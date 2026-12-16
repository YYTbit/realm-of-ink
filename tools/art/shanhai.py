"""Blender 4.5 LTS: blender -b --factory-startup --python tools/art/shanhai.py"""
from pathlib import Path
from math import pi, cos, sin, sqrt
from struct import pack
from collections import defaultdict
import bpy
import bmesh
from mathutils import Vector as V

root = Path(__file__).resolve().parents[2]
studio = root / 'artifacts/foundry'
studio.mkdir(exist_ok=True, parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
palette = dict(ink='0a142b', lapis='164078', sea='097da0', pearl='b5d8d9', ivory='ffe8ba',
               gold='e8a646', ochre='9a5022', copper='743932', vermilion='cc3624', jade='126157',
               obsidian='20333b', sky='1df6ff', fire='ff5c17', sun='fff180', mist='62969f')
mats = {}
for key, value in palette.items():
    m = bpy.data.materials.new(key)
    m.diffuse_color = tuple((i/255)**2.2 for i in bytes.fromhex(value))+(1,)
    m.metallic = .68
    m.roughness = .28
    mats[key] = m
output = open(root/'code/Assets/RealmOfInk/Combat/Resources/Shanhai.bytes','wb')
output.write(b'SH03')
scene.frame_start,scene.frame_end=1,49
scene.render.fps=48
for label,f in [('Brace',10),('Launch',19),('Contact',33),('Recover',49)]:
    scene.timeline_markers.new(label,frame=f)

def animate(obj,species,label):
    s=-1 if label.endswith('-1') else 1
    keys=None
    if species=='Kapok':
        if label.startswith('Paw'):keys=[0,-32,52,79+6*s,24,-18,0]
        if label.startswith('Hind'):keys=[0,40,22,-34,-18,29,0]
        if label=='Jaw':keys=[0,-6,-25,-31,-21,-8,0]
        if label=='Head':keys=[0,14,-11,-17,10,6,0]
        if label=='Tail':keys=[0,-30,15,38,27,-9,0]
    if species=='Peng':
        if label.startswith('Wing'):keys=[0,41,49,32,-19,-31,0]
        if label.startswith('Pinion'):keys=[0,18,54,43,-9,-36,0]
        if label.startswith('Talon'):keys=[0,-16,-28,4,42,13,0]
    if species=='Dragon':
        if label=='Mandible':keys=[0,-11,-24,-31,-6,-3,0]
        if label.startswith('Whisker'):keys=[0,11,26,45,32,-8,0]
        if label.startswith('Fin'):keys=[0,23,52,37,18,-9,0]
    if keys is None:return []
    for f,k in zip((1,10,19,26,33,40,49),keys):
        xyz=(k,0,0)
        if label.startswith(('Wing','Pinion')):xyz=(0,s*k*.38,s*k)
        if label.startswith(('Whisker','Fin')):xyz=(0,s*k,s*k*.48)
        obj.rotation_euler=tuple(-a*pi/180 for a in (xyz[0],xyz[2],xyz[1]))
        obj.keyframe_insert(data_path='rotation_euler',frame=f)
    action=obj.animation_data.action
    action.name=f'{species} strike {label}'
    samples=[]
    for f in range(1,50):
        from mathutils import Euler
        q=Euler([ch.evaluate(f) for ch in action.fcurves]).to_quaternion()
        samples.append(pack('<4f',-q.x,-q.z,-q.y,q.w))
    return samples
groups = {}
def pose(name, pivot=(0,0,0)):
    global batch
    batch = groups.setdefault(name, (V(pivot), defaultdict(lambda: [[],[]])))[1]

def rings(mat, sections):
    v, f = batch[mat]
    n, k = len(sections[0]), len(v)
    for section in sections:
        v.extend(section)
    for j in range(len(sections)-1):
        a=k+j*n
        for i in range(n):
            b=a+(i+1)%n
            f.append((a+i,b,b+n,a+i+n))
    f.extend([tuple(range(k,k+n)),tuple(range(len(v)-1,len(v)-n-1,-1))])

def oval(mat,c,w,h,d,n=12):
    x,y,z=c
    ss=[]
    for j in range(n+1):
        b=(j/n-.5)*3.13
        ss.append([(x+w*cos(a)*cos(b),y+h*sin(b),z+d*sin(a)*cos(b)) for a in [2*pi*i/n for i in range(n)]])
    rings(mat,ss)

def flow(mat,points,width,depth=1,n=8,axis=(0,0,1)):
    # Variable oval profiles swept along a space curve, first width perpendicular to axis.
    p=list(map(V,points))
    if isinstance(width,(float,int)): width=[width]*len(p)
    ss=[]
    for j,x in enumerate(p):
        t=(p[min(j+1,len(p)-1)]-p[max(j-1,0)]).normalized()
        u=V(axis).cross(t)
        if u.length<.001: u=t.orthogonal()
        u.normalize()
        b=t.cross(u)
        ss.append([x+width[j]*(cos(i*2*pi/n)*u+depth*sin(i*2*pi/n)*b) for i in range(n)])
    rings(mat,ss)

def arc(mat,x,y,z,r,w,start=0,end=2*pi,stretch=1):
    flow(mat,[(x+r*cos(start+(end-start)*i/40),y+stretch*r*sin(start+(end-start)*i/40),z) for i in range(41)],w,n=6)

def plume(mat,points,width,trim='gold'):
    flow(mat,points,width,.34,8)
    flow(trim,[(x,y,z-.31*w) for (x,y,z),w in zip(points,width)],[min(.018,w*.18) for w in width],1,6)

def publish(name):
    global groups
    folder=bpy.data.collections.new(name)
    scene.collection.children.link(folder)
    folder.hide_render=name!='Dragon'
    folder.hide_viewport=name!='Dragon'
    output.write(pack('<B',len(groups)))
    total=0
    for label,(pivot,parts) in groups.items():
        data=bytearray()
        ids=[]
        count=0
        joint=bpy.data.objects.new(name+' '+label,None)
        folder.objects.link(joint)
        joint.location=pivot.x,pivot.z,pivot.y
        joint.empty_display_size=.15
        for key,(v,f) in parts.items():
            mesh=bpy.data.meshes.new(name+' '+label+' '+key)
            mesh.from_pydata([(x-pivot.x,z-pivot.z,y-pivot.y) for x,y,z in v],[],f)
            assert not mesh.validate(),label
            bm=bmesh.new()
            bm.from_mesh(mesh)
            bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
            bm.to_mesh(mesh)
            bm.free()
            mesh.update()
            mesh.calc_loop_triangles()
            obj=bpy.data.objects.new(mesh.name,mesh)
            folder.objects.link(obj)
            obj.parent=joint
            mesh.materials.append(mats[key])
            mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
            rgb=bytes.fromhex(palette[key])+bytes([255 if key in ('sky','sun','fire') else 0])
            for vert in mesh.vertices:
                x,z,y=vert.co
                a,c,b=vert.normal
                data.extend(pack('<6f',x,y,z,a,b,c)+rgb)
            for tri in mesh.loop_triangles:
                ids.extend(count+i for i in reversed(tri.vertices))
            count+=len(mesh.vertices)
        assert 1<count<65536 and max(ids)<count
        output.write(pack('<B',len(label))+label.encode()+pack('<3fii',*pivot,count,len(ids))+data+pack('<%dH'%len(ids),*ids))
        samples=animate(joint,name,label)
        output.write(pack('<B',len(samples))+b''.join(samples))
        total+=len(ids)//3
    print(name,len(groups),'moving parts',total,'triangles')
    groups={}

# Kapok guardian. A Lingnan lion with a five-petal corolla, articulated jaw and paws.
pose('Chest')
oval('copper',(0,-.12,.51),.89,.86,1.42,24)
oval('vermilion',(0,-.22,1.22),.83,.81,.84,18)
for j in range(7):
    a=.97-.055*j
    for h,m in [(0,'ochre'),(.04,'gold')]:
        flow(m,[(a*cos(t),-.08+a*sin(t),.02+j*.238+h+.21*sin(t)) for t in [pi*k/20 for k in range(21)]],.088 if not h else .024)
def flower(x,y,z,r):
    for k in range(5):
        a=k*2*pi/5+.314
        def ray(q,h):
            return (x+cos(a)*r*q,y+sin(a)*r*q,z-h*r)
        plume('vermilion',[ray(.08,.05),ray(.52,.18),ray(.83,.26),ray(1,.16)],[.04*r,.35*r,.38*r,.03*r],'fire')
    oval('gold',(x,y,z-r*.18),r*.27,r*.27,r*.26)
    for k in range(14):
        a=k*2*pi/14
        tip=(x+cos(a)*r*.21,y+sin(a)*r*.21,z-r*.46)
        flow('ochre',[(x,y,z),tip],r*.018,n=5)
        oval('sun',tip,.026*r,.026*r,.027*r,5)
for s in [-1,1]:
    for j in range(7):
        z=.18+j*.23
        for k in range(3):
            x=s*(.63+.082*k)
            y=.5-.29*k-.023*j
            plume('vermilion' if k!=1 else 'ochre',[(x,y,z),(x+s*.15,y-.09,z+.16),(x+s*.19,y-.21,z+.37),(x+s*.1,y-.28,z+.6)],[.075,.21,.156,.002])
    for j in range(2):
        x=s*(.74 if j else .63)
        z=1.29 if j else -.36
        y=-.22
        pose(('Hind' if j else 'Paw')+str(s),(x,y,z))
        oval('copper',(x,-.61,z),.431,.59,.475,16)
        flow('vermilion',[(x,-.62,z),(x+s*.19,-1,z+.13),(x+s*.16,-1.41,z-.31)],[.33,.36,.264],n=15)
        for k in range(5):
            t=k/4
            flow('gold' if k!=2 else 'jade',[(x+s*.18+.32*cos(a),-1.06-t*.27,z+.08-t*.25+.36*sin(a)) for a in [q*pi/11 for q in range(23)]],.036 if k!=2 else .106)
        oval('ochre',(x+s*.16,-1.48,z-.41),.431,.25,.49,14)
        for k in [-1,0,1]:
            u=x+s*.16+.228*k
            oval('vermilion',(u,-1.49,z-.67),.16,.197,.31)
            flow('ivory',[(u,-1.48,z-.77),(u,-1.54,z-.94),(u,-1.68,z-1.08)],[.137,.085,.006])
pose('Head',(0,.25,-.61))
oval('vermilion',(0,.27,-.95),1.03,1.01,.88,26)
for j in range(2):
    for k in range(26):
        a=2*pi*(k+j*.5)/26
        def P(r,z,t=0):return (r*cos(a+t),.29+r*.94*sin(a+t),z)
        length=1.44+.38*j+.19*sin(a*5)
        plume(['vermilion','copper','ochre'][(k+2*j)%3],
            [P(.76,-1.12),P(1.21,-1.27+.36*j,.04),P(length-.094,-1.03+.64*j,.21),P(length,-.61+.8*j,.32)],
            [.11,.268,.199,.006],'gold' if k%3 else 'fire')
for s in [-1,1]:
    plume('ivory',[(s*.64,.79,-.91),(s*.93,1.36,-.71),(s*1.11,1.61,-.43),(s*1.19,1.94,-.56)],[.26,.22,.134,.002])
    plume('copper',[(s*.77,.73,-1),(s*1.19,1.06,-.96),(s*1.55,1.4,-.85),(s*1.56,1.64,-.73)],[.24,.37,.22,.002])
    x=s*.493
    oval('ink',(x,.43,-1.63),.404,.397,.235,22)
    for r,z,m,w in [(.389,-1.7,'gold',.055),(.322,-1.79,'ivory',.073),(.246,-1.855,'ochre',.049),(.194,-1.87,'fire',.042)]:
        arc(m,x,.43,z,r,w)
    oval('ink',(x,.43,-1.855),.146,.165,.08,14)
    oval('sun',(x-.071,.51,-1.934),.042,.051,.021)
    for j in range(3):
        y=.62+.092*j
        plume(['gold','ivory','vermilion'][j],[(s*.056,y-.22,-1.84),(s*.38,y+.087,-1.924),(s*.8,y+.23,-1.81),(s*1.14,y+.27,-1.61),(s*1.34,y+.53,-1.31)],[.014,.122,.133,.084,.009])
    oval('ivory',(s*.32,-.11,-1.76),.443,.27,.32,16)
    for j in range(5):
        a=.26*j
        flow('ivory' if j%2 else 'gold',[(s*.28,-.01-a*.14,-2.04),(s*.83,.06-a*.24,-2.14),(s*1.38,.28-a*.58,-2.05),(s*1.82,.47-a*.78,-1.86),(s*2.13,.41-a*.51,-1.72)],[.021,.033,.022,.016,.002],n=6)
        oval('copper',(s*(.24+.07*j),-.17+.05*(j%2),-2.05),.019,.018,.03,6)
    for j in range(3):
        u=s*(.267+.149*j)
        flow('ivory',[(u,-.24,-1.85),(u,-.37,-1.95),(u,-.51-.091*j,-1.97)],[.09,.064,.005])
    flower(s*1.18,.09,-1.25,.38)
flower(0,1.22,-1.46,.573)
oval('ink',(0,.041,-2),.294,.186,.185,18)
for s in (-1,1):oval('ochre',(s*.14,.021,-2.148),.056,.043,.03)
pose('Jaw',(0,-.22,-1.22))
oval('ink',(0,-.392,-1.64),.593,.233,.396,18)
oval('vermilion',(0,-.56,-1.65),.68,.198,.438,16)
for j in range(-6,7):
    x=j*.093
    plume('ivory',[(x,-.59,-1.87),(x*1.06,-.79,-1.96),(x*.89,-1.13+abs(x)*.4,-1.92),(x*.73,-1.44+abs(x)*.83,-1.65)],[.051,.085,.076,.001],'ochre')
pose('Tail',(0,.16,1.69))
flow('copper',[(0,.14,1.63),(.83,.49,2.41),(1.22,1.17,2.82),(1.34,1.84,2.46),(1.04,2.17,2.2)],[.25,.22,.16,.13,.14],n=18)
for k in range(13):
    a=2*pi*k/13
    plume('vermilion',[(1.09,2.14,2.28),(1+.25*cos(a),2.49,2.29+.25*sin(a)),(.7+.46*cos(a),2.75,2.23+.4*sin(a)),(.34+.27*cos(a),2.99,1.86)],[.12,.183,.141,.003])
publish('Kapok')

# Peng. Overlapping articulated pinions, gold wire and a hooked, two-piece bill.
pose('Body')
oval('ink',(0,0,.14),.56,.84,.69,24)
oval('ivory',(0,.55,-.48),.375,.433,.54,20)
flow('gold',[(0,.52,-.86),(0,.48,-1.23),(0,.41,-1.42),(0,.18,-1.45)],[.22,.16,.097,.011],.72,12,(0,1,0))
flow('ochre',[(0,.32,-.79),(0,.31,-1.17),(0,.36,-1.34)],[.16,.11,.02],.54,10,(0,1,0))
for s in [-1,1]:
    oval('ink',(s*.217,.616,-.895),.119,.086,.088)
    oval('sky',(s*.224,.62,-.946),.078,.039,.057)
    for j in range(4):
        plume('gold' if j==0 else 'lapis',[(s*.03,.59+.084*j,-1),(s*.285,.724+.078*j,-.932),(s*.49,.87+.075*j,-.63),(s*(.7-j*.13),1.03+j*.124,.12)],[.042,.07,.115,.003],'sky' if j==0 else 'gold')
    for j in range(8):
        t=j*.109
        plume('jade' if j%2 else 'lapis',[(s*(.45-.3*t),.34-t,-.35),(s*(.38-.18*t),.18-t,-.56),(0,-.16-t,-.55+.25*t)],[.09,.122,.006])
    for j in range(5):
        plume('lapis',[(0,-.25,.49),(s*(.1+.19*j),-.96,1.21),(s*(.18+.38*j),-1.75+.13*j,2.24),(s*(.28+.49*j),-2.46+.19*j,3.17)],[.05,.2,.16,.004],'sky' if j%2==0 else 'gold')
    pose('Talon'+str(s),(s*.31,-.37,.22))
    flow('ochre',[(s*.31,-.37,.22),(s*.37,-.75,.25),(s*.39,-.94,-.04)],[.14,.102,.126],n=12)
    for k in (-1,0,1):
        x=s*(.39+.121*k)
        flow('gold',[(s*.39,-.91,-.04),(x,-.98,-.19),(x+s*.06*k,-1.02,-.43),(x,-1.19,-.49)],[.071,.08,.046,.004],n=9)
    pose('Pinion'+str(s),(s*.38,.24,.1))
    for j in range(8):
        y=2.47-.18*j
        pts=[]
        for k in range(17):
            t=k/16
            pts.append((s*(.38+t*(5.13-.16*j)),.24+y*t+.38*sin(pi*t),.1+.63*t+.41*sin(pi*t)*j/7))
        plume('sea' if j%2 else 'ink',pts,[.004+.109*sin(pi*k/16) for k in range(17)],'sky')
        for k in range(7,15):
            x,h,z=pts[k]
            flow('gold',[(x,h,z),(x-.056*s,h-.08,z+.012),(x-.26*s,h-.15,z+.072)],[.018,.011,.001],n=5)
    pose('Wing'+str(s),(s*.38,.24,.1))
    for layer,num in enumerate([16,12,8]):
        for j in range(num):
            f=j/(num-1)
            length=(4.94-3.34*f)*(1-.22*layer)
            y=2.24-3.92*f+.33*f*f
            pts=[]
            for k in range(8):
                t=k/7
                pts.append((s*(.31+t*length),.23+y*t*(1-.27*layer)+.34*sin(2*pi*t)*(1-f),.17-.2*layer+t*(1.98*f+.4)))
            plume(['lapis','sea','jade'][layer] if j%5 else 'gold',pts,[.07,.15,.2,.26,.22,.159,.074,.003],'sky' if j%3==0 else 'gold')
    plume('gold',[(s*.28,.26,-.18),(s*1.08,.93,-.1),(s*1.95,1.23,-.14),(s*2.9,1.22,.09),(s*4.12,1.93,.26)],[.132,.23,.18,.12,.004],'sky')
    for j in range(3):
        x=s*(.93+j*.73)
        y=.82+.175*j
        oval('ink',(x,y,-.27),.22,.22,.09)
        arc('gold',x,y,-.363,.183,.033)
        arc('sky',x,y,-.373,.11,.018)
    pose('Body')
arc('gold',0,-.09,-.625,.2,.043)
oval('sky',(0,-.09,-.63),.143,.143,.079)
publish('Peng')


# Eastern dragon. Head anchor at the mouth, a chain of overlapping articulated scales.
pose('Head')
oval('jade',(0,.23,.01),.782,.701,.911,26)
oval('jade',(0,.05,-.76),.512,.356,.71,20)
oval('ink',(0,-.209,-.856),.465,.14,.582,18)
pose('Mandible',(0,-.21,-.39))
oval('copper',(0,-.36,-.849),.43,.12,.57,20)
oval('vermilion',(0,-.26,-.91),.31,.055,.43,16)
for s in (-1,1):
    for j in range(6):
        x=s*(.23+.14*sin(.47*j))
        z=-1.26+.124*j
        flow('ivory',[(x,-.339,z),(x,-.23,z),(x*.96,-.14,z-.045)],[.063,.035,.002],n=9)
    pose('Fin'+str(s),(s*.53,.14,.21))
    for j in range(9):
        t=j/8
        plume('jade' if j%2 else 'lapis',[(s*.53,.14,.21),(s*.96,.56-t,.94),(s*1.22,.82-1.37*t,1.52),(s*(1.59-.31*t),1.08-t*1.81,2.28)],[.049,.156,.13,.001],'gold')
    pose('Mandible')
pose('Head')
oval('ochre',(0,.078,-1.335),.485,.189,.258,20)
for s in (-1,1):
    oval('ink',(s*.273,.15,-1.497),.099,.071,.061)
    oval('ink',(s*.436,.354,-.629),.242,.147,.149,16)
    oval('sun',(s*.448,.356,-.699),.166,.091,.117,16)
    oval('ink',(s*.448,.356,-.81),.022,.079,.014)
    plume('gold',[(s*.164,.325,-.86),(s*.49,.529,-.794),(s*.808,.692,-.368),(s*1.136,.902,.315)],[.04,.125,.108,.004],'sun')
    for j in range(5):
        x=s*(.225+j*.041)
        z=-1.32+j*.13
        flow('ivory',[(x,-.031,z),(x,-.143,z-.014),(x*.963,-.245-.101*(j%2),z+.025)],[.078,.054,.001],n=7)
    horn=[(s*.403,.625,.155),(s*.584,.98,.321),(s*.644,1.213,.648),(s*.926,1.32,1.048),(s*1.01,1.68,1.527)]
    flow('gold',horn,[.154,.134,.107,.078,.001],n=12)
    for j in range(3):
        x,y,z=horn[j+1]
        flow('ivory',[(x,y,z),(x+s*.17,y+.18,z-.045),(x+s*.22,y+.49,z+.17)],[.084,.064,.001])
    for j in range(12):
        y=.62-j*.103
        w=.69+.32*sin(pi*j/12)
        plume('vermilion' if j%3 else 'gold',[(s*.53,y,-.29),(s*.86,y-.08,.053),(s*w,y+.09,.465),(s*(w+.4),y+j*(-.036)+.076,1.19),(s*(w+.45),y+.14,1.73)],[.067,.17,.232,.106,.004],'ochre')
    for j in range(4):
        x=s*j*.085
        plume('ivory',[(x,-.362,-1.104),(x*1.29,-.55,-.916),(x*1.92,-.836,-.704),(x*2,-1.34+.093*j,-.15)],[.039,.086,.044,.001])
    pose('Whisker'+str(s),(s*.35,.065,-1.34))
    flow('gold',[(s*(.35+.154*j),.063+.343*sin(j*.43)-.017*j,-1.34+.006*j*j) for j in range(19)],[.035*(1-j/19) for j in range(19)])
    pose('Head')
for i in range(22):
    z=.68+i*.57
    r=.69*(1-.033*i)
    pose('Scale'+str(i),(0,0,z))
    oval('jade',(0,0,z),r,r,.54,14)
    for j in range(11):
        a=j*2*pi/11
        x,y=cos(a),sin(a)
        tip=[(r*x*k,r*y*k,z+d) for k,d in [(1.04,-.224),(1.11,.021),(.99,.31),(.87,.573)]]
        flow('lapis' if j%2 else 'sea',tip,[r*.095,r*.3,r*.243,.003],.32,6,(x,y,0))
        flow('gold',[(u+v*.035,t+y*.035,k) for (u,t,k),v in zip(tip,[x]*4)],.012,n=4)
    plume('vermilion',[(0,r*.94,z-.15),(0,r*1.38,z+.04),(0,r*1.64,z+.52),(0,r*1.53,z+.91)],[.048,.145,.061,.001])
    if i in (4,12):
        for s in (-1,1):
            flow('jade',[(s*.41,0,z),(s*.97,-.258,z+.26),(s*1.4,-.875,z-.133),(s*1.38,-1,z-.67)],[.235,.21,.13,.095])
            for j in range(3):
                x=s*(1.37+.203*(j-1))
                flow('gold',[(s*1.38,-1,z-.67),(x,-1.05,z-.95),(x,-1.31,z-1.095)],[.091,.052,.002])
publish('Dragon')
output.close()
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(studio/'Shanhai.blend'),compress=True)
