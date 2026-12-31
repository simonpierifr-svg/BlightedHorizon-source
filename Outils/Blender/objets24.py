"""objets24.py <Resources/Props> <dossier des vues> [noms…]   (sans nom : tout)
Objets tenus en main ou ramassés, refaits de près : pierre éclatée, ficelles, chiffons, lames usées, filons, cartons imprimés.
Repère : avant vers -Y ; les manches sont couchés le long de X, la tête vers +X (soit -X dans Unity, comme les anciens modèles)."""
import re, struct
import modeles_forge as mf
from modeles_forge import *
from forge import _lin, _pose
T24 = {}; V = Vector; PRES = {}
def objet(pres=None, **k):
    def d(f): T24[f.__name__] = (f, {**dict(tex=1024, tris=9000), **k}); PRES[f.__name__] = pres; return f
    return d
br = lambda x, y=0., z=0.: noise.noise(V((x, y, z)))
fr = lambda x, y=0., z=0., o=4: noise.fractal(V((x, y, z)), 1., 2., o)
def vf(x, y, z=0.): return noise.voronoi(V((x, y, z)))[0][0]
def soude(o, angle=60, d=2e-6):
    """recolle la couture d'une nappe fermée"""
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=d); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-7); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    for p in o.data.polygons: p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(angle)); return o
def sans_face(o, d):
    """retire les faces jamais vues (envers des planches) : la texture sert au reste"""
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.dot(V(d)) > .95], context="FACES"); bm.to_mesh(o.data); bm.free(); return o
def unir(o, autres):
    """soude des cristaux au rocher : un seul morceau, donc rien ne se perd quand on ne tient que lui"""
    for a in autres:
        m = o.modifiers.new("u", "BOOLEAN"); m.operation = "UNION"; m.solver = "EXACT"; m.object = a
        if hasattr(m, "material_mode"): m.material_mode = "TRANSFER"
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="u"); PIECES.remove(a); bpy.data.objects.remove(a)
    o.data.set_sharp_from_angle(angle=math.radians(40)); return o
def change(nom, m):
    """remplace une matière d'un modèle de modeles_forge"""
    for o in PIECES:
        for i, x in enumerate(o.data.materials):
            if x and x.name == nom: o.data.materials[i] = m.m
def xyz(s, co): q = s.n("ShaderNodeSeparateXYZ"); s.l(co, q.inputs[0]); return q.outputs
def fois(s, *a):
    r = a[0]
    for x in a[1:]: r = s.math("MULTIPLY", r, x)
    return r

# ================================================================ matières
def mat_silex(nom="silex", col="6a645d", col2="3d3935", cortex=.55, **k):
    """pierre dure éclatée : zones claires et sombres, reste de croûte crayeuse, arêtes blanchies"""
    def f(s, co, c, r, me, h):
        b = s.bruit(co, 34., 7, .62, 1.6); q = s.mix(s.rampe(b, .44, .6), c, _lin("7d7569")); q = s.mix(fois(s, s.rampe(s.bruit(co, 160., 5, .7), .58, .7), .5), q, _lin("2f2c29")); x = s.rampe(s.bruit(co, 15., 6, .62), 1.22 - cortex, 1.25 - cortex)
        q = s.mix(x, q, _lin("b9ab8d")); return q, s.mixf(x, s.math("ADD", .42, s.math("MULTIPLY", b, .22)), .92), 0., s.math("ADD", s.math("MULTIPLY", h, .3), s.math("MULTIPLY", x, .35))
    return M(nom, col, col2=col2, motif=f, **{**dict(rug=.5, ech=30, var=.5, usure=.5, sous=("aaa396", 0, .55), rayon=.0012, sale=.45, crasse="2a2119", relief=.3, ech_relief=420), **k})
def mat_ficelle(nom="ficelle", col="a8906a", col2="6d5738", pas=520., **k):
    """brins tordus, fibres qui dépassent, crasse entre les tours"""
    def f(s, co, c, r, me, h):
        t = s.math("MULTIPLY", s.math("ADD", s.onde(s.echelle(co, (1, 1, 1), (.5, .3, .6)), pas, 2.5, "X"), s.onde(s.echelle(co, (1, 1, 1), (.2, .7, -.5)), pas, 2.5, "Y")), .5); g = s.bruit(co, 1500., 3, .7)
        return s.mix(s.math("MULTIPLY", s.rampe(t, .55, .2), .75), s.mix(s.math("MULTIPLY", s.rampe(g, .55, .75), .5), c, _lin("cdb98f")), _lin("33261a")), .95, 0., s.math("ADD", s.math("MULTIPLY", t, .9), s.math("MULTIPLY", g, .3))
    return M(nom, col, col2=col2, motif=f, **{**dict(rug=.95, ech=60, var=.6, usure=0, sale=.7, crasse="1c140d", rayon=.0014, relief=.2), **k})
def mat_manche(nom="manche", x_main=None, brule=None, col="86694a", col2="4f3823", **k):
    """branche écorcée : fibres, restes d'écorce, zone de prise noircie par la main ; brule=(x0, x1) : bois noirci au feu"""
    def f(s, co, c, r, me, h):
        v = s.echelle(co, (1, 13, 13)); fib = s.bruit(v, 7., 10, .68, .5); fin = s.bruit(v, 34., 6, .7); q = s.mix(s.rampe(fib, .36, .66), _lin(col), _lin(col2)); q = s.mix(fois(s, s.rampe(fin, .5, .72), .7), q, _lin("21160d"))
        e = s.rampe(s.bruit(s.echelle(co, (1, 2.2, 2.2)), 17., 7, .66), .57, .6); q = s.mix(e, q, s.mix(s.rampe(fin, .35, .65), _lin("5b4a3a"), _lin("2c2119"))); X = xyz(s, co)[0]; ru = s.math("ADD", .66, s.math("MULTIPLY", fib, .22)); hh = s.math("ADD", s.math("ADD", s.math("MULTIPLY", fib, -.9), s.math("MULTIPLY", fin, -.6)), s.math("MULTIPLY", e, .7))
        if x_main: d = s.math("ABSOLUTE", s.math("SUBTRACT", X, x_main[0])); m = fois(s, s.rampe(s.math("ADD", d, s.math("MULTIPLY", s.math("SUBTRACT", fib, .5), .06)), x_main[1], x_main[1] * .4), .62); q = s.mix(m, q, _lin("2b1d12")); ru = s.mixf(m, ru, .42)
        if brule: m = s.rampe(s.math("ADD", X, s.math("MULTIPLY", s.math("SUBTRACT", s.bruit(co, 40., 6, .7), .5), .09)), brule[0], brule[1]); q = s.mix(m, q, s.mix(s.rampe(fin, .4, .7), _lin("16130f"), _lin("3a332c"))); ru = s.mixf(m, ru, .85)
        return q, ru, 0., hh
    return M(nom, col, motif=f, **{**dict(usure=.35, sous=("b0946b", 0, .75), sale=.45, crasse="150f09", rayon=.003), **k})
def mat_chiffon(nom="chiffon", col="8d7f68", col2="5f5341", brule=None, axe=0, pas=900., tache="3a2a1a", **k):
    """toile déchirée : trame, taches, bords brûlés"""
    def f(s, co, c, r, me, h):
        a, b, d = (s.onde(co, pas, 1.5, x) for x in "XYZ"); t = s.math("MULTIPLY", s.math("ADD", s.math("ADD", a, b), d), .33); q = s.mix(s.math("MULTIPLY", t, .4), c, s.mul(c, .5)); q = s.mix(fois(s, s.rampe(s.bruit(co, 26., 7, .66), .5, .62), .7), q, _lin(tache)); ru = .94; g = s.bruit(co, 70., 8, .7)
        if brule: m = s.rampe(s.math("ADD", xyz(s, co)[axe], s.math("MULTIPLY", s.math("SUBTRACT", g, .5), brule[2])), brule[0], brule[1]); q = s.mix(s.rampe(m, .05, .55), q, _lin("3b2110")); q = s.mix(s.rampe(m, .4, .8), q, s.mix(s.rampe(s.bruit(co, 240., 5, .7), .45, .68), _lin("100e0c"), _lin("45403a")))
        return q, ru, 0., s.math("ADD", s.math("MULTIPLY", t, .5), s.math("MULTIPLY", g, .5))
    return M(nom, col, col2=col2, motif=f, **{**dict(rug=.94, ech=20, var=.6, usure=.25, sous=("b5a78c", 0, .95), sale=.6, crasse="17110b", rayon=.002, relief=.2), **k})
def mat_lame(nom="acier", x_g=0., sens=1, col="8f8c86", col2="5d5a55", rouille=.55, traits=(60, 1.6, 60), **k):
    """acier travaillé : traits de lime, taches brunes, rouille près de la garde et par plaques"""
    def f(s, co, c, r, me, h):
        t = s.bruit(s.echelle(co, traits), 14., 4, .7); t2 = s.bruit(s.echelle(co, (22, 5, 22), (0, 0, .5)), 16., 3, .6); q = s.mix(fois(s, s.rampe(t, .42, .66), .55), c, _lin("b9b5ac")); q = s.mix(fois(s, s.rampe(t2, .6, .66), .5), q, _lin("47433e")); ru = s.math("ADD", .24, s.math("MULTIPLY", t, .3)); pat = s.rampe(s.bruit(co, 20., 7, .65), .47, .62); q = s.mix(fois(s, pat, .55), q, _lin("4d443a")); ru = s.math("ADD", ru, s.math("MULTIPLY", pat, .16))
        d = s.math("MULTIPLY", s.math("SUBTRACT", xyz(s, co)[0], x_g), float(sens)); n = s.bruit(co, 55., 10, .72); z = s.rampe(s.math("ADD", n, s.math("MULTIPLY", s.rampe(d, .07, 0.), .2)), .79 - .27 * rouille, .85 - .27 * rouille); cr = s.mix(s.rampe(s.bruit(co, 420., 6, .7), .35, .65), _lin("371c0f"), _lin("7c4523"))
        return s.mix(z, q, cr), s.mixf(z, ru, .93), s.mixf(z, 1., 0.), s.math("ADD", s.math("MULTIPLY", t, .3), s.math("MULTIPLY", z, s.math("ADD", .3, s.bruit(co, 700., 4, .7))))
    return M(nom, col, col2=col2, metal=1, motif=f, **{**dict(rug=.35, ech=26, var=.35, usure=.35, sous=("c9c5bc", 1, .24), sale=.35, rayon=.0012, relief=.1), **k})
def carton(nom, col, sous, **k): return M(nom, col, **{**dict(rug=.86, usure=.75, sous=(sous, 0, .92), rayon=.0014, sale=.35, ech=45, var=.35, relief=.35, ech_relief=600, crasse="3a2f22"), **k})
def use(d, w, h, g, col, n=260, t=3):
    """impression frottée : petits manques et plis"""
    rd = random.Random(g)
    for _ in range(n): x, y = rd.uniform(0, w), rd.uniform(0, h); l = rd.expovariate(1 / 9.); a = rd.uniform(0, 6.3); d.line((x, y, x + l * cos(a), y + l * sin(a)), fill=col, width=rd.randint(1, t))
    for _ in range(3): x = rd.uniform(0, w); d.line((x, 0, x + rd.uniform(-60, 60), h), fill=col, width=1)

# ================================================================ formes
def silex(contour, mat, g=1, nu=64, nv=52, ech=60., creux=.55, c=(0, 0, 0), rot=(0, 0, 0), etire=.6):
    """pierre taillée à plat le long de +X. contour(u) -> x, y bas, y haut, épaisseur ; chaque éclat laisse une cuvette bordée d'arêtes vives"""
    n0 = len(PIECES)
    def f(u, v):
        t = 2 * pi * v; x, a, b, e = contour(u); s_ = cos(t); sd = 1 if sin(t) >= 0 else -1; m, l = (a + b) / 2, (b - a) / 2; l *= 1 + .10 * br(x * 95, s_ * 2, g) - .10 * max(0, br(x * 210, round(s_) * 5., g + 3)); y = m + l * s_; F = vf(x * ech + g * 3.1, y * ech * etire + g, sd * 4. + g)
        p = (1 - abs(s_) ** 2.4) ** .75; return (x + .0016 * br(y * 70, g), y, sd * e / 2 * p * (1 - creux * .45 + creux * 1.5 * min(.9, F * F)) + .0012 * br(x * 40, y * 40, g))
    soude(nappe(f, nu, nv, mat), 24); return deplace(depuis(n0), c, rot)
def branche(xs, rs, mat, c=(0, 0), g=1, courbe=.004, noeuds=(), sg=18, taille=0, morceaux=1):
    """manche tiré d'une branche : xs, rs = profil ; noeuds = [(x, angle)] ; morceaux : coupé pour une texture plus fine (jonctions sous les liens)"""
    L = xs[-1] - xs[0]; n = max(24, int(L / .011)); X = [xs[0]] * 3 + list(np.linspace(xs[0], xs[-1], n)[1:-1]) + [xs[-1]] * 3; F = [0, .82, .97] + [1] * (n - 2) + [.97, .82, 0]; X[2] += .0012; X[-3] -= .0012
    def f(i, v):
        t = 2 * pi * v; x = X[i]; r = float(np.interp(x, xs, rs)) * F[i] * (1 + .07 * fr(x * 9, cos(t) * .8, sin(t) * .8 + g, 3) + .02 * br(x * 60, cos(t) * 3, sin(t) * 3 + g))
        for xn, an in noeuds: r += rs[0] * .3 * math.exp(-((x - xn) / .009) ** 2 - ((((t - an + pi) % (2 * pi)) - pi) / .55) ** 2)
        if taille: k = 2 * pi / taille; q = (t % k) - k / 2; r *= .5 * (1 + cos(k / 2) / cos(q)) if F[i] else 1
        return (x, c[0] + r * cos(t) + courbe * sin((x - xs[0]) / L * pi * 1.7 + g), c[1] + r * sin(t) + courbe * .6 * sin((x - xs[0]) / L * pi * 2.6 + g * 2))
    N = len(X) - 1; b = [round(N * k / morceaux) for k in range(morceaux + 1)]
    for a, z in zip(b, b[1:]): soude(nappe(lambda u, v, a=a, z=z: f(a + round(u * (z - a)), v), z - a, sg, mat), 50)
def ligature(x0, x1, ry, rz, tours, r, mat, c=(0, 0), g=1, n=14, bout=True):
    """ficelle enroulée serrée autour de X ; ry, rz : nombres ou fonctions de x"""
    P_ = []; Y = ry if callable(ry) else (lambda x: ry); Z = rz if callable(rz) else (lambda x: rz)
    for i in range(int(tours * n) + 1): a = 2 * pi * i / n + g; t = i / (tours * n); x = x0 + (x1 - x0) * (t + .35 / tours * br(i * .07, g)); k = r * (.7 + .5 * br(i * .11, g, 5)); P_.append((x, c[0] + (Y(x) + k) * cos(a), c[1] + (Z(x) + k) * sin(a)))
    if bout: a = V(P_[-1]); d = (a - V(P_[-2])).normalized(); P_ += [a + d * .006 + V((.001, 0, -.001)), a + d * .013 + V((.004, 0, -.005)), a + d * .017 + V((.008, 0, -.011))]
    return tube(P_, r, mat, 6, 0)
def boucle(c, a, b, r, mat, n=22, carre=.0):
    """tour de lien : ellipse d'axes a et b"""
    a, b, c = V(a), V(b), V(c); return tube([c + a * (cos(t) * (1 + carre * abs(sin(2 * t)))) + b * (sin(t) * (1 + carre * abs(sin(2 * t)))) + V((.0004 * br(i, 1), .0005 * br(i, 2), .0005 * br(i, 3))) for i, t in enumerate(2 * pi * k / n for k in range(n))], r, mat, 6, 0, True)
def bandage(x0, x1, rayon, pas, h, mat, c=(0, 0), g=1, nu=70, nv=30, fronce=.0012, bouts=True, plat=1.):
    """bande de toile ou de cuir enroulée autour de X : marche nette à chaque tour, fronces"""
    R = rayon if callable(rayon) else (lambda x: rayon)
    def f(u, v):
        t = 2 * pi * v; x = x0 + (x1 - x0) * u; w = pas * (1 + .25 * br(x * 20, g)); p = ((x - x0) / w + v + .12 * br(cos(t), sin(t), x * 30 + g)) % 1.; r = R(x) + h * (1 - p) + fronce * fr(x * 130, cos(t) * 2.4, sin(t) * 2.4 + g)
        if bouts: r *= math.sqrt(max(0., 1 - max(0, 1 - min(u, 1 - u) / .035) ** 2)) if min(u, 1 - u) < .035 else 1
        return (x, c[0] + r * cos(t), c[1] + r * sin(t) * plat)
    return soude(nappe(f, nu, nv, mat), 38)
def pan(p0, d, larg, mat, g=1, n=10, l=6, chute=.5, ep=.0011):
    """bout de chiffon qui pend"""
    p0, d, w = V(p0), V(d), V(larg)
    def f(u, v): q = p0 + d * u + w * ((v - .5) * (1 - .25 * u + .2 * br(u * 5, g))) + V((0, 0, -chute * d.length * u * u)); return q + V((br(u * 4, v * 3, g), br(u * 4, v * 3, g + 5), br(u * 5, v * 4, g + 9))) * d.length * .13 - d * (.12 * abs(br(v * 9, g)) * u)
    return nappe(f, n, l, mat, ep)
def tranchant(st, mat, fil, c=(0, 0, 0), rot=(0, 0, 0)):
    """lame à deux biseaux : st = [(x, y dos, y arête du biseau, y fil, épaisseur)] ; double : y dos est aussi un fil si l'épaisseur du dos est nulle"""
    n0 = len(PIECES); N = len(st) - 1
    def face(s, a, b, za, zb): return lambda u, v: (lambda q: (q[0], q[a] * (1 - v) + q[b] * v, s * (za * (1 - v) + zb * v) * q[4]))(st[round(u * N)])
    for s in (1, -1): nappe(face(s, 1, 2, .5, .5), N, 3, mat); nappe(face(s, 2, 3, .5, .03), N, 2, fil)
    nappe(lambda u, v: (lambda q: (q[0], q[1], (v - .5) * q[4]))(st[round(u * N)]), N, 1, mat); nappe(lambda u, v: (lambda q: (q[0], q[3], (v - .5) * .06 * q[4]))(st[round(u * N)]), N, 1, fil)
    a = st[0]; nappe(lambda u, v: (a[0], a[1] + (a[2] - a[1]) * u, (v - .5) * a[4]), 1, 1, mat); return deplace(depuis(n0), c, rot)

# ================================================================ 1-4 pierres, filons, coffre, champignon
@objet(tris=9000)
def bh_pierre():
    """bloc de roche fraîchement cassé : faces claires à gros grain, dessus patiné, lichen, terre dessous"""
    def f(s, co, c, r, me, h):
        g = s.bruit(co, 190., 7, .7); g2 = s.bruit(co, 620., 3, .7); q = s.mix(fois(s, s.rampe(g2, .52, .64), .55), c, _lin("b5aea1")); q = s.mix(fois(s, s.rampe(g2, .44, .34), .6), q, _lin("403c38")); q = s.mix(fois(s, s.rampe(s.bruit(s.echelle(co, (1, 1, 3.5), (.5, .3, 0)), 24., 7, .7), .47, .6), .5), q, _lin("57504a")); X = xyz(s, co); d = s.bruit(co, 26., 8, .66); p = s.rampe(s.math("ADD", s.math("MULTIPLY", X[2], 9.), s.math("MULTIPLY", s.math("SUBTRACT", d, .5), 1.6)), .5, .85); q = s.mix(fois(s, p, .7), q, _lin("5a5348"))
        li = fois(s, s.rampe(s.bruit(co, 38., 6, .6, .6), .6, .63), p); q = s.mix(li, q, s.mix(s.rampe(s.bruit(co, 300., 3), .4, .6), _lin("8f9172"), _lin("c0bd9c"))); t = s.rampe(s.math("ADD", X[2], s.math("MULTIPLY", s.math("SUBTRACT", d, .5), .05)), .022, .004); q = s.mix(fois(s, t, .85), q, _lin("4a3727")); return q, s.math("ADD", .8, s.math("MULTIPLY", li, .12)), 0., s.math("ADD", s.math("MULTIPLY", g, .55), s.math("ADD", s.math("MULTIPLY", d, .7), s.math("MULTIPLY", li, .5)))
    M.sepr = lambda s, c: (lambda q: (s.l(c, q.inputs[0]), q.outputs[0])[1])(s.n("ShaderNodeSeparateColor"))
    m = M("roche", "8f8a82", col2="6f6a63", motif=f, rug=.85, ech=20, var=.5, usure=.45, sous=("bdb7aa", 0, .85), rayon=.004, sale=.5, crasse="2b231b", relief=.3); roche(.081, 137, m, (0, 0, .05), 6, 3, (1.12, .84, .74), .03, (6, -4, 20))
    o = PIECES[-1]
    for v in o.data.vertices: p = v.co; k = vf(p.x * 24, p.y * 24, p.z * 24); v.co = p + (p - V((0, 0, .05))).normalized() * (.012 * min(.8, k) ** 2 - .003 + .0022 * fr(p.x * 60, p.y * 60, p.z * 60, 4) + .0016 * abs(fr(p.x * 25, p.y * 25, p.z * 90, 3)))
    o.data.set_sharp_from_angle(angle=math.radians(34))
def filon(nom, col, col2, halo, coeur, metal, rug, ech, larg, eclat=None, **k):
    """gangue traversée par des veines : halo d'altération large, minerai au milieu"""
    def f(s, co, c, r, me, h):
        n = s.bruit(co, ech, 5, .55, 1.4); n2 = s.bruit(co, ech * .55, 6, .6, .8); d = s.math("ABSOLUTE", s.math("SUBTRACT", n, .5)); w = s.math("ADD", larg, s.math("MULTIPLY", s.math("SUBTRACT", n2, .5), larg * 2.2)); H = s.rampe(d, s.math("MULTIPLY", w, 2.4), w); C = s.rampe(d, w, s.math("MULTIPLY", w, .55)); g = s.voronoi(co, 210.); g3 = s.bruit(co, 170., 6, .7)
        q = s.mix(fois(s, s.rampe(g3, .5, .66), .6), c, _lin(col2)); q = s.mix(s.math("MULTIPLY", H, .92), q, s.mix(s.rampe(g3, .38, .62), _lin(halo[0]), _lin(halo[1]))); q = s.mix(C, q, s.mix(s.rampe(g, .25, .7), _lin(coeur[0]), _lin(coeur[1])))
        return q, s.mixf(C, .88, rug), s.mixf(C, 0., metal), s.math("ADD", s.math("ADD", s.math("MULTIPLY", h, .6), s.math("MULTIPLY", H, .25)), s.math("MULTIPLY", C, s.math("ADD", .5, s.math("MULTIPLY", g, .9))))
    return M(nom, col, col2=col2, motif=f, **{**dict(rug=.88, ech=22, var=.55, usure=.35, sous=("a59d90", 0, .9), rayon=.0035, sale=.45, crasse="241b13", relief=.8, ech_relief=140), **k})
# M.rampe attend des nombres : version qui accepte des bornes calculées
def _rampe(s, v, a, b):
    x = s.n("ShaderNodeMapRange"); x.interpolation_type = "SMOOTHSTEP"; s._in(v, x.inputs[0]); s._in(a, x.inputs[1]); s._in(b, x.inputs[2]); return x.outputs[0]
M.rampe = _rampe
def sur(o, g, n, zmin=.02, vers=None):
    """points et normales au hasard à la surface d'un rocher, groupés autour de « vers »"""
    rd = random.Random(g); L = [(v.co.copy(), v.normal.copy()) for v in o.data.vertices if v.co.z > zmin]; r = []
    if vers: L.sort(key=lambda p: min((p[0] - V(q)).length for q in vers)); L = L[:max(n * 5, 60 * len(vers))]
    for _ in range(4000):
        p = rd.choice(L)
        if all((p[0] - q[0]).length > .0095 for q in r): r.append(p)
        if len(r) >= n: break
    return r
def cube(p, d, t, m, rd): o = boite((t, t * rd.uniform(.8, 1.1), t * rd.uniform(.8, 1.2)), (0, 0, 0), m, .0005, 1, (rd.uniform(-35, 35), rd.uniform(-35, 35), rd.uniform(0, 90))); o.data.transform(Matrix.Translation(p - d * t * .1)); return o
def cristal(p, d, l, r, m, rd):
    """cristal de soufre : double pyramide tronquée"""
    o = tour([(0, -l * .5), (r * .8, -l * .3), (r, 0), (r * .72, l * .3), (r * .22, l * .5), (0, l * .52)], m, 6 if rd.random() < .4 else 4, lisse=20); d = (d + V((rd.gauss(0, .4), rd.gauss(0, .4), rd.gauss(0, .4)))).normalized(); o.data.transform(Matrix.Translation(p + d * l * .22) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4() @ Matrix.Rotation(rd.uniform(0, 3), 4, "Z") @ Matrix.Diagonal((1, rd.uniform(.6, 1), 1, 1))); return o
@objet(tris=8000)
def bh_minerai():
    p = filon("minerai", "857a6e", "5b5249", ("40200f", "6b3819"), ("8a8781", "56524d"), .9, .36, 15., .055, usure=.4); fe = acier("fer", "6f6b66", .4, rayon=.0025, rouille=.75, sale=.5, usure=.6); rd = random.Random(4)
    o = roche(.082, 4, p, (0, 0, .055)); unir(o, [cube(a, n, rd.uniform(.008, .015), fe, rd) for a, n in sur(o, 5, 7, .045, [(-.03, -.06, .06), (.05, -.02, .09)])]); roche(.034, 8, p, (.095, -.05, .02), 4); roche(.022, 9, p, (-.085, -.065, .014), 4)
@objet(tris=9500)
def bh_minerai_riche():
    p = filon("minerai", "5d5650", "37322f", ("4a3d30", "77644a"), ("d3d0c8", "a19d94"), 1., .22, 19., .075); py = acier("galene", "c4c0b4", .2, col2="8f8b80", rayon=.0012, sale=.3, usure=.4, sous=("efece2", 1, .14), var=.5, ech=90); rd = random.Random(14)
    o = roche(.08, 14, p, (0, 0, .055)); unir(o, [cube(a, n, rd.uniform(.007, .019), py, rd) for a, n in sur(o, 15, 24, .045, [(-.04, -.05, .05), (.03, -.03, .1), (.06, -.03, .05)])])
    q = roche(.036, 18, p, (-.09, -.045, .021), 4); unir(q, [cube(a, n, rd.uniform(.006, .012), py, rd) for a, n in sur(q, 16, 6, .02)]); roche(.024, 19, p, (.08, -.07, .015), 4)
@objet(tris=9500)
def bh_soufre_brut():
    p = filon("soufre", "7d7466", "544c41", ("9a8330", "c4a837"), ("e6cb3a", "b89a1e"), 0., .5, 15., .034); so = M("cristaux", "e8cc3c", col2="c39f1f", rug=.24, ech=70, var=.5, usure=.4, sous=("f5e88e", 0, .3), rayon=.0014, sale=.3, crasse="6b5212", relief=.12, ech_relief=300); rd = random.Random(24)
    o = roche(.08, 24, p, (0, 0, .055)); unir(o, [cristal(a, n, rd.uniform(.014, .034), rd.uniform(.0045, .009), so, rd) for a, n in sur(o, 25, 34, .04, [(-.035, -.06, .05), (.02, -.02, .1), (.055, -.045, .045)])])
    q = roche(.032, 28, p, (.09, .045, .02), 4); unir(q, [cristal(a, n, rd.uniform(.01, .02), rd.uniform(.003, .006), so, rd) for a, n in sur(q, 26, 6, .02)]); roche(.026, 29, p, (.05, -.09, .016), 4)
@objet(tris=9500, pres=((-.1, -.35, .4), .55))
def bh_grand_coffre():
    """grand coffre de planches : montants, cornières et bandes de fer rivetées, moraillon et cadenas, poignées de corde"""
    b = bois("planches", "80664a", "4a3522", 1.1, "X", rayon=.007, usure=.6, sous=("a58c68", 0, .8), sale=.6); b2 = bois("montants", "6d553c", "3d2b1b", 1.1, "Z", rayon=.007, usure=.6, sous=("a58c68", 0, .8), sale=.6); f = acier("ferrures", "625e58", .5, col2="3f3c38", rayon=.004, rouille=.62, usure=.6, sale=.6); co = mat_ficelle("corde", rayon=.004, pas=170.); rd = random.Random(3); X, Y, H = 1.14, .62, .47
    for s in (-1, 1):
        for i in range(3): sans_face(boite((X, .026, .148), (rd.uniform(-.004, .004), s * (Y / 2 - .013 + rd.uniform(0, .004)), .055 + .0755 + i * .1525), b, .005, 2, (rd.uniform(-.4, .4), 0, rd.uniform(-.25, .25)), bosse=.002), (0, -s, 0))
        for i in range(4): sans_face(boite((.026, .148, .455), (s * (X / 2 - .006), -.2265 + i * .151, .055 + .228), b2, .005, 2, (0, rd.uniform(-.4, .4), 0)), (-s, 0, 0))
        boite((.09, .69, .055), (s * .44, 0, .0275), b2, .008, 2); [boite((.05, .05, .47), (s * (X / 2 - .012), t * (Y / 2 - .012), .29), f, .004, 2, bosse=.002) for t in (-1, 1)]
        boite((.02, .3, .045), (s * (X / 2 + .012), 0, .37), b2, .006, 2); tube([(s * (X / 2 + .02), -.12, .372), (s * (X / 2 + .028), -.1, .33), (s * (X / 2 + .0285), -.05, .285), (s * (X / 2 + .0285), .05, .283), (s * (X / 2 + .028), .1, .33), (s * (X / 2 + .02), .12, .372)], .0095, co, 9, 6)
    for i in range(4): boite((1.196, .168, .034), (rd.uniform(-.002, .002), -.2595 + i * .173, .55 + rd.uniform(-.002, .002)), b, .006, 2, (rd.uniform(-.5, .5), 0, 0), bosse=.0025)
    for x in (-.4, .4):                                                                # bandes : dessus du couvercle, rabat et pentures
        boite((.055, .688, .005), (x, 0, .5695), f, .0015, 1, bosse=.001); boite((.055, .005, .19), (x, -.3435, .482), f, .0015, 1); boite((.055, .005, .09), (x, .3435, .53), f, .0015, 1); boite((.06, .006, .32), (x, -Y / 2 - .003, .225), f, .0015, 1); cyl(.009, .062, (x, -.335, .4), f, "x", 14, .001)
        for y in (-.29, -.15, .0, .15, .29): rivet((x, y, .571), .0095, f)
        for z in (.09, .2, .31, .36, .44, .52): rivet((x, -Y / 2 - .005 if z < .38 else -.3455, z), .0085, f, "-y")
    for x in (-.592, .592): boite((.014, .688, .05), (x, 0, .552), f, .002, 1)
    boite((.1, .006, .15), (0, -.3435, .5), f, .002, 1); boite((.13, .007, .12), (0, -Y / 2 - .003, .375), f, .002, 1); [rivet((sx * .05, -Y / 2 - .006, z), .007, f, "-y") for sx in (-1, 1) for z in (.33, .42)]; tube([(-.016, -.336, .405), (-.016, -.348, .41), (.016, -.348, .41), (.016, -.336, .405)], .005, f, 8, 3)
    ca = acier("cadenas", "8c7440", .4, col2="5f4c26", rayon=.003, usure=.5, sous=("c9ad6a", 1, .25), sale=.6); boite((.062, .024, .055), (0, -.334, .335), ca, .006, 3); tube([(-.02, -.334, .355), (-.02, -.334, .385), (-.012, -.336, .402), (0, -.337, .408), (.012, -.336, .402), (.02, -.334, .385), (.02, -.334, .355)], .0048, f, 8, 4); cyl(.0045, .003, (0, -.3465, .325), f, "y", 10, 0)
    def et(d, w, h, P_): d.rectangle((0, 0, w, h), fill="#80664a")
    boite((.2, .004, .062), (-.2, -.3125, .285), M("plaque", "a39a80", rug=.7, usure=.6, sous=("6b6459", 1, .5), rouille=.35, rayon=.003, sale=.6), .001, 1); decal(.19, .054, (-.2, -.3148, .285), image("nom", 512, 146, lambda d, w, h, P_: (d.rectangle((8, 8, w - 8, h - 8), outline="#3c3a30", width=5), d.text((w / 2, h / 2), "RÉSERVE", font=P_(96), fill="#33322a", anchor="mm"), use(d, w, h, 5, "#8d8468", 300, 4)), fond="#a39a80", rayon=.002, sale=.55, usure=.5, sous=("7a7260", 0, .8)))
@objet(tris=7000)
def bh_champignon_cuit():
    """cèpe grillé : chapeau fripé et doré, marques de gril noires, pied fendu, jus luisant"""
    def f(s, co, c, r, me, h):
        X = xyz(s, co); n = s.bruit(co, 45., 7, .65); q = s.mix(s.rampe(n, .36, .62), _lin("8a5b30"), _lin("4a2b16")); q = s.mix(fois(s, s.rampe(s.bruit(co, 170., 5, .7), .56, .68), .45), q, _lin("b98a55")); q = s.mix(fois(s, s.rampe(s.bruit(co, 19., 5, .6), .5, .64), .7), q, _lin("2c190d")); w = s.math("ABSOLUTE", s.math("SUBTRACT", s.math("FRACT", s.math("ADD", s.math("MULTIPLY", s.math("ADD", X[0], s.math("MULTIPLY", X[2], .25)), 52.), s.math("MULTIPLY", n, .35))), .5)); q = s.mix(fois(s, s.rampe(w, .2, .06), .6), q, _lin("32190b")); g = fois(s, s.rampe(w, .085, .045), s.rampe(s.bruit(co, 75., 6, .7), .4, .5)); q = s.mix(fois(s, g, .93), q, s.mix(s.rampe(s.bruit(co, 260., 4), .4, .65), _lin("0f0a07"), _lin("2f1c10"))); return q, s.mixf(g, s.math("ADD", .3, s.math("MULTIPLY", n, .35)), .8), 0., s.math("SUBTRACT", s.math("MULTIPLY", n, .8), s.math("MULTIPLY", g, .7))
    k = dict(usure=.25, sous=("2a160b", 0, .7), rayon=.0025, sale=.35, crasse="140b06"); ch = M("chapeau", "8a5526", motif=f, rug=.45, **k)
    def f2(s, co, c, r, me, h): n = s.bruit(s.echelle(co, (6, 6, 1)), 30., 7, .66); X = xyz(s, co); q = s.mix(s.rampe(n, .36, .64), _lin("cfa66b"), _lin("8a5a2b")); q = s.mix(s.rampe(s.math("ADD", X[2], s.math("MULTIPLY", s.math("SUBTRACT", n, .5), .05)), .018, .0), q, _lin("24140a")); return q, .6, 0., s.math("MULTIPLY", n, .8)
    pi_ = M("pied", "c79a5f", motif=f2, rug=.6, **k); tu = M("tubes", "8f6f35", col2="5a3e1a", rug=.7, relief=1., ech_relief=700, ech=40, var=.6, usure=0, sale=.5, rayon=.002, crasse="1d1108")
    prof = [(0, .067), (.012, .0665), (.024, .064), (.035, .0585), (.0425, .051), (.0455, .0445), (.044, .0405), (.039, .039), (.028, .0405), (.012, .042)]
    def ch_(a, z): return lambda u, v: (lambda q, t: (q[0] * (1 + .09 * br(cos(t) * 1.6, sin(t) * 1.6, 3) + .035 * sin(9 * t + 2) * (q[0] / .045) ** 3) * cos(t), q[0] * (1 + .09 * br(cos(t) * 1.6, sin(t) * 1.6, 3)) * sin(t) * .94, q[1] + (.0035 * fr(q[0] * cos(t) * 60, q[0] * sin(t) * 60, 2) - .0022 * abs(br(q[0] * cos(t) * 95, q[0] * sin(t) * 95, 6))) * (q[1] > .04) - .005 * (q[0] / .045) ** 2 * (1 + sin(2 * t))))(tuple(np.interp(a + (z - a) * u, range(len(prof)), [p[j] for p in prof]) for j in (0, 1)), 2 * pi * v)
    soude(nappe(ch_(0, 6), 36, 72, ch), 70); soude(nappe(ch_(6, 9), 8, 72, tu), 60)
    def pd(u, v): t = 2 * pi * v; z = .046 * u; r = float(np.interp(u, (0, .04, .12, .35, .7, 1), (0, .011, .0165, .018, .0145, .013))) * (1 + .06 * fr(cos(t) * 2, sin(t) * 2, z * 40, 3) - .16 * math.exp(-((t - 4.5) / .13) ** 2) * u); return (r * cos(t) + .006 * (1 - u) ** 2, r * sin(t), z)
    soude(nappe(pd, 26, 30, pi_), 60); deplace(PIECES, (0, 0, .0), (0, 0, 0))

# ================================================================ 5 outils et lances de pierre
@objet(tris=11000, pres=((.2, .02, .03), .22, (38, 0, 150)))
def bh_hache_pierre():
    m = mat_manche(x_main=(-.12, .16)); si = mat_silex(cortex=.52); fi = mat_ficelle(); y0, z0 = -.036, .031
    branche([-.25, -.2, .1, .2, .25], [.0165, .0155, .016, .0195, .019], m, (y0, z0), 2, .003, [(-.05, 1.2), (.07, 4.)])
    def ct(u):                                                                         # lame : talon étroit derrière le manche, tranchant large et arrondi
        y = -.07 + .147 * u; w = float(np.interp(u, (0, .03, .1, .35, .7, .9, .97, 1), (.001, .013, .02, .024, .034, .04, .032, .004))); return y, -w, w * .95, float(np.interp(u, (0, .05, .3, .6, .9, 1), (.004, .022, .032, .03, .014, .001)))
    silex(ct, si, 3, 84, 60, 52., .95, (.196, 0, z0), (0, 0, 90))
    for i, (dx, r) in enumerate(((-.036, 7), (.036, 5))): ligature(.196 + dx - .012 if dx < 0 else .196 + dx - .006, .196 + dx + .008 if dx < 0 else .196 + dx + .012, .0172, .0172, r - 1, .0019, fi, (y0, z0), i + 1)
    for i in range(5):                                                                 # croisillons qui serrent la pierre contre le manche
        d = (i - 2) * .0038
        for s in (-1, 1): boucle((.196 + d * .7, y0 + .001, z0), (.027, s * .021, .0), (0, .0, .0205), .00185, fi, 24, .12)
    for i in range(3): boucle((.196, y0 + .021 + i * .0036, z0), (.027, 0, 0), (0, .001, .0185), .0018, fi, 24, .1)
@objet(tris=11000, pres=((.24, .0, .03), .29, (38, 0, 60)))
def bh_pioche_pierre():
    m = mat_manche(x_main=(-.17, .17)); si = mat_silex(cortex=.5, col="6f6a64"); fi = mat_ficelle(); z0 = .03
    branche([-.3, -.25, .1, .22, .3], [.0165, .0155, .016, .0195, .019], m, (0, z0), 5, .003, [(-.09, 2.2), (.05, 5.)])
    def ct(u): y = -.13 + .26 * u; q = 2 * u - 1; w = .0205 * (1 - abs(q) ** 1.9) ** .8 + .001; m_ = -.02 * q * q; return y, m_ - w, m_ + w, .038 * (1 - abs(q) ** 2.2) ** .7 + .002
    silex(ct, si, 7, 96, 52, 50., .9, (-.0, 0, 0), (0, 0, 90)); deplace([PIECES[-1]], (.252, 0, z0))
    for i, x in enumerate((.219, .276)): ligature(x, x + .015, .0178, .0178, 6, .0019, fi, (0, z0), i + 3)
    for i in range(6):
        d = (i - 2.5) * .0036
        for s in (-1, 1): boucle((.25 + d * .6, 0, z0), (.0275, s * .0225, .0), (0, .0, .0222), .0019, fi, 24, .12)
@objet(tris=9000, pres=((.72, 0, .02), .4))
def bh_lance():
    """perche épointée au couteau et durcie au feu, prise en chiffon"""
    m = mat_manche(x_main=(-.1, .3), brule=(.66, .84), rayon=.0025); ch = mat_chiffon(); fi = mat_ficelle(); z0 = .02
    branche([-.88, -.8, 0, .66], [.0165, .016, .0158, .0152], m, (0, z0), 4, .0, [(-.55, 1.), (-.32, 3.6), (.12, 5.2), (.4, 2.)], 16, 0, 4)
    def po(u, v): t = 2 * pi * v; x = .655 + .225 * u; r = .0152 * (1 - u ** 1.25) ** .85 + .0006; k = 2 * pi / 7; q = ((t + 1.2 * br(u * 3, 4)) % k) - k / 2; r *= .35 + .65 * cos(k / 2) / cos(q) * (1 + .09 * br(x * 60, round(t / k), 2)); return (x, r * cos(t), z0 + r * sin(t))
    soude(nappe(po, 40, 28, m), 22); bandage(-.283, -.077, .0162, .024, .0024, ch, (0, z0), 3, 80, 26); ligature(-.092, -.08, .0185, .0185, 4, .0014, fi, (0, z0), 2); ligature(-.28, -.27, .0185, .0185, 3, .0014, fi, (0, z0), 5, bout=False); pan((-.09, .012, z0 - .012), (.05, .012, -.004), (.02, .004, 0), ch, 3)
@objet(tris=9500, pres=((.72, 0, .02), .34))
def bh_lance_pierre():
    m = mat_manche(x_main=(-.1, .3), rayon=.0025); si = mat_silex(cortex=.45); fi = mat_ficelle(); z0 = .021; cu = tissu("cuir", "5c3b23", 900., .4, col2="3a2414", rayon=.002, rug=.6, sale=.6)
    branche([-.845, -.8, 0, .62, .7], [.0165, .016, .0158, .016, .0145], m, (0, z0), 6, .0, [(-.5, 1.), (-.2, 3.9), (.2, 5.2), (.45, 2.)], 16, 0, 4)
    def ct(u): x = .655 + .19 * u; w = float(np.interp(u, (0, .04, .25, .3, .42, .6, .8, .93, 1), (.004, .010, .0125, .017, .0275, .0245, .0165, .0085, .0008))); return x, -w, w, float(np.interp(u, (0, .1, .4, .8, 1), (.006, .012, .0165, .011, .002)))
    silex(ct, si, 11, 96, 48, 72., .95, (0, 0, z0)); ligature(.627, .713, .0155, .0155, 21, .0021, fi, (0, z0), 1)
    for s in (-1, 1): boucle((.69, 0, z0), (.024, s * .012, 0), (0, 0, .0175), .0019, fi, 22, .1)
    bandage(-.26, -.1, .0162, .017, .0018, cu, (0, z0), 7, 70, 24, .0006); [boucle((x, 0, z0), (0, .0192, 0), (0, 0, .0192), .0014, fi) for x in (-.256, -.252, -.108, -.104)]

# ================================================================ 6 torche
@objet(tris=11000, pres=((-.2, 0, .04), .26))
def bh_torche():
    """manche et chiffon huilé enroulé, calciné au bout. Tête vers -X (+X dans Unity) : la flamme s'y accroche"""
    m = mat_manche(x_main=(.12, .16), rayon=.0028, brule=(-.12, -.18)); ch = mat_chiffon("chiffon", "85765c", "56492f", (-.15, -.245, .1), 0, 700., "241a10"); fi = mat_ficelle("fer", "4a443d", "2b2622"); fil = acier("fil", "57504a", .55, col2="35302b", rouille=.6, rayon=.001, sale=.6); z0 = .041
    branche([-.285, -.24, 0, .16, .2], [.0175, .0165, .0165, .017, .016], m, (0, z0), 8, .003, [(-.06, 1.), (.05, 4.4)])
    R = lambda x: float(np.interp(x, (.138, .15, .175, .215, .25, .272, .285), (.0205, .026, .0315, .034, .032, .0265, .012))) * (1 + .05 * br(x * 40, 2)); bandage(.138, .285, R, .03, .0062, ch, (0, z0), 5, 110, 44, .0035)
    bandage(.20, .286, lambda x: R(x) * .93, .021, .007, ch, (0, z0), 9, 60, 40, .004); ligature(.146, .162, .0275, .0275, 4, .0014, fil, (0, z0), 1, 18); ligature(.172, .262, lambda x: R(x) + .0035, lambda x: R(x) + .0035, 3.2, .0013, fil, (0, z0), 3, 22)
    for i, (a, b) in enumerate(((.4, .16), (2.5, .19), (4.2, .15), (5.4, .23))): pan((b, (R(b) + .002) * cos(a), z0 + (R(b) + .002) * sin(a)), (-.03, .008 * cos(a), .008 * sin(a) - .004), (.0, -.024 * sin(a), .024 * cos(a)), ch, i + 2, 8, 6, .25)
    deplace(PIECES, (0, 0, 0), (0, 0, 180))

# ================================================================ 7 lames
def dents(x, g, a=.0009): return a * max(0, br(x * 130, g) - .22) * 3 + a * .35 * br(x * 60, g + 4)
@objet(tris=8000, pres=((.05, 0, .017), .2))
def bh_couteau():
    a = mat_lame("lame", -.035, 1, "85827c", rouille=.6); f = mat_lame("fil", -.035, 1, "b4b0a6", "8b877f", .3, (3, 60, 60), rayon=.0008, sale=.12, usure=0); la = acier("garde", "77736c", .42, rayon=.0014, rouille=.4, usure=.6); cu = tissu("cuir", "4c3828", 1100., .35, col2="291b11", rayon=.0014, rug=.55, sale=.6, sous=("8f6b48", 0, .6)); z0 = .017; st = []
    for u in np.linspace(0, 1, 46): x = -.036 + .191 * u; k = max(0, (u - .66) / .34); d = -.0148 + .016 * k ** 1.5; y = .0155 - .0145 * k ** 2.3 - dents(x, 2); b = max(d + .0004, min(.0045 - .003 * k, y - .0008)); st.append((x, d, b + .0008 * br(x * 30, 3), y, .0042 * (1 - .75 * u ** 3)))
    st[-1] = (.155, .0012, .0013, .0014, .0004); tranchant(st, a, f, (0, 0, z0))
    for s in (-1, 1): nappe(lambda u, v, s=s: (-.03 + .12 * u, -.0088 + .0032 * v, z0 + s * (.00212 - .0006 * sin(pi * v)) * (1 if .02 < u < .98 else .99)), 20, 4, a)   # gouttière
    boite((.0085, .049, .0155), (-.041, 0, z0), la, .003, 3); boite((.004, .03, .0195), (-.036, 0, z0), la, .001, 2)
    prof = lambda x: float(np.interp(x, (-.146, -.135, -.1, -.065, -.045), (.0125, .0135, .0145, .0128, .0118))); bandage(-.142, -.045, prof, .0068, .0014, cu, (0, z0), 3, 100, 28, .0004, False, .82); tour([(0, -.155), (.009, -.155), (.0135, -.1525), (.0142, -.147), (.0125, -.1415), (0, -.141)], la, 20, (0, 0, z0), (0, 90, 0)); cyl(.0035, .003, (-.1552, 0, z0), a, "x", 10, .0008)
@objet(tris=9000, pres=((-.2, 0, .06), .32))
def bh_epee():
    """épée forgée dans une lame de ressort : gouttière meulée, garde en fer à béton aplati, poignée de cuir, pommeau d'écrou"""
    a = mat_lame("lame", -.235, 1, "787570", "4a4743", rouille=.68); f = mat_lame("fil", -.235, 1, "c6c2b8", "98948b", .3, (3, 60, 60), rayon=.0008, sale=.15, usure=0); la = acier("garde", "5f5a53", .5, col2="3b3732", rayon=.002, rouille=.6, usure=.6); cu = tissu("cuir", "4a3627", 1100., .4, col2="281a10", rayon=.0016, rug=.55, sale=.6, sous=("8a6644", 0, .6)); fi = mat_ficelle("lien", "8f7a58"); n0 = len(PIECES); N = 60; S = []
    for u in np.linspace(0, 1, N + 1): x = -.238 + .683 * u; w = .02 * (1 - .18 * u) * (1 if u < .88 else max(.0, 1 - ((u - .88) / .12) ** 1.7)); S.append((x, w - dents(x, 5, .0012), w - dents(x, 9, .0012), .0062 * (1 - .45 * u)))
    for s in (1, -1):
        def coupe(u, v, s=s):                                                           # du fil à la gouttière puis à l'autre fil
            x, w1, w2, e = S[round(u * N)]; q = v * 2 - 1; w = (w1 if q < 0 else w2) + 1e-5; g = .55 * math.exp(-(q / .2) ** 4) * (1 if u < .7 else max(0, 1 - (u - .7) / .06)); return (x, q * w, s * e / 2 * (min(1, (1 - abs(q)) / .36) * (1 - g) + .02))
        o = nappe(coupe, N, 22, a); o.data.materials.append(f.m)
        for i, p in enumerate(o.data.polygons):
            if abs((i % 22 + .5) / 11 - 1) > .64: p.material_index = 1
        o.data.set_sharp_from_angle(angle=math.radians(14))
    for sg in (-1, 1): nappe(lambda u, v, sg=sg: (S[round(u * N)][0], sg * S[round(u * N)][1 if sg < 0 else 2], (v - .5) * .04 * S[round(u * N)][3]), N, 1, f)
    deplace(depuis(n0), (0, 0, .06), (90, 0, 0)); tube([(-.243, 0, .001), (-.2445, .001, .02), (-.246, 0, .06), (-.2445, -.001, .1), (-.243, 0, .119)], [.0085, .0098, .0115, .0098, .0085], la, 14, 5, plat=1.); boite((.012, .024, .034), (-.244, 0, .06), la, .004, 2)
    prof = lambda x: float(np.interp(x, (-.415, -.39, -.335, -.28, -.252), (.0135, .0148, .0162, .0145, .0138))); bandage(-.416, -.25, prof, .0135, .0017, cu, (0, .06), 3, 120, 28, .0005, False, 1.); ligature(-.263, -.252, .0148, .0148, 5, .0012, fi, (0, .06), 1); ligature(-.415, -.404, .0152, .0152, 5, .0012, fi, (0, .06), 4); boulon((-.445, 0, .06), .0195, la, "x", .026); tour([(0, 0), (.0135, 0), (.012, .004), (0, .005)], a, 14, (-.419, 0, .06), (0, 90, 0))
@objet(tris=7000, pres=((-.02, 0, .01), .22))
def bh_lame():
    """ébauche de lame taillée dans une tôle épaisse : meulée, bleuie par la chauffe, soie emballée de toile"""
    a = mat_lame("acier", -.12, 1, "7f7c77", "504d49", .55, (60, 3, 60)); f = mat_lame("fil", -.12, 1, "b0aca3", "85817a", .3, (3, 60, 60), rayon=.0008, sale=.12, usure=0); ch = mat_chiffon("toile", "8f8069"); fi = mat_ficelle(); st = []; z0 = .01
    for u in np.linspace(0, 1, 50): x = -.125 + .29 * u; k = max(0, (u - .72) / .28); d = -.0245 + .021 * k ** 1.8 + .0006 * br(x * 40, 1); y = .0255 - .025 * k ** 2.2 - dents(x, 6, .0014); st.append((x, d, max(d + .0004, min(.009 - .008 * k + .0014 * br(x * 25, 8), y - .001)), y, .005 * (1 - .5 * u ** 4)))
    st[-1] = (.165, -.0022, -.002, -.0016, .001); tranchant(st, a, f, (0, 0, z0)); boite((.046, .021, .005), (-.142, -.001, z0), a, .0012, 2); [cyl(.0032, .0056, (x, -.001, z0), M("trou", "120f0c", rug=.9, usure=0, sale=0), "z", 12, 0) for x in (-.158,)]
    def en(u, v): t = 2 * pi * v; x = -.15 + .038 * u; p = (u * 2.6 + v) % 1; q = 1 + .12 * (1 - p) + .05 * br(x * 160, cos(t) * 2, sin(t) * 2); q *= 1 if .06 < u < .94 else .72; return (x, -.001 + .0148 * q * cos(t), z0 + .0072 * q * sin(t))
    soude(nappe(en, 46, 30, ch), 40); ligature(-.138, -.124, .0162, .0078, 4, .0011, fi, (-.001, z0), 1)

# ================================================================ 8 bouteilles, seringue, graisse
@objet(tris=8000, pres=((0, 0, .2), .2))
def bh_molotov():
    """bouteille de verre brun-vert à moitié pleine : niveau du liquide, étiquette grattée, mèche de chiffon imbibée"""
    def f(s, co, c, r, me, h):
        X = xyz(s, co); z = s.math("ADD", X[2], s.math("MULTIPLY", s.math("SUBTRACT", s.bruit(co, 18., 2), .5), .004)); y = s.math("DIVIDE", s.math("ABSOLUTE", X[0]), .037); lq = s.rampe(z, .1165, .1145); me_ = s.rampe(s.math("ABSOLUTE", s.math("SUBTRACT", z, .1165)), .0022, .0008); v = s.mix(s.rampe(y, .25, .95), _lin("41562f"), _lin("0f170b")); l = s.mix(s.rampe(y, .3, 1.), _lin("a8701f"), _lin("35200b")); l = s.mix(s.rampe(X[2], .03, .004), l, _lin("3f220b")); q = s.mix(lq, v, l); q = s.mix(s.math("MULTIPLY", me_, .8), q, _lin("e9c27a"))
        co_ = s.echelle(co, (1, 1, .14)); go = fois(s, s.rampe(s.bruit(co_, 120., 3, .5), .64, .7), s.rampe(X[2], .235, .15)); q = s.mix(fois(s, go, .6), q, _lin("2b2013")); d = fois(s, s.rampe(s.bruit(co, 60., 7, .7), .5, .75), .5); q = s.mix(d, q, _lin("7d7460")); return q, s.math("ADD", .06, s.math("ADD", s.math("MULTIPLY", d, .9), s.math("MULTIPLY", go, .1))), 0., s.math("MULTIPLY", go, .25)
    ve = M("verre", "3f5a34", motif=f, rug=.1, usure=.2, sous=("a9b59a", 0, .2), sale=.35, crasse="1f1a10", rayon=.002, relief=0); tour([(0, .006), (.02, .003), (.03, 0), (.0345, .002), (.036, .008), (.036, .135), (.0352, .146), (.031, .16), (.023, .175), (.0165, .188), (.0142, .2), (.0136, .226), (.0162, .2265), (.0168, .23), (.0165, .236), (.0145, .238), (.0112, .2375), (.0105, .228)], ve, 44, lisse=40, ferme=False)
    def et(d, w, h, P_): d.rectangle((0, 0, w, h), fill="#c9bd9b"); d.rectangle((0, 0, w, 40), fill="#7a2a1c"); d.rectangle((0, h - 40, w, h), fill="#7a2a1c"); d.text((w / 2, h * .4), "ALCOOL", font=P_(90), fill="#3a2a1a", anchor="mm"); d.text((w / 2, h * .7), "À BRÛLER · 1 L", font=P_(46), fill="#3a2a1a", anchor="mm"); use(d, w, h, 7, "#ded5bb", 500, 6); d.polygon([(w, 0), (w * .8, 0), (w * .86, h * .25), (w * .93, h * .4), (w, h * .55)], fill="#6f6a4c"); d.polygon([(0, h), (w * .2, h), (w * .12, h * .8), (0, h * .7)], fill="#8f7f55")
    e = image("etiquette", 512, 300, et, rayon=.0012, sale=.55, usure=.4, rug=.85); A = 1.15; o = nappe(lambda u, v: (.0363 * sin((u - .5) * 2 * A), -.0363 * cos((u - .5) * 2 * A), .035 + .05 * v), 16, 1, e); uv = o.data.uv_layers.new(name="img")
    for l in o.data.loops: p = o.data.vertices[l.vertex_index].co; uv.data[l.index].uv = (math.atan2(p.x, -p.y) / (2 * A) + .5, (p.z - .035) / .05)
    ch = mat_chiffon("chiffon", "c2b28f", "8a7a5a", (.262, .283, .012), 2, 1000., "7a5a2a"); fi = mat_ficelle()
    def me(u, v): t = 2 * pi * v; z = .222 + .064 * u; r = float(np.interp(u, (0, .2, .32, .6, .9, 1), (.0095, .0102, .0125, .0145, .012, .004))) * (1 + .3 * sin(5 * t + 3 * u) * min(1, u * 2) * .6 + .15 * br(cos(t) * 3, sin(t) * 3, u * 6)); return (r * cos(t) + .009 * sin(u * 2.4), r * sin(t) * .8 - .004 * u, z)
    soude(nappe(me, 34, 36, ch), 45); pan((.012, -.004, .246), (.026, -.008, -.02), (.004, .024, .004), ch, 4, 14, 8, .9, .0014); pan((-.01, .004, .243), (-.024, .004, -.016), (.004, .02, .0), ch, 8, 14, 8, 1., .0014); ligature(-.2205, -.2145, .0142, .0142, 4, .0011, fi, (0, 0), 2); o = PIECES[-1]; o.data.transform(Matrix.Rotation(pi / 2, 4, "Y"))
@objet(tris=6500)
def bh_seringue():
    """auto-injecteur de secours : corps clair à fenêtre de produit, embouts orange vif, notice lisible"""
    mf.bh_seringue(); change("corps", plastique("corps2", "98a08a", rayon=.0012, usure=.5, sous=("c9ccbf", 0, .6), sale=.45)); change("embout", plastique("embout2", "e0661a", rayon=.001, usure=.4, sous=("f0b284", 0, .6), sale=.35))
    def et(d, w, h, P_): d.rectangle((0, 0, w, h), fill="#e6e0cc"); d.rectangle((0, 0, 72, h), fill="#b8301f"); d.rectangle((14, h / 2 - 10, 58, h / 2 + 10), fill="#fff8e6"); d.rectangle((26, h / 2 - 22, 46, h / 2 + 22), fill="#fff8e6"); d.text((88, h * .3), "SOIN D'URGENCE", font=P_(46), fill="#1c1c18", anchor="lm"); d.text((88, h * .68), "PLANTER DANS LE BRAS · 5 s", font=P_(28), fill="#b8301f", anchor="lm"); use(d, w, h, 3, "#cfc8b2", 120, 2)
    change("notice", image("notice2", 512, 160, et, rayon=.001, rug=.55, sale=.35)); fe = M("fenetre", "d9b24a", col2="b98a2a", rug=.08, usure=0, sale=.3, rayon=.001, relief=0); boite((.0085, .03, .003), (0, .034, .0112), M("cadre", "2a2c2c", rug=.5, usure=.3, sous=("6b6b68", 0, .6), rayon=.0008), .0012, 2); boite((.0058, .025, .003), (0, .034, .0118), fe, .0014, 2)
@objet(tris=8000)
def bh_eau_sale():
    """la bouteille d'eau du jeu, remplie d'eau trouble : niveau, dépôt au fond, vase collée aux parois, plastique rayé au-dessus"""
    t = open(f"{P}/bh_eau_sale/bh_eau.asset").read() if os.path.exists(f"{P}/bh_eau_sale/bh_eau.asset") else open(f"{P}/bh_eau/bh_eau.asset").read(); n = int(re.search(r"m_VertexCount: (\d+)", t).group(1)); d = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", t).group(1)); st = len(d) // n; ix = struct.unpack(f"<{len(re.search(r'm_IndexBuffer: ([0-9a-f]+)', t).group(1)) // 4}H", bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", t).group(1))); vs = [struct.unpack_from("<3f", d, i * st) for i in range(n)]; vs = [(-x, -z, y) for x, y, z in vs]; nb = [int(x) for x in re.findall(r"indexCount: (\d+)", t)][:2]
    def f(s, co, c, r, me, h):
        X = xyz(s, co); n_ = s.bruit(co, 14., 5, .6, 1.); z = X[2]; y = s.math("DIVIDE", s.math("ABSOLUTE", X[0]), .036); ni = s.math("ADD", z, s.math("MULTIPLY", X[0], .05)); q = s.mix(s.rampe(y, .2, 1.), _lin("8d7f49"), _lin("463d1d")); q = s.mix(fois(s, s.rampe(n_, .4, .64), .6), q, _lin("6f6a36")); q = s.mix(s.rampe(s.math("ADD", z, s.math("MULTIPLY", s.math("SUBTRACT", n_, .5), .06)), .062, .012), q, _lin("33260f")); q = s.mix(fois(s, s.rampe(s.bruit(co, 260., 4, .7), .63, .7), s.rampe(z, .14, .03)), q, _lin("1f170b"))
        q = s.mix(fois(s, s.rampe(s.bruit(co, 330., 2), .68, .73), .7), q, _lin("cfc58d")); a = s.rampe(ni, .1885, .1905); vi = s.mix(s.rampe(y, .3, 1.), _lin("b9bfb4"), _lin("6f7a73")); vi = s.mix(fois(s, s.rampe(s.bruit(s.echelle(co, (1, 1, .3)), 70., 5, .7), .5, .66), .55), vi, _lin("8a8050")); q = s.mix(a, q, vi); li = s.rampe(s.math("ABSOLUTE", s.math("SUBTRACT", ni, .1885)), .0028, .001); q = s.mix(s.math("MULTIPLY", li, .85), q, _lin("d8cf9c")); return q, s.math("ADD", .13, fois(s, s.rampe(n_, .5, .7), .22)), 0., s.math("MULTIPLY", n_, .1)
    pl = M("eau", "8a7d45", motif=f, usure=.35, sous=("cfcbb0", 0, .35), sale=.3, crasse="2a2210", rayon=.0016, relief=.05, rug=.15); bo = plastique("bouchon", "2f6f86", rayon=.0012, usure=.5, sous=("8fb3bd", 0, .6), sale=.6); k = 0
    for m, c in zip((pl, bo), nb):
        bm = bmesh.new(); L = {}
        for i in range(k, k + c, 3):
            q = []
            for j in ix[i:i + 3]:
                p = tuple(round(x, 6) for x in vs[j]); L[p] = L.get(p) or bm.verts.new(p); q.append(L[p])
            if len(set(q)) == 3:
                try: bm.faces.new(q)
                except ValueError: pass
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); _pose(bm, m, "bouteille", 50); k += c
@objet(tris=8000)
def bh_graisse():
    """gamelle de fer pleine de graisse figée qui déborde, cuillère de bois plantée dedans"""
    b = acier("fer", "8d8a83", .42, rayon=.002, rouille=.5, sale=.6); w = bois("bois", "8a6a45", "4f3822", 3., "X", rayon=.002, usure=.4, sous=("b0956b", 0, .8))
    def f(s, co, c, r, me, h): n = s.bruit(co, 55., 7, .62); v = s.bruit(co, 22., 4, .6, 1.5); q = s.mix(s.rampe(v, .4, .62), _lin("d3bf85"), _lin("a88f55")); q = s.mix(fois(s, s.rampe(s.bruit(co, 190., 5, .7), .62, .7), .8), q, _lin("5b3d1e")); q = s.mix(fois(s, s.rampe(s.bruit(co, 420., 4, .7), .64, .7), .9), q, _lin("2c1c10")); q = s.mix(fois(s, s.rampe(n, .54, .7), .35), q, _lin("e6d9ae")); return q, s.math("ADD", .24, s.math("MULTIPLY", n, .22)), 0., s.math("ADD", s.math("MULTIPLY", n, .7), s.math("MULTIPLY", v, .6))
    g = M("graisse", "c9b47c", motif=f, usure=0, sale=.55, crasse="8f7443", rayon=.004); tour([(0, 0), (.06, 0), (.0645, .003), (.0675, .044), (.0705, .046), (.0718, .0485), (.0708, .051), (.0665, .05), (.064, .046)], b, 44, ferme=False)
    def h_(u, v): t = 2 * pi * v; r = .067 * u; x, y = r * cos(t), r * sin(t); z = .047 + .021 * (1 - u ** 3.2) * (1 + .3 * br(x * 30, y * 30, 2)) + .006 * fr(x * 38, y * 38, 4) + .0035 * sin(t * 3 + u * 11) * u * (1 - u) * 4; k = math.exp(-((x + .02) ** 2 + (y + .022) ** 2) / .00035); return (x, y, z - .012 * k)
    soude(nappe(h_, 26, 60, g), 70)
    for a, l, r in ((-1.9, .03, .009), (-1.2, .018, .007), (-2.5, .015, .006), (.4, .022, .008), (2.2, .024, .008)): nappe(lambda u, v, a=a, l=l, r=r: (lambda R, q: (R * cos(a + q), R * sin(a + q), .0525 - l * u))(.0665 + .0032 * sin(pi * v) + .0055 * math.exp(-(u / .16) ** 2) + .0012 * u, (v - .5) * 2 * r / .07 * (1 - .35 * u) * math.sqrt(max(0.02, 1 - max(0, (u - .75) / .25) ** 2))), 12, 6, g)
    tube([(-.03, .004, .058), (.004, -.004, .069), (.05, -.014, .08), (.086, -.022, .0885), (.112, -.028, .092)], [.008, .0055, .0048, .005, .0068], w, 12, plat=.65)

# ================================================================ 9 flèches
def fleche(tete):
    m = mat_manche("hampe", col="9a7c58", col2="604732", rayon=.0012, sale=.3); fi = mat_ficelle(rayon=.0009, pas=900.); z0 = .0145
    def pl(s, co, c, r, me, h): b = s.onde(s.echelle(co, (1, 1, 1), (0, 0, .0)), 330., 3., "X"); q = s.mix(s.rampe(s.bruit(s.echelle(co, (1, .3, .3)), 90., 4), .42, .6), _lin("d8d0bd"), _lin("6a5b49")); return s.mix(s.math("MULTIPLY", b, .35), q, _lin("40362a")), .8, 0., s.math("MULTIPLY", b, .6)
    p = M("plume", "cfc6b2", motif=pl, usure=0, sale=.3, rayon=.001, rug=.8); branche([-.365, -.34, 0, .34], [.0046, .0043, .0043, .0043], m, (0, z0), 3, .0008, [(-.1, 2.), (.13, 5.)], 10, 0, 3); boite((.012, .0022, .0105), (-.367, 0, z0), fi, .0006, 1)
    for k in range(3):
        a = pi / 2 + k * 2 * pi / 3; d = V((0, cos(a), sin(a))); n = V((0, -sin(a), cos(a)))
        nappe(lambda u, v: V((-.345 + .1 * u - .014 * v, 0, z0)) + d * (.0038 + .0125 * v * (min(1, u * 5) * (1 - u) ** .45 + .12) * (1 - .12 * (br(u * 26, k) > .28))) + n * (.0014 * sin(u * 9 + v * 2) * v), 26, 3, p, .0006)
    ligature(-.249, -.241, .0044, .0044, 6, .0007, fi, (0, z0), 1, 10, False); ligature(-.352, -.345, .0044, .0044, 5, .0007, fi, (0, z0), 2, 10, False); tete(m, fi, z0)
@objet(tris=6500, pres=((.32, 0, .014), .16))
def bh_fleche_os():
    def t(m, fi, z0):
        o = mat_os(); ct = lambda u: (.268 + .107 * u, -(w := float(np.interp(u, (0, .1, .3, .36, .45, .7, .92, 1), (.0035, .0055, .006, .0142, .0135, .0092, .0032, .0004)))), w * .96, float(np.interp(u, (0, .15, .4, .8, 1), (.006, .0085, .0095, .006, .001)))); silex(ct, o, 5, 60, 26, 60., .25, (0, 0, z0)); ligature(.272, .302, .0056, .0056, 14, .0011, fi, (0, z0), 1, 12)
        for s in (-1, 1): boucle((.302, 0, z0), (.009, s * .006, 0), (0, 0, .0065), .001, fi, 18, .1)
    fleche(t)
@objet(tris=8000, pres=((.31, 0, .014), .17))
def bh_fleche_feu():
    def t(m, fi, z0):
        a = mat_lame("pointe", .33, 1, "77736c", rouille=.6); ch = mat_chiffon("chiffon", "a08a62", "6b573a", (.285, .33, .04), 0, 1100., "2a1a0c"); fil = acier("fil", "57504a", .55, rouille=.5, rayon=.0007); tour([(.0046, 0), (.0048, .012), (.0078, .016), (.0062, .026), (.0028, .042), (0, .046)], a, 4, (.329, 0, z0), (0, 90, 0), 30)
        R = lambda x: float(np.interp(x, (.248, .256, .275, .3, .322, .332), (.006, .0095, .0128, .0135, .0105, .006))); bandage(.248, .332, R, .017, .0026, ch, (0, z0), 4, 80, 30, .0016); ligature(.262, .322, lambda x: R(x) + .0015, lambda x: R(x) + .0015, 3.5, .0007, fil, (0, z0), 2, 16); pan((.262, .009, z0 + .004), (-.022, .004, -.002), (.002, .003, .012), ch, 2, 8, 5, .3, .0009); pan((.27, -.01, z0 - .002), (-.02, -.003, -.004), (.002, .003, .012), ch, 6, 8, 5, .3, .0009)
    fleche(t)

# ================================================================ 10 ferraille, tôle, peau, canne, poisson
@objet(tris=11000)
def bh_ferraille():
    """tas de ferraille récupérée : tôle peinte froissée, cornière, tuyau coupé, pignon, ressort, boulons"""
    pe = peint("peinture", "5d7466", rayon=.0022, usure=1., rouille=.5, sale=.6, col2="42564b"); r1 = acier("rouille", "6b645c", .55, rayon=.0025, rouille=.85, sale=.6); a = acier("acier", "7c7972", .4, rayon=.0018, rouille=.35, sale=.55, usure=.6); a2 = acier("fonte", "55514c", .5, rayon=.002, rouille=.45, sale=.6); rd = random.Random(8); no = M("vide", "0d0b09", rug=.95, usure=0, sale=0)
    def pli(u, v): x = (u - .5) * .165; y = (v - .5) * .13; q = max(0, x - .025); z = .012 + .016 * fr(x * 13, y * 13, 3, 3) + 1.05 * q * (1 - 5 * q) + .011 * abs(((y * 17 + x * 6) % 1) - .5); return (x - .12 * q - .02 * (br(y * 40, 2) > .15) * (u < .04), y + .3 * x * .2, z)
    nappe(pli, 40, 32, pe, .0022); deplace([PIECES[-1]], (-.02, .02, .006), (0, 4, 14))
    k = len(PIECES); boite((.19, .028, .0035), (0, 0, 0), r1, .001, 2, bosse=.002, decoupe=.03); boite((.19, .0035, .028), (0, .0125, .0125), r1, .001, 2, bosse=.002, decoupe=.03); [cyl(.0042, .0042, (x, -.002, 0), no, "z", 12, 0) for x in (-.07, -.03, .04, .078)]; deplace(depuis(k), (.005, -.045, .012), (12, -5, -16))
    k = len(PIECES); tour([(.0135, 0), (.0135, .105), (.0142, .106), (.0142, .124), (.011, .124), (.0105, .122), (.0105, .002)], r1, 26, ferme=False); tour([(.0135, 0), (.0105, .002)], r1, 26, ferme=False); deplace(depuis(k), (-.062, -.07, .034), (-78, 0, -38))
    roue_dentee(.034, 14, .011, .009, a2, (.052, .03, .042), (24, -14, 10), 0, .015); helice(.0085, .0052, 8, .0014, a, (-.075, .062, .035), 7, 14, "x")
    tube([(.02, .09, .014), (.05, .075, .02), (.085, .03, .024), (.1, -.02, .02), (.088, -.06, .016), (.06, -.085, .014)], .0042, a, 8)
    for x, y, z, rx, rz in ((-.03, -.012, .037, 75, 40), (.028, -.07, .03, 82, 110), (-.09, .015, .03, 60, 200)): k = len(PIECES); boulon((0, 0, 0), .0095, a, "z", .0065); cyl(.0048, .032, (0, 0, -.0155), a, seg=14, b=.0008); [cyl(.0053, .0009, (0, 0, -.013 - i * .0022), a, seg=14, b=0) for i in range(8)]; deplace(depuis(k), (x, y, z), (rx, 0, rz))
    tour([(.0105, 0), (.0105, .007), (.0055, .007), (.0055, 0)], a, 6, (.01, .012, .034), (12, 6, 0), ferme=False)
@objet(tris=10000)
def bh_tole():
    """trois tôles ondulées empilées : galvanisé terni, coulures de rouille sous les trous de vis, bord déchiré, coin plié"""
    def f(s, co, c, r, me, h):
        X = xyz(s, co); g = s.voronoi(co, 75., "F1", 1); q = s.mix(.3, c, s.mix(fois(s, s.sepr(g), .9), _lin("6f7375"), _lin("a9adad"))); q = s.mix(fois(s, s.rampe(s.bruit(co, 9., 7, .65), .45, .62), .6), q, _lin("55564f")); co_ = s.echelle(co, (1, .13, 1)); n = s.bruit(co_, 34., 9, .7); n2 = s.bruit(co, 11., 7, .66, .5); bo = s.rampe(s.math("ABSOLUTE", X[1]), .13, .195); z = s.rampe(s.math("ADD", s.math("ADD", s.math("MULTIPLY", n, .55), s.math("MULTIPLY", n2, .55)), s.math("MULTIPLY", bo, .13)), .59, .635); cl = s.rampe(s.math("ADD", s.math("MULTIPLY", n, .55), s.math("MULTIPLY", n2, .55)), .56, .62); q = s.mix(fois(s, cl, .5), q, _lin("7a5a3a"))
        q = s.mix(z, q, s.mix(s.rampe(s.bruit(co, 160., 7, .7), .36, .64), _lin("331a0e"), _lin("7a4422"))); return q, s.mixf(z, s.math("ADD", .36, s.math("MULTIPLY", n2, .25)), .94), s.mixf(z, 1., 0.), s.math("MULTIPLY", z, s.math("ADD", .3, s.bruit(co, 420., 5, .7)))
    M.sepr = lambda s, c: (lambda q: (s.l(c, q.inputs[0]), q.outputs[0])[1])(s.n("ShaderNodeSeparateColor"))
    m = M("tole", "8b8f90", col2="6d7071", metal=1, motif=f, rug=.42, ech=8, var=.5, usure=.4, sous=("c2c4c2", 1, .28), sale=.45, crasse="2a221a", rayon=.0025, relief=.05); tr = M("trou", "0e0b09", rug=.95, usure=0, sale=0); ro = acier("vis", "6b5a4b", .6, rouille=.8, rayon=.0012)
    for k, (dx, dy, a, z) in enumerate(((0, 0, 0, .002), (.006, -.008, 1.6, .0095), (-.01, .006, -2.2, .017))):
        n0 = len(PIECES)
        def o_(u, v, k=k):
            x = (u - .5) * .468; y = (v - .5) * .352; z_ = .0095 * (1 + sin(x * 2 * pi / .0585)) + .0012 * fr(x * 7, y * 7, k, 3); e = max(0, x + y * .9 - .285) if k == 2 else max(0, -x - y * .9 - .33); y += (.012 * br(x * 34, k, 3) + .006 * br(x * 120, k)) * (max(0, abs(v - .5) - .47) / .03) * (k != 1); return (x - .4 * e, y - .2 * e, z_ + .42 * e * (1 - 3. * e))
        nappe(o_, 96, 22, m, .0011)
        if k == 2:
            for i in (-3, -1, 1, 3): [cyl(.0032, .0012, (i * .0585 + .0146, y, .0202), ro, "z", 12, .0003) for y in (-.13,)]; [plaque([(.0036 * cos(t) * (1 + .3 * br(t, i)), .0036 * sin(t)) for t in np.linspace(0, 2 * pi, 11)[:-1]], .0005, tr, (i * .0585 + .0146, .12, .0204), (0, 0, 0), 0) for i in (-2, 0, 2)]
        deplace(depuis(n0), (dx, dy, z), (0, 0, a))
@objet(tris=12000)
def bh_peau():
    """peau de bête séchée, poils dessus : mèches couchées, échine sombre, bord de cuir nu et poils qui dépassent"""
    def f(s, co, c, r, me, h):
        X = xyz(s, co); w = s.n("ShaderNodeVectorMath"); w.operation = "ADD"; s.l(co, w.inputs[0]); nz = s.n("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 9.; s.l(co, nz.inputs["Vector"]); sc = s.n("ShaderNodeVectorMath"); sc.operation = "SCALE"; sc.inputs["Scale"].default_value = .05; s.l(nz.outputs[1], sc.inputs[0]); s.l(sc.outputs[0], w.inputs[1]); v = w.outputs[0]
        p = s.bruit(s.echelle(v, (34, 250, 60)), 3.2, 6, .72); p2 = s.bruit(s.echelle(v, (26, 120, 40)), 1.6, 4, .6); ec = s.rampe(s.math("ADD", s.math("ABSOLUTE", X[1]), s.math("MULTIPLY", s.math("SUBTRACT", s.bruit(co, 16., 5), .5), .06)), .055, .008); q = s.mix(s.rampe(p2, .36, .64), _lin("76532f"), _lin("442c19")); q = s.mix(s.math("MULTIPLY", ec, .8), q, _lin("2b1c11")); ve = s.rampe(s.math("ABSOLUTE", X[1]), .085, .15); q = s.mix(s.math("MULTIPLY", ve, .4), q, _lin("98774c")); q = s.mix(fois(s, s.rampe(p, .52, .74), .55), q, _lin("b08c5c")); q = s.mix(fois(s, s.rampe(p, .46, .28), .85), q, _lin("1f140c")); return q, .82, 0., s.math("ADD", s.math("MULTIPLY", p, 1.6), s.math("MULTIPLY", p2, .9))
    po = M("poils", "7a5838", motif=f, usure=0, sale=.35, crasse="1d140c", rayon=.004, rug=.85); cu = M("cuir", "a98a63", col2="7d6142", rug=.7, ech=16, var=.6, usure=.5, sous=("cdb48c", 0, .85), rayon=.003, sale=.6, relief=.5, ech_relief=380, crasse="3b2817")
    pr = lambda t: .163 * (1 + .16 * cos(2 * t) + .24 * sum(math.exp(-((((t - a + pi) % (2 * pi)) - pi) / .2) ** 2) for a in (.75, 2.35, 3.9, 5.5)) + .05 * br(cos(t) * 3, sin(t) * 3, 2) + .016 * br(cos(t) * 14, sin(t) * 14, 5))
    H = lambda x, y, u, t: .007 + .014 * fr(x * 9, y * 9, 1) * u + .024 * u ** 4 * (1 + sin(3 * t + 1)) * .6 + .012 * math.exp(-(x / .05) ** 2) * (1 - u)
    def cu_(u, v): t = 2 * pi * v; r = u * pr(t); x, y = r * cos(t) * 1.12, r * sin(t); return (x, y, H(x, y, u, t) - .001)
    def po_(u, v): t = 2 * pi * v; r = u * pr(t) * (.965 + .02 * br(cos(t) * 22, sin(t) * 22)); x, y = r * cos(t) * 1.12, r * sin(t); m = br(x * 60 + 3 * br(x * 9, y * 9), y * 210, 7); return (x, y, H(x, y, u * .965, t) + .0045 * (1 - u ** 12) + .0016 * m + .0014 * br(x * 40, y * 40, 3))
    soude(nappe(cu_, 20, 80, cu, .0022), 70); nappe(po_, 56, 120, po); rd = random.Random(6); bm = bmesh.new()
    for i in range(620):                                                               # mèches : sur le bord et couchées sur le dos
        t = rd.uniform(0, 2 * pi); bord = i < 430; u = rd.uniform(.93, .985) if bord else math.sqrt(rd.uniform(.02, .85)); r = u * pr(t); x, y = r * cos(t) * 1.12, r * sin(t); p = V((x, y, H(x, y, u, t) + .004)); d = V((x, y, 0)).normalized() * (1. if bord else .15) + V((-.8 if not bord else -.35, (1 if y > 0 else -1) * .45, .12 if bord else .2)); d.x += rd.gauss(0, .3); d.y += rd.gauss(0, .3); d.normalize(); l = rd.uniform(.011, .021); w = d.cross(V((0, 0, 1))).normalized() * rd.uniform(.0012, .0026); a = [bm.verts.new(q) for q in (p - w, p + w, p + d * l * .6 + w * .6 + V((0, 0, .001)), p + d * l * .6 - w * .6 + V((0, 0, .001)), p + d * l + V((0, 0, -.0015)))]; bm.faces.new((a[0], a[1], a[2], a[3])); bm.faces.new((a[3], a[2], a[4]))
    _pose(bm, po, "meches", 180)
@objet(tris=12000, pres=((-.6, 0, .03), .5))
def bh_canne_peche():
    """canne à moulinet : liège sali, porte-moulinet, moulinet complet (bobine de fil, anse, manivelle), anneaux et hameçon piqué"""
    n = plastique("noir", "2a2c2e", rayon=.0014, usure=.5, sous=("75746f", 0, .6), sale=.5); br_ = plastique("brin", "5a3222", rayon=.0012, usure=.5, sous=("a07a5c", 0, .6), sale=.45, col2="3a2016"); a = acier("moulinet", "8f8c85", .34, rayon=.0014, usure=.6, rouille=.2, sale=.5); fi = M("fil", "c3c9a4", col2="98a07c", rug=.35, relief=.5, ech_relief=1300, usure=0, sale=.35, rayon=.001, ech=200); z0 = .0535
    def lg(s, co, c, r, me, h): v = s.voronoi(co, 260., "F1", 1); g = s.bruit(co, 240., 5, .7); q = s.mix(s.rampe(g, .4, .62), _lin("b98f5f"), _lin("94683f")); q = s.mix(s.rampe(g, .66, .7), q, _lin("2f1d10")); q = s.mix(fois(s, s.rampe(s.bruit(co, 22., 6), .48, .66), .6), q, _lin("4a3421")); return q, .8, 0., s.math("MULTIPLY", s.rampe(g, .7, .5), .8)
    li = M("liege", "b98f5f", motif=lg, usure=.3, sous=("d1ad7e", 0, .85), sale=.45, rayon=.002, rug=.8)
    tour([(0, 0), (.0125, 0), (.0155, .003), (.0162, .012), (.0145, .03), (.0135, .09), (.0148, .118), (.015, .122)], li, 24, (-.8, 0, z0), (0, 90, 0)); tour([(.0118, .122), (.0118, .205)], n, 24, (-.8, 0, z0), (0, 90, 0), ferme=False); tour([(.015, .205), (.0148, .21), (.0132, .24), (.0118, .272), (.0095, .28), (0, .28)], li, 24, (-.8, 0, z0), (0, 90, 0)); [tour([(.0118, x), (.0152, x), (.0156, x + .004), (.0152, x + .012), (.0118, x + .012)], n, 24, (-.8, 0, z0), (0, 90, 0), ferme=False) for x in (.12, .193)]
    xs = [-.525, -.2, .15, .5, .8]; rs = [.0068, .0054, .0042, .003, .0017]
    for x0, x1 in zip(xs, xs[1:]): r0, r1 = np.interp((x0, x1), xs, rs); tour([(r0, x0), (r1, x1)], br_, 12, (0, 0, z0), (0, 90, 0), ferme=False)
    for x in (-.2, .15, .5): r = float(np.interp(x, xs, rs)); tour([(r, x - .012), (r + .0012, x - .01), (r + .0012, x + .01), (r, x + .012)], a, 14, (0, 0, z0), (0, 90, 0), ferme=False)
    A = [(-.3, .0088), (-.05, .0066), (.18, .0052), (.4, .0042), (.6, .0034), (.797, .0028)]
    for x, R in A: r = float(np.interp(x, xs, rs)); zc = z0 - r - R - .0025; boucle((x, 0, zc), (0, R, 0), (0, 0, R), .0009, a, 18); tube([(x - .008, 0, z0 - r), (x - .002, 0, zc + R)], .0008, a, 6, 0); tour([(r, x - .012), (r + .0009, x - .01), (r + .0009, x + .004), (r, x + .006)], n, 12, (0, 0, z0), (0, 90, 0), ferme=False)
    # moulinet pendu sous la poignée
    k = len(PIECES); boite((.058, .0085, .0035), (0, 0, -.0138), a, .0012, 2); boite((.011, .0075, .02), (-.002, 0, -.0235), a, .003, 2, effile=(1.5, 1.)); tour([(0, -.021), (.0085, -.02), (.0115, -.015), (.012, .002), (.0112, .007), (0, .007)], n, 24, (-.006, 0, -.0385), (0, 90, 0)); tour([(.0108, .007), (.013, .0085), (.013, .0125), (.0095, .0135)], n, 26, (-.006, 0, -.0385), (0, 90, 0), ferme=False)
    tour([(.0088, .0135), (.0124, .0142), (.0124, .0162), (.0098, .0172), (.0098, .029), (.0126, .0298), (.0126, .0315), (.0065, .0335), (0, .0335)], a, 28, (-.006, 0, -.0385), (0, 90, 0), ferme=False); tour([(.0099, .0172), (.0116, .0185), (.0117, .0275), (.0099, .029)], fi, 28, (-.006, 0, -.0385), (0, 90, 0), ferme=False)
    tube([(.004, .0145, -.0385), (.017, .0165, -.0385), (.0245, .012, -.0435), (.0265, .0, -.0485), (.0245, -.012, -.0435), (.017, -.0165, -.0385), (.004, -.0145, -.0385)], .001, a, 8, 5); tube([(-.012, .01, -.0385), (-.012, .0185, -.0385), (-.012, .0215, -.041), (-.012, .023, -.0505)], .0021, a, 8, 4); cyl(.0042, .0068, (-.012, .0262, -.0498), n, "y", 14, .0012); [o.data.transform(Matrix.Scale(1.35, 4)) for o in depuis(k)]; deplace(depuis(k), (-.6375, 0, z0 + .0045))
    L = [(-.609, .0, z0 - .063)] + [(x, 0, z0 - float(np.interp(x, xs, rs)) - R - .0025 + R * .75) for x, R in A] + [(.7985, 0, z0 - .01), (.7, .0045, z0 - .008), (.45, .0065, z0 - .012), (.2, .0062, z0 - .014), (-.1, .0075, z0 - .017), (-.45, .0105, z0 - .015), (-.525, .011, z0 - .0125)]; tube(L, .00035, fi, 4, 0); tube([(-.525, .0135, z0 - .003), (-.525, .0145, z0 - .011), (-.529, .0142, z0 - .0165), (-.5345, .0138, z0 - .0165), (-.537, .0132, z0 - .012), (-.5355, .013, z0 - .0075)], .0008, a, 7, 5)
@objet(tris=8000)
def bh_poisson_cuit():
    """le même poisson, grillé : peau dorée cloquée, marques de gril d'un seul côté, chair blanche aux fentes"""
    mf.poisson(True)()
    def f(s, co, c, r, me, h):
        X = xyz(s, co); d = X[0]; n = s.bruit(co, 34., 7, .66); v = s.voronoi(s.echelle(co, (150, 105, 150)), 1.); q = s.mix(s.rampe(d, -.02, .02), _lin("bd8c48"), _lin("7d4d20")); q = s.mix(fois(s, s.rampe(d, .012, .028), .7), q, _lin("4a2a12")); q = s.mix(fois(s, s.rampe(n, .48, .66), .7), q, _lin("5a2f12")); q = s.mix(fois(s, s.rampe(v, .35, .6), .35), q, _lin("3a1f0c")); q = s.mix(fois(s, s.rampe(s.bruit(co, 150., 6, .7), .6, .68), .7), q, _lin("cda566"))
        w = s.math("ABSOLUTE", s.math("SUBTRACT", s.math("FRACT", s.math("ADD", s.math("ADD", s.math("MULTIPLY", X[1], 36.), s.math("MULTIPLY", X[0], 16.)), s.math("MULTIPLY", n, .3))), .5)); g = fois(s, s.rampe(w, .13, .06), s.rampe(X[2], .002, .012), s.rampe(s.bruit(co, 70., 5, .7), .34, .5)); q = s.mix(fois(s, g, .92), q, s.mix(s.rampe(n, .4, .6), _lin("0e0906"), _lin("2a170b"))); fe = s.math("ABSOLUTE", s.math("SUBTRACT", s.math("FRACT", s.math("ADD", s.math("MULTIPLY", s.math("SUBTRACT", X[1], s.math("MULTIPLY", X[0], .5)), 21.), s.math("MULTIPLY", n, .12))), .5)); z = fois(s, s.rampe(fe, .055, .03), s.rampe(s.math("ABSOLUTE", X[1]), .066, .05), s.rampe(s.math("ABSOLUTE", X[0]), .02, .014), s.rampe(X[2], .004, .01)); q = s.mix(z, q, s.mix(s.rampe(s.bruit(s.echelle(co, (1, 5, 1)), 90., 5), .4, .62), _lin("efe0bf"), _lin("c79a5a")))
        return q, s.math("ADD", .34, s.math("ADD", s.math("MULTIPLY", g, .35), s.math("MULTIPLY", n, .22))), 0., s.math("SUBTRACT", s.math("ADD", s.math("MULTIPLY", n, .7), s.math("MULTIPLY", s.rampe(v, .6, .2), .5)), s.math("ADD", s.math("MULTIPLY", g, .5), s.math("MULTIPLY", z, 1.2)))
    change("poisson", M("poisson2", "8a5a2a", motif=f, usure=0, sale=.3, rayon=.0025, crasse="1b0f07")); change("nageoire", M("nageoire2", "5f3818", col2="1f110a", rug=.88, ech=160, var=.6, usure=0, sale=.4, rayon=.001, crasse="120a05"))

# ================================================================ 11 boîtes et papiers
def bandeau(w, h, c, mat, rot=(90, 0, 0)): return decal(w, h, c, mat, rot)
@objet(tris=11500)
def bh_balles():
    mf.bh_balles(); change("carton", carton("carton2", "b59f6b", "ddcfa8")); X, Y, Z = .062, .05, .032
    def et(d, w, h, P_): d.rectangle((0, 0, w, h), fill="#c8b27a"); d.rectangle((0, h * .16, w, h * .84), fill="#a03522"); d.rectangle((0, h * .2, w, h * .225), fill="#efe3bf"); d.rectangle((0, h * .775, w, h * .8), fill="#efe3bf"); d.text((w * .3, h * .5), "9 mm", font=P_(112), fill="#f3e8c8", anchor="mm"); d.text((w * .74, h * .41), "50", font=P_(80), fill="#f3e8c8", anchor="mm"); d.text((w * .74, h * .64), "CARTOUCHES", font=P_(33), fill="#f3e8c8", anchor="mm"); use(d, w, h, 2, "#d3c08d", 220, 3)
    change("etiquette", image("etiquette2", 512, 256, et, rayon=.001, sale=.3, usure=.45, sous=("d9cba2", 0, .9)))
    for o in [o for o in PIECES if o.name.startswith("decal")]: o.data.transform(Matrix.Translation((0, -Y / 2 - .0009, Z / 2)) @ Matrix.Diagonal((.0612 / .05, 1, .0305 / .025, 1)) @ Matrix.Translation((0, Y / 2 + .0008, -.0165)))
    c = image("cote", 384, 256, lambda d, w, h, P_: (d.rectangle((0, 0, w, h), fill="#c8b27a"), d.rectangle((0, h * .16, w, h * .84), fill="#a03522"), d.text((w / 2, h * .38), "CHEMISÉES", font=P_(46), fill="#f3e8c8", anchor="mm"), d.text((w / 2, h * .62), "LOT 17 — 7,5 g", font=P_(34), fill="#f3e8c8", anchor="mm"), use(d, w, h, 4, "#d3c08d", 220, 3)), rayon=.001, sale=.35, usure=.45, sous=("d9cba2", 0, .9)); decal(.049, .0305, (X / 2 + .0009, 0, Z / 2), c, (90, 0, 90)); decal(.049, .0305, (-X / 2 - .0009, 0, Z / 2), c, (90, 0, -90))
    a = math.radians(-46); decal(.058, .03, (0, Y / 2 + .012 + .001 * -cos(a), Z + .0115 + .001 * -sin(a)), image("rabat", 512, 264, lambda d, w, h, P_: (d.rectangle((0, 0, w, h), fill="#c2ac75"), d.text((w / 2, h * .3), "TENIR AU SEC", font=P_(52), fill="#6b2a1a", anchor="mm"), d.text((w / 2, h * .62), "HORS DE PORTÉE DES ENFANTS", font=P_(30), fill="#6b2a1a", anchor="mm"), use(d, w, h, 9, "#d6c494", 200, 3)), rayon=.001, sale=.3, usure=.4, sous=("ddcfa8", 0, .9)), (90 - 46, 0, 0))
@objet(tris=9500)
def bh_cartouches():
    mf.bh_cartouches(); change("carton", carton("carton2", "a8492f", "e0cfa8")); change("tube", plastique("tube2", "b02c1f", rayon=.0012, col2="861c13", usure=.5, sous=("d98a78", 0, .6), relief=.02, sale=.4)); X, Y, Z = .108, .05, .062
    def et(d, w, h, P_):
        d.rectangle((0, 0, w, h), fill="#b14e32"); d.rectangle((14, 14, w - 14, h * .6), fill="#ead9ad"); d.text((w * .32, h * .31), "CAL. 12", font=P_(98), fill="#8a2517", anchor="mm"); d.ellipse((w * .7, h * .08, w * .93, h * .5), fill="#8a2517")
        for i, j in ((0, 0), (1, 0), (-1, 0), (.5, .86), (-.5, .86), (.5, -.86), (-.5, -.86)): x, y = w * .815 + i * 26, h * .29 + j * 26; d.ellipse((x - 11, y - 11, x + 11, y + 11), fill="#ead9ad")
        d.text((w / 2, h * .72), "CHEVROTINE", font=P_(62), fill="#f0e2bc", anchor="mm"); d.text((w / 2, h * .9), "8 CARTOUCHES · 70 mm", font=P_(30), fill="#f0e2bc", anchor="mm"); use(d, w, h, 6, "#d9b48a", 260, 3)
    change("etiquette", image("etiquette2", 600, 340, et, rayon=.0012, sale=.3, usure=.45, sous=("e0cfa8", 0, .9)))
    for o in [o for o in PIECES if o.name.startswith("decal")]: o.data.transform(Matrix.Translation((0, 0, Z / 2)) @ Matrix.Diagonal((.106 / .084, 1, .06 / .042, 1)) @ Matrix.Translation((0, 0, -.031)))
    c = image("cote", 300, 372, lambda d, w, h, P_: (d.rectangle((0, 0, w, h), fill="#b14e32"), d.rectangle((14, 14, w - 14, h * .42), fill="#ead9ad"), d.text((w / 2, h * .22), "12", font=P_(120), fill="#8a2517", anchor="mm"), d.text((w / 2, h * .56), "GROS GIBIER", font=P_(38), fill="#f0e2bc", anchor="mm"), d.text((w / 2, h * .7), "LOT 204", font=P_(34), fill="#f0e2bc", anchor="mm"), use(d, w, h, 8, "#d9b48a", 240, 3)), rayon=.0012, sale=.35, usure=.45, sous=("e0cfa8", 0, .9)); decal(.049, .0605, (X / 2 + .0011, 0, Z / 2), c, (90, 0, 90)); decal(.049, .0605, (-X / 2 - .0011, 0, Z / 2), c, (90, 0, -90))
@objet(tris=11000)
def bh_explosifs():
    """sept bâtons d'explosif emballés de papier kraft imprimé, ruban toilé, cordon et détonateur"""
    im = lambda d, w, h, P_: (d.rectangle((0, 0, w, h), fill="#a03a27"), [d.rectangle((0, y, w, y + 7), fill="#7e2413") for y in (18, h - 26)], [(d.text((w * .27, y), "EXPLOSIF", font=P_(60), fill="#f0ddb4", anchor="mm"), d.text((w * .72, y), "DANGER · 200 g", font=P_(44), fill="#f0ddb4", anchor="mm"), d.line((0, y + h * .125, w, y + h * .125), fill="#96351f", width=3)) for y in (h * .125, h * .375, h * .625, h * .875)], use(d, w, h, 12, "#cf8a68", 700, 4))
    pa = image("papier", 1024, 512, im, rayon=.0016, sale=.4, usure=.4, sous=("cf9a76", 0, .9), rug=.62, relief=.2); bo = M("bout", "c9a77d", col2="9a7850", rug=.85, usure=.3, sous=("e0c79f", 0, .9), rayon=.0014, sale=.5, relief=.4, ech_relief=500); ru = tissu("ruban", "3b3d38", 900., .5, col2="272824", rayon=.0012, rug=.6, sale=.4, usure=.5, sous=("77786f", 0, .8)); me = mat_ficelle("meche", "b9ab86", "80714f", rayon=.0012); al = acier("detonateur", "a9a6a0", .32, rayon=.001, sale=.4); R = .0165; z0 = .036; C = [(0, 0)] + [(2 * R * cos(k * pi / 3), 2 * R * sin(k * pi / 3)) for k in range(6)]; rd = random.Random(2)
    for i, (x, z) in enumerate(C):
        y0 = -.064 + rd.uniform(0, .006); L = .174 + rd.uniform(-.004, .0); t0 = rd.uniform(0, 6); x *= .985; z *= .985
        o = soude(nappe(lambda u, v: ((R + .0004 * br(u * 14, cos(2 * pi * v) * 2, sin(2 * pi * v) * 2 + i)) * cos(2 * pi * v) + x, y0 + L * u, z0 + z + (R + .0004 * br(u * 14, cos(2 * pi * v) * 2, i)) * sin(2 * pi * v)), 12, 20, pa), 60); uv = o.data.uv_layers.new(name="img")
        for p in o.data.polygons:
            a = [(math.atan2(o.data.vertices[o.data.loops[l].vertex_index].co.z - z0 - z, o.data.vertices[o.data.loops[l].vertex_index].co.x - x) + t0) / (2 * pi) for l in p.loop_indices]; a = [q + 1 if max(a) - q > .5 else q for q in a]
            for l, q in zip(p.loop_indices, a): uv.data[l].uv = ((o.data.vertices[o.data.loops[l].vertex_index].co.y - y0) / L, q)
        for s, y in ((-1, y0), (1, y0 + L)): soude(nappe(lambda u, v, s=s, y=y: (x + R * (1 - u) * cos(2 * pi * v), y + s * (.0022 * sin(min(1, u * 3.2) * pi / 2) - .0022 * max(0, u - .35) * 1.5) + .0007 * sin(16 * pi * v + 5 * u) * (u > .1) * (u < .9), z0 + z + R * (1 - u) * sin(2 * pi * v)), 6, 24, bo), 50)
    def ceint(y, w, k):
        P_ = []; r = 2 * R
        for a in range(6):
            for q in (-26, -9, 9, 26): t = math.radians(a * 60 + q); P_.append((r * .985 * cos(a * pi / 3) + (R + .0011) * cos(t), z0 + r * .985 * sin(a * pi / 3) + (R + .0011) * sin(t)))
        n = len(P_); nappe(lambda u, v: (P_[round(u * n) % n][0], y + (v - .5) * w + .0012 * sin(u * 25 + k), P_[round(u * n) % n][1]), n, 3, ru, .0009)
    ceint(-.03, .017, 1); ceint(.072, .02, 2); ceint(.076, .015, 4); cyl(.0048, .03, (0, -.072, z0), al, "y", 16, .001); cyl(.0054, .004, (0, -.082, z0), al, "y", 16, .0008); tube([(0, -.085, z0), (.002, -.098, z0 + .004), (.012, -.107, z0 + .002), (.02, -.112, z0 - .008), (.012, -.1145, z0 - .017), (-.004, -.1135, z0 - .0135), (-.012, -.108, z0 - .004)], .0026, me, 8, 6)
@objet(tris=7500)
def bh_chocolat():
    mf.bh_chocolat(); change("chocolat", M("chocolat2", "5a3320", col2="42230f", rug=.34, ech=40, var=.5, usure=.5, sous=("8a5a3a", 0, .45), sale=.12, rayon=.0015, relief=.12)); change("alu", M("alu2", "c9c8c2", metal=1, rug=.26, ech=90, var=.3, relief=1.4, ech_relief=320, usure=0, sale=.2, rayon=.002)); change("dessous", M("dessous2", "8a2c1c", rayon=.0012, rug=.55, usure=.6, sous=("d9c6a0", 0, .85), sale=.3))
    def et(d, w, h, P_): d.rectangle((0, 0, w, h), fill="#9a3120"); d.rectangle((0, h * .62, w, h), fill="#ead7a6"); d.rectangle((0, h * .6, w, h * .63), fill="#c9983e"); d.rectangle((w * .03, h * .05, w * .97, h * .56), outline="#d9ac52", width=5); d.text((w / 2, h * .31), "CHOCOLAT", font=P_(112), fill="#f3dfae", anchor="mm"); d.text((w / 2, h * .74), "NOIR · RATION DE L'ÎLE", font=P_(48), fill="#5a1d12", anchor="mm"); d.text((w / 2, h * .89), "100 g — 520 kcal", font=P_(34), fill="#5a1d12", anchor="mm"); use(d, w, h, 5, "#d6a483", 320, 3)
    change("papier", image("papier2", 700, 486, et, rayon=.0012, usure=.5, sale=.28, rug=.5, sous=("e0cfae", 0, .85)))
@objet(tris=6000)
def bh_bons():
    random.seed("bh_bons"); mf.bh_bons()
    def bi(d, w, h, P_):
        d.rectangle((0, 0, w, h), fill="#cfc79c"); rd = random.Random(1)
        for k in range(0, w, 7): d.line([(k + 9 * sin(y / 17.), y) for y in range(22, h - 22, 6)], fill="#bcc09a", width=1)
        d.rectangle((14, 14, w - 14, h - 14), outline="#3f5a3a", width=7); d.rectangle((28, 28, w - 28, h - 28), outline="#6f8a5f", width=2)
        for x, y in ((56, 54), (w - 56, 54), (56, h - 54), (w - 56, h - 54)): d.ellipse((x - 26, y - 22, x + 26, y + 22), fill="#3f5a3a"); d.text((x, y), "50", font=P_(28), fill="#e6dfba", anchor="mm")
        d.ellipse((w / 2 - 92, h / 2 - 86, w / 2 + 92, h / 2 + 86), fill="#dcd4ac", outline="#3f5a3a", width=6); [d.ellipse((w / 2 - 92 + q, h / 2 - 86 + q, w / 2 + 92 - q, h / 2 + 86 - q), outline="#8ba07a", width=1) for q in (12, 17, 22)]; d.text((w / 2, h / 2), "50", font=P_(104), fill="#2f4629", anchor="mm"); d.text((w * .24, h * .46), "BON", font=P_(54), fill="#2f4629", anchor="mm"); d.text((w * .24, h * .63), "D'ÉCHANGE", font=P_(24), fill="#2f4629", anchor="mm"); d.text((w * .77, h * .46), "ÎLE", font=P_(54), fill="#2f4629", anchor="mm"); d.text((w * .77, h * .63), "N° 004 182", font=P_(24), fill="#8a2a1a", anchor="mm"); use(d, w, h, 3, "#ddd6b4", 260, 2)
    change("bon", image("bon2", 760, 340, bi, rayon=.0012, sale=.35, usure=.45, sous=("e2dbb9", 0, .9))); change("tranche", M("tranche2", "d3caa4", col2="9d9470", rug=.95, rayon=.0012, ech=900, var=.8, sale=.4, usure=.3, sous=("e6dfc0", 0, .95), crasse="4b4330")); change("bande", M("bande2", "9a3a26", col2="742818", rug=.75, rayon=.0012, sale=.35, usure=.5, sous=("cf9a80", 0, .9)))

# ================================================================ vues de contrôle
def vue(o, nom, dossier, sortie, pres=None, taille=420):
    """vue d'ensemble (cadrée sur la longueur) et vue de près, avec les textures cuites"""
    photo(o, nom, dossier, sortie, 8) if False else None
    sc = bpy.context.scene; d = f"{dossier}/{nom}/{nom}"; m = bpy.data.materials.new("vue"); m.use_nodes = True; nt = m.node_tree; b = next(x for x in nt.nodes if x.type == "BSDF_PRINCIPLED"); T = {}
    for k, f, cs in (("c", "_diff_hd.jpg", "sRGB"), ("n", "_nor_gl_hd.jpg", "Non-Color"), ("m", "_vrai_mask_hd.png", "Non-Color")): t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(d + f); t.image.colorspace_settings.name = cs; t.image.alpha_mode = "CHANNEL_PACKED"; T[k] = t
    L = nt.links.new; L(T["c"].outputs[0], b.inputs["Base Color"]); s = nt.nodes.new("ShaderNodeSeparateColor"); L(T["m"].outputs[0], s.inputs[0]); L(s.outputs[0], b.inputs["Metallic"]); iv = nt.nodes.new("ShaderNodeInvert"); L(T["m"].outputs[1], iv.inputs[1]); L(iv.outputs[0], b.inputs["Roughness"]); nm = nt.nodes.new("ShaderNodeNormalMap"); L(T["n"].outputs[0], nm.inputs[1]); L(nm.outputs[0], b.inputs["Normal"]); o.data.materials.clear(); o.data.materials.append(m)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.32, .37, .44, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .7; D = max(o.dimensions); ce = V((0, 0, o.dimensions.z / 2)); ca = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", ca); sc.collection.objects.link(co); ca.lens = 70; sc.camera = co; ca.clip_start = .005
    bpy.ops.mesh.primitive_plane_add(size=D * 12); so = bpy.context.object; ms = bpy.data.materials.new("sol"); ms.use_nodes = True; next(x for x in ms.node_tree.nodes if x.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (.16, .15, .14, 1); so.data.materials.append(ms); sc.cycles.samples = 32; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "AgX"; fs = []
    for i, (c, t, R) in enumerate([(ce, D, (62, 0, 32))] + ([(V(pres[0]), pres[1], pres[2] if len(pres) > 2 else (52, 0, 20))] if pres else [])):
        for l in [x for x in sc.collection.objects if x.type == "LIGHT"]: bpy.data.objects.remove(l)
        for p, e, q in (((-1.6, -1.8, 2.4), 60, .5), ((2.2, .6, 1.2), 25, 1.2), ((-.5, 2.2, 1.6), 30, .8)): l = bpy.data.lights.new("l", "AREA"); l.energy = e * t * t * 1.6; l.size = q * t; g = bpy.data.objects.new("l", l); sc.collection.objects.link(g); g.location = c + V(p) * t; g.rotation_euler = (c - g.location).to_track_quat("-Z", "Y").to_euler()
        R = Euler([math.radians(a) for a in R]).to_matrix(); co.location = c + R @ V((0, 0, t * 2.5)); co.rotation_euler = R.to_euler(); sc.render.resolution_x = sc.render.resolution_y = taille; sc.render.filepath = f"{sortie}/{nom}_{i}.png"; bpy.ops.render.render(write_still=True); fs.append(sc.render.filepath)
    im = Image.new("RGB", (taille * len(fs), taille)); [im.paste(Image.open(f).convert("RGB"), (i * taille, 0)) for i, f in enumerate(fs)]; im.save(f"{sortie}/{nom}.jpg", quality=90); [os.remove(f) for f in fs]
if __name__ == "__main__":
    for nom in NOMS or T24:
        try:
            f, k = T24[nom]; neuf(); random.seed(nom); f(); o = ecrire(nom, P, **k); a = np.asarray(Image.open(f"{P}/{nom}/{nom}_vrai_mask_hd.png"), "f4") / 255; print("MASQUE", nom, "métal %.2f lissé %.2f" % (a[..., 0].mean(), a[..., 3].mean())); vue(o, nom, P, VUES, PRES[nom])
        except Exception as e:
            import traceback; print("RATE", nom, repr(e)); traceback.print_exc()
