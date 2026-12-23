# Echo Vault | a standalone Blender scene for StarGate
import bpy as B, math, random as R, os, sys
from mathutils import Vector as V, Euler, Matrix
from math import sin,cos,pi,radians as rad,sqrt
from collections import defaultdict
B.ops.wm.read_factory_settings(use_empty=True)
s=B.context.scene
R.seed(917); u=R.uniform; pick=R.choice
T=pi*2
dst=os.path.abspath(os.path.join(os.path.dirname(__file__),'../local/Vault/Assets/Vault'))
os.makedirs(dst,exist_ok=True)
def color(h):
 return tuple((int(h[i:i+2],16)/255)**2.2 for i in [0,2,4])
def mat(n,h,metal=0,rough=.46,bump=0,scale=2,glow=0):
 m=B.data.materials.new(n);m.use_nodes=True
 tree=m.node_tree;new=tree.nodes.new;link=tree.links.new
 bs=tree.nodes.get('Principled BSDF');c=color(h)
 m.diffuse_color=(*c,1)
 def val(k,v):bs.inputs[k].default_value=v
 val('Base Color',(*c,1));val('Metallic',metal);val('Roughness',rough)
 if glow:
  val('Emission Color',(*c,1));val('Emission Strength',glow)
  if n.startswith(('Iolite','Azurite','Sunstone','Moon milk','Mycelium','Silk')):
   xyz=new('ShaderNodeTexCoord');xyz.location=(-1150,-130)
   sc=new('ShaderNodeVectorMath');sc.operation='MULTIPLY';sc.inputs[1].default_value=(4.4,4.4,1.32);sc.location=(-920,100)
   link(xyz.outputs['Object'],sc.inputs[0])
   cloud=new('ShaderNodeTexNoise');cloud.location=(-695,210)
   cloud.inputs['Scale'].default_value=3.4;cloud.inputs['Detail'].default_value=4.3;cloud.inputs['Roughness'].default_value=.68
   link(sc.outputs[0],cloud.inputs[0])
   cr=new('ShaderNodeValToRGB');cr.location=(-452,350)
   for e,q,v in zip(cr.color_ramp.elements,[.29,.73],[.064,1.45]):
    e.position=q;e.color=tuple(min(1,j*v) for j in c)+(1,)
   link(cloud.outputs['Fac'],cr.inputs[0]);link(cr.outputs[0],bs.inputs['Emission Color']);link(cr.outputs[0],bs.inputs['Base Color'])
   val('Coat Weight',.55);val('Coat Roughness',.09)
   val('Metallic',.46)
 if bump:
  xyz=new('ShaderNodeTexCoord');xyz.location=(-1200,0)
  def noise(freq,y):
   a=new('ShaderNodeTexNoise');a.location=(-990,y)
   a.inputs['Scale'].default_value=freq;a.inputs['Detail'].default_value=5;a.inputs['Roughness'].default_value=.68
   link(xyz.outputs['Object'],a.inputs[0]);return a.outputs[0]
  f=noise(scale,300);g=noise(scale*8,-150)
  cr=new('ShaderNodeValToRGB');cr.location=(-640,320)
  for e,q,amp in zip(cr.color_ramp.elements,[.30,.655],[.19,1.52]):
   e.position=q;e.color=tuple(min(1,j*amp) for j in c)+(1,)
  link(f,cr.inputs[0]);link(cr.outputs[0],bs.inputs['Base Color'])
  mix=new('ShaderNodeMath');mix.location=(-590,25);mix.operation='MULTIPLY_ADD'
  link(g,mix.inputs[0]);mix.inputs[1].default_value=.34;link(f,mix.inputs[2])
  bu=new('ShaderNodeBump');bu.location=(-240,-50);bu.inputs['Strength'].default_value=.52;bu.inputs['Distance'].default_value=bump
  link(mix.outputs[0],bu.inputs['Height']);link(bu.outputs[0],bs.inputs['Normal'])
  rg=new('ShaderNodeMapRange');rg.location=(-300,335);link(f,rg.inputs[0]);rg.inputs[1].default_value=.34;rg.inputs[2].default_value=.64;rg.inputs[3].default_value=max(.06,rough-.18);rg.inputs[4].default_value=rough+.2;link(rg.outputs[0],bs.inputs['Roughness'])
 return m
def em(n,h,p):return mat(n,h,.18,.25,glow=p)
rock=[mat('Columnar basalt '+str(i),h,.18,.39,.096,1.35) for i,h in enumerate(['474463','504662','303754','33324d','464c67','5b5670'])]
stone=[mat('Ancient marble '+str(i),h,.085,.43,.055,2.7) for i,h in enumerate(['9699a5','a59e91','767687','c8bcaa','8c877f'])]
road=[mat('Wet slate '+str(i),h,.24,.265,.047,3.6) for i,h in enumerate(['49455a','575e73','333548','666077'])]
brass=mat('Lost wax bronze','c07432',.78,.33,.024,5)
gold=mat('Gilt edges','ffb74e',.84,.235,.009,9)
bronze=mat('Verdigris','2b7776',.6,.4,.04,3)
iron=mat('Blackened steel','283347',.74,.32,.009,6)
teal=em('Luminous turquoise','19fff5',3.7);ice=em('Arc light','8cffff',8)
warm=em('Furnace','ff771a',8);sun=em('Starfire','ffac2e',9)
spark=em('Cinders','ffad36',5);lilac=em('Spore','ba68ff',3)
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
I=Matrix.Identity(3)
def rot(x=0,y=0,z=0):return Euler((x,y,z)).to_matrix()
def basis(axis):return V(axis).to_track_quat('Z','Y').to_matrix()
def section(n):
 global coll
 coll=B.data.collections.new(n);s.collection.children.link(coll)
def obj(n,d):
 o=B.data.objects.new(n,d);coll.objects.link(o);return o
def newmesh(n,vs,fs,ms,bevel=0,smooth=False):
 d=B.data.meshes.new(n);d.from_pydata(vs,[],fs)
 o=obj(n,d)
 lut={}
 for p,m in zip(d.polygons,ms):
  if m not in lut:lut[m]=len(lut);d.materials.append(m)
  p.material_index=lut[m];p.use_smooth=smooth
 if bevel:
  be=o.modifiers.new('Worn arrises','BEVEL');be.width=bevel;be.segments=1;be.limit_method='ANGLE';be.angle_limit=.34;be.harden_normals=True
  no=o.modifiers.new('Weighted highlights','WEIGHTED_NORMAL');no.keep_sharp=True
 return o
groups={}
def add(v,f,m,b=0,sm=False):
 vs,fs,ms=groups.setdefault((b,sm),([],[],[]));i=len(vs)
 vs.extend(v);fs.extend(tuple(k+i for k in face) for face in f)
 ms.extend(m if isinstance(m,list) else [m]*len(f))
def flush():
 for (b,sm),(v,f,m) in groups.items():newmesh(coll.name+' / '+str(b),v,f,m,b,sm)
 groups.clear()
def box(c,d,m,b=.02,r=I,j=0):
 x,y,z=[t/2 for t in d];c=V(c)
 v=[c+r@V((a+u(-j,j),h+u(-j,j),k+u(-j,j))) for k in (-z,z) for a,h in ((-x,-y),(x,-y),(x,y),(-x,y))]
 add(v,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,b)
def tube(a,c,r,m,n=10,r2=None,b=0,sm=False):
 a=V(a);c=V(c);ax=basis(c-a);r2=r if r2 is None else r2
 v=[o+ax@V((ra*cos(T*i/n),ra*sin(T*i/n),0)) for o,ra in [(a,r),(c,r2)] for i in range(n)]
 f=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
 add(v,f,m,b,sm)
def rod(a,c,r,m,n=8):tube(a,c,r,m,n)
def disc(c,r,h,m,n=32,axis=Z,b=.016):
 c=V(c);tube(c-axis*h/2,c+axis*h/2,r,m,n,b=b)
def gem(c,sz,m,r=I,n=6):
 c=V(c);a,b,h=sz
 v=[c+r@V((a*cos(i*T/n),b*sin(i*T/n),0)) for i in range(n)]+[c+r@(h*Z),c-r@(h*Z)]
 f=[(i,(i+1)%n,n) for i in range(n)]+[((i+1)%n,i,n+1) for i in range(n)]
 add(v,f,m)
def loop(c,r,t,m,ax=Z,n=52,start=0,end=T):
 R0=basis(ax);v=[];f=[];c=V(c)
 for i in range(n+1):
  a=start+(end-start)*i/n;D=V((cos(a),sin(a),0))
  for k in range(6):
   v.append(c+R0@((r+t*cos(k*T/6))*D+t*sin(k*T/6)*Z))
   if i:
    j=(i-1)*6+k;l=(i-1)*6+(k+1)%6;f.append((j,j+6,l+6,l))
 add(v,f,m,0,True)
def light(c,col,e,size=1,dest=None,kind='POINT'):
 d=B.data.lights.new(kind if dest is None else 'Key','AREA' if dest is not None else kind)
 d.energy=e;d.color=color(col)
 if dest is not None:d.shape='DISK';d.size=size
 else:d.shadow_soft_size=size
 o=obj('Light '+col,d);o.location=c
 if dest is not None:o.rotation_euler=(V(dest)-V(c)).to_track_quat('-Z','Y').to_euler()
 return o
section('01   •   The chamber')
cam=obj('Lens / Crossing the threshold',B.data.cameras.new('Lens'))
cam.location=(0,-15,2.28);cam.data.lens=29
cam.rotation_euler=(V((0,6,3.53))-cam.location).to_track_quat('-Z','Y').to_euler()
s.camera=cam

# Basalt terraces, each fracture is modelled in world space
def cliff(x,y,z,h,w,d,lean=0):
 r=rot(u(-.08,.08),lean+u(-.07,.07),u(-.22,.22))
 box((x,y,z+h/2),(w,d,h),pick(rock),.048,r,min(.145,w*.14,h*.12))
for side in [-1,1]:
 for lane in range(4):
  for i in range(28):
   y=-8+1.33*i+u(-.45,.45);x=side*(5.65+lane*1.95+u(-.76,.65)+sin(y*.50)*.65+max(y,0)*.225)
   h=[u(.4,2.8),u(2.2,6.6),u(4,10),u(11,19)][lane]
   cliff(x,y,-1,h,u(.87,2.25),u(1.2,2.9),-side*.09)
   if lane in [1,2]:
    cliff(x-side*.47,y,10+u(-4,3),11,u(1.25,2.35),2.3,side*.18)
 for i in range(36):
  x=u(3.8,16)*side;y=u(5,22)
  cliff(x,y,13.5-abs(x)*.34+u(-1,2.5),7,u(.55,2),u(.7,2.3),side*.17)
for row in range(3):
 for i in range(38):
  x=(i-19)*1.17
  cliff(x,15+row*5+u(-2,2),-1,u(1.5,4.4)+row*3.1+row*abs(x)*.32,1.6,1.7)
for i in range(35):
 cliff(u(-20,20),29,0,25,2.2,3)
for i in range(84):
 x=u(-16,16);y=u(7,20)
 tube((x,y,16),(x+u(-1,1),y, u(7,14)+max(0,4-abs(x))),u(.23,.95),pick(rock),5,.024)
flush()
section('02   •   Flooded causeway')
water=mat('Rippled obsidian water','10253c',.62,.108)
bs=water.node_tree.nodes.get('Principled BSDF');bs.inputs['Coat Weight'].default_value=.43;bs.inputs['Coat Roughness'].default_value=.07
def ripple():
 nd=water.node_tree.nodes;L=water.node_tree.links.new
 co=nd.new('ShaderNodeTexCoord');co.location=(-1040,0)
 sc=nd.new('ShaderNodeVectorMath');sc.operation='MULTIPLY';sc.inputs[1].default_value=(.8,3.1,1);sc.location=(-820,0);L(co.outputs['Object'],sc.inputs[0])
 n=nd.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=2.7;n.inputs['Detail'].default_value=3;n.location=(-560,0);L(sc.outputs[0],n.inputs[0])
 b=nd.new('ShaderNodeBump');b.inputs['Strength'].default_value=.38;b.inputs['Distance'].default_value=.016;b.location=(-240,0);L(n.outputs['Fac'],b.inputs['Height']);L(b.outputs[0],bs.inputs['Normal'])
ripple()
section('Pool')
box((0,6,-.25),(65,52,.5),water,0)
flush()
section('Road')
for j in range(12):
 for i in range(-4,4):
  x=i*.94-1.22+j*.18;y=-10.8+j*1.02
  if j>2 and i>0:continue
  if j>3 and (abs(i) > 2 or u(0,1)<.29):continue
  if j>=8 and (abs(i)>1 or u(0,1)<.47):continue
  z=.31+u(-.048,.048)-max(0,j-3)*.052
  if i>=2 or i<=-3:z+=u(-.32,.18)
  box((x,y,z-.32),(.921,.983,.64),pick(road),.033,rot(u(-.04,.04),u(-.035,.035),u(-.03,.03)),.014)
for i in range(115):
 x=u(-7,7);y=u(-8,10)
 if abs(x)<2.75 and y>-.6:continue
 if abs(x)<2.4 and y<-1.2:continue
 size=u(.10,.74);box((x,y,-.07),(size,size*u(.7,1.7),size*u(.3,.95)),pick(road),.022,rot(u(-.3,.3),u(-.25,.25),u(-2,2)),size*.1)
for i in range(165):
 x=u(-4.1,1.75);y=u(-10,-6.55);d=u(.017,.18)
 if x>0.98 or x< -3.5:continue
 box((x,y,.32),(d,d*.8,d*.57),pick(road),.004,rot(0,u(-.5,.5),u(0,6)),.002)
flush()
section('03   •   Orrery | carved limestone & bronze')
O=V((1.40,6.9,5.23))
def rim(a,d=4.35,y=0):return O+V((sin(a)*d,y,cos(a)*d))
def arc(a1,a2,r1,r2,y,depth,m,b=.02,n=5):
 vs=[];fs=[]
 for i in range(n+1):
  a=a1+(a2-a1)*i/n
  for d,l in [(r1,-1),(r2,-1),(r2,1),(r1,1)]:vs.append(rim(a,d,y+l*depth*.5))
  if i:
   for k in range(4):
    j=4*(i-1)+k;l=4*(i-1)+(k+1)%4;fs.append((j,l,l+4,j+4))
 fs.extend([(3,2,1,0),tuple(4*n+j for j in range(4))])
 # cross radial and vertical-depth axes yields negative tangent
 add(vs,[tuple(reversed(f)) for f in fs],m,b)
for i in range(40):
 a=i*T/40;da=pi/40-.004
 if i in [0,1,2,38,39,10,31]:continue
 off=u(-.08,.09)
 if i in [3,37,9,32]:off=u(.14,.38)
 r=rot(0,a,0)
 arc(a-da,a+da,3.94+off,4.89+off+u(-.11,.17),0,1.04,pick(stone),.038)
 arc(a-da,a+da,3.67+off,3.94+off,0,.72,bronze)
 arc(a-da,a+da,3.747+off,3.84+off,-.385,.08,teal,.008)
 arc(a-da,a+da,4.02+off,4.10+off,-.535,.093,brass,.01)
 arc(a-da,a+da,4.23+off,4.68+off,-.534,.055,pick(stone),.014)
 if i%4!=0:
  for dd in [4.25,4.63]:box(rim(a,dd+off,-.595),(.105,.072,.105),gold,.01,r@rot(0,pi/4,0))
  box(rim(a,4.435+off,-.581),(.24,.04,.032),bronze,.006,r)
 else:
  box(rim(a,4.37+off,0),(.61,1.36,1.55),brass,.048,r)
  box(rim(a,4.34+off,-.73),(.45,.23,1.18),bronze,.038,r)
  for j in [-1,1]:box(rim(a+j*.052,4.34+off,-.81),(.058,.15,1.23),gold,.012,r)
  disc(rim(a,4.28+off,-.92),.255,.18,gold,8,Y)
  disc(rim(a,4.28+off,-1.02),.197,.085,iron,8,Y)
  gem(rim(a,4.28+off,-1.08),(.13,.09,.22),teal,r,4)
 for k in range(3):
  box(rim(a+(k-1)*.045,3.63+off,-.33),(.05,.084,.11 if k!=1 else .24),gold,.006,r)
for i in range(72):
 a=u(-1.55,1.55);size=u(.045,.29)
 if abs(a)<.36:continue
 box(rim(a,u(4.95,5.92),u(-.7,1.6)),(size,size*1.32,size*1.7),pick(stone+[brass]),.013,rot(u(0,3),a,u(0,3)))
for i in range(3):
 a=rad((i-1)*17);r=rot(.18,a,.2)
 gem(rim(a,4.48 if i!=1 else 4.92),(.4,.38,.81),gold,r,4)
 gem(rim(a,4.48 if i!=1 else 4.92,-.16),(.29,.33,.59),warm,r,4)
for rad0 in (2.64,2.77,3.34):
 for i in range(8):
  a=i*T/8
  arc(a+.014,a+.71,rad0,rad0+(.022 if rad0<3 else .056),.30,.07,brass if rad0!=2.77 else spark,.004,12)
for i in range(72):
 a=i*T/72
 box(rim(a,2.94,.23),(.033,.05,.26 if i%3==0 else .105),gold if i%3 else teal,.003,rot(0,a,0))
base=V((1.4,6.9,0))
for i,(d,h,m) in enumerate([(4.55,.21,road[0]),(4.15,.44,road[2]),(3.67,.66,stone[2]),(3.40,.85,road[1]),(2.74,1,brass),(2.6,1.1,iron),(1.79,1.34,bronze),(1.54,1.50,brass),(.96,1.72,iron),(.68,1.99,brass)]):
 disc(base+Z*(h-.15),d,.30,m,48,Z,.025)
 if i in (1,3,6,8):loop(base+Z*(h-.069),d,.025,teal if i<=3 else warm)
for i in range(28):
 a=T*i/28;r=rot(0,0,-a)
 box(base+r@V((0,3.99,.34)),(.84,.50,.21),pick(road),.018,r)
 if i%7==0:continue
 box(base+r@V((0,2.96,.878)),(.12,.37,.045),brass,.008,r)
for i in range(8):
 a=T*i/8;aa=rot(0,0,-a)
 box(base+aa@V((0,1.27,1.84)),(.36,.4,.95),bronze,.03,aa@rot(-.43,0,0))
 gem(base+aa@V((0,1.53,2.49)),(.15,.15,.36),warm,aa@rot(-.43,0,0),4)
flush()
section('Heart')
# The heart, hand-cut triangular facets and gilt inclusions
fire=[em('Sunstone '+str(i),c,e) for i,(c,e) in enumerate([('ff6001',.82),('ff9203',2.6),('ffab0b',4),('d64501',.3),('ff6600',1.4),('bf2404',.19)])]
A=O+Z*.15
v=[A+Z*1.68];f=[]
for j,(h,r) in enumerate([(.86,.79),(.18,1.24),(-.32,1.07),(-.97,.61)]):
 for i in range(8):
  a=T*(i+.5*(j%2)+.11)/8
  v.append(A+V((r*sin(a),r*cos(a),h+u(-.15,.15))))
v.append(A-Z*1.94)
for i in range(8):
 k=(i+1)%8;f.extend([(0,k+1,i+1),(33,i+25,k+25)])
 for j in range(3):
  a=1+j*8
  f.extend([(a+i,a+k,a+8+i),(a+k,a+8+k,a+8+i)])
for tri in f:
 verts=[v[i] for i in tri];g=sum(verts,V())/3
 vv=[g+(pt-g)*.964 for pt in verts]
 add(vv,[tuple(range(3))],pick(fire))
 for j in range(3):rod(verts[j],verts[(j+1)%3],.012,sun,5)
gem(A,(1,1,1.51),sun)
for i in range(27):
 a=u(0,T);sz=u(.02,.125)
 gem(rim(a,u(1.55,2.56),u(-.65,1.2)),(sz,sz,sz*2),pick(fire+[gold]),rot(u(-1,1),a,u(0,3)),4)
flush()

section('04   •   The rift | broken scree')
R.seed(664)
for side in [-1,1]:
 for j in range(31):
  x=side*u(4.7,7.8);y=u(-7,5);h=u(.0,3.4)
  if x>0 and y>2:x+=2
  for i in range(R.randint(3,8)):
   d=u(.22,.79)
   cliff(x+u(-.52,.52),y+u(-.44,.44),-.75,h+u(.5,1.28),d,d*1.2,side*u(-.25,.18))
 for i in range(140):
  y=u(-8.5,11);x=side*(u(3.46,5.9)+max(0,y)*.258)
  r=u(.04,.39)
  box((x,y,u(-.08,.08)),(r*1.3,r*1.25,r*1.67),pick(rock),.013,rot(u(-1,1),u(-1,1),u(-1,1)),r*.115)
 for j in range(14):
  y=u(-4,9);x=side*(u(4.6,6.4)+y*.29)
  for i in range(6):
   d=u(.18,.68)
   cliff(x+u(-.8,.8),y, u(4.0,10.2),u(2.3,5.7),d,d*1.48,side*.24)
flush()
section('05   •   Selenite')
def tints(label,colors,power):
 return [em(label+str(i),c,power[i]) for i,c in enumerate(colors)]
tide=tints('Azurite ',['104178','118eba','0beaf9','76ffff'],[.056,.22,.82,2.5])
vio=tints('Iolite ',['321b60','4b2dba','8548f1','d690ff'],[.052,.1,.58,1.7])
def crystal(c,h,w0,r,colors):
 v=[];f=[];m=[]
 a0=u(-1,1)
 for j,(d,hh) in enumerate([(1,0),(.87,.63),(.73,.87),(.029,1)]):
  for i in range(6):
   a=a0+i*T/6
   v.append(c+r@V((cos(a)*w0*d,sin(a)*w0*d,h*(hh+(.043*sin(a) if j==2 else 0)))))
   if j:
    k=(j-1)*6+i;l=(j-1)*6+(i+1)%6
    f.append((k,l,l+6,k+6));m.append(colors[min(3,j-1+int((i%3==1) or u(0,1)>.74))])
    if j==2 and i%3==1:rod(v[k],v[k+6],.006,colors[3],4)
 add(v,f,m,.007)
def cluster(pos,h,t,bright=1):
 c=V(pos)
 for i in range(10):
  a=i*2.4;q=i/10;s0=h*(1-.74*q)*u(.82,1.16)
  p0=c+V((cos(a),sin(a),0))*q*h*.225
  crystal(p0,s0,u(.055,.127)*s0,rot(u(-.15,.15)+q*.88*sin(a),u(-.16,.16)+q*.91*cos(a),0),t)
 if bright:light(c+Z*h*.68,'02deff' if t==tide else '9d46ff',h*h*18*bright,h*.26)
for pos,h,t in [
 ((-5.52,1.16,.52),4.35,tide),((-6.93,4.2,2.36),4.7,vio),((-3.82,4.2,-.25),2.2,tide),
 ((-4.09,-3,.1),1.75,vio),((-4.37,-2.4,2.43),1.4,tide),((-4,-6.25,0),2.19,tide),
 ((6.09,1.54,.24),4.25,vio),((5.12,-.5,-.23),2.2,tide),((4.28,-3,-.21),1.54,vio),((7.3,6,.35),2.87,tide),
 ((3.76,-6.58,-.1),2.24,tide),((2.93,-8.36,-.2),1.65,vio),((-3.64,-8.28,.23),1.12,vio),
 ((-3.28,9,.27),1.72,tide),((5.9,9,0),2.61,tide),((-7.4,8,4.22),3.16,tide),((-2.83,.38,0),.86,vio),((3.2,1.3,0),.56,tide)]:
 cluster(V(pos),h,t)
for i in range(42):
 x=pick([-1,1])*(u(3.25,5.56));y=u(-8,7)
 if y>0 and x>0:x+=y*.32
 cluster((x,y,0),u(.19,.85),pick([tide,vio]),0)
flush()
section('06   •   Frostcaps and luminous reeds')
mint=em('Moon milk','27ffc6',1.2);mauve=em('Mycelium','fd54dd',.67)
gill=em('Silk','80e6ff',.54)
leafM=[mat('Ferns '+str(i),h,.095,.37) for i,h in enumerate(['16696c','125369','37ada2','42347e','253c53'])]
def shroom(pos,h,col):
 p=V(pos);tip=p+V((u(-.2,.2)*h,u(-.2,.2)*h,h))
 tube(p,tip,h*.065,gill,6,h*.037)
 disc(tip,h*.345,h*.046,col,12,Z,0)
 tube(tip,tip+Z*h*.155,h*.35,col,12,h*.197)
 tube(tip+Z*h*.155,tip+Z*h*.205,h*.197,col,12,h*.078)
 loop(tip-Z*h*.017,h*.33,h*.021,ice if col==mint else lilac,n=12)
def bush(pos,h):
 c=V(pos)
 for i in range(16):
  r=rot(0,u(.12,1.44),i*2.401)
  w0=u(.026,.112);l=u(.36,1.13)
  pts=[c+r@(V(v)*h*l) for v in [(0,0,0),(-.14,-w0,.41),(-.14,w0,.41),(-.13,0,.47),(-.11,-w0*.69,.72),(-.11,w0*.69,.72),(.09,0,1)]]
  add(pts,[(0,1,3),(0,3,2),(1,4,3),(3,5,2),(4,6,3),(3,6,5)],pick(leafM))
for x,y,z,h in [(-3.1,-7.2,.39,.55),(-2.86,-8.7,.39,.72),(1.33,-8.98,.17,.52),(2.23,-7.47,.14,0.71),(3.9,-4,.44,.72),(-4.18,-1.37,1.42,.83),(-5.92,3.24,2.31,1.21),(-4.23,2.52,.42,1),(5.38,2.84,.64,.81),(4.35,-1.1,.38,1.26),(-2.63,-3.61,.14,.52)]:
 box((x,y,z-.32),(1.15,.89,.62),pick(rock),.034,rot(0,.08,.22),.032)
 for i in range(7):
  a=i*T/7
  bush((x+.46*cos(a),y+.3*sin(a),z-.09),h*.65)
 for i in range(6):shroom((x+u(-.37,.37),y+u(-.32,.32),z-.058),h*u(.28,1.14),mint if y>0 else mauve)
 light((x,y,z+h*.47),'24ffc2' if y>0 else 'cd47fb',h*h*24,.32)
for i in range(65):
 x=pick([-1,1])*u(3.3,5.5);y=u(-8,3)
 bush((x,y,.04),u(.16,.84))
flush()
section('Motes')
for i in range(470):
 x,y,z=u(-8,8),u(-9,13),u(.08,8.5)
 d=u(.004,.022);gem((x,y,z),(d,d,d*1.31),pick([lilac,teal,sun,spark]),I,4)
for i in range(160):
 a=u(0,T);ra=u(.75,3.54);d=u(.006,.032)
 gem(A+V((ra*cos(a),u(-.8,1.3),ra*sin(a))),(d,d,d*u(1,2.73)),pick([spark,sun]),I,4)
flush()

section('07   •   Wayfarer | temporary costume study')
R.seed(2571)
cloak=mat('Madder red velvet','b5231b',.03,.59,.004,21)
shade=mat('Oxblood folds','701720',.04,.62,.009,13)
scarf=mat('Red silk','e63513',0,.38,.003,14)
trim=mat('Embroidered hem','ec9f36',.41,.41,.003,18)
leather=mat('Cordovan','4b281e',.16,.39,.009,15)
pack=mat('Chestnut','804023',.13,.51,.018,13)
boot=mat('Worn buffalo hide','281e23',.22,.47,.013,15)
linen=mat('Ash canvas','85735b',0,.6,.009,15)
mail=mat('Deep blue mail','183346',.46,.39,.007,15)
white=mat('Antique pearl','e4dcc6',.48,.27,.006,15)
P=V((-1.48,-7.27,.311));F=rot(0,0,-.4)
def H(x,y,z):return P+F@V((x,y,z))
def slab(x,y,z,size,m,b=.012,r=I):box(H(x,y,z),size,m,b,F@r)
def limb(a,b,w1,w2,m,n=9):
 tube(H(*a),H(*b),w1,m,n,w2,.008)
def layer(rings,m,n=16):
 vs=[];fs=[]
 for j,(x,y,z,dx,dy) in enumerate(rings):
  for i in range(n):
   a=T*i/n
   vs.append(H(x+dx*cos(a),y+dy*sin(a),z))
   if j:
    k=(j-1)*n+i;l=(j-1)*n+(i+1)%n
    fs.append((k,l,l+n,k+n))
 fs+=[tuple(reversed(range(n))),tuple(range(len(vs)-n,len(vs)))]
 add(vs,fs,m,0,True)
for side in [-1,1]:
 flush()
 section('LeftLeg' if side<0 else 'RightLeg')
 a=side*.226;d=side*.09
 slab(a,d+.043,.086,(.20,.32,.174),boot,.04,rot(0,0,-side*.18))
 slab(a,d+.043,.034,(.214,.334,.051),iron,.013)
 knee=(a*.84,d+.038,.52)
 limb((a,d,.14),knee,.088,.121,leather)
 limb(knee,(side*.104,0,.951),.113,.146,mail)
 for z,ma in [(.17,brass),(.207,boot),(.412,brass),(.47,boot),(.515,leather)]:
  limb((a*(1-z*.32),d,z),(a*(1-z*.32),d,z+.043),.12,.123,ma)
 slab(a*.91,d-.114,.325,(.106,.048,.188),iron,.016)
 slab(a*.91,d-.136,.328,(.055,.024,.063),gold)
flush()
section('Body')
layer([(0,0,.77,.266,.193),(0,0,1.02,.215,.152),(0,0,1.34,.32,.201),(0,0,1.48,.242,.165)],mail)
layer([(0,0,.92,.251,.183),(0,0,1.035,.241,.18)],leather)
for k in [-1,1]:
 flush()
 section('Belt'+str(k))
 slab(.245*k,-.077,.895,(.145,.173,.202),pack,.031)
 slab(.245*k,-.105,.94,(.159,.189,.087),leather)
 slab(.245*k,-.2,.915,(.046,.012,.043),gold)
 flush()
 section('LeftArm' if k<0 else 'RightArm')
 elb=(k*.389,-.018,1.11);hand=(.595,.131,.976) if k==1 else (-.357,.107,.886)
 limb((.266*k,0,1.42),elb,.129,.106,linen)
 limb(elb,hand,.113,.076,boot)
 for t in [.14,.31,.82]:
  e=V(elb);v=V(hand)-e
  limb(e+t*v,e+(t+.115)*v,.109,.105,brass if t!=.31 else mail)
 slab(*hand,(.139,.167,.175),boot,.042)
 for z,r,ma in [(1.329,.159,brass),(1.373,.165,iron),(1.447,.147,brass),(1.477,.119,gold)]:
  limb((k*.31,0,z),(k*.31,0,z+.067),r,r*.77,ma)
flush()
section('Cape')
# Wind-swept, pleated half-cloak; woven chevrons follow the garment
def cape(t,v):
 width=.305+.34*t
 return H(v*width-.63*t*t,-.182-.282*t-.1*t*sin(6*v+3*t)-.042*cos(10*v+3*t),1.491-1.00*t+.39*t*t*(.26-v)+.046*t*sin(v*9+4*t))
def ribbon(fn,n1,n2,fnm):
 vs=[];fs=[];ms=[]
 for i in range(n1+1):
  for j in range(n2+1):
   vs.append(fn(i/n1,2*j/n2-1))
   if i*j:
    l=i*(n2+1)+j;fs.append((l-n2-2,l-n2-1,l,l-1));ms.append(fnm(i,j))
 add(vs,fs,ms,0,True)
ribbon(cape,44,38,lambda i,j:trim if i in (41,43) or j in (1,38) else shade if i in (42,44) else cloak)
for t in [.64,.717,.786]:
 for j in range(14):
  a=-.57+j*.077;b=a+.077
  rod(cape(t-abs(a)*.29,a)-Y*.014,cape(t-abs(b)*.29,b)-Y*.014,.012,trim,6)
for j in range(8):
 a=j*.222-.87
 gem(cape(.907,a)-Y*.012,(.028,.014,.056),trim,F@rot(0,-.4,0),4)
flush()
section('Hood')
# scarf and hood
layer([(0,0,1.434,.24,.21),(0,0,1.557,.201,.192),(0,.05,1.744,.181,.19)],boot)
layer([(-.024,.015,1.524,.205,.196),(-.032,.015,1.63,.224,.221),(-.04,.032,1.81,.201,.209),(-.069,.024,1.903,.141,.158),(-.086,.018,1.96,.047,.084),(-.108,.006,1.968,.016,.04)],cloak,20)
flush()
section('Flags')
for a in [0,1]:
 col=scarf if a==0 else shade
 def flag(t,v):
  return H(-.12-t*(1.186+a*.32),-.184-.257*t+.088*sin(6*t+a),1.52-.11*a+.122*sin(5.3*t+a)+.22*t*t+v*(.061+.022*t)-.069*t**8*abs(v))
 ribbon(flag,34,7,lambda i,j:trim if j==1 or i in (30,32) else col)
flush()
section('Pack')
for j in range(3):
 loop(H(0,-.01,1.465+j*.051),.261-j*.018,.057,shade if j==0 else scarf,F@rot(0,.1-j*.116,0)@Z,28)
# Field pack
slab(0,-.304,1.16,(.428,.212,.454),leather,.048)
slab(0,-.433,1.18,(.364,.094,.334),pack,.026)
slab(0,-.463,1.236,(.398,.082,.178),leather,.035)
for k in [-1,1]:
 slab(k*.133,-.507,1.173,(.037,.021,.345),boot,.006)
 slab(k*.133,-.52,1.142,(.062,.013,.076),gold,.005)
 slab(k*.133,-.529,1.152,(.033,.013,.05),leather,.004)
 x=k*.233
 limb((x,-.35,1.02),(x,-.35,1.285),.065,.065,bronze)
 slab(x,-.41,1.158,(.055,.02,.15),teal)
 for z in [1.00,1.056,1.238,1.29]:
  limb((x,-.35,z),(x,-.35,z+.026),.078,.078,brass)
disc(H(0,-.53,1.222),.087,.034,brass,12,F@Y,.004)
gem(H(0,-.556,1.222),(.046,.021,.067),teal,F,4)
limb((-.268,-.35,1.39),(.268,-.35,1.39),.076,.076,linen)
for k in [-1,1]:limb((k*.158,-.35,1.39),(k*.199,-.35,1.39),.082,.082,brass)
flush()
section('Pike')
# Electrum pike
hand=H(.595,.131,.976);az=F@V((.69,.18,.75)).normalized()
rod(hand-1.01*az,hand+1.26*az,.03,iron,12)
for d in [-1,-.87,-.13,.12,.83,.894,.997,1.069,1.15]:
 rod(hand+az*d,hand+az*(d+.045),.045,brass if d!=.894 else teal,12)
gem(hand+az*1.374,(.104,.054,.354),white,basis(az),4)
gem(hand+az*1.358-Y*.043,(.052,.033,.295),ice,basis(az),4)
for k in [-1,1]:
 v=basis(az)@X*k
 tube(hand+az*1.045,hand+az*1.16+v*.132,.042,gold,6,.039)
 tube(hand+az*1.16+v*.132,hand+az*1.413+v*.154,.047,gold,6,.004)
light(hand+az*1.42,'40eaff',24,.18)
light(H(-1.86,-1.8,3.23),'ffaf66',186,1.48,H(0,0,1.35))
light(H(.78,1.33,2.4),'ffab58',184,1.1,H(0,0,1.34))
flush()

section('08   •   Hanging gardens')
R.seed(194)
leafB=mat('Nightvine','20515e',.13,.31,.013,4)
for k in [-1,1]:
 for j in range(20):
  x=k*u(3.6,6.1);y=u(-6,-.6)
  if abs(x)/(y+15)<.319:continue
  z=(y+15)*u(.115,.324)+2.4
  if k<0:z+=.51
  q=V((x,y,z))
  r=u(.014,.035)
  for i in range(30):
   prev=q
   q=prev+V((.046*k*sin(i*.63+j)+.023*k,.065*cos(i*.55),.177))
   rod(prev,q,r,leafB,5)
   if u(0,1)>.24:
    a=u(0,T)
    tip=prev+V((cos(a)*.18,sin(a)*.16,-.235))
    g=(prev+tip)*.5
    p0=V((-sin(a),cos(a),0))*u(.036,.117)
    add([prev,g+p0,tip,g-p0,g+Z*.035],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],pick([leafB,leafB,leafM[0],leafM[1]]))
   if i<8 and u(0,1)<.21:
    gem(q,(.022,.022,.059),mint,I,5)
# luminous spores across the water
for j in range(38):
 x=u(-4,4);y=u(-6,2)
 d=u(.011,.057);gem((x,y,.017),(d,d,.021),pick([brass,bronze,spark]),I,4)
for p0 in [(1.4,-3,.007),(.38,-1.65,.007),(1.73,1,.007),(-.15,-4,.008)]:
 for r in [.22,.34,.61]:loop(p0,r,.003,water,start=r*7,end=r*7+2.2)
flush()

section('09   •   Lighting')
light(A-Y*1.8,'ff790c',710,1.1)
light(A-Z*1.65,'ff7615',765,.58)
light((1,12,5),'55bfff',2500,3)
light((-5,3,6.5),'2cf6ff',1450,2)
light((7,3,4),'7194ff',1300,1.5)
light((2,0,10),'ffe3b9',920,6,(1,7,4))
light((1,-4,6),'81aaff',630,5,(-2,-7,1))
light((-9,0,8),'7055ff',3600,3)
light((11,6,9),'9e58ff',3600,2.5)
light((3.46,-5.5,3.2),'64c7ff',125,1.5)
light((-4,15,8),'498eff',5600,3.5)

# Fill the reverse view beyond the original camera. Reuse the same rock strata.
section('Rear')
for i in range(-9,10):
 x=1.28*i
 cliff(x,u(-24,-22),-1,u(14,22),1.84,2.5,.1)
 cliff(x,u(-22,-20.5),-1,u(1,6),1.7,2.2)
 if i%3==0:cluster((x,-19.4,0),u(2,5),tide if i%2 else vio)
 for k in (-1,1):
  cliff(k*u(6,8),i*.61-11,-1,u(7,17),2.6,1.5,k*.08)
 cliff(x,-9,10,6,2.3,19)
light((0,-12,5),'656aff',1800,2)
flush()

# Export evaluated geometry and bake per-corner diffuse light and contact visibility.
import numpy as np, struct
from mathutils.bvhtree import BVHTree
objects=[o for o in s.objects if o.type=='MESH']
lights=[(np.array(o.location),np.array(o.data.color)*o.data.energy/(4*pi*pi),
         o.data.size*.45 if o.data.type=='AREA' else o.data.shadow_soft_size)
        for o in s.objects if o.type=='LIGHT' and o.users_collection[0].name!='Pike']
hero={'Body','Belt1','Belt-1','LeftLeg','RightLeg','LeftArm','RightArm','Hood','Pack','Flags','Cape','Pike'}
points=[];faces=[]
for o in objects:
 k=o.users_collection[0].name
 if k[:2] in ('01','03','04','06') or k in ('Road','Rear'):
  b=len(points)
  points.extend(v.co.copy() for v in o.data.vertices)
  faces.extend(tuple(i+b for i in f.vertices) for f in o.data.polygons)
tree=BVHTree.FromPolygons(points,faces)
def properties(m):
 b=m.node_tree.nodes.get('Principled BSDF')
 def get(k):return b.inputs[k].default_value
 scales=[n.inputs['Scale'].default_value for n in m.node_tree.nodes if n.type=='TEX_NOISE']
 emiss=get('Emission Strength') if (b.inputs['Emission Color'].is_linked or sum(get('Emission Color')[:3])>0) else 0.
 mode=1 if m.name.startswith(('Azurite','Iolite','Silk','Mycelium','Moon milk')) else 2 if m.name.startswith('Sunstone') else 0
 return [*m.diffuse_color[:3],emiss,get('Metallic'),min(scales or [0.]),get('Roughness'),mode]
def illuminate(pos,nrm,k):
 count=len(pos)
 if k in hero or k in ('Pool','Motes'):return np.ones((count,4))
 vis=np.ones(count)
 if k[:2] in ('01','03','04','06') or k in ('Road','Rear'):
  cells=np.column_stack((np.round(pos*7),np.round(nrm*1.7))).astype(np.int32)
  _,si,reverse=np.unique(cells,axis=0,return_index=True,return_inverse=True)
  occ=[]
  for a in si:
   no=V(nrm[a]);p=V(pos[a])+no*.036
   tangent=no.orthogonal().normalized();cross=no.cross(tangent)
   dark=0.
   for dd in [no,no+tangent*1.55,no-tangent*1.55,no+cross*1.55,no-cross*1.55]:
    hit=tree.ray_cast(p,dd.normalized(),1.6)[3]
    if hit is not None:dark+=.177*(1-hit/1.6)
   occ.append(1.-dark)
  vis=np.asarray(occ)[reverse.ravel()]
 lum=np.array([.064,.098,.23])[None,:]*(.68+.32*nrm[:,2:3])
 for loc,col,sz in lights:
  delta=loc-pos
  r2=np.sum(delta*delta,axis=1)
  ldot=np.sum(delta*nrm,axis=1)/np.sqrt(r2+.0001)
  factor=(np.maximum(0,ldot)*.89+.11)/(r2+sz*sz+.03)
  lum+=factor[:,None]*col
 return np.column_stack((lum*vis[:,None],vis))
deps=B.context.evaluated_depsgraph_get()
def field(arr,prop,cols,typ=np.float32):
 out=np.empty((len(arr),cols),dtype=typ);arr.foreach_get(prop,out.ravel());return out
with open(os.path.join(dst,'Chamber.bytes'),'wb') as file:
 file.write(struct.pack('<II',202012,len(objects)))
 for o in objects:
  k=o.users_collection[0].name.split(' ')[0]
  m=o.evaluated_get(deps).to_mesh()
  m.calc_loop_triangles()
  v=field(m.vertices,'co',3)
  li=field(m.loops,'vertex_index',1,np.int32).ravel()
  face=field(m.loop_triangles,'loops',3,np.int32)
  normal=field(m.corner_normals,'vector',3)
  mi=np.repeat(field(m.polygons,'material_index',1,np.int32).ravel(),field(m.polygons,'loop_total',1,np.int32).ravel())
  keys=np.column_stack((li,np.round(normal*2048).astype(np.int32),mi))
  _,idx,inv=np.unique(keys,axis=0,return_index=True,return_inverse=True)
  pos=v[li[idx]];nrm=normal[idx]
  lightmap=illuminate(pos,nrm,k)
  matdata=np.array([properties(mat0) for mat0 in m.materials])[mi[idx]]
  a=np.column_stack((pos[:,[0,2,1]],nrm[:,[0,2,1]],matdata[:,:4],lightmap,matdata[:,4:]))
  assert np.isfinite(a).all()
  code=k.encode('ascii')
  file.write(struct.pack('<B',len(code))+code+struct.pack('<II',len(a),face.size))
  file.write(a.astype('<f4').tobytes())
  file.write(inv.ravel()[face].astype('<i4').tobytes())
  print('export',k,len(a),face.size,flush=True)
  o.evaluated_get(deps).to_mesh_clear()
