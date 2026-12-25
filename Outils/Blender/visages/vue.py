# rend le visage de face et de trois-quarts : vue.py nom dossier_textures sortie
import sys,bpy,numpy as np,math; from mathutils import Vector; from lire import *
def rendre(n,D,sortie,yaws=(0,40),t=520,ext=.36,haut=None,argile=False,plat=False):
    bpy.ops.wm.read_factory_settings(use_empty=True); P,N,U,I,_=mesh('Infecte_'+n)
    V=np.c_[-P[:,0],P[:,1],P[:,2]]/1000; I=I[:,::-1]; N=np.c_[-N[:,0],N[:,1],N[:,2]]
    me=bpy.data.meshes.new('m'); me.from_pydata(V.tolist(),[],I.tolist()); uv=me.uv_layers.new(); uv.data.foreach_set('uv',U[np.array([l.vertex_index for l in me.loops])].ravel()); me.polygons.foreach_set('use_smooth',[True]*len(I)); me.normals_split_custom_set_from_vertices(N.tolist())
    o=bpy.data.objects.new('o',me); sc=bpy.context.scene; sc.collection.objects.link(o)
    m=bpy.data.materials.new('m'); m.use_nodes=True; nt=m.node_tree; b=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=.55
    for f,k in (('diff','c'),('normal','n')):
        i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(f'{D}Infecte_{n}_corps_{f}.png')
        if k=='c': nt.links.new(i.outputs[0],b.inputs['Base Color'])
        else: i.image.colorspace_settings.name='Non-Color'; q=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(i.outputs[0],q.inputs[1]); nt.links.new(q.outputs[0],b.inputs['Normal'])
    if argile:
        for l in list(b.inputs['Base Color'].links)+list(b.inputs['Normal'].links): nt.links.remove(l)
        b.inputs['Base Color'].default_value=(.5,.5,.5,1)
    if plat:
        i=next(x for x in nt.nodes if x.type=='TEX_IMAGE'); e=nt.nodes.new('ShaderNodeEmission'); nt.links.new(i.outputs[0],e.inputs[0]); nt.links.new(e.outputs[0],next(x for x in nt.nodes if x.type=='OUTPUT_MATERIAL').inputs[0])
    me.materials.append(m); w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.35,.38,.42,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
    top=V[:,2].max(); T=V[V[:,2]>top-.2*(V[:,2].max()-V[:,2].min())/1.7]; c=Vector(((T[:,0].min()+T[:,0].max())/2,(T[:,1].min()+T[:,1].max())/2,top-ext*.42))
    if haut is not None: c=Vector(haut)
    s=bpy.data.lights.new('s','SUN'); s.energy=2.5; so=bpy.data.objects.new('s',s); sc.collection.objects.link(so); so.rotation_euler=(math.radians(55),0,math.radians(-35))
    cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.ortho_scale=ext; co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co
    sc.render.engine='CYCLES'; sc.cycles.samples=24; sc.cycles.use_denoising=False; sc.render.resolution_x=sc.render.resolution_y=t; sc.view_settings.view_transform='Standard'
    for k,y in enumerate(yaws):
        a=math.radians(y); d=Vector((math.sin(a),-math.cos(a),0)); co.location=c+d*2; co.rotation_euler=(math.pi/2,0,a); sc.render.filepath=f'{sortie}_{k}.png'; bpy.ops.render.render(write_still=True)
    return c
if __name__=='__main__':
    for n in sys.argv[3:]: print('VUE',n,rendre(n,sys.argv[1],f'{sys.argv[2]}/{n}'))
