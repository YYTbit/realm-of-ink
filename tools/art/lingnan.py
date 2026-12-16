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

part('College')
for x,w,front,high in [(0,15.2,16.6,11.56),(-10.5,6.3,13.92,13.64),(10.5,6.3,13.92,13.64)]:
    slab('brick',x,high*.5,front+3.38,w,high,6.76,.13)
    for j in range(4 if x else 3):
        y=1.67+j*3.08
        bays=3 if x else 7
        for i in range(bays):
            xx=x+(i-(bays-1)*.5)*1.92
            slab(pick(['glass','mirror','glass2','smoke']),xx,y,front-.076,1.67,2.39,.16,.024)
            for offset in [-.81,0,.81]: slab('steel',xx+offset,y,front-.17,.045,2.45,.105)
            for offset in (-.94,.76,1.15): slab('brass',xx,y+offset,front-.18,1.66,.045,.086)
            if rng.random()<.57:slab('lamp',xx,y+.92,front-.17,1.44,.074,.039)
        for u,m in [(0,'cream'),(.137,'gold')]:slab(m,x,y+1.39+u,front-.16,w+.27,.17-u*.75,.53,.018)
    for s in (-1,1):
        a=x+s*(w/2-.13)
        slab('burnt',a,high*.5,front-.19,.43,high,.6,.07)
        slab('gold',a,high*.5,front-.5,.069,high,.07)
    slab('slate',x,high,front+2.8,w+.94,.34,7.88,.12)
    slab('brass',x,high+.21,front+2.8,w+1.04,.09,7.99,.024)
    if x:
        for j in range(10):
            slab('brass',x+(j-4.5)*.586,high-.52,front-.54,.086,.92,.37,.024)
        for s in (-1,1):
            for k in range(7):
                slab('patina',x+s*3.19,high*.5,front+k+.15,.23,high,.113,.022)
slab('night',0,10.47,16.32,14.87,1.86,.57,.11)
for y in (9.58,11.34):slab('gold',0,y,16.018,14.48,.043,.066)
for s in (-1,1):
    for i in range(3):
        x=s*(4.15+i*1.42)
        pillar(x,0,15.2,9.43,.24)
        lamp(x,3.9,14.65,.28)
for j in range(6): slab('stone',0,.056+j*.111,11.72+j*.54,13.3,.135,1.3,.024)
slab('glass',0,4.15,15.38,8.11,.24,2.55,.06)
for i in range(-6,7): slab('brass',i*.642,4.29,15.38,.042,.1,2.63)
# Lake-side red brick academic buildings, white lantern and roof colonnade.
for s in [-1,1]:
    x=s*19.83
    slab('brick',x,7.37,19,12.57,14.74,8.92,.08)
    for i in range(6):
        for j in range(5):
            window(x+(i-2.5)*1.94,1.71+j*2.78,14.42,1.31,1.68,False)
    slab('cream',x,14.78,19,12.77,.27,9.15)
    for j in range(4):
        slab('cream',x+s*4.24,12.72,15.72+j*1.46,.26,4.05,.32)
x=-8.72
slab('cream',x,15.54,17.4,5.3,4.02,5.56,.057)
for j in range(4):window(x-1.75+j*1.17,15.24,14.51,.69,1.36,True)
slab('marble',x,17.51,17.4,5.83,.43,6.21,.082)
for j in range(12):
    a=j*tau/12
    lathe('cream',[(x+1.29*cos(a),h,17.4+1.29*sin(a),r,r) for h,r in [(17.62,.164),(17.78,.113),(19.44,.113),(19.68,.173)]],10)
lathe('marble',[(x,h,17.4,r,r) for h,r in [(19.58,1.47),(19.89,1.59),(20.04,1.52),(20.23,.71),(20.3,.28)]],32)
part('Mark')
geom('pearl',[(-5.24,9.65,15.999),(5.24,9.65,15.999),(5.24,11.29,15.999),(-5.24,11.29,15.999)],[(0,1,2,3)],False)
part('Neon')
for s in (-1,1):
    color='pink' if s>0 else 'cyan'
    for i in range(3):
        slab(color,s*(8.02+i*.125),6.52,13.34,.043,12.45,.053)
        slab(color,s*(3.41+i*.17),.014,2,.035,.02,24)
    for i in range(3):
        r=4.7+i*.17
        for j in range(8):
            a=pi*j/4
            tube(color if j%2 else 'gold',[(r*cos(a+t),4+r*sin(a+t),11.7) for t in [k*.042 for k in range(17)]],.019,5)
        if s==1: break
for i in range(96):
    a=i*tau/96
    tube('pearl' if i%6==0 else 'cyan',[(r*cos(a),4+r*sin(a),11.66) for r in (4.51,4.26 if i%6 else 3.98)],.023,4)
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
    slab('leaf',s*9,.022,6.8,6,.062,25)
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
part('Seal')
for i in range(5):band(['gold','brass','lamp','gold','lamp'][i],0,.065,-3.75,1.32+i*.10,.043,False,48)
for j in range(16):
    a=tau*j/16
    tube('gold',[(r*cos(a),.06,-3.75+r*sin(a)) for r in (.36,1.28)],.035,6)
part('Gate')
# Stone gateway with three openings, stepped beams and projecting corbels.
for s in [-1,1]:
    for x,h in [(3.63,10.47),(7.92,7.62)]:
        x*=s
        slab('marble',x,h*.5,7,.82,h,1.23,.073)
        for y,w,r in [(.33,1.52,.66),(1.02,1.18,.76),(h-1.12,1.03,.24),(h-.46,1.46,.46)]:
            slab('stone',x,y,7,w,r,1.76,.084)
        for z in [5.65,8.35]:
            slab('stone',x,1.17,z,.71,2.36,.79,.116)
            tube('marble',[(x,.44,z),(x,3.19,7)],[.31,.18],8)
for x,y,w in [(0,9.41,10.98),(-6,6.85,5.61),(6,6.85,5.61)]:
    for shift,h,m in [(-1.7,.71,'marble'),(-1.23,.18,'stone'),(-.52,1.21,'marble'),(.16,.16,'stone')]:
        slab(m,x,y+shift,7,w,h,1.06,.052)
    for k in range(int(w/.29)):
        u=x-w/2+.19+k*.29
        for j in range(3):slab('stone',u,y+.22+.19*j,7,.175,.21,1.37+j*.46,.018)
    for i in range(3):
        slab('marble',x,y+.78+i*.142,7,w+.19*i,.144,2.64+i*.24,.029)
    for s in [-1,1]:
        tube('marble',[(x+w*s*.39,y+1.11,7),(x+w*s*.53,y+1.17,7),(x+w*s*.585,y+1.62,7)],[.18,.18,.045])
    for i in range(int(w/.27)):
        u=x-w/2+.15+i*.27
        tube('stone',[(u,y+1.24,5.49),(u,y+1.52,7),(u,y+1.24,8.5)],.064,5)
    for j in range(15):
        band('stone',x+(j-7)*w*.058,y-1.66,6.425,.18,.035,True,6)
part('Door')
for s in (-1,1):
    for i in range(10):slab('cedar',s*(.18+.36*i),2.55,7,.355,5.1,.32,.032)
    for j in range(5):
        for i in range(6):oval('gold',s*(.29+.58*i),.49+j*.94,6.78,.082,.084,.079,8)
    for h in [.18,4.76]:slab('brass',s*1.8,h,6.78,3.6,.11,.19)
    oval('brass',s*.58,2.56,6.75,.33,.32,.17)
    band('gold',s*.58,2.29,6.51,.28,.047)
part('Hall')
# South elevation, paired brick towers and recessed loggia above a granite plinth.
def gable(x,y,z,w,d,r):
    for s in [-1,1]:
        end=x+s*w/2
        geom('roof',[(x,y+r,z-d/2),(x,y+r,z+d/2),(end,y,z+d/2),(end,y,z-d/2)],[(0,1,2,3)],False)
        for i in range(1,40):
            a=z-d/2+i*d/40
            tube('tile',[(end,y,a),(x,y+r,a)],.077,6)
        tube('slate',[(end,y,z-d/2),(x,y+r,z-d/2)],.173)
        tube('cream',[(end,y-.19,z-d/2),(x,y+r-.19,z-d/2)],.084)
    tube('tile',[(x,y+r+.1,z-d/2-.18),(x,y+r+.1,z+d/2+.18)],.161)
    geom('brick',[(x-w*.39,y-.24,z-d/2+.65),(x,y+r,z-d/2+.65),(x+w*.39,y-.24,z-d/2+.65)],[(0,1,2)],False)
slab('brick',0,6.41,59,26,12.82,11,.06)
slab('stone',0,1,58.95,26.25,2.03,11.43,.075)
eaves(0,12.92,58.35,27.7,13.8,3.27,.18)
for side in [-1,1]:
    x=side*7.11
    z=50
    slab('brick',x,7.91,z+5,5.41,15.82,10,.061)
    slab('stone',x,1,z+4.88,5.56,2.18,10.43,.042)
    gable(x,15.75,z+4.68,7.45,12,3.48)
    for h in [2.18,14.03,15.11]:
        slab('stone',x,h,z+.05,5.56,.19,1,.035)
    for s in [-1,1]:
        for k in range(2):
            a=x+s*(1.23+1.21*k)
            slab('rust',a,9,z-.21,.42,13.66,.53)
            for h in [2.24,14.09,15.32]:
                slab('cream',a,h,z-.25,.48,.22,.57)
        for lo,hi in [(2.83,4.63),(5.26,10.52),(10.86,13.54),(14.28,14.84)]:
            a=x+s*1.83
            slab('tile',a,(hi+lo)/2,z-.095,.61,hi-lo,.16)
            for j in range(int((hi-lo)/.22)):
                slab('patina',a,lo+.22*j,z-.18,.55,.043,.03)
        tube('stone',[(x+s*2.39,15.11,z-.41),(x,16.92,z-.41)],.185)
        slab('burnt',side*11.76,6,53.35,.52,12,.67)
    for y,h in [(1,.99),(4.58,2.92),(8.66,1.78),(12.17,2.04)]:
        window(x,y,z-.21,1.45,h,y==4.58)
    for h in [7.12,10.46]:
        geom('marble',[(x-.72,h,z-.3),(x,h+.39,z-.3),(x+.72,h,z-.3),(x,h-.39,z-.3)],[(0,1,2,3)],False)
    arch('cream',x,13.61,z-.23,.99,.103)
    band('stone',x,14.43,z-.32,.44,.109,True,8)
    oval('cream',x,14.43,z-.32,.4,.4,.05,8)
    window(side*11.48,5.1,53.29,1.78,3.65,True)
    window(side*3.23,4.25,53.3,1.59,2.54,False)
    for a in [1.87,4.11]:
        x=side*a
        slab('brick',x,7.39,51.64,.83,10.8,1.15)
        slab('tile',x,7.65,51.01,.3,8.59,.08)
        for h,w in [(1.16,1.16),(2.16,1.22),(11.97,1.36),(12.48,1.79)]:
            slab('stone',x,h,51.64,w,2 if h<2 else .44,1.51,.042)
    for j in range(6):
        slab('brick',side*12.99,6.53,54.07+j*1.95,.31,9.4,.35)
for x in [-3.35,-1.12,1.12,3.35]:window(x,10.09,53.25,1.64,2.37,True)
slab('cedar',0,3.78,53.18,2.8,3.48,.62)
for j in range(9):slab('wood',.295*(j-4),3.78,52.84,.039,3.46,.06)
arch('stone',0,5.47,52.85,1.48,.17)
band('jade',0,6.17,52.86,.39,.079)
for j in range(12):
    slab('stone',0,.09+j*.168,48.11+j*.392,3.6,.19,.86,.029)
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
    for index,(cx,cz,scale) in enumerate([(4.82,-37.375-side*7.72,.87),(11.15,-37.375-side*8.3,.96),
           (side*7.24,-25,.81),(side*7.88,-15,.85),(side*8.16,-2,.94),(side*10.1,10,1.17),(side*25.73,16,1.51),(side*26,27,1.7),(side*25.72,37,1.48),(side*25.35,46,1.84),(side*16.85,51,1.71),(side*21,61,1.55),(side*9.1,65,1.48)]):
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
