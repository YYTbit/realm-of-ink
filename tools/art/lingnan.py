"""Run in Blender 4.5 LTS. Build the editable set and the two view rigs.
Axes in the design tables are right, up, forward in metres. North is forward.
"""
import bpy, bmesh, random, math, struct, zlib
from math import sin, cos, tau, pi, sqrt
from mathutils import Vector as V
from pathlib import Path
from collections import defaultdict

root=Path(__file__).resolve().parents[2]
out=root/'artifacts/foundry'
out.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=random.Random(2124)
rand=rng.uniform
pick=rng.choice
scene=bpy.context.scene
palette={}
def colors(kind,**items):
    for key,h in items.items():
        color=bytes.fromhex(h)
        m=bpy.data.materials.new(key)
        m.diffuse_color=tuple((x/255)**2.2 for x in color)+(1,)
        m.metallic=.82 if kind==2 else .06
        m.roughness=.24 if kind in (2,4) else .61
        palette[key]=(m,color+bytes([kind]))
colors(0,cream='ebdcb9',ink='091129',blue='192e49',black='161326',wine='611d27',red='bd3423',
       jade='106363',silk='112139',night='24314b',porcelain='e0eddd',lips='993d42',skin='dc9468',
       cheek='f2b489',shade='a45439',hair='101321',strand='283148',iris='27887c',verm='ed5525')
colors(1,brick='bd5230',burnt='8a3826',rust='984437')
colors(2,gold='dfa047',brass='a26329',sun='ffd678',steel='7592a7',patina='2f7770')
colors(3,pink='ff2369',cyan='23dfef',lamp='ffb456',pearl='fff0b7',fire='ff5125',aqua='38f5c6')
colors(4,glass='194456',glass2='417180',smoke='253345',mirror='435368')
colors(5,stone='a29d90',paving='968877',marble='e9d9b9',slate='454856',tile='1f5144',roof='193731')
colors(6,wood='69351f',bark='61402e',cedar='882d1d')
colors(7,leaf='317555',moss='84a647',pine='114735',lime='b6c956',bud='ff4923',rose='e83331')
colors(8,water='236768')
colors(9,cloth='123242',ocean='077077',scarf='bb291f',hem='efb94a')
colors(10,city='18203d',tower='283155')
groups=defaultdict(lambda:defaultdict(lambda:[[],[]]))
mode='east'
def part(name,space=None):
    global group,mode
    if space: mode=space
    group=groups[name]
def point(p):
    x,y,z=p
    if mode=='east': return (z,-37.375-x,y)
    return (x,z,y)
def geom(m,pts,polys,smooth=True):
    v,f=group[(m,smooth)]
    k=len(v)
    v.extend(point(p) for p in pts)
    f.extend(tuple(k+i for i in face) for face in polys)
def skin(m,rows,closed=True,caps=True,smooth=True):
    n=len(rows[0])
    faces=[]
    for j in range(len(rows)-1):
        for i in range(n if closed else n-1):
            a=j*n+i;b=j*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    if caps:
        faces.extend([tuple(reversed(range(n))),tuple(range(n*(len(rows)-1),n*len(rows)))])
    geom(m,[p for row in rows for p in row],faces,smooth)
def tube(m,path,r,n=8):
    path=list(map(V,path))
    rows=[]
    for j,p in enumerate(path):
        t=(path[min(j+1,len(path)-1)]-path[max(0,j-1)]).normalized()
        u=t.orthogonal().normalized() if j==0 else (u-t*u.dot(t)).normalized()
        v=t.cross(u)
        w=r[j] if isinstance(r,list) else r
        rows.append([p+w*(cos(i*tau/n)*u+sin(i*tau/n)*v) for i in range(n)])
    skin(m,rows)
def lathe(m,profile,n=20):
    skin(m,[[(x+rx*cos(tau*i/n),y,z+rz*sin(tau*i/n)) for i in range(n)] for x,y,z,rx,rz in profile])
def oval(m,x,y,z,a,b,c,n=12):
    k=max(4,n//2)
    lathe(m,[(x,y+b*sin(t),z,a*cos(t),c*cos(t)) for t in [1.56*(2*i/k-1) for i in range(k+1)]],n)
def band(m,x,y,z,r,w,vertical=True,n=36):
    tube(m,[(x+r*cos(t),y+(r*sin(t) if vertical else 0),z+(0 if vertical else r*sin(t))) for t in [tau*j/n for j in range(n+1)]],w,6)
def slab(m,x,y,z,w,h,d,b=.0):
    a=w*.5;c=d*.5
    b=min(b,a*.45,c*.45,h*.24)
    def row(y,k):
        if not b: return [(x+u,y,z+v) for u,v in [(-a,-c),(a,-c),(a,c),(-a,c)]]
        return [(x+u,y,z+v) for u,v in [(-a+b,-c+k),(a-b,-c+k),(a-k,-c+b),(a-k,c-b),(a-b,c-k),(-a+b,c-k),(-a+k,c-b),(-a+k,-c+b)]]
    rows=[row(y-h/2,b*.72),row(y-h/2+b,0),row(y+h/2-b,0),row(y+h/2,b*.72)] if b else [row(y-h/2,0),row(y+h/2,0)]
    skin(m,rows,smooth=False)
def arch(m,x,y,z,r,w,n=18):
    tube(m,[(x+r*cos(i*pi/n),y+r*sin(i*pi/n),z) for i in range(n+1)],w,8)
def lamp(x,y,z,r):
    tube('brass',[(x,y+r*2,z),(x,y+r,z)],.017)
    oval('fire',x,y,z,r,r*1.23,r,12)
    for s in (-1,1):
        band('gold',x,y+s*r,z,r*.52,.026,False,14)
    for i in range(8):
        a=i*pi/4
        tube('brass',[(x+cos(t)*cos(a)*r,y+sin(t)*r*1.23,z+cos(t)*sin(a)*r) for t in [-1,-.5,0,.5,1]],.009,4)
    tube('lamp',[(x,y-1.15*r,z),(x,y-2*r,z)],[.017,.046],7)
def eaves(x,y,z,w,d,rise,lift):
    # Paired swept slopes with glazed half-round tiles, hip returns and raised corners.
    for side in (-1,1):
        def P(u,v,k=0):
            return (x+u*(w*.5-.22*v),y+rise*v**1.45+lift*abs(u)**5*(1-.42*v)+k,z+side*d*.5*(1-v))
        skin('tile',[[P(i/18,j/6) for i in range(-18,19)] for j in range(7)],False,False)
        for h,r,m in [(0,.085,'roof'),(-.12,.062,'brass'),(-.22,.091,'cedar')]:
            tube(m,[P(i/18,0,h) for i in range(-18,19)],r)
        count=int(w/.23)
        for i in range(count+1):
            u=2*i/count-1
            tube('roof' if i%3 else 'jade',[P(u,j/5,.04) for j in range(6)],.056,5)
            if side==-1 and i%3==0:
                a,b,c=P(u,0)
                oval('gold',a,b-.045,c-.065,.046,.05,.027,6)
        for s in (-1,1):
            tube('patina',[P(s,j/8,.096) for j in range(9)],.105)
    tube('tile',[(x+u*w*.5,y+rise+.13+lift*.55*abs(u)**5,z) for u in [i/22 for i in range(-22,23)]],.15)
    for s in (-1,1):
        a=x+s*w*.5
        b=y+rise+lift*.55
        tube('gold',[(a-s*.37,b,z),(a,b+.15,z),(a+s*.29,b+.44,z),(a+s*.28,b+.74,z)],[.125,.13,.073,.006])
def pillar(x,y,z,h,r):
    lathe('cedar',[(x,y+h*t,z,r*w,r*w) for t,w in [(0,1.28),(.12,1),(.77,.94),(.93,1),(1,1.38)]],16)
    for t in (.08,.91,.965): band('gold',x,y+h*t,z,r*1.1,.035,False,16)
    slab('slate',x,y+.2,z,r*3,.4,r*3,.064)
def window(x,y,z,w,h,arched):
    m=pick(['glass','glass2','smoke'])
    slab(m,x,y,z,w,h,.095)
    for i in (-.5,-.25,0,.25,.5):slab('wood',x+i*w,y,z-.066,.048,h,.095)
    for k in (-.5,-.19,.25,.5):slab('cedar',x,y+h*k,z-.076,w+.14,.05,.12)
    slab('cream',x,y-h*.5-.08,z-.05,w+.29,.136,.33,.025)
    if arched:
        top=y+h*.5
        r=w*.49
        geom('glass',[(x+r*cos(j*pi/20),top+r*sin(j*pi/20),z-.044) for j in range(21)],[tuple(range(21))],False)
        arch('marble',x,top,z-.091,r+.05,.096)
        arch('brass',x,top,z-.111,r*.54,.02)
        for j in range(1,8):
            a=j*pi/8
            tube('wood',[(x,top,z-.09),(x+r*cos(a),top+r*sin(a),z-.09)],.026,5)

colors(0,cement='ebe7da',frame='455459',tealglass='22404c',reveal='21232a',tintglass='36535c',
       celadon='627d68',sash='37281f',soot='211e1c',pewter='a89c87')
colors(1,fired='d66e4c',terracotta='c97e59')
def casement(x,y,z,w,h,div=2):
    slab('reveal',x,y,z,w+.14,h+.13,.075)
    slab('tintglass',x,y,z-.039,w,h,.031)
    for j in range(div+1):
        slab('frame',x+w*(j/div-.5),y,z-.09,.044,h,.07)
    for k in (-.5,.15,.5):
        slab('cement',x,y+k*h,z-.069,w+.07,.046,.086)
    slab('cement',x,y-h*.5-.066,z-.08,w+.23,.096,.23,.012)
part('College')
# Lake elevation. The taller brick wing wraps around the glazed corner.
for x,z,w,h,d in [(-14.62,17.96,16.4,13.35,9.2),(-2.63,16.51,7.64,11.62,10),
                  (7.17,13.92,12.18,13.16,11.4),(18.36,16.74,10.3,12.7,8.8)]:
    slab('fired',x,h*.5,z+d/2,w,h,d,.044)
    for y in (.37,6.67,h-.41,h):
        slab('cement',x,y,z+d/2,w+.12,.15 if y else .36,d+.17,.013)
    slab('ashlar',x,.29,z-.04,w,.54,.16)
    if x<0 and x>-5:continue
    n=round(w/2.87)
    for i in range(n):
        a=x+(i-(n-1)*.5)*(w-.55)/n
        for j in range(2):
            casement(a,8.18+j*2.83,z-.043,1.68,1.54)
        if x>0 and i<2 and x<10:continue
        for j in range(2):
            casement(a,1.99+j*3,z-.04,1.53,2.04)
            slab('cement',a-.91,2+j*3,z-.104,.14,2.83,.24)
    if x<0:
        for side in (-1,1):
            u=x+side*5.91
            slab('fired',u,h*.5+.18,z-.58,2.02,h+.36,1.3)
            casement(u-side*.7,h*.5,z-1.28,.56,h-.62,1)
            for y in range(3,13,3):slab('frame',u-side*.7,y,z-1.42,.58,.13,.12)
        slab('cement',x,11.37,z-1.03,14.2,.52,2.28)
        for j in range(7):slab('cement',x-4.55+j*1.52,8.98,z-1.78,.25,4.63,.29)
for i in range(4):
    casement(-5.61+i*1.85,3.61,16.44,1.67,5.67)
    casement(-5.61+i*1.85,9.14,16.44,1.12,2.28)
for j in range(5):
    slab('stone',-2.66,.051+j*.116,12.24+j*.52,7.73,.127,1.26,.014)
for x in (-5.88,.46):
    slab('cement',x,3.37,13.73,.71,6.13,.76,.032)
slab('cement',-2.71,6.42,15.05,7.78,.45,4.65,.038)
slab('fired',-2.71,7.19,14.83,8.06,1.36,4.26,.034)
for y in (6.53,7.87):slab('cement',-2.71,y,12.69,8.2,.106,.16)
slab('cement',4.19,2.99,13.45,5.86,.41,1.27)
slab('cement',4.19,6.49,13.45,5.86,.25,1.27)
for x in (1.47,4.19,6.91):
    slab('cement',x,1.58,13.33,.39,3.16,.4)
for y in (1.71,4.82):
    casement(4.19,y,12.91,5.46,2.24 if y<2 else 2.94,8)
for i in range(4):
    for j in range(4):
        z=15.48+i*2.47
        y=1.8+j*3.04
        slab('tealglass',13.29,y,z,.14,1.75,1.58)
        for k in (-1,0,1):slab('cement',13.36,y,z+k*.79,.086,1.78,.049)
        slab('cement',13.37,y-.9,z,.21,.105,1.8)
# White lantern with recessed round-headed lights and a vented drum.
x=-.63
slab('cement',x,13.09,19,6.22,6.04,6.5,.049)
slab('fired',-2.69,9.42,15.99,7.76,3.22,.94)
for j in range(4):casement(-5.48+j*1.86,9.37,15.48,1.13,2.15)
slab('cement',-2.69,11.13,15.94,7.96,.2,1.34)
for j in range(5):
    a=x-2.32+j*1.16
    casement(a,13.59,15.68,.72,2.48,1)
    arch('tealglass',a,14.78,15.61,.185,.184)
    arch('pewter',a,14.78,15.54,.397,.042)
for y,w,h in [(15.82,6.53,.23),(16.08,6.92,.29),(16.31,6.48,.19)]:
    slab('cement',x,y,19,w,h,w+.29,.039)
lathe('tealglass',[(x,y,19,.97,.97) for y in [16.37,18.66]],32)
for j in range(12):
    a=j*tau/12
    lathe('cement',[(x+1.31*cos(a),y,19+1.31*sin(a),r,r) for y,r in
        [(16.39,.196),(16.52,.14),(18.42,.14),(18.62,.203)]],10)
lathe('limestone',[(x,y,19,r,r) for y,r in [(18.49,1.5),(18.69,1.71),(18.83,1.71),
      (18.92,1.41),(19.03,1.31),(19.23,1.28),(19.37,1.52),(19.49,1.5),(19.63,.7)]],36)
part('Mark')
geom('pearl',[(x,y,12.649) for x,y in [(-6.36,6.63),(.94,6.63),(.94,7.77),(-6.36,7.77)]],[(0,1,2,3)],False)
part('Neon')
for s in (-1,1):
    color='pink' if s>0 else 'cyan'
    for i in range(3):
        slab(color,s*(10.42+i*.125),6.52,13.77,.043,12.45,.053)
        slab(color,s*(3.41+i*.17),.014,2,.035,.02,24)
    for i in range(3):
        r=4.14+i*.086
        for j in range(8):
            a=pi*j/4
            tube(color if j%2 else 'gold',[(r*cos(a+t),2+r*sin(a+t),11.7) for t in [k*.042 for k in range(17)]],.019,5)
        if s==1: break
for i in range(96):
    a=i*tau/96
    tube('pearl' if i%6==0 else 'cyan',[(r*cos(a),2+r*sin(a),11.66) for r in (4.04,3.93 if i%6 else 3.79)],.023,4)
part('City')
for i in range(60):
    a=tau*i/60
    r=rand(35,66)
    x=sin(a)*r; z=cos(a)*r
    h=rand(12,46)
    w=rand(3,8)
    slab(pick(['city','tower']),x,h/2,z,w,h,w,.5)
    col=pick(['cyan','pink','lamp'])
    for j in range(2):
        slab('night',x,h+j*.68,z,w-.9-j,.72,w-.9-j,.2)
    slab(col,x,h+.24,z,w+.04,.108,w+.04,.021)
    tube(col,[(x,h,z),(x,h+rand(1.5,7),z)],[.048,.009],5)
    for side in (-1,1):
        slab(col,x+side*(w*.5-.56),h*.77,z-w*.5-.08,.044,h*.43,.053)
part('Paving','north')
slab('paving',0,-.06,-43.9,56,.118,62.3)
part('Garden')
slab('stone',0,-.065,36,128,.12,84.75)
for s in (-1,1):
    slab('leaf',s*16.8,.022,6.8,5,.062,25)
    for z in [-12.88,-6.23]:
        for i in range(10):
            slab('slate',s*(i+.5)*1.46,.044,z,1.45,.18,.41,.04)
    for x in (3.75,4.1):
        slab('brass',s*x,.013,6.8,.05,.026,25.5)
    for i in range(18):
        z=-13.5-i*1.96
        slab('slate',s*4.5,.031,z,.54,.082,1.91,.035)
        if i%3==1:
            x=s*4.6
            lathe('patina',[(x,h,z,w,w) for h,w in [(0,.21),(.12,.18),(.19,.096),(.74,.074),(.79,.22),(.87,.25)]],10)
            oval('lamp',x,1.03,z,.19,.255,.19)
            band('gold',x,1.21,z,.142,.025,False,12)
part('Water')
slab('water',0,.121,-9.5625,52,.05,6.375)
# Two rows of six granite piers. Sign faces point outwards from the passage.
colors(11,granite='cec2ad',ashlar='b5a891',limestone='e3d9c6')
colors(0,groove='86796a',cinnabar='ad1821',bronze='414339')
part('Gate')
def finial(x,y,z,r):
    lathe('ashlar',[(x,y+h*r,z,r*k,r*k) for h,k in
        [(0,.67),(.15,.87),(.47,1),(.86,.92),(1.36,.52),(1.63,.42),(1.72,.1)]],24)
    for i in range(10):
        a=i*tau/10
        tube('granite',[(x+r*k*cos(a),y+h*r,z+r*k*sin(a)) for h,k in
            [(.15,.82),(.48,1),(.85,.91),(1.32,.5)]],[.012,.056,.049,.008],6)
def scroll(x,z,side,r):
    path=[]
    for i in range(40):
        a=i*.26
        d=r*(1-i/46)
        path.append((x+side*d*cos(a),r*1.18+d*sin(a),z))
    tube('ashlar',path,.054,7)
for side in (-1,1):
    for j,(u,h) in enumerate([(3.62,11.6),(8.9,10.97),(13.09,10.26)]):
        x=u*side
        for face in (-1,1):
            z=7+face*1.59
            slab('groove',x,h/2,z,1.12,h,1.11)
            for k in range(7):
                slab('granite',x,(k+.5)*h/7,z,1.19,h/7-.013,1.17,.024)
            for y,w,t in [(.23,1.4,.46),(h-1.08,1.26,.086),(h-.12,1.25,.16),(h+.016,1.17,.071)]:
                slab('ashlar',x,y,z,w,t,w,.03)
            finial(x,h+.04,z,.55)
            for s in (-1,1):
                tube('granite',[(x+s*.42,h-1.29,z),(x+s*.88,h-1.06,z),(x+s*1.14,h-.68,z)],
                     [.275,.176,.059],8)
                oval('ashlar',x+s*1.07,h-.8,z,.125,.155,.144,8)
            if not j:
                band('bronze',x,10.1,z+face*.606,.17,.043,True,8)
                for k in range(8):
                    a=tau*k/8
                    tube('bronze',[(x,10.1,z+face*.612),(x+.18*cos(a),10.1+.18*sin(a),z+face*.612)],.024,5)
            slab('ashlar',x,1.44,z+face*.71,.52,2.88,.33,.04)
            for y in [.78,2.03]:
                oval('granite',x,y,z+face*.94,.24,.52,.344,12)
                band('ashlar',x,y,z+face*1.248,.16,.046,True,14)
            if j==2:
                slab('granite',x+side*1.2,.83,z,1.31,1.66,.63,.07)
                for t in (-1,1):scroll(x+side*1.18,z+t*.331,side,.68)
                tube('granite',[(x+side*.53,2.94,z),(x+side*.95,2.37,z),(x+side*1.67,1.62,z)],.245)
        slab('granite',x,h-2.66,7,.92,2.04,3.17)
        for f in (-1,1):
            tube('ashlar',[(x,h-4.32,7+1.21*f),(x,h-3.64,7+.42*f)],[.27,.105])
for f in (-1,1):
    z=7+1.59*f
    for x,y,w in [(0,9.12,6.29),(-6.26,8.69,4.4),(6.26,8.69,4.4),(-11,8.32,3.32),(11,8.32,3.32)]:
        slab('granite',x,y,z,w,2.41,.76)
        slab('limestone',x,y,z+f*.396,w-.28,1.57,.056,.018)
        for k in (-1,1):
            slab('ashlar',x,y+k*1.034,z,w,.438,.93,.031)
            slab('groove',x,y+k*.794,z+f*.42,w-.43,.033,.037)
            slab('ashlar',x+(w*.5-.145)*k,y,z+f*.415,.064,1.61,.05)
            for i in range(4):
                a=w*.27-.15*i
                slab('granite',x+k*(w-a)*.5,y-1.31-.128*i,z,a,.147,.62,.033)
            for i in range(3):
                a=w*.5-.34-i*.305
                band('ashlar',x+k*a,y-1.6+.087*i,z+f*.334,.142-.021*i,.035,True,12)

# Bake the strokes as geometry so both inscriptions also work offline.
import hashlib
fontfile=root/'artifacts/refs/Wen.ttf'
if not fontfile.exists():
    raise FileNotFoundError('See docs/art/VISUAL_UPGRADE.md for LXGW WenKai TC')
if hashlib.sha256(fontfile.read_bytes()).hexdigest()!='4fcc5aec11cbbf737b0cfab7b63796f7f280087a7a656b2f13342cd5e5318d95':
    raise ValueError('Unexpected WenKai TC file')
font=bpy.data.fonts.load(str(fontfile))
def glyph(char,x,y,f,width):
    curve=bpy.data.curves.new('Inscription','FONT')
    curve.font=font
    curve.body=char
    curve.resolution_u=3
    curve.fill_mode='FRONT'
    obj=bpy.data.objects.new('Letter',curve)
    scene.collection.objects.link(obj)
    mesh=obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    coords=[v.co.copy() for v in mesh.vertices]
    lo,hi=[V([op(v[i] for v in coords) for i in range(3)]) for op in (min,max)]
    mid=(lo+hi)*.5
    scale=width/max(hi.x-lo.x,hi.y-lo.y)
    geom('cinnabar',[(x-f*(p.x-mid.x)*scale,y+(p.y-mid.y)*scale,7+f*2.027) for p in coords],
         [tuple(p.vertices) for p in mesh.polygons],False)
    bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.curves.remove(curve)
for f,title,date in [(-1,'國立中山大學','中華民國二十四年二月一日'),(1,'格致誠正修齊治平','中華民國二十四年春')]:
    pitch=5.55/len(title)
    if f<0:
        import runpy
        runpy.run_path(str(root/'tools/art/north_gate.py'))['inscription'](geom)
    else:
        for i,char in enumerate(title):
            glyph(char,(i-(len(title)-1)*.5)*pitch*f,9.12,f,pitch*.997)
    margin=2.74 if f<0 else 2.874
    for u,words in [(margin,date),(-margin,'鄒魯敬書')]:
        for k,char in enumerate(words):glyph(char,-u*f,9.12+((len(words)-1)*.5-k)*.114,f,.107)
bpy.data.fonts.remove(font)
part('Hall')
# Paired gables, a recessed two-storey gallery and a tiled transverse roof.
def block(x,y,z,w,h,arched=False,bars=4):
    slab('burnt',x,y,z,w+.28,h+.34,.1)
    slab('soot',x,y,z-.105,w+.12,h+.14,.16)
    slab('tealglass',x,y,z-.195,w,h,.05)
    for j in range(bars+1):
        slab('soot',x+w*(j/bars-.5),y,z-.252,.051 if j%2 else .092,h+.075,.09)
    for k in (-.5,-.32,.09,.31,.5):
        slab('soot',x,y+k*h,z-.253,w+.05,.056,.084)
    slab('limestone',x,y-h*.5-.126,z-.195,w+.22,.143,.386,.018)
    if arched:
        top=y+h*.5
        r=w*.5
        geom('soot',[(x+r*cos(j*pi/28),top+r*sin(j*pi/28),z-.162) for j in range(29)],[tuple(range(29))],False)
        for j in range(1,8):
            a=j*pi/8
            tube('frame',[(x,top,z-.233),(x+r*cos(a),top+r*sin(a),z-.233)],.023,5)
        arch('sash',x,top,z-.201,r+.052,.069)
        arch('burnt',x,top,z-.093,r+.225,.123)
        for j in range(15):
            a=(j+.5)*pi/15
            tube('terracotta',[(x+k*cos(a),top+k*sin(a),z-.208) for k in (r+.13,r+.32)],.029,5)
def mosaic(x,y,z,w,h):
    slab('roof',x,y,z,w,h,.081)
    n=max(2,round(w/.119))
    for j in range(n):
        slab('tile',x+w*((j+.5)/n-.5),y,z-.05,w/n-.012,h,.037)
    for k in range(1,round(h/.197)):
        slab('celadon',x,y-h/2+.197*k,z-.071,w,.016,.009)
    for k in [-1,1]:
        slab('burnt',x,y+k*(h/2+.07),z,w+.106,.087,.122)
def lozenge(x,y,z,w,h):
    skin('limestone',[[(x+a*w,y+b*h,t) for a,b in [(1,0),(0,1),(-1,0),(0,-1)]]
                       for t in [z,z-.096]],smooth=False)
def tower_roof(x):
    geom('terracotta',[(x-3.3,15.84,49.975),(x,18.88,49.975),(x+3.3,15.84,49.975)],[(0,1,2)],False)
    for s in [-1,1]:
        ex=x+s*4.43
        for h,mat in [(0,'roof'),(-.34,'limestone')]:
            geom(mat,[(ex,15.99+h,48.67),(x,18.93+h,48.67),(x,18.93+h,61),(ex,15.99+h,61)],[(0,1,2,3)],False)
        for j in range(55):
            z=48.85+j*.224
            tube('tile',[(ex,16.02,z),(x,18.96,z)],.074,6)
        for h,m,r in [(0,'roof',.11),(-.22,'slate',.176),(-.407,'ashlar',.068)]:
            tube(m,[(ex,16+h,48.59),(x,18.94+h,48.59)],r,6)
        for j in range(6):
            slab('limestone',x+s*3.23,15.56,49.82+j*1.82,1.35,.194,.183)
        slab('ashlar',x+s*2.6,15.92,49.57,.31,.64,1.16)
        tube('ashlar',[(x+s*2,15.28,49.67),(x+s*2,15.72,49.67),(x,17.16,49.67)],.146,6)
    tube('tile',[(x,19.08,48.37),(x,19.08,61.09)],.15)
    oval('celadon',x,19.22,48.56,.123,.267,.146,10)
slab('terracotta',0,5.85,59.16,32.96,11.7,11.49)
slab('stone',0,.91,58.99,33.11,1.84,11.82)
for s in (-1,1):
    slope=4.4 if s<0 else 10.3
    geom('tile',[(x,y,54.82+s*z) for x,y,z in [(-17.34,11.78,slope),(17.34,11.78,slope),
          (14.94,14.88,0),(-14.94,14.88,0)]],[(0,1,2,3)],False)
    for i in range(-74,75):
        x=i*.232
        tube('celadon' if i%3 else 'tile',[(x,11.84,54.82+s*slope),(x*.862,14.94,54.82)],.082,7)
        if s<0:oval('roof',x,11.81,50.42,.107,.11,.096,7)
tube('tile',[(-15,14.99,54.82),(15,14.99,54.82)],.18)
slab('ashlar',0,11.48,51.98,34.63,.43,3.06)
slab('roof',0,11.69,50.39,34.75,.126,.243)
for side in [-1,1]:
    x=side*8.19
    slab('terracotta',x,8.14,55.36,5.87,16.28,10.77,.019)
    slab('ashlar',x,.92,55.22,6.1,1.84,11.23)
    tower_roof(x)
    for j in range(4):
        for k in range(6):
            slab('stone' if (j+3*k)%5 else 'ashlar',x+(k-2.5)*.984,.228+.443*j,49.524,.96,.421,.22,.032)
    for h in [1.81,2.18,14.39,15.37]:
        slab('ashlar',x,h,49.864,5.99,.205,.622,.019)
    for s in [-1,1]:
        a=x+s*2.23
        slab('terracotta',a,8.23,49.831,1.37,12.11,.482)
        for y,h in [(4.25,2.03),(8.67,5.46),(12.92,2.17),(14.89,.51)]:
            mosaic(a,y,49.551,.528,h)
        for k in [-1,1]:
            slab('terracotta',a+k*.534,8.27,49.56,.24,12.08,.273)
        for h in [2.24,14.37,15.37]:slab('granite',a,h,49.558,1.42,.187,.38)
    for y,h in [(.81,1.21),(4.34,2.18),(8.79,1.62),(12.74,1.8)]:
        block(x,y,49.32 if y==.81 else 49.81,1.44,h,y==4.34)
    for y in (7.35,10.98,14.25):
        slab('fired',x,y,49.785,1.78,.82,.26)
        if y<14:lozenge(x,y,49.628,.72,.36)
    arch('burnt',x,14.13,49.59,1.176,.106)
    arch('fired',x,14.13,49.604,.914,.122)
    band('ashlar',x,14.86,49.535,.425,.088,True,12)
    oval('limestone',x,14.86,49.586,.363,.364,.061,14)
    lozenge(x,16.23,49.49,.881,.574)
    for i in range(2):
        block(side*(12.58+i*2.56),4.59,53.36,1.47,2.84,True)
        block(side*(12.58+i*2.56),9.11,53.36,1.47,2.32,True)
    for i in range(5):slab('burnt',16.5*side,6.31,54.21+i*2.34,.23,9.27,.34)
    block(side*3.72,4.26,53.32,1.39,2.38)
    slab('stone',side*3.72,6.33,53.35,1.03,1.49,.26)
    for u in (2.27,5.03):
        a=side*u
        slab('terracotta',a,6.57,51.16,.916,9.25,1.17)
        mosaic(a,6.42,50.518,.293,6.53)
        for y,w,h in [(1.17,1.11,2.34),(2.28,1.17,.36),(10.14,1.01,.22),
                      (10.52,1.12,.59),(10.91,1.46,.22),(11.14,1.96,.31)]:
            slab('granite',a,y,51.16,w,h,1.43,.037)
    mosaic(side*3.64,2.51,50.786,1.82,.593)
    for y in (2.08,2.89):slab('ashlar',side*3.64,y,50.834,1.93,.16,.51)
    for k in range(6):slab('ashlar',side*(3.18+.18*k),2.51,50.67,.046,.71,.065)
    block(side*3.73,9.23,53.34,1.54,2.08,True)
    block(side*.77,9.1,53.34,1.05,1.81,True)
block(0,3.74,53.21,2.13,3.32,True,6)
arch('ashlar',0,5.42,52.962,1.401,.117)
for x in (-.139,.139):slab('brass',x,3.19,52.91,.046,.59,.081)
# SYSU emblem above the recessed entry. Keep the stone surround separate.
colors(12,university='ffffff')
emblem=palette['university'][0]
emblem.use_nodes=True
tree=emblem.node_tree
tex=tree.nodes.new('ShaderNodeTexImage')
tex.image=bpy.data.images.load(str(root/'code/Assets/RealmOfInk/Combat/Resources/SysuEmblem.png'))
tex.image.pack()
tree.links.new(tex.outputs['Color'],tree.nodes.get('Principled BSDF').inputs['Base Color'])
oval('limestone',0,5.91,52.86,.491,.491,.087)
band('ashlar',0,5.91,52.785,.467,.028)
disk=[(.45*cos(tau*i/64),5.91+.45*sin(tau*i/64),52.74) for i in range(64)]
geom('university',[(0,5.91,52.74)]+disk,[(0,i+1,(i+1)%64+1) for i in range(64)],False)
for j in range(12):
    slab('stone',0,.09+j*.168,47.47+j*.472,3.63,.187,.69,.017)
    for s in (-1,1):
        slab('ashlar',2.131*s,.182+j*.084,47.47+j*.472,.624,.364+j*.168,.49,.019)
# Front lawn, tree-lined walks and brick wings.
part('Garden')
slab('leaf',0,.018,28.73,39,.065,34.52)
for s in [-1,1]:
    for x in [19.54,24.32]:slab('marble',s*x,.052,29.15,.33,.16,37.71,.035)
    slab('moss',s*31,.018,33,13,.08,46)
    for j in range(8):
        z=11.9+j*4.81
        x=s*24.45
        tube('patina',[(x,0,z),(x,3.6,z)],[.104,.048])
        oval('cream',x,3.71,z,.24,.28,.24)
    for z in [21,44]:
        x=s*43
        slab('brick',x,5.04,z,15,10,12,.085)
        for h in [1,4.86,9.88]:slab('stone',x,h,z,15.4,.19,12.38)
        eaves(x,10.32,z,16.94,13.48,3.16,.39)
        for j in range(7):
            for y in [3.04,7.22]:
                window(x+1.87*(j-3),y,z-6.12,1.26,2.36,True)
                slab('glass',s*35.41,y,z+1.52*(j-3),.19,2.43,1.18)
    for j in range(26):
        x=s*(8+.86*j)
        oval('pine',x,.44,47.57,.71,.59,.76,9)
        for k in range(5):
            oval('bud',x+rand(-.3,.3),rand(.68,.94),47.18, .093,.096,.132,6)
# Bent kapok trunks, radial branch fans, folded leaflets and flowers.
part('Canopy')
for side in (-1,1):
    for index,(cx,cz,scale) in enumerate([(4.82,-37.375-side*11.85,.87),(11.15,-37.375-side*15.3,.92),
           (side*7.24,-25,.81),(side*7.88,-15,.85),(side*15.84,-2,1.14),(side*17.3,12,1.47),(side*25.73,16,1.51),(side*26,27,1.7),(side*25.72,37,1.48),(side*25.35,46,1.84),(side*14.89,48,1.55),(side*21,61,1.55),(side*9.1,65,1.48)]):
        def W(x,y,z):return V((cx+x*scale,y*scale,cz+z*scale))
        base=[W(0,0,0),W(.16,1.6,.05),W(-.12,3.36,.16),W(.29,5.1,0),W(0,6.4,.27)]
        tube('bark',base,[.53,.37,.29,.186,.07],11)
        for j in range(7):
            a=tau*j/7
            tube('bark',[W(1.25*cos(a),.032,1.25*sin(a)),W(.31*cos(a),.27,.31*sin(a)),W(.12,.99,0)],[.038,.18,.16],6)
        for j in range(13):
            a=j*2.399
            r=rand(2.1,3.98)*(1-.043*j)
            tip=W(cos(a)*r,4.37+j*.373,sin(a)*r)
            first=base[2+j//6]
            elbow=first.lerp(tip,.53)-V((0,.46,0))
            tube('bark',[first,elbow,tip],[.145,.1,.038],7)
            for k in range(4):
                b=k*1.57+a
                top=tip+V((cos(b),rand(-.17,.97),sin(b)))*rand(.64,1.46)
                tube('bark',[elbow,tip,top],[.038,.033,.008],4)
                for f in range(15):
                    u=rand(0,tau)
                    stem=top+V((rand(-.49,.49),rand(-.34,.39),rand(-.5,.5)))
                    axis=V((cos(u),rand(-.51,.64),sin(u)))*rand(.39,.86)
                    sidevec=V((-sin(u),.21,cos(u)))*rand(.109,.287)
                    mid=stem+.46*axis
                    geom(pick(['leaf','leaf','moss','pine','pine','lime']),[stem,mid+sidevec,mid+V((0,.117,0)),mid-sidevec,stem+axis],[(0,1,2),(2,1,4),(4,3,2),(2,3,0)])
                if k==2 or (k==0 and j%3):
                    for f in range(5):
                        u=tau*f/5
                        end=top+V((cos(u)*.24,.22,sin(u)*.24))
                        tube('rose' if f%2 else 'bud',[top,top.lerp(end,.68),end],[.03,.11,.048],5)
                    oval('sun',top.x,top.y+.136,top.z,.076,.061,.076,6)
        if index<6:
            dx=-1.3*side if index>1 else -.55
            lamp(cx+dx,3.3,cz-.35,.24)
part('Meadow')
# Clumps with shared wind and a darker root, bounded away from the paving.
for j in range(25164):
    x=rand(-19.4,19.4)
    z=rand(11.5,45.92)
    h=rand(.07,.22)
    for k in range(3):
        a=k*2.09+rand(-.42,.42)
        dx,dz=.047*cos(a),.047*sin(a)
        geom(pick(['moss','pine','leaf','moss','lime']),[(x-dx,.042,z-dz),(x+dx,.044,z+dz),(x+dz*2+.047,.056+h,z-dx*2)],[(0,1,2)],False)
# Layered canopies at the field edges break the skyline.
for s in [-1,1]:
    for j in range(55):
        x=rand(26,38)*s if j<30 else rand(4,35)*s
        z=rand(10,60) if j<30 else rand(65,75)
        h=rand(5,16)
        tube('bark',[(x,0,z),(x+.76,h*.81,z)],[.32,.185],7)
        for i in range(7):
            a=i*2.4
            r=rand(1.92,3.59)
            oval(pick(['leaf','pine','pine','moss']),x+r*cos(a),h+rand(-1.88,1.3),z+r*sin(a),r,r*.83,r,9)
part('Reeds')
for j in range(236):
    x=pick([-1,1])*rand(3.2,10.5)
    z=pick([-12.88,-6.17])+rand(-.35,.35)
    for k in range(6):
        u=rand(0,tau)
        t=rand(.34,.93)
        geom(pick(['moss','pine','leaf','lime']),[(x,.13,z),(x+.13*cos(u),.25+t*.33,z+.11*sin(u)),(x+.43*cos(u),t,z+.42*sin(u)),(x-.1*sin(u),.27+t*.42,z+.17*cos(u))],[(0,1,3),(1,2,3)])
    if j%4==0:oval(pick(['rose','pearl','bud']),x,.58,z,.105,.094,.105,6)
part('Sky')
oval('sky' if 'sky' in palette else 'night',0,10,0,128,98,146,48)
part('Cell','rig')
slab('night',0,0,0,.53,.73,.74,.054)
for a,m in [(.237,'cyan'),(-.236,'gold')]:slab(m,0,a,-.38,.44,.027,.027)
for j in range(3):slab('steel',j*.124-.124,0,-.39,.053,.31,.04,.009)
# Fronts point along local +Z. Individual curved petals and quills retain thickness.
part('Crest')
def petal(m,p,q,r,w):
    tube(m,[p,V(p).lerp(V(q),.53),q,V(q).lerp(V(r),.72),r],[.021,.72*w,w,.59*w,.004],7)
for j in range(13):
    a=j*.466
    x=-1.1+j*.18
    path=[]
    for k in range(17):
        t=k/16
        b=-1.34+4.97*t
        path.append((x+.21*sin(t*3+a),.26+.65*sin(b)+.14*sin(a*3.2),.51*cos(b)-(1-t)**4*1.7))
    tube(['wine','red','verm'][j%3],path,[.015+.129*sin(pi*k/17)**.6 for k in range(17)],8)
    tube('gold',[(x,y+.042,z+.115) for x,y,z in path],.019,5)
for j in range(22):
    x=rand(-1.12,1.12)
    y=rand(.18,1.02)
    z=rand(-.64,.41)
    petal(pick(['verm','red','fire']),(x,y,z),(x+.19,y+.18,z+.12),(x+.32,y+.22,z+.26),.075)
for i in range(5):
    a=i*tau/5
    petal('red',(0,.12,.59),(.3*cos(a),.12+.3*sin(a),.69),(.55*cos(a),.12+.55*sin(a),.53),.141)
oval('lamp',0,.12,.746,.128,.128,.114)
part('Quill')
tube('gold',[(0,0,-1.33),(0,.04,0),(0,0,1.2)],[.041,.082,.002])
for s in (-1,1):
    for j in range(20):
        t=j/20
        z=-.77+t*1.83
        w=(.16+.32*sin(t*pi))*(1-t*t)
        path=[(0,0,z),(s*w*.53,.12,z-.18),(s*w,.04,z-.39),(s*w*1.36,-.03,z-.58)]
        tube(['jade','ocean','steel','gold'][j%4],path,[.018,.089,.06,.003],7)
        tube('pearl',[(x,y+.054,z) for x,y,z in path],[.009,.021,.013,.001],5)
    for j in range(4):
        petal('gold',(.06*s,0,1.02-j*.11),(.31*s,.06,.72-j*.19),(.38*s,.21,.22-j*.28),.054)
part('Breath')
for j in range(15):
    a=tau*j/15
    def flame(t):
        r=(.23+.46*sin(t*pi))*(1-t**4)
        return (r*cos(a+t*5),r*sin(a+t*5),t*3.7-2.89+.3*cos(3*a)*(1-t))
    tube(['verm','fire','red','gold','wine'][j%5],[flame(k/19) for k in range(20)],[.01+.143*sin(pi*k/19) for k in range(20)],7)
for j in range(3):
    band('lamp',0,0,.13-.52*j,.42+.092*j,.024)
part('Thunder')
for j in range(5):
    a=j*tau/5
    path=[]
    for k in range(16):
        t=k/15
        r=(1-t)*rand(.27,1.13)
        x,y,z=r*cos(a+.54*k),r*sin(a+.54*k),t*5-4
        path.append((x,y,z))
        if k%3==2:
            tube('pearl',[(x,y,z),(x+.46*cos(a),y+.61*sin(a),z+.32),(x+cos(a),y+sin(a),z+.55)],[.045,.023,.001],5)
    tube('ink' if j%2 else 'gold',path,[.033+.104*k/16 for k in range(16)],6)
    tube('pearl',[(x+.029,y-.049,z+.055) for x,y,z in path],.04,5)
# Concentric pressure front and curved streamers. Y holds altitude in the Unity mesh.
part('ShockFront')
for j in range(3):
    path=[]
    for k in range(193):
        a=tau*k/192
        r=1-.072*j+.012*sin(17*a+j)+.024*sin(5*a)
        path.append((r*cos(a),.035*sin(9*a+j)+.084*j,r*sin(a)))
    tube(['pearl','fire','lamp'][j],path,.011+j*.004,6)
for j in range(72):
    a=tau*j/72
    h=.13+.34*(.5+.5*sin(5*a))**3
    path=[]
    for k in range(10):
        t=k/9
        r=.53+.44*t+.08*sin(j)
        b=a+.38*t
        path.append((r*cos(b),h*t*t+.024*sin(9*a),r*sin(b)))
    tube('lamp' if j%3 else 'pearl',path,[.002+.025*sin(pi*k/9) for k in range(10)],5)
part('InkSplash')
for j in range(91):
    a=tau*j/91
    r=rand(.38,1.31)
    def spray(t):
        return (r*t*cos(a+.18*t),r*t*sin(a+.18*t),.13*sin(t*pi)-.17*t)
    w=rand(.012,.07)
    tube('ink' if j%9 else 'gold',[spray(t) for t in [.06,.45,.71,.89,1]],[w*.65,w,w*.38,w*.22,.001],6)
    x,y,z=spray(rand(1.02,1.17))
    oval('black',x,y,z,w*.49,w*.44,w*.46,6)
part('Sigil')
for j in range(3):band(['gold','lamp','jade'][j],0,0,0,.102-j*.024,.0026,True,40)
for i in range(24):
    a=tau*i/24
    tube('lamp',[(r*cos(a),r*sin(a),0) for r in (.086,.126 if i%4==0 else .111)],.002,5)
part('Spine')
lathe('cloth',[(0,y,0,w,d) for y,w,d in [(-.26,.216,.169),(-.18,.249,.174),(.031,.176,.133),(.18,.211,.14),(.34,.281,.177),(.449,.267,.133),(.518,.128,.116)]],24)
for s in (-1,1):
    for j,m in enumerate(['ocean','hem','ink','gold']):
        tube(m,[(s*.114,.509,.066),(s*.12,.41,.146),(s*.025,.282-j*.018,.188),(-s*.174,.13-j*.029,.109)],[.047,.043,.025,.014] if j%2==0 else .01)
    for j in range(3):
        tube('patina' if j%2 else 'gold',[(s*.201,.45-j*.052,-.056),(s*.167,.37-j*.045,-.165),(0,.276-j*.044,-.193)],.012)
for y in [-.065,-.024,.015]:
    lathe('gold' if y!=-.024 else 'wine',[(0,y+t,0,.214,.174) for t in (-.017,.017)])
band('sun',0,-.02,.18,.06,.011)
oval('cyan',0,-.02,.19,.042,.042,.019)
lathe('skin',[(0,y,0,.085,.082) for y in (.412,.676)])
lathe('scarf',[(0,.442,0,.221,.165),(0,.496,0,.184,.152),(0,.553,0,.141,.121)])
part('Head')
# Soft oval sections taper to the jaw. The eyes sit below defined orbital ridges.
lathe('cheek',[(0,y,z,w,d) for y,z,w,d in [(-.239,.061,.026,.05),(-.213,.03,.078,.098),(-.159,.015,.116,.125),(-.09,.0,.147,.149),(-.029,0,.153,.152),(.038,0,.155,.15),(.123,-.01,.157,.155),(.18,-.019,.116,.14),(.208,-.018,.045,.068)]],32)
for s in (-1,1):
    oval('skin',s*.148,-.052,-.004,.031,.063,.034,14)
    band('gold',s*.155,-.12,.016,.016,.004,True,14)
    oval('porcelain',s*.066,-.037,.132,.041,.013,.012,16)
    oval('hair',s*.062,-.036,.144,.013,.014,.004)
    oval('iris',s*.062,-.04,.147,.009,.007,.002)
    oval('pearl',s*.059,-.032,.15,.002,.002,.001,8)
    tube('hair',[(s*.025,-.037,.145),(s*.063,-.023,.147),(s*.091,-.023,.135),(s*.119,-.014,.112)],[.001,.004,.004,.0005])
    tube('hair',[(s*.021,-.001,.155),(s*.066,.013,.147),(s*.097,.018,.124),(s*.126,.012,.096)],[.005,.009,.007,.0005])
    tube('lips',[(0,-.156,.146),(s*.023,-.154,.144),(s*.046,-.149,.131)],[.004,.004,.001])
tube('cheek',[(0,.004,.14),(0,-.075,.161),(0,-.101,.179),(0,-.116,.149)],[.013,.017,.02,.017],12)
oval('hair',0,.063,-.055,.186,.2,.184,24)
oval('hair',0,.253,-.125,.09,.092,.096,18)
for j in range(28):
    a=j*tau/28
    u=sin(a);v=cos(a)
    tube('strand' if j%4==0 else 'hair',[(.026,.229,-.095),(.117*u,.204,.128*v-.024),(.169*u,.117,.171*v-.02),(.176*u,.028,.16*v-.036),(.159*u+.023,(-.04 if v>.66 else -.221)-rand(0,.045),.164*v-.024)],[.01,.046,.041,.026,.001],7)
for j in range(7):
    dx=(j-3)*.017
    tube('hair' if j%2 else 'strand',[(dx,.253,-.14),(dx+.02,.284,-.264),(dx,.163,-.316),(dx-.057,-.112,-.331),(dx-.096,-.38,-.398),(dx,-.513,-.56+dx)],[.03,.037,.033,.024,.018,.001])
for y in (.197,.225,.245):band('gold',0,y,-.126,.094,.009,False,20)
for s in (-1,1):
    tube('gold',[(0,.068,.179),(s*.066,.104,.17),(s*.133,.13,.116),(s*.19,.212,.02)],[.009,.014,.01,.001])
oval('cyan',0,.083,.19,.012,.025,.008)
def brush(scale=1):
    lathe('cloth',[(0,-.48*scale,0,.017,.017),(0,.387*scale,0,.014,.014)],18)
    for i in range(7):
        a=tau*i/7
        tube('gold',[(.016*cos(a+t*1.8),t*scale,.016*sin(a+t*1.8)) for t in [j*.035 for j in range(10)]],.0018,4)
    for k,y in enumerate([-.463,-.421,-.142,.12,.143,.299,.317,.341,.387]):
        lathe('cyan' if k in (3,6) else 'gold',[(0,y*scale+v,0,r,r) for v,r in [(-.009,.017),(-.006,.021),(.006,.021),(.009,.017)]],16)
    lathe('porcelain',[(0,y*scale,0,r,r) for y,r in [(.389,.017),(.416,.024),(.445,.02),(.497,.001)]],18)
    for j in range(16):
        a=tau*j/16
        tube('ink' if j%2 else 'brass',[(cos(a)*r,y*scale,sin(a)*r) for r,y in [(.025,.418),(.017,.457),(.001,.497)]],[.002,.003,.0006],5)
    for i in range(2):
        x=i*.014
        tube('scarf',[(x,-.47*scale,0),(x+.023,-.54*scale,0),(x+.009,-.59*scale,.045),(x+.069,-.66*scale,.036)],[.004,.009,.008,.001])
part('Wrist')
brush(1.32)
for s in (-1,1):
    part('Hip'+str(s))
    lathe('cloth',[(0,y,0,r,r) for y,r in [(0,.113),(-.26,.119),(-.35,.088),(-.46,.095),(-.62,.067),(-.71,.057)]])
    oval('ink',0,-.775,.042,.093,.087,.156)
    for j in range(4):band('gold' if j%3==0 else 'patina',0,-.47-j*.074,0,.098-.009*j,.014,False,16)
    oval('gold',0,-.399,.081,.062,.089,.03)
    part('Shoulder'+str(s))
    tube('cloth',[(0,.013,0),(0,-.26,0),(s*.042,-.48,.035)],[.104,.084,.065],14)
    for j in range(3):
        oval('gold',s*j*.016,-.047*j,0,.128,.084,.132)
        oval('patina',s*j*.016,.02-.047*j,0,.127,.087,.137)
    for j in range(6):
        band('gold' if j%3==0 else 'jade',s*.019,-.28-.037*j,.02,.081-.002*j,.011,False,14)
    oval('ink',s*.034,-.529,.04,.069,.084,.074)
    for j in range(4):oval('brass',s*.028,-.49-.024*j,.092,.044,.016,.026,8)
    part('Cloud wing'+str(s))
    for j in range(12):
        h=.57-.087*j
        w=1.53-.073*j
        path=[(0,.06,0),(s*.31,.261-.047*j,-.12),(s*w*.72,h-.11,-.175),(s*w,h+.18,-.096)]
        tube('ocean' if j%2 else 'cloth',path,[.036,.067,.056,.001],9)
        tube('gold',[(x,y+.037,z-.03) for x,y,z in path],[.011,.016,.012,.001],5)
        if j%3==0:tube('aqua',[(x,y,z-.061) for x,y,z in path],.006,5)
part('Silk')
for j in range(9):
    dx=(j-4)*.043
    rows=[]
    for i in range(16):
        t=i/15
        rows.append([(u*(1+t)+.06*sin(4*t),-t*(1.169-.5*abs(dx)),.038*sin(u*63)-.22*t*t) for u in [dx-.022,dx+.022]])
    skin('scarf' if j in (1,7) else 'ocean',rows,False,False)
    tube('gold',[row[0] for row in rows],.005,4)
part('Halo')
for i in range(3):band('gold' if i!=1 else 'cyan',0,0,0,.284-.046*i,.007)
for j in range(14):
    a=tau*j/14
    tube('gold',[(r*cos(a),r*sin(a),0) for r in (.068,.29)],.006,5)

for s in (-1,1):
    part('Left' if s<0 else 'Right')
    def wrist(t):return V((s*.128*t,-.074-.238*t,-.037-.245*t))
    axis=(wrist(1)-wrist(0)).normalized()
    u=axis.orthogonal().normalized()
    v=axis.cross(u)
    tube('cloth',[wrist(t) for t in (0,.26,.57,1.26)],[.05,.067,.074,.112],20)
    for i in range(7):
        t=.096+i*.101
        m='sun' if i in [0,3,6] else 'ocean'
        tube(m,[wrist(t),wrist(t+.043)],[.064+.037*t,.068+.037*t],20)
    for i in range(12):
        a=i*tau/12
        tube('gold' if i%3 else 'cyan',[wrist(t)+(u*cos(a+t)+v*sin(a+t))*(.067+.041*t) for t in [j*.06 for j in range(13)]],.0023,5)
    oval('ink',s*.009,-.023,-.02,.054,.072,.04,20)
    oval('brass',s*.015,-.03,-.049,.047,.05,.014,18)
    oval('patina',s*.015,-.028,-.057,.042,.046,.011,18)
    band('gold',s*.015,-.029,-.069,.028,.0037,True,24)
    oval('cyan',s*.015,-.029,-.071,.011,.018,.006)
    for j in range(4):
        if s<0:
            x=(j-1.5)*.025
            y=[.077,.101,.113,.102][j]
            pts=[(x,.015,-.012),(x*1.22,y*.51,-.005),(x*1.45,y*.84,.009),(x*1.59,y,.031)]
        else:
            y=.038-j*.026
            pts=[(.041,y,-.017),(.02,y,.029),(-.021,y,.034),(-.035,y-.003,.003)]
        tube('cloth',pts,[.015,.014,.012,.009],10)
        for k in range(1,4):
            x,y,z=pts[k]
            oval('gold' if k==2 else 'jade',x,y,z,.012,.012,.012,10)
        x,y,z=pts[0]
        oval('gold',x,y,z-.022,.011,.016,.009)
    thumb=[(.031,-.031,.002),(.056,-.012,.018),(.081,.022,.034),(.09,.038,.051)] if s<0 else [(.018,-.036,-.032),(-.039,-.021,-.026),(-.043,.016,-.018),(-.022,.035,-.016)]
    tube('cloth',thumb,[.026,.019,.015,.013])
    oval('gold',*thumb[2],.016,.017,.014)
    if s>0:brush(.8)

# Each object carries editable material slots and its Unity pivot. Apply smoothing
# and face orientation in Blender, then export the evaluated triangles and normals.
folder=scene.collection
packed=bytearray(b'LY03')
rig=False
student={}
for name,batches in groups.items():
    rig=rig or name=='Cell'
    vs=[];fs=[];slots=[];smooth=[];rgba=[];mats=[]
    for (m,soft),(verts,faces) in batches.items():
        idx=len(vs)
        fs.extend(tuple(k+idx for k in f) for f in faces)
        slots.extend([len(mats)]*len(faces));smooth.extend([soft]*len(faces))
        vs.extend(verts);rgba.extend([palette[m][1]]*len(verts));mats.append(palette[m][0])
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vs,[],fs)
    for m in mats: mesh.materials.append(m)
    mesh.polygons.foreach_set('material_index',slots)
    mesh.polygons.foreach_set('use_smooth',smooth)
    mesh.validate()
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    if name=='Hall':
        uv=mesh.uv_layers.new(name='Emblem')
        for face in mesh.polygons:
            if mats[face.material_index]!=emblem: continue
            for k in face.loop_indices:
                x,z,y=mesh.vertices[mesh.loops[k].vertex_index].co
                uv.data[k].uv=(x/.90+.5,(y-5.91)/.90+.5)
    mesh.calc_loop_triangles()
    obj=bpy.data.objects.new(name,mesh)
    folder.objects.link(obj)
    if rig:student[name]=obj
    if name in ('Sky','Cell','Sigil'):obj.hide_set(True)
    verts=bytearray()
    assert len(rgba)==len(mesh.vertices)
    for vert,c in zip(mesh.vertices,rgba):
        x,z,y=vert.co
        a,d,b=vert.normal
        verts.extend(struct.pack('<fffbbb',x,y,z,round(a*127),round(b*127),round(d*127))+c)
    ids=[k for t in mesh.loop_triangles for k in reversed(t.vertices)]
    packed.extend(struct.pack('<B',len(name))+name.encode()+struct.pack('<II',len(vs),len(ids))+verts+struct.pack('<%dI'%len(ids),*ids))
    print(name,len(vs),len(ids)//3)
    if name=='Sky':
        bpy.ops.wm.save_as_mainfile(filepath=str(out/'Lingnan.blend'),compress=True)
        for ob in list(scene.objects):bpy.data.objects.remove(ob,do_unlink=True)
for name,ob in student.items():
    if name=='Spine':ob.location=(0,0,1.025)
    elif name.startswith('Hip'):ob.location=(.137*int(name[3:]),0,.855)
    elif name.startswith('Shoulder'):
        ob.parent=student['Spine'];ob.location=(.29*int(name[8:]),0,.44)
    elif name.startswith('Cloud wing'):
        ob.parent=student['Spine'];ob.location=(.185*int(name[10:]),-.31,.33)
    elif name in ('Head','Halo','Silk'):
        ob.parent=student['Spine']
        ob.location={'Head':(0,0,.763),'Halo':(0,-.53,.42),'Silk':(0,-.245,.53)}[name]
        if name=='Head':ob.scale=(.788,)*3
    elif name in ('Crest','Quill','Breath','Thunder','InkSplash','ShockFront'):
        ob.location=(6+3*['Crest','Quill','Breath','Thunder','InkSplash','ShockFront'].index(name),0,1.1)
    elif name=='Wrist':
        ob.parent=student['Shoulder1'];ob.location=(.04,.04,-.55)
    else:ob.location=({'Left':-1.8,'Right':1.8,'Sigil':-1.8}.get(name,3),0,1.1)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Scholar.blend'),compress=True)
import gzip
(root/'code/Assets/RealmOfInk/Combat/Resources/Lingnan.bytes').write_bytes(gzip.compress(packed,compresslevel=3,mtime=0))
