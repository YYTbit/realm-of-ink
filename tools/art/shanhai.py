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
output.write(b'SH02')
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
    folder.hide_render=name!='Peng'
    folder.hide_viewport=name!='Peng'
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
        total+=len(ids)//3
    print(name,len(groups),'moving parts',total,'triangles')
    groups={}

# Kun. Deep blue baleen, luminous pleats, bronze ornamental saddle and forked flukes.
pose('Body')
spine=[(-1.68,.06,.02),(-1.59,.07,.45),(-1.35,.08,.82),(-.91,.06,1),(-.28,.05,1.06),(.38,0,.96),(1.1,-.07,.8),(1.85,-.13,.55),(2.47,-.15,.39),(3.05,.11,.28),(3.65,.51,.15),(3.9,.62,.03)]
for mat,lo,hi,factor in [('lapis',-.1,pi+.1,1),('pearl',pi+.1,2*pi-.1,1),('sea',-.14,-.02,1.012),('sea',pi+.02,pi+.14,1.012)]:
    rings(mat,[[(w*cos(a)*factor,y+.83*w*sin(a)*factor,z) for a in [lo+(hi-lo)*i/24 for i in range(25)]] for z,y,w in spine])
for i in range(19):
    a=pi+.15+(pi-.3)*i/18
    flow('sea' if i%3 else 'sky',[(w*cos(a),y+.83*w*sin(a),z) for z,y,w in spine[1:-2]],.013,1,5,axis=(0,1,0))
for s in [-1,1]:
    flow('gold',[(s*w*1.014,y-.06*w,z) for z,y,w in spine],.032,1,8,(0,1,0))
    oval('ink',(s*.78,.15,-1.33),.165,.115,.152)
    oval('sky',(s*.806,.154,-1.39),.146,.044,.107)
    for j in range(3):
        y=.23+.115*j
        flow('gold' if j==1 else 'sky',[(s*.48,y,-1.52+j*.065),(s*.83,y+.025,-1.29+j*.09),(s*.986,y+.07,-.72+j*.14),(s*1.02,y+.13,-.32+j*.24)],[.007,.021,.02,.002])
    for j in range(8):
        z=-.3+j*.29
        a=1-j*.059
        flow('ochre' if j%2 else 'gold',[(0,.89*a,z),(s*.65*a,.72*a,z+.12),(s*1.04*a,.23*a,z+.27)],[.066,.1,.01],.46,8,(0,0,1))
        for k in range(4):
            oval('sky',(s*1.03*a,.13+k*.075*a,z+.13+k*.02),.022,.019,.038,6)
    for j in range(3):
        plume('jade',[(s*(.14+.12*j),.5,-1.39+j*.15),(s*(.28+.18*j),.82,-.83),(s*(.37+.26*j),1.02,-.46),(s*(.4+j*.35),1.2,.16)],[.01,.092,.055,.004])
    pose('Fin'+str(s),(s*.8,0,-.44))
    for j in range(5):
        plume('sea' if j%2 else 'lapis',[(s*.72,-.03,-.64+j*.14),(s*1.46,-.18+.09*j,-.34+j*.26),(s*(2.34-.13*j),-.42+.08*j,.18+j*.3),(s*(3.32-.27*j),-.21+.1*j,.97+j*.32)],[.09,.24,.145,.003],'sky' if j%2==0 else 'gold')
    pose('Tail',(0,.2,3.15))
    plume('sea',[(0,.44,3.54),(s*.55,.59,3.72),(s*1.11,.88,3.98),(s*1.77,1.14,4.22)],[.16,.42,.21,.003])
    pose('Body')
flow('lapis',[(0,.59,1),(0,1.08,1.45),(0,1.25,1.9)],[.34,.13,.008],.31,9,axis=(1,0,0))
publish('Kun')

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


# Qilin. A deer gait, recurved antlers, shield scales, flame-shaped mane and twin whiskers.
pose('Body')
oval('jade',(0,0,.05),.55,.58,1.12,20)
oval('copper',(0,.12,-.56),.59,.7,.62,16)
flow('vermilion',[(0,.11,-.65),(0,.59,-.78),(0,.91,-.99)],[.55,.42,.34],1,16,(0,1,0))
for s in [-1,1]:
    for j in range(9):
        for i in range(4):
            z=-.71+.19*j+.05*(i%2)
            a=.095+.29*i
            r=.58*sqrt(1-(z*.85)**2)+.1*max(0,-z)
            x=s*r*cos(a)
            y=r*sin(a)
            plume('jade' if (j+i)%3 else 'gold',[(x*.94,y,z-.14),(x*1.05,y,z),(x*1.07,y-.042,z+.165)],[.05,.136,.002])
    for i in range(7):
        h=.12*i
        plume('vermilion',[(s*.28,.78-h,-.89),(s*.53,.93-h,-.6),(s*.66,.78-h,-.38),(s*.73,1.15-h,-.04)],[.07,.15,.085,.002],'fire')
    for j in [0,1]:
        z=1.34*j-.68
        x=s*.37
        pose(('Hip' if j else 'Arm')+str(s),(x,0,z))
        oval('copper',(x,-.16,z),.239,.406,.278)
        flow('jade',[(x,-.29,z),(x,-.64,z+.21),(x,-.93,z+.07),(x,-1.21,z+.13)],[.194,.147,.097,.122],1,12)
        for h in [-.39,-.61,-1.13]:
            oval('gold',(x,h,z+.12),.18,.06,.19)
        oval('ink',(x,-1.29,z+.06),.171,.14,.211)
        for i in [-1,1]:
            oval('gold',(x+i*.08,-1.34,z-.074),.079,.105,.15)
    pose('Body')
pose('Tail',(0,.11,1))
for j in range(6):
    plume('vermilion',[(0,.12,1),(.06*j,.4,1.5),(.2+.09*j,.95,1.8),(.52+.073*j,.89,2.29),(.84+.09*j,1+.09*j,2.45)],[.052,.071,.123,.066,.003],'fire')
pose('Head',(0,.66,-.95))
oval('jade',(0,.86,-1.12),.456,.45,.49,20)
oval('copper',(0,.69,-1.57),.298,.218,.36)
oval('ink',(0,.63,-1.86),.27,.11,.14)
oval('gold',(0,.46,-1.6),.218,.092,.32)
for s in [-1,1]:
    oval('ink',(s*.27,.887,-1.48),.164,.11,.081)
    oval('sun',(s*.27,.896,-1.531),.106,.046,.05)
    oval('ink',(s*.13,.69,-1.956),.055,.036,.029)
    plume('gold',[(s*.09,.91,-1.58),(s*.29,1.025,-1.57),(s*.51,1.17,-1.4),(s*.69,1.32,-1.27)],[.03,.093,.071,.002],'fire')
    plume('vermilion',[(s*.26,1.04,-1.16),(s*.55,1.19,-.95),(s*.78,1.49,-.8)],[.071,.172,.01])
    flow('gold',[(s*.22,1.13,-1.18),(s*.32,1.52,-.94),(s*.54,1.79,-.88),(s*.76,1.89,-.81),(s*.87,2.24,-.74)],[.117,.081,.068,.047,.006],1,10)
    for j in range(3):
        x=s*(.32+.195*j)
        y=1.5+.18*j
        flow('gold',[(x,y,-.91),(x-.07*s,y+.24,-.83),(x-.048*s,y+.395,-.85)],[.058,.036,.002])
    for j in range(5):
        a=.107*j
        plume('copper' if j%2 else 'vermilion',[(s*.31,.91-a,-1.34),(s*.55,.81-a,-1.37),(s*.74,.94-a,-1.07),(s*.88,1.17-a,-1.01)],[.04,.128,.078,.003],'gold')
    flow('ivory',[(s*.18,.55,-1.82),(s*.47,.55,-1.97),(s*.68,.43,-1.92),(s*.83,.29,-1.68),(s*1.08,.36,-1.4),(s*1.28,.62,-1.14)],[.022,.026,.024,.022,.014,.002])
    flow('fire',[(s*.07,1.05,-1.52),(s*.13,1.29,-1.29),(s*.04,1.56,-1.2)],[.015,.029,.005])
publish('Qilin')

# Pangu. Mountain silhouettes, hammered brass inlays and a jade ceremonial mask.
pose('Body')
flow('obsidian',[(0,.65,0),(0,.98,0),(0,1.36,0),(0,1.78,0),(0,2.04,0),(0,2.22,0)],[.44,.41,.39,.71,.84,.34],.57,20)
oval('copper',(0,2.26,0),.28,.34,.27)
for s in [-1,1]:
    oval('jade',(s*.34,1.93,-.252),.397,.265,.26,16)
    for j in range(4):
        h=1.05+.17*j
        plume('copper',[(0,h,-.33),(s*.19,h+.027,-.34),(s*(.444+.054*j),h+.153,-.123)],[.066,.116,.02])
    for j in range(6):
        a=j*pi*.084
        x=s*.39*sin(a)
        z=-.32*cos(a)
        plume('jade' if j%2 else 'copper',[(x,1.24,z),(x*1.47,.85,z*1.54),(x*1.9,.34+.048*j,z*2)],[.08,.205,.015])
    pose('Hip'+str(s),(s*.275,.97,0))
    flow('obsidian',[(s*.28,1.01,0),(s*.39,.58,-.1),(s*.43,.15,.01)],[.226,.168,.159],1,12)
    oval('gold',(s*.398,.56,-.18),.176,.178,.113)
    oval('copper',(s*.44,.097,-.077),.19,.132,.31)
    pose('Arm'+str(s),(s*.79,2.03,0))
    oval('obsidian',(s*.815,1.99,0),.359,.37,.423,16)
    flow('jade',[(s*.77,2,0),(s*1.03,1.51,0),(s*1.045,1.302,-.202),(s*.982,1.02,-.49)],[.281,.18,.26,.164],1,12)
    for i in range(3):
        oval('gold' if i!=1 else 'sky',(s*1.012,1.06+i*.11,-.43+i*.114),.224+i*.024,.064,.219+i*.022)
    oval('copper',(s*.962,.9,-.516),.197,.225,.172)
    for i in range(4):
        oval('ochre',(s*(.826+i*.089),.824,-.625),.052,.129,.075)
    for i in range(4):
        h=i*.106
        plume('jade' if i%2 else 'copper',[(s*.45,1.884+h,-.16),(s*.76,1.943+h,-.34),(s*1.09,1.89+h,-.271),(s*(1.3+.066*i),2.09+h,-.04)],[.028,.093,.12,.002])
    pose('Body')
for r in [.21,.29]:
    arc('gold',0,1.858,-.53,r,.024)
oval('sky',(0,1.857,-.53),.147,.147,.09)
pose('Head',(0,2.37,0))
oval('obsidian',(0,2.58,0),.35,.44,.34,20)
oval('jade',(0,2.61,-.195),.308,.349,.222,16)
for s in [-1,1]:
    for i in range(5):
        x=s*(.026+.052*i)
        plume('ink',[(x,2.422,-.371+i*.013),(x*1.093,2.24,-.42+.013*i),(x*1.18,1.985+.08*i,-.563)],[.048,.065,.006],'ochre')
    oval('sky',(s*.141,2.635,-.397),.083,.025,.031)
    plume('gold',[(0,2.652,-.426),(s*.166,2.728,-.423),(s*.326,2.755,-.312),(s*.423,2.86,-.142)],[.023,.05,.052,.005])
    plume('gold',[(s*.052,2.469,-.44),(s*.175,2.454,-.41),(s*.326,2.324,-.325)],[.02,.043,.002])
    for i in range(4):
        y=2.49+.048*i
        plume('copper',[(s*.197,y,-.362),(s*.325,y+.064,-.28),(s*.387,y+.177,-.046)],[.015,.044,.003])
    for i in range(3):
        x=s*(.09+i*.095)
        plume('gold',[(x,2.88,-.21),(x*1.66,3.043,-.112),(x*2.21,3.36-i*.073,.051)],[.068,.063,.004],'sun')
flow('gold',[(0,2.95,-.21),(0,2.69,-.39),(0,2.51,-.477)],[.063,.031,.069])
pose('Halo',(0,2.58,.49))
for i in range(3):
    arc('gold' if i!=1 else 'sky',0,2.58,.49,.726+i*.065,.011)
for j in range(40):
    a=j*pi/20
    flow('gold',[(r*cos(a),2.58+r*sin(a),.49) for r in (.81,1.02 if j%5==0 else .89)],[.027,.004],n=5)
publish('Pangu')

output.close()
bpy.ops.wm.save_as_mainfile(filepath=str(studio/'Shanhai.blend'))
