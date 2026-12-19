import os, math, json, struct, collections, shutil
from pathlib import Path
import numpy as np
import trimesh as T
from PIL import Image, ImageDraw, ImageFont
ROOT=Path(__file__).resolve().parents[1]
for f in ['models','ui','preview','docs']: (ROOT/f).mkdir(exist_ok=True)
P={
'orange':'E78A36','orange_dark':'B95624','orange_light':'FFB963','cream':'F3E5C8','navy':'22394C','rubber':'292F36','tread':'3D4248','steel':'657783','silver':'A8B5BB','darksteel':'404E58','glass':'47778A','glass_light':'7CA6B2','blackglass':'2E5264','blue':'3D9BC2','blue_dark':'246583','white':'F7F2DF','red':'C74E42','amber':'FFC253','wood':'BC8A53','wood_dark':'805F43','wood_light':'D9B17C','concrete':'B8B9AE','rock':'798A88','rock_light':'9DA9A0','soil':'9E795B','grass':'759B68','grass_light':'A3BD78','pine':'376B5C','pine_light':'578B70','asphalt':'505C64','line':'F7DA8B','water':'5AADC2','mud':'9C7955','darkmud':'785C47','yellow':'E9B64A','hazard':'E7A445'}
def rgba(k):return tuple(bytes.fromhex(P[k]))+(255,)
M={k:T.visual.material.PBRMaterial(name=k,baseColorFactor=rgba(k),metallicFactor=0.12 if k in ['steel','silver','darksteel'] else 0.0,roughnessFactor=.36 if 'glass' in k else .78) for k in P}
def trans(p=(0,0,0)):return T.transformations.translation_matrix(p)
def rot(a,axis):return T.transformations.rotation_matrix(math.radians(a),axis)
def xform(m,p=(0,0,0),r=None):
    m=m.copy();m.apply_transform(trans(p)@(r if r is not None else np.eye(4)));return m
# Rounded boxes: convex hull of sampled inset corner spheres; flat-faced, low-poly bevels.
def box(s,p=(0,0,0),bevel=.04):
    s=np.asarray(s,dtype=float); b=min(bevel,min(s)*.45)
    if b<=.001: return xform(T.creation.box(s),p)
    dirs=np.array([[a,b1,c] for a in [-1,0,1] for b1 in [-1,0,1] for c in [-1,0,1] if (a,b1,c)!=(0,0,0)],float);dirs/=np.linalg.norm(dirs,axis=1)[:,None]
    corners=np.array([[a,b1,c] for a in [-1,1] for b1 in [-1,1] for c in [-1,1]],float)*(s/2-b)
    v=(corners[:,None,:]+dirs[None,:,:]*b).reshape(-1,3)
    return xform(T.convex.convex_hull(v),p)
def cyl(rad,length,p=(0,0,0),axis='y',sections=16):
    r={'x':rot(90,[0,1,0]),'y':rot(-90,[1,0,0]),'z':np.eye(4)}[axis];return xform(T.creation.cylinder(rad,length,sections=sections),p,r)
def beam(a,b,r=.035,sections=10):return T.creation.cylinder(radius=r,segment=np.array([a,b]),sections=sections)
def panel(points,depth=.035):
    # convex polygon thickened along plane normal; preserve exact window profile
    pts=np.array(points,float);n=np.cross(pts[1]-pts[0],pts[2]-pts[0]);n/=np.linalg.norm(n);return T.convex.convex_hull(np.vstack([pts+n*depth/2,pts-n*depth/2]))
def profile(poly,width,xcenter=0):
    return T.convex.convex_hull(np.array([[xcenter+x,y,z] for x in [-width/2,width/2] for y,z in poly]))
def rock_mesh(seed,scale,p=(0,0,0)):
    rng=np.random.default_rng(seed);m=T.creation.icosphere(subdivisions=1);m.vertices*=rng.uniform(.79,1.13,len(m.vertices))[:,None];m.vertices*=np.array(scale)/2; m.vertices[:,1]-=m.vertices[:,1].min();return xform(m,p)
class Asset:
    def __init__(self,name):self.name=name;self.parts=collections.defaultdict(list);self.nodes={name:('world',np.eye(4))};self.meta={}
    def node(self,name,p=(0,0,0),parent=None):self.nodes[name]=(parent or self.name,trans(p));return name
    def add(self,mesh,col,node=None):self.parts[(node or self.name,col)].append(mesh)
    def b(self,s,p,col,node=None,bevel=.04):self.add(box(s,p,bevel),col,node)
    def c(self,r,l,p,col,axis='y',node=None,sections=16):self.add(cyl(r,l,p,axis,sections),col,node)
    def line(self,a,b,r,col,node=None):self.add(beam(a,b,r),col,node)
    def scene(self):
        sc=T.Scene(base_frame='world')
        for name,(parent,mat) in self.nodes.items():sc.graph.update(frame_to=name,frame_from=parent,matrix=mat)
        for (node,col),parts in self.parts.items():
            mesh=T.util.concatenate(parts);mesh.visual=T.visual.TextureVisuals(material=M[col]);key=f'{node}__{col}';sc.add_geometry(mesh,node_name=key,geom_name=key,parent_node_name=node)
        return sc
    def export(self):
        sc=self.scene();path=ROOT/'models'/f'{self.name}.glb';path.write_bytes(T.exchange.gltf.export_glb(sc,include_normals=True));return sc
A={}
def register(a,**meta):a.meta=meta;A[a.name]=a;return a
# Main vehicle: wheel pivots, steer pivots and recovery gear in metres.
def wheel(a,name,x,y,z,r,w,steer=False):
    parent=a.node('steer_'+name,(x,y,z)) if steer else a.name
    n=a.node('wheel_'+name,(0,0,0) if steer else (x,y,z),parent)
    a.c(r,w,(0,0,0),'rubber','x',n,24)
    a.c(r*.90,w*1.02,(0,0,0),'tread','x',n,24)
    a.c(r*.93,w*.82,(0,0,0),'rubber','x',n,24)
    for sign in [-1,1]:
        a.c(r*.59,.035,(sign*(w/2+.008),0,0),'silver','x',n,20)
        a.c(r*.33,.045,(sign*(w/2+.03),0,0),'steel','x',n,16)
        a.c(r*.16,.06,(sign*(w/2+.053),0,0),'darksteel','x',n,12)
        for j in range(5):
            q=2*math.pi*j/5;a.c(.022,.025,(sign*(w/2+.053),r*.43*math.cos(q),r*.43*math.sin(q)),'darksteel','x',n,8)
    return n
truck=Asset('rw_recovery_truck_01')
# frame, cab and front hood
truck.b((1.64,.29,4.45),(0,.72,-.05),'darksteel',bevel=.07)
truck.b((1.88,.18,2.02),(0,1.02,-1.20),'steel')
truck.b((1.77,.64,1.35),(0,1.46,.24),'orange',bevel=.10)
truck.add(profile([(1.65,-.43),(2.57,-.39),(2.63,.48),(2.29,.91),(1.65,.91)],1.77),'orange')
truck.b((1.86,.15,1.29),(0,2.61,.16),'orange_light',bevel=.07)
truck.b((1.85,.49,1.08),(0,1.38,1.43),'orange',bevel=.10)
truck.b((1.66,.12,.93),(0,1.69,1.44),'orange_light')
# windshield angled, framed split glass
for s in [-1,1]:
    x0=.085*s;x1=.77*s
    truck.add(panel([(x0,1.77,.97),(x1,1.77,.97),(x1,2.29,.97),(x0,2.29,.97)],.025),'blackglass')
    truck.add(panel([(x0,2.29,.97),(x1,2.29,.97),(x1,2.51,.69),(x0,2.51,.69)],.025),'blackglass')
    truck.add(panel([(s*.920,1.79,-.31),(s*.920,2.45,-.28),(s*.920,2.46,.43),(s*.920,2.24,.78),(s*.920,1.79,.78)]),'glass')
    truck.b((.035,.08,.23),(s*.91,1.63,.54),'darksteel',bevel=.012)
    truck.b((.22,.12,.83),(s*.99,.92,.2),'steel')
    truck.line((s*.91,2.18,.65),(s*1.18,2.16,.81),.035,'darksteel')
    truck.b((.15,.26,.16),(s*1.19,2.17,.83),'darksteel')
    truck.b((.05,.20,.12),(s*1.26,2.17,.83),'silver',bevel=.015)
    truck.b((.47,.28,.12),(s*.63,1.36,2.0),'cream',bevel=.035)
    truck.b((.16,.14,.13),(s*.84,1.12,2.02),'amber',bevel=.025)
    truck.b((.15,.26,.11),(s*.85,.99,-2.28),'red')
    # angular fenders across wheel tops
    for z in [1.41,-1.40]:
        truck.b((.39,.13,1.15),(s*.92,1.13,z),'orange_dark',bevel=.06)
        truck.b((.40,.10,1.08),(s*.92,1.20,z),'orange_light',bevel=.04)
# front grille and bumper
truck.b((.95,.42,.12),(0,1.40,2.01),'navy',bevel=.05)
for y in [1.27,1.38,1.49,1.60]:truck.b((.84,.045,.045),(0,y,2.085),'silver',bevel=.008)
truck.b((1.98,.23,.32),(0,.92,2.10),'darksteel',bevel=.06)
truck.b((1.56,.075,.32),(0,1.045,2.10),'silver')
truck.b((.60,.16,.14),(0,.91,2.30),'steel')
truck.b((1.89,.20,.25),(0,.80,-2.28),'darksteel')
# rear flat deck & side storage
truck.b((1.91,.14,2.12),(0,1.15,-1.29),'darksteel')
for x in [-.89,.89]:
    truck.b((.14,.16,2.02),(x,1.28,-1.29),'silver')
    truck.b((.38,.47,.99),(x,1.47,-.98),'orange_dark')
    truck.b((.39,.08,.87),(x,1.75,-.98),'orange_light')
    truck.b((.06,.09,.25),(x+(.2 if x>0 else -.2),1.52,-.96),'silver')
for z in np.linspace(-2.12,-.57,8):truck.b((1.48,.018,.035),(0,1.23,float(z)),'steel',bevel=.006)
# recovery A-frame and winch drum
for x in [-.56,.56]:
    truck.line((x,1.23,-1.93),(x*.52,2.34,-.79),.095,'orange_dark')
    truck.line((x,1.23,-.56),(x*.52,2.34,-.79),.09,'orange')
truck.b((.78,.15,.28),(0,2.33,-.79),'orange_light')
truck.b((.66,.36,.53),(0,1.51,-1.72),'navy')
wn=truck.node('winch_drum',(0,1.72,-1.78));truck.c(.20,.55,(0,0,0),'darksteel','x',wn,24)
for x in [-.30,.30]:truck.c(.26,.065,(x,0,0),'silver','x',wn,24)
for x in np.linspace(-.25,.25,10):truck.c(.212,.018,(float(x),0,0),'steel','x',wn,24)
truck.b((.52,.18,.14),(0,1.30,-2.30),'silver')
truck.b((.30,.09,.10),(0,1.30,-2.38),'navy')
truck.node('winch_exit',(0,1.30,-2.44));truck.node('tow_front',(0,.91,2.31));truck.node('tow_rear',(0,.81,-2.42));truck.node('camera_target',(0,1.6,0))
truck.b((.91,.12,.27),(0,2.74,.02),'navy');truck.b((.72,.13,.22),(0,2.84,.02),'amber',bevel=.05)
for x in [-.38,.38]:truck.b((.11,.09,.22),(x,2.84,.02),'orange_dark')
for side,x in [('L',-.99),('R',.99)]:
    for axle,z in [('F',1.41),('R',-1.4)]:wheel(truck,f'{axle}{side}',x,.49,z,.49,.37,axle=='F')
register(truck,description='Orange 4x4 recovery truck; independent four wheels, front steering pivots, winch spool and attachment markers.',colliders=[{'type':'box','center':[0,1.28,0],'size':[1.83,1.02,4.48]},{'type':'box','center':[0,2.12,.18],'size':[1.74,.97,1.30]}],mass_kg=2900,wheel_radius=.49,wheel_width=.37)
# stranded hatchback
car=Asset('rw_stranded_car_01');car.b((1.73,.42,3.77),(0,.68,0),'blue_dark',bevel=.12);car.b((1.79,.43,3.51),(0,.90,0),'blue',bevel=.13)
car.add(profile([(1.0,-1.34),(1.42,-1.06),(1.58,-.73),(1.58,.45),(1.12,1.03),(1.0,1.1)],1.52),'blue')
car.b((1.43,.10,1.22),(0,1.59,-.14),'blue',bevel=.04)
car.add(panel([(-.69,1.14,1.075),(.69,1.14,1.075),(.65,1.55,.52),(-.65,1.55,.52)]),'blackglass')
car.add(panel([(-.66,1.13,-1.34),(.66,1.13,-1.34),(.62,1.52,-.86),(-.62,1.52,-.86)]),'glass')
for s in [-1,1]:
    for z0,z1 in [(-.98,-.22),(-.12,.75)]:
        car.add(panel([(s*.80,1.13,z0),(s*.80,1.13,z1),(s*.80,1.49,min(z1,.48)),(s*.80,1.49,max(z0,-.79))]),'glass')
    car.b((.03,.055,.19),(s*.904,1.02,.35),'darksteel',bevel=.009)
    car.b((.25,.13,.20),(s*.91,1.24,.64),'blue_dark')
    car.b((.49,.15,.13),(s*.56,1.0,1.79),'cream')
    car.b((.42,.16,.13),(s*.59,.96,-1.79),'red')
    car.b((.17,.10,1.07),(s*.85,.83,1.16),'blue_dark')
    car.b((.17,.10,1.07),(s*.85,.83,-1.16),'blue_dark')
car.b((1.67,.16,.21),(0,.58,1.83),'darksteel');car.b((1.67,.16,.21),(0,.58,-1.83),'darksteel');car.b((.73,.13,.12),(0,.87,1.82),'navy');car.b((.35,.11,.03),(0,.81,-1.955),'white')
for side,x in [('L',-.87),('R',.87)]:
    for axle,z in [('F',1.16),('R',-1.16)]:wheel(car,f'{axle}{side}',x,.35,z,.35,.24,axle=='F')
car.node('tow_front',(0,.59,1.99));car.node('tow_rear',(0,.59,-1.99));car.node('camera_target',(0,1,0))
register(car,description='Blue compact car; movable wheels and two tow markers.',colliders=[{'type':'box','center':[0,.84,0],'size':[1.74,.70,3.77]},{'type':'box','center':[0,1.32,-.10],'size':[1.49,.51,1.78]}],mass_kg=1250,wheel_radius=.35,wheel_width=.24)
# props and engineering tools
anchor=Asset('rw_ground_anchor');anchor.b((.52,.12,.52),(0,.06,0),'darksteel');anchor.c(.075,.63,(0,.30,0),'steel');anchor.c(.18,.08,(0,.61,0),'orange_dark')
for i in range(4):
    q=i*math.pi/2;anchor.c(.045,.07,(.18*math.cos(q),.135,.18*math.sin(q)),'silver')
for i in range(12):
    q=i*math.pi/6;r=.16;anchor.line((r*math.cos(q),.73+r*math.sin(q),0),(r*math.cos(q+math.pi/6),.73+r*math.sin(q+math.pi/6),0),.045,'silver')
anchor.node('attach',(0,.73,0));register(anchor,description='Ground anchor and eye; placement base is Y=0.',colliders=[{'type':'box','center':[0,.11,0],'size':[.52,.22,.52]}])
pulley=Asset('rw_pulley');pulley.b((.13,.52,.37),(-.12,.36,0),'orange');pulley.b((.13,.52,.37),(.12,.36,0),'orange');pn=pulley.node('sheave',(0,.36,0));pulley.c(.185,.16,(0,0,0),'darksteel','x',pn,24);pulley.c(.144,.18,(0,0,0),'steel','x',pn,24);pulley.c(.07,.42,(0,.36,0),'silver','x');pulley.b((.30,.10,.16),(0,.67,0),'silver');pulley.node('attach',(0,.72,0));register(pulley,description='Pulley with independent rotating sheave; rope is runtime geometry.',colliders=[{'type':'box','center':[0,.36,0],'size':[.37,.72,.38]}])
ramp=Asset('rw_modular_ramp');ramp.add(profile([(0,-1.35),(0,1.35),(.60,1.35)],1.45),'wood');ramp.add(profile([(.045,-1.35),(.645,1.35),(.60,1.35),(0,-1.35)],1.5),'wood_light')
for z in np.linspace(-1.2,1.2,10):
    y=.045+(z+1.35)/2.7*.60;ramp.add(xform(box((1.48,.055,.085),bevel=.008),(0,y,float(z)),rot(-12.53,[1,0,0])),'wood_dark')
for x in [-.69,.69]:ramp.add(profile([(0,-1.35),(0,1.35),(.6,1.35)],.12,x),'wood_dark')
register(ramp,description='Modular drive-on ramp, 1.5m wide, 2.7m long.',colliders=[{'type':'convex_mesh','source':'visual simplified by agent'}])
plate=Asset('rw_traction_plate');plate.b((1.0,.075,2.4),(0,.04,0),'steel',bevel=.025)
for x in np.linspace(-.36,.36,5):
    for z in np.linspace(-1.03,1.03,10):plate.b((.10,.027,.12),(float(x),.085,float(z)),'silver',bevel=.008)
plate.b((.08,.045,2.20),(-.44,.07,0),'orange_dark');plate.b((.08,.045,2.20),(.44,.07,0),'orange_dark');register(plate,description='Steel traction plate; add higher-friction physical material.',colliders=[{'type':'box','center':[0,.05,0],'size':[1,.10,2.4]}])
bar=Asset('rw_road_barrier');bar.add(profile([(0,-.30),(.15,-.30),(.61,-.13),(.61,.13),(.15,.30),(0,.30)],1.9),'concrete')
for x in [-.70,-.35,0,.35,.70]:bar.b((.23,.10,.025),(x,.43,.205),'orange' if int((x+.7)/.35+.1)%2==0 else 'cream',bevel=.003)
register(bar,description='Concrete road barrier.',colliders=[{'type':'box','center':[0,.30,0],'size':[1.9,.60,.60]}])
cone=Asset('rw_warning_cone');cone.b((.44,.06,.44),(0,.03,0),'rubber',bevel=.025)
# cone truncated mesh via hull rings
def frustum(r1,r2,h,y0,sections=16):
    return T.convex.convex_hull([[r*math.cos(q*2*math.pi/sections),y,r*math.sin(q*2*math.pi/sections)] for r,y in [(r1,y0),(r2,y0+h)] for q in range(sections)])
for r1,r2,h,y,col in [(.19,.135,.22,.06,'orange'),(.135,.101,.14,.28,'cream'),(.101,.035,.27,.42,'orange')]:cone.add(frustum(r1,r2,h,y),col)
register(cone,description='Traffic cone with reflective stripe.',colliders=[{'type':'box','center':[0,.33,0],'size':[.44,.66,.44]}])
crate=Asset('rw_supply_crate');crate.b((.9,.79,.9),(0,.42,0),'wood',bevel=.025)
for x in [-.42,.42]:
    for z in [-.42,.42]:crate.b((.09,.85,.09),(x,.425,z),'wood_dark')
for z in [-.46,.46]:
    for y in [.12,.70]:crate.b((.90,.12,.055),(0,y,z),'wood_light')
    crate.add(xform(box((.09,.78,.05),bevel=.005),(0,.42,z),rot(45,[0,0,1])),'wood_dark')
for x in [-.46,.46]:
    for y in [.12,.70]:crate.b((.055,.12,.90),(x,y,0),'wood_light')
register(crate,description='Wooden supply crate.',colliders=[{'type':'box','center':[0,.425,0],'size':[.96,.85,.96]}],mass_kg=60)
# environment components
road=Asset('rw_road_segment_8m');road.b((6,.25,8),(0,-.125,0),'asphalt',bevel=.02)
for x in [-2.72,2.72]:road.b((.07,.012,8),(x,.008,0),'cream',bevel=0)
for z in [-3,-1,1,3]:road.b((.10,.012,.90),(0,.009,z),'line',bevel=0)
register(road,description='6m wide, 8m straight road, driving surface y=0. Tile along Z.',colliders=[{'type':'box','center':[0,-.125,0],'size':[6,.25,8]}])
rail=Asset('rw_guardrail_4m');
for z in [-1.6,0,1.6]:rail.b((.11,.80,.13),(0,.40,z),'darksteel')
rail.b((.15,.24,4),(0,.73,0),'silver',bevel=.035);rail.b((.20,.055,4),(0,.74,0),'steel');register(rail,description='4m modular guardrail.',colliders=[{'type':'box','center':[0,.50,0],'size':[.22,1,4]}])
for i,s in enumerate([(2.0,1.35,1.7),(1.25,.8,1.45),(2.6,1.1,1.3)],1):
    a=Asset(f'rw_rock_{i:02}');a.add(rock_mesh(100+i,s),'rock');register(a,description='Faceted terrain rock; static decoration.',colliders=[{'type':'convex_mesh','source':'visual'}])
for i,h in enumerate([3.4,4.5],1):
    tree=Asset(f'rw_pine_{i:02}');tree.c(.14,h*.57,(0,h*.285,0),'wood_dark',sections=9)
    for y,r,hh,col in [(h*.20,h*.26,h*.42,'pine'),(h*.42,h*.22,h*.36,'pine_light'),(h*.61,h*.15,h*.39,'pine')]:tree.add(frustum(r,.025,hh,y,sections=9),col)
    register(tree,description='Stylized conifer; decoration, optional trunk collider.',colliders=[{'type':'capsule','center':[0,h*.25,0],'radius':.14,'height':h*.5}])
cliff=Asset('rw_cliff_chunk');
# roadside terrain slab, cliff face jagged rocks, height top = 0
cliff.b((9,.36,8),(0,-.18,0),'grass',bevel=.09)
cliff.add(profile([(-.3,-4),(-.3,4),(-3.6,3.4),(-4.3,-2.5),(-2.8,-4)],8.7),'soil')
for j in range(8):
    z=-3.6+j*1.03;cliff.add(rock_mesh(300+j,(2.7,3.1+(j%3)*.3,1.6),(3.3,-3.6,z)),'rock' if j%2 else 'rock_light')
register(cliff,description='Static cliff chunk: flat top y=0, cliff side +X; visual reference, level designer must build simplified ground collider.',colliders=[{'type':'box','center':[0,-.18,0],'size':[9,.36,8]}])
# hook, dynamic cable endpoint prop
hook=Asset('rw_tow_hook');hook.c(.08,.17,(0,.34,0),'steel');
for j in range(10):
    t0=math.radians(30+j*28);t1=math.radians(30+(j+1)*28);hook.line((.14*math.cos(t0),.17+.14*math.sin(t0),0),(.14*math.cos(t1),.17+.14*math.sin(t1),0),.045,'orange_dark')
hook.node('attach',(0,.43,0));register(hook,description='Tow hook visual; attach marker at top.',colliders=[])
# Export separate GLBs
scenes={k:a.export() for k,a in A.items()}
# scene assembly by copying meshes/graph transforms into static reference; individual models used for gameplay.
assembly=T.Scene(base_frame='world')
def add_instance(key,p=(0,0,0),angle=0,label=None):
    sc=scenes[key]; mat=trans(p)@rot(angle,[0,1,0]); prefix=label or f'{key}_{len(assembly.geometry)}'
    for n in sc.graph.nodes_geometry:
        world,g=sc.graph.get(n);mesh=sc.geometry[g].copy();assembly.add_geometry(mesh,node_name=f'{prefix}_{n}',geom_name=f'{prefix}_{n}',transform=mat@world)
for z in [-8,0,8]:
    add_instance('rw_cliff_chunk',(0,0,z));add_instance('rw_road_segment_8m',(-.6,.012,z))
for z in [-10,-6,6,10]:add_instance('rw_guardrail_4m',(2.37,0,z))
add_instance('rw_recovery_truck_01',(-.85,.035,-3.2),180,'recovery_truck');add_instance('rw_stranded_car_01',(3.60,.12,2.45),67,'stranded_car')
for p in [(-3.1,0,-1),(-3.8,0,5.2),(-3.5,0,-7.4),(-3.1,0,8.7)]:add_instance('rw_pine_01',p)
for j,p in enumerate([(-3.6,0,2),(-3.9,0,-4),(-3.7,0,10)]):add_instance(f'rw_rock_{j+1:02}',p)
for p in [(.4,.03,1.0),(.8,.03,3.1),(.7,.03,5.2)]:add_instance('rw_warning_cone',p)
add_instance('rw_ground_anchor',(-1.7,.03,2.2));add_instance('rw_pulley',(-1.4,.03,1.8));add_instance('rw_traction_plate',(1.25,.025,.2),90)
# cable for static reference only
assembly.add_geometry(beam((-.85,1.33,-.76),(3.0,.72,1.99),.023,8),geom_name='reference_cable',node_name='reference_cable')
(ROOT/'models'/'rw_cliff_scene_reference.glb').write_bytes(T.exchange.gltf.export_glb(assembly,include_normals=True))
# metadata validate by GLB re-import, count tris, nodes
manifest={'project':'Rescue Works','version':'0.1','units':'metres','coordinate_system':'glTF right-handed, Y up, +Z vehicle forward; verify Unity importer handedness','assets':[],'reference_scene':{'file':'models/rw_cliff_scene_reference.glb','note':'Static composition only; use separate assets and implement physics independently.'}}
for k,a in A.items():
    fp=ROOT/'models'/f'{k}.glb';s=T.load(fp,force='scene');bounds=s.bounds;tri=sum(len(m.faces) for m in s.geometry.values());manifest['assets'].append({'id':k,'file':f'models/{k}.glb','triangles':tri,'bytes':fp.stat().st_size,'bounds_min_m':np.round(bounds[0],3).tolist(),'bounds_max_m':np.round(bounds[1],3).tolist(),'named_nodes':[{'name':n,'parent':p,'local_position_m':np.round(m[:3,3],3).tolist()} for n,(p,m) in a.nodes.items()],**a.meta})
(ROOT/'assets_manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
(ROOT/'physics_shapes.json').write_text(json.dumps({a.name:{k:v for k,v in a.meta.items() if k in ['colliders','mass_kg','wheel_radius','wheel_width']} for a in A.values()},indent=2),encoding='utf8')
# UI art: transparent PNGs drawn in consistent palette, no baked text.
def ui(name,fn,size=(128,128)):
    k=3;im=Image.new('RGBA',(size[0]*k,size[1]*k));d=ImageDraw.Draw(im)
    def rr(b,r,f,o=None,w=1):d.rounded_rectangle(tuple(int(v*k) for v in b),radius=int(r*k),fill=f,outline=o,width=int(w*k))
    def line(points,f,w):d.line([(int(x*k),int(y*k)) for x,y in points],fill=f,width=int(w*k),joint='curve')
    def poly(points,f,o=None):d.polygon([(int(x*k),int(y*k)) for x,y in points],fill=f,outline=o)
    def ell(b,f,o=None,w=1):d.ellipse(tuple(int(v*k) for v in b),fill=f,outline=o,width=int(w*k))
    fn(rr,line,poly,ell);im.resize(size,Image.Resampling.LANCZOS).save(ROOT/'ui'/f'{name}.png')
nav='#22394c';wh='#f7f2df';og='#e78a36';gd='#ffbf55';st='#657783'
ui('button_primary',lambda r,l,p,e:(r((3,7,253,61),15,'#753a24'),r((3,2,253,55),15,og,'#ffb963',2),r((13,8,243,18),6,'#ffac53')), (256,64))
ui('button_secondary',lambda r,l,p,e:(r((3,7,253,61),15,'#142837'),r((3,2,253,55),15,nav,'#6d95a6',2),r((13,8,243,17),5,'#3d5869')),(256,64))
ui('panel_nineslice',lambda r,l,p,e:(r((4,6,124,124),18,'#132735'),r((3,2,125,119),17,nav,'#678899',3)),(128,128))
ui('icon_coin',lambda r,l,p,e:(e((12,12,116,116),'#a76928'),e((12,7,116,109),gd,'#e09236',5),e((27,22,101,94),'#f5ad44','#ffe29a',3),p([(64,31),(81,54),(64,83),(47,54)],wh)))
ui('icon_star',lambda r,l,p,e:p([(64+rad*math.sin(i*math.pi/5),64-rad*math.cos(i*math.pi/5)) for i in range(10) for rad in [56 if i%2==0 else 24]],gd,'#a76928'))
ui('icon_play',lambda r,l,p,e:p([(42,22),(103,64),(42,106)],wh))
ui('icon_pause',lambda r,l,p,e:(r((33,25,52,103),5,wh),r((76,25,95,103),5,wh)))
ui('icon_retry',lambda r,l,p,e:(l([(92,38),(79,26),(61,22),(41,29),(27,44),(23,64),(30,86),(47,101),(69,105),(91,96),(103,78)],wh,11),p([(76,43),(105,44),(104,15)],wh)))
ui('icon_winch',lambda r,l,p,e:(r((17,39,111,83),8,st,wh,3),e((21,35,51,87),nav,wh,4),e((77,35,107,87),nav,wh,4),l([(62,64),(62,103),(88,103)],gd,8),l([(88,103),(88,88)],gd,8)))
ui('icon_anchor',lambda r,l,p,e:(e((49,12,79,42),None,wh,8),l([(64,40),(64,105)],wh,9),l([(38,57),(90,57)],wh,8),l([(23,72),(30,90),(48,104),(64,107),(81,104),(98,90),(105,72)],wh,9),p([(12,75),(23,56),(36,76)],wh),p([(92,76),(105,56),(117,75)],wh)))
ui('icon_camera',lambda r,l,p,e:(r((17,36,111,94),9,wh),r((36,26,63,42),5,wh),e((48,43,84,79),nav),e((57,52,75,70),st)))
ui('icon_check',lambda r,l,p,e:l([(23,65),(52,93),(107,35)],'#8fc78a',13))
ui('icon_warning',lambda r,l,p,e:(p([(64,10),(122,112),(6,112)],gd,'#a76928'),r((57,40,71,79),4,nav),e((57,88,71,102),nav)))
ui('icon_steer',lambda r,l,p,e:(e((12,12,116,116),None,wh,11),e((50,50,78,78),wh),l([(20,43),(64,64),(108,43)],wh,9),l([(64,64),(64,111)],wh,9)))
print('exported',len(A),'models',sum(x['triangles'] for x in manifest['assets']),'triangles')
# preview actual meshes via orthographic depth-sorted flat shaded rendering
fontp='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf';fontb='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
def render(sc,size=(900,600),direction=(6,4,8),bg='#d9e7e9',pad=.12):
    W,H=size;cam=np.array(direction,float);cam/=np.linalg.norm(cam);right=np.cross(np.array([0.,1.,0.]),cam);right/=np.linalg.norm(right);up=np.cross(cam,right);basis=np.stack([right,up,cam],axis=1)
    faces=[];allv=[]
    for n in sc.graph.nodes_geometry:
        mat,g=sc.graph.get(n);m=sc.geometry[g];v=T.transform_points(m.vertices,mat);v2=v@basis;allv.append(v2)
        color=np.asarray(getattr(m.visual.material,'baseColorFactor',None) if hasattr(m.visual,'material') else [100,110,115,255]);
        if color.shape==() or color.size<3:color=np.array([100,110,115,255])
        if max(color[:3])<=1:color=color*255
        tri=v[m.faces];norm=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]);norm/=np.maximum(np.linalg.norm(norm,axis=1)[:,None],1e-9);lit=np.clip(norm@np.array([-.40,.85,.34]),0,1);shade=.58+.42*lit
        for f,sh,no in zip(m.faces,shade,norm):
            if no@cam<-.015:continue
            q=v2[f];faces.append((float(q[:,2].mean()),q.copy(),tuple(np.clip(color[:3]*sh,0,255).astype(int))))
    allv=np.vstack(allv);lo=allv[:,:2].min(0);hi=allv[:,:2].max(0);center=(lo+hi)/2;scale=min(W*(1-2*pad)/max(hi[0]-lo[0],.01),H*(1-2*pad)/max(hi[1]-lo[1],.01));im=Image.new('RGB',(W,H),bg);d=ImageDraw.Draw(im)
    pix=np.array(im);depth=np.full((H,W),-np.inf,dtype=np.float32)
    for _,q,c in faces:
        q[:,:2]=(q[:,:2]-center)*scale;q[:,0]+=W/2;q[:,1]=H/2-q[:,1]
        x0=max(0,int(np.floor(q[:,0].min())));x1=min(W-1,int(np.ceil(q[:,0].max())))
        y0=max(0,int(np.floor(q[:,1].min())));y1=min(H-1,int(np.ceil(q[:,1].max())))
        if x1<x0 or y1<y0:continue
        a,b,c0=q;den=(b[1]-c0[1])*(a[0]-c0[0])+(c0[0]-b[0])*(a[1]-c0[1])
        if abs(den)<1e-8:continue
        yy,xx=np.ogrid[y0:y1+1,x0:x1+1];xx=xx+.5;yy=yy+.5
        u=((b[1]-c0[1])*(xx-c0[0])+(c0[0]-b[0])*(yy-c0[1]))/den
        v=((c0[1]-a[1])*(xx-c0[0])+(a[0]-c0[0])*(yy-c0[1]))/den
        w=1-u-v;z=u*a[2]+v*b[2]+w*c0[2];dep=depth[y0:y1+1,x0:x1+1];mask=(u>=-1e-6)&(v>=-1e-6)&(w>=-1e-6)&(z>dep)
        dep[mask]=z[mask];pix[y0:y1+1,x0:x1+1][mask]=c
    return Image.fromarray(pix)
for k in ['rw_recovery_truck_01','rw_stranded_car_01']:
    render(scenes[k],(1000,630),direction=(6,3.2,8),pad=.10).save(ROOT/'preview'/f'{k}.png')
render(assembly,(1400,950),direction=(8,8,12),pad=.075).save(ROOT/'preview'/'rw_cliff_scene_reference.png')
# contact sheet
W=1500;H=1210;im=Image.new('RGB',(W,H),'#edf2f2');d=ImageDraw.Draw(im);d.text((48,32),'RESCUE WORKS',font=ImageFont.truetype(fontb,47),fill=nav);d.text((50,92),'ART KIT  /  0.1    •    ACTUAL GLB GEOMETRY PREVIEWS',font=ImageFont.truetype(fontp,22),fill='#526b75')
for i,(k,sc) in enumerate(scenes.items()):
    col=i%4;row=i//4;x=38+col*358;y=142+row*206;d.rounded_rectangle((x,y,x+343,y+193),14,fill='#d9e7e9');r=render(sc,(331,151),direction=(5,3.8,7),pad=.12);im.paste(r,(x+6,y+5));d.text((x+12,y+162),k.replace('rw_','').replace('_',' ').upper(),font=ImageFont.truetype(fontb,17),fill=nav)
im.save(ROOT/'preview'/'asset_contact_sheet.png')
print('preview complete')
