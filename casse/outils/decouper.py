# decouper.py <nom> : découpe un modèle de import/ en morceaux qui montrent leur intérieur -> casse/modeles/<nom>.glb
import bpy, bmesh, sys, random, math
from mathutils import Vector, noise
# genre : plein (coupe remplie) ou coque (épaisseur en m) ; n morceaux ; fil = allongement des éclats selon le grand axe ; fer = armature
R = {
 'wooden_crate_01': ('coque', 12, 2.6, .018), 'wooden_military_crate': ('coque', 14, 2.6, .02), 'wooden_picnic_table': ('coque', 18, 3.0, .03),
 'Barrel_01': ('coque', 9, 1, .004), 'barrel_03': ('coque', 9, 1, .004), 'metal_jerrycan_green': ('coque', 6, 1, .003),
 'plastic_monobloc_chair_01': ('coque', 9, 1, .005), 'old_tyre': ('coque', 6, 1, .012), 'trashbag': ('coque', 7, 1, .004), 'cardboard_box_01': ('coque', 6, 1, .005),
 'bh_sacs_sable': ('coque', 16, 1, .012), 'concrete_road_barrier': ('plein', 16, 1, 0), 'stone_fire_pit': ('plein', 12, 1, 0),
 'sf_tente_militaire': ('coque', 26, 1, .01), 'sf_camion_ural': ('coque', 26, 1, .012), 'sf_epave_pickup': ('coque', 20, 1, .01), 'sf_epave_berline': ('coque', 18, 1, .01),
 'bh_barque': ('coque', 18, 3.0, .025), 'poteau_elec_a': ('plein', 9, 1, 0), 'kit_porte': ('coque', 10, 2.4, .03)}
nom = sys.argv[-1]; genre, n, fil, ep = R[nom]; random.seed(nom); base = '/home/user/godot/BlightedGodot/'
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f'{base}import/{nom}/{nom}.gltf')
src = bmesh.new(); mats = []
for o in [o for o in bpy.data.objects if o.type == 'MESH']:
    me = o.data.copy(); me.transform(o.matrix_world); dec = len(mats); mats += [m.name for m in me.materials]
    for p in me.polygons: p.material_index += dec
    src.from_mesh(me)
bmesh.ops.remove_doubles(src, verts=src.verts, dist=1e-4 * max(1, max(v.co.length for v in src.verts) * .1))
co = [v.co for v in src.verts]; lo = Vector([min(c[i] for c in co) for i in range(3)]); hi = Vector([max(c[i] for c in co) for i in range(3)]); T = hi - lo; G = max(T); ax = list(T).index(G)
ech = {'sf_epave_pickup': 5.3 / G, 'sf_epave_berline': 4.3 / G, 'barrel_03': .93 / G, 'plastic_monobloc_chair_01': .88 / G, 'old_tyre': .8 / G, 'stone_fire_pit': 1.45 / G, 'bh_sacs_sable': 3.5 / G}.get(nom, 1.)   # taille en jeu
ep /= ech; DED = len(mats)
def neuve(m):
    x = bpy.data.materials.new(m + '_x'); return x
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for m in list(bpy.data.materials): bpy.data.materials.remove(m)
M = [bpy.data.materials.new(m) for m in mats] + [bpy.data.materials.new('dedans'), bpy.data.materials.new('fer')]
K = Vector((1, 1, 1)); K[ax] = 1 / fil                                  # espace resserré selon le fil : éclats allongés
def mul(a, b): return Vector((a.x * b.x, a.y * b.y, a.z * b.z))
# graines : tirées sur la surface, éloignées les unes des autres
src.faces.ensure_lookup_table(); aires = [f.calc_area() for f in src.faces]; g = []
if nom == 'poteau_elec_a': g = [Vector(((lo.x + hi.x) / 2 + random.uniform(-.05, .05), (lo.y + hi.y) / 2, lo.z + T.z * (i + .5) / n)) for i in range(n)]
else:
    cand = [f.calc_center_median() + Vector([random.gauss(0, .02) * G for _ in range(3)]) for f in random.choices(src.faces, aires, k=400)]; g = [cand[0]]
    while len(g) < n: g.append(max(cand, key=lambda c: min(mul(c - q, K).length for q in g)))
uv = None; objs = []
for i, s in enumerate(g):
    b = src.copy(); uvl = b.loops.layers.uv.active
    for j, q in enumerate(g):
        if i == j or not b.faces: continue
        d = mul(q - s, mul(K, K)); mi = (s + q) / 2
        d += Vector([random.uniform(-.12, .12) * d.length for _ in range(3)]) if i < j and nom != 'poteau_elec_a' else Vector(); d.normalize()
        if i > j: d = -cle[(j, i)]
        else: globals().setdefault('cle', {})[(i, j)] = d.copy()
        r = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], dist=1e-6 * G, plane_co=mi, plane_no=d, clear_outer=True)
        if genre == 'plein':
            e = [x for x in r['geom_cut'] if isinstance(x, bmesh.types.BMEdge)]
            if e:
                if nom == 'poteau_elec_a':                               # bois debout : un éventail par contour, puis des échardes
                    f = {'geom': []}; reste = set(e)
                    while reste:
                        pile = [reste.pop()]; ile = []
                        while pile:
                            y = pile.pop(); ile.append(y)
                            for v in y.verts:
                                for z in v.link_edges:
                                    if z in reste: reste.discard(z); pile.append(z)
                        vs = {v for y in ile for v in y.verts}
                        if len(ile) < 3: continue
                        m0 = b.verts.new(sum((v.co for v in vs), Vector()) / len(vs))
                        for y in ile: f['geom'].append(b.faces.new((y.verts[0], y.verts[1], m0)))
                    b.normal_update()
                else: f = bmesh.ops.triangle_fill(b, use_beauty=True, use_dissolve=False, edges=e, normal=d)
                for x in f['geom']:
                    if isinstance(x, bmesh.types.BMFace):
                        x.material_index = DED
                        if x.normal.dot(d) < 0: x.normal_flip()
    if len(b.faces) < 4: b.free(); continue
    if genre == 'plein':                                                # cassure rugueuse
        fi = [f for f in b.faces if f.material_index == DED]
        for _ in range(3 if nom == 'poteau_elec_a' else 2):
            ed = [e for e in {e for f in b.faces if f.material_index == DED for e in f.edges} if e.calc_length() > (.03 if nom == 'poteau_elec_a' else .075) / ech and all(f.material_index == DED for f in e.link_faces)]
            if ed: bmesh.ops.subdivide_edges(b, edges=ed, cuts=1); bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 3])
        for v in b.verts:
            if nom == 'poteau_elec_a':
                if v.link_faces and all(f.material_index == DED for f in v.link_faces): h_ = noise.noise(Vector((v.co.x * 34, v.co.y * 34, round(v.co.z * 2)))); v.co.z += (h_ * .16 + abs(h_) * .05) * (1 if v.normal.z >= 0 else 1)
                continue
            if v.link_faces and all(f.material_index == DED for f in v.link_faces): v.co += v.normal * (noise.noise(v.co * ech * 14) * .03 + noise.noise(v.co * ech * 40) * .012) / ech
        if uvl:
            for f in b.faces:
                if f.material_index == DED:
                    a = max(range(3), key=lambda k: abs(f.normal[k])); u, w = [(1, 2), (0, 2), (0, 1)][a]
                    for l in f.loops: l[uvl].uv = (l.vert.co[u] * ech, l.vert.co[w] * ech)
    c = sum((v.co for v in b.verts), Vector()) / len(b.verts)
    for v in b.verts: v.co -= c
    me = bpy.data.meshes.new(f'm{len(objs)}'); b.to_mesh(me); b.free()
    for m in M: me.materials.append(m)
    o = bpy.data.objects.new(f'm{len(objs)}', me); o.location = c; bpy.context.collection.objects.link(o)
    if genre == 'coque':
        s_ = o.modifiers.new('s', 'SOLIDIFY'); s_.thickness = ep; s_.offset = -1; s_.use_rim = True; s_.material_offset = DED if len(mats) == 1 else 0; s_.material_offset_rim = DED; s_.use_even_offset = False
        bpy.context.view_layer.update(); n2 = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = n2
    if nom == 'concrete_road_barrier':                                  # fers à béton qui dépassent de chaque cassure
        x = bmesh.new(); x.from_mesh(o.data); vs = [v.co for v in o.data.vertices]; a0 = min(v[ax] for v in vs); a1 = max(v[ax] for v in vs); autres = [k for k in range(3) if k != ax]
        for h in (.22, .5, .78):
            for l in (.34, .66):
                p = Vector(); p[2] = lo.z + T.z * h; y = [k for k in autres if k != 2][0]; larg = T[y] * (1 - h * .72); p[y] = (lo[y] + hi[y]) / 2 + (l - .5) * larg
                q = p - c
                ins = [v for v in vs if abs(v[2] - q[2]) < .13 and abs(v[y] - q[y]) < .13]
                if len(ins) < 4: continue
                b0 = max(min(v[ax] for v in ins) - random.uniform(.03, .14), lo[ax] - c[ax] + .03); b1 = min(max(v[ax] for v in ins) + random.uniform(.03, .14), hi[ax] - c[ax] - .03)
                if b1 - b0 < .1: continue
                cen = q.copy(); cen[ax] = 0; seg = 6; an = []; plis = [random.uniform(-.035, .035) for _ in range(4)]
                for t in range(5):
                    pos = cen.copy(); pos[ax] = b0 + (b1 - b0) * [0, .12, .5, .88, 1][t]
                    if t in (0, 4): pos[2] += plis[0 if t == 0 else 1]; pos[y] += plis[2 if t == 0 else 3]
                    ring = []
                    for k in range(seg):
                        w = pos.copy(); w[2] += math.cos(k * math.tau / seg) * .007; w[y] += math.sin(k * math.tau / seg) * .007; ring.append(x.verts.new(w))
                    an.append(ring)
                fs = [x.faces.new((an[t][k], an[t][(k + 1) % seg], an[t + 1][(k + 1) % seg], an[t + 1][k])) for t in range(4) for k in range(seg)] + [x.faces.new(an[0]), x.faces.new(an[-1])]
                for f in fs: f.material_index = DED + 1
                bmesh.ops.recalc_face_normals(x, faces=fs)
        x.to_mesh(o.data); x.free()
    o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.set_sharp_from_angle(angle=math.radians(38)); objs.append(o)
import json
def coque(o):
    x = bmesh.new()
    for v in o.data.vertices: x.verts.new(v.co)
    x.verts.ensure_lookup_table(); r = bmesh.ops.convex_hull(x, input=x.verts); h = [v.co.copy() for v in {e for e in r['geom'] if isinstance(e, bmesh.types.BMVert)}]; x.free(); k = [max(h, key=lambda c: c.length)]
    while len(k) < min(20, len(h)): k.append(max(h, key=lambda c: min((c - q).length_squared for q in k)))
    return [round(q, 5) for c in k for q in (c.x, c.z, -c.y)]
json.dump([{'c': [o.location.x, o.location.z, -o.location.y], 'p': coque(o)} for o in objs], open(f'{base}casse/modeles/{nom}.json', 'w'), separators=(',', ':'))
bpy.ops.export_scene.gltf(filepath=f'{base}casse/modeles/{nom}.glb', export_format='GLB', export_image_format='NONE', export_tangents=False, export_animations=False, export_apply=False)
print('DECOUPE', nom, len(objs), 'morceaux', sum(len(o.data.polygons) for o in objs), 'faces', 'matières', mats)
