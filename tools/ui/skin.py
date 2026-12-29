#!/usr/bin/env python3
"""Draws the flat furniture of the interface (brass plates, enamel plaques, paper, felt recesses, small tools) from plain maths:
a signed distance gives a height, the height gives a normal, the normal is lit by a small workshop window. Run: python tools/ui/skin.py
Needs numpy, scipy, pillow. Writes unity/Assets/Resources/ui/skin/*.png"""
import numpy as np, os, sys
from PIL import Image
from scipy.ndimage import gaussian_filter as gf, zoom
O=os.path.join(os.path.dirname(__file__),'../../unity/Assets/Resources/ui/skin'); os.makedirs(O,exist_ok=True)
only=set(sys.argv[1:]); SS=2
def grid(w,h): y,x=np.mgrid[0:h*SS,0:w*SS]; return (x+.5)/SS-w/2,(y+.5)/SS-h/2      # px, centre 0, y down
def sm(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def mix(a,b,t): return a+(b-a)*t
def col(h): return np.array([int(h[i:i+2],16)/255 for i in (0,2,4)])
def rng(s): return np.random.default_rng(s)
def noise(h,w,sy,sx,s=1): n=gf(rng(s).standard_normal((h,w)),(sy,sx),mode='wrap'); return n/n.std()
def box(x,y,w,h,r=0): qx,qy=abs(x)-w/2+r,abs(y)-h/2+r; return np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r
def plaque(x,y,w,h,r): return np.maximum(box(x,y,w,h),r-np.hypot(abs(x)-w/2,abs(y)-h/2))         # corners bitten out, like an engraved plate
def cham(x,y,w,h,c): return np.maximum(box(x,y,w,h),(abs(x)-w/2+abs(y)-h/2+c)*.7071)
def circ(x,y,r): return np.hypot(x,y)-r
def seg(x,y,ax,ay,bx,by,r): px,py,dx,dy=x-ax,y-ay,bx-ax,by-ay; t=np.clip((px*dx+py*dy)/(dx*dx+dy*dy),0,1); return np.hypot(px-dx*t,py-dy*t)-r
def normal(H,k=1.): gy,gx=np.gradient(H*SS); n=np.stack([-gx*k,-gy*k,np.ones_like(H)],-1); return n/np.linalg.norm(n,axis=-1,keepdims=True)
L=np.array([-.45,-.72,.53]); L/=np.linalg.norm(L)
def brass(H,seed=1,tone=1.,brush=.05,warm=0.):
  n=normal(H); h,w=H.shape; b=noise(h,w,.6*SS,26*SS,seed)*brush; n=n+np.stack([0*b,b,0*b],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True)
  d=n@L; r=2*n[...,2:3]*n-np.array([0,0,1.]); win=np.exp(-((r[...,0]+.55)**2/.16+(r[...,1]+.62)**2/.06)); floor=np.exp(-((r[...,1]-.75)**2/.05))
  v=.30+.42*np.clip(d,-.4,1)+.10*noise(h,w,40*SS,40*SS,seed+5)*.4+.55*win+.12*floor; v*=tone; v=np.clip(v,0,1.25)
  ks=[0,.28,.52,.75,1.0,1.25]; cs=[col('1c0f05'),col('5a3a14'),col('a67a34'),col('d3ab5a'),col('f6dd9a'),col('fff6d8')]
  return np.stack([np.interp(v,ks,[c[i] for c in cs]) for i in range(3)],-1)*(1+warm*np.array([.04,0,-.06]))
def save(name,rgb,a):
  if only and name not in only: return
  rgb=np.clip(rgb,0,1); im=np.concatenate([rgb*a[...,None],a[...,None]],-1); h,w=a.shape; im=im.reshape(h//SS,SS,w//SS,SS,4).mean((1,3)); al=im[...,3:]; c=im[...,:3]/np.maximum(al,1e-4)
  c=np.where(al>.004,c,rgb.reshape(h//SS,SS,w//SS,SS,3).mean((1,3))); c+=(rng(3).random(c.shape)-.5)/255
  Image.fromarray((np.clip(np.concatenate([c,al],-1),0,1)*255+.5).astype('uint8')).save(f'{O}/{name}.png'); print(name,w//SS,h//SS)
def cov(d): return np.clip(.5-d*SS,0,1)
def over(rgb,a,rgb2,a2): A=a2+a*(1-a2); return (rgb2*a2[...,None]+rgb*(a*(1-a2))[...,None])/np.maximum(A,1e-5)[...,None],A
def shadow(d,blur,k,dy): s=gf(cov(d),blur*SS); return np.roll(s,int(dy*SS),0)*k
ink=lambda x,c:np.broadcast_to(col(c),x.shape+(3,)).copy()

# --- plates
def plate(name,W,Hh,shape,bev,line,seed,tone=1.,screws=False,sh=True):
  x,y=grid(W,Hh); d=shape(x,y); H=bev*np.sqrt(np.clip(1-np.clip(1+d/bev,0,1)**2,0,1))
  if line: H-=1.5*np.exp(-((d+line)/1.3)**2)
  if screws:
    for sx in (-1,1):
      for sy in (-1,1):
        cx,cy=x-sx*(W/2-34),y-sy*(Hh/2-34); r=np.hypot(cx,cy); H=np.where(r<11.5,3.4*np.sqrt(np.clip(1-(r/13)**2,0,1)),H); H-=2.2*np.exp(-((r-11.5)/1.1)**2); an=.6*sx+1.1*sy; H-=np.where(r<9.5,2.4*np.exp(-((cx*np.sin(an)-cy*np.cos(an))/1.2)**4),0)
  c=brass(H,seed,tone); ao=gf(H,3*SS); c*=(1-.10*np.clip(ao-H,0,2))[...,None]; a=cov(d)
  if sh: c,a=over(ink(x,'070402'),shadow(d,5,.55,4),c,a)
  save(name,c,a)
plate('plate',256,256,lambda x,y:plaque(x,y,236,236,14),7,15,1,.86,True)
plate('strip',256,128,lambda x,y:plaque(x,y,240,112,9),5,10,2,.9)
plate('tab',128,128,lambda x,y:np.maximum(cham(x,y-20,120,160,24),box(x,y,120,120)),5,0,3,.62)
plate('tab_on',128,128,lambda x,y:np.maximum(cham(x,y-20,120,160,24),box(x,y,120,120)),5,0,3,1.02)
# --- enamel: brass rim, glass colour in the well
def enamel(name,W,Hh,shape,c0,c1,rim=6,seed=4,sh=True,dish=0.):
  x,y=grid(W,Hh); d=shape(x,y); R=rim/2; H=np.where(d>-rim,np.sqrt(np.clip(R*R-(d+R)**2,0,None))*1.5,0.); c=brass(H,seed,.95,.02); i=d+rim; e=cov(i)
  h,w=x.shape; g=np.clip(y/(Hh)+.5,0,1)[...,None]; E=mix(col(c1),col(c0),g)*(1+.035*noise(h,w,10*SS,14*SS,seed+2)[...,None]); dome=np.sqrt(np.clip(-i/9,0,1)); n=normal(5*dome+dish*np.hypot(x,y)*.02)
  spec=np.clip(n@L,0,1)**18; E=E*(.80+.20*dome[...,None])+.55*spec[...,None]*np.exp(-((-i-3)/4)**2)[...,None]; E+=(.10*np.exp(-((y/Hh+.30)/.13)**2)*sm(0,14,-i))[...,None]
  cr=abs(noise(h,w,7*SS,7*SS,seed+9)); E*=(1-.10*np.exp(-(cr/.012)**2))[...,None]; E*=(1-.45*np.exp(-(np.clip(-i,0,None)/3.)))[...,None]
  c=c*(1-e[...,None])+E*e[...,None]; a=cov(d)
  if sh: c,a=over(ink(x,'050302'),shadow(d,4,.6,3),c,a)
  save(name,c,a)
pl=lambda x,y:plaque(x,y,118,118,13)
for n,a,b in (('cream','cdbd92','f6ecca'),('green','0f3a2c','2f7358'),('red','5e130c','ad3522'),('blue','10294a','2d5f92'),('black','0c0b0c','35302c'),('dull','4a4436','6a6350')): enamel('btn_'+n,128,128,pl,a,b)
for n,a,b in (('black','0b0a0b','37322e'),('cream','cdbd92','f6ecca'),('green','0f3a2c','2f7358')): enamel('round_'+n,128,128,lambda x,y:circ(x,y,58),a,b,7)
for n,a,b in (('fair','c79a3a','f0d17c'),('harbour','143c5c','3f86ad'),('winter','8fa9b8','e4eef2'),('lantern','8c3513','e08a3a'),('road','4a1226','98304e'),('morning','2d6b52','8fc29a')): enamel('mode_'+n,256,256,lambda x,y:circ(x,y,116),a,b,11,6,True)
# --- paper
def paper(h,w,seed,base='efe2c0'):
  f=noise(h,w,1.2,1.2,seed)*.010+noise(h,w,2.5,9,seed+1)*.012+noise(h,w,60,60,seed+2)*.022; c=col(base)*(1+f[...,None]); sp=noise(h,w,2.2,2.2,seed+4)>3.6; return c*(1-.22*gf(sp.astype(float),1.2)[...,None])
def label(name,W,Hh,shape,seed,base,hole=False):
  x,y=grid(W,Hh); h,w=x.shape; d=shape(x,y)+noise(h,w,3*SS,3*SS,seed)*.35; c=paper(h,w,seed,base); c*=(1-.20*np.exp(d/9)*sm(-40,0,d))[...,None]; c+=.10*np.exp(-((d+1.6)/1.2)**2)[...,None]*(y<0)[...,None]
  a=cov(d); c,a=over(ink(x,'0a0603'),shadow(d,5,.5,4),c,a); save(name,c,a)
label('label',256,256,lambda x,y:cham(x,y,232,232,20),11,'efe2c0'); label('sheet',512,512,lambda x,y:box(x,y,484,484,3),21,'f1e6c8'); label('card',256,256,lambda x,y:box(x,y,234,234,5),31,'e6d6ae')
# --- felt recess: a hole cut in the baize
def recess(name,shape,W=256,Hh=256):
  x,y=grid(W,Hh); d=shape(x,y); h,w=x.shape; f=1+.10*noise(h,w,1.1,1.1,5)+.05*noise(h,w,3,3,6); c=col('0b2219')*f[...,None]; m=cov(d); sh=np.roll(np.roll(gf(1-m,10*SS),9*SS,0),5*SS,1); c=c*(1-.93*np.clip(sh*1.5,0,1))[...,None]
  lip=np.exp(-((d-1.5)/2.)**2)*np.clip(normal(-np.clip(d,-6,6))@np.array([-.5,-.8,.1]),0,1); a=np.maximum(m*.96,lip*.55); c=np.where((d>0)[...,None],col('8fc29a')*.75,c); save(name,c,a)
recess('recess',lambda x,y:box(x,y,240,240,16))
# --- cloth and wood to tile (used only when the workshop ones are missing)
h=w=256*SS; f=noise(h,w,1.0,1.0,7)*.10+noise(h,w,1,5,8)*.06+noise(h,w,5,1,9)*.06+noise(h,w,50,50,10)*.05; save('felt',col('1f5a42')*(1+f[...,None]),np.ones((h,w)))
g=noise(h,w,1.2,90,12)*.5+noise(h,w,5,160,13)*.6; save('wood',np.clip(mix(col('3a1d0d'),col('6e3b1a'),(.5+.22*g)[...,None])*(1-.10*(noise(h,w,.8,14,14)>1.6))[...,None],0,1),np.ones((h,w)))
# --- small things: white masks (tinted in the style sheet) and little brass tools
def mask(name,d,s=128): save(name,np.ones(d.shape+(3,)),cov(d))
x,y=grid(128,128)
r=np.hypot(x,y); an=np.arctan2(y,x)
star=lambda x,y,R,k=.5:(np.power(abs(x)/R,k)+np.power(abs(y)/R,k)-1)*R*.35
mask('i_glint',np.minimum(star(x,y,60),star((x-y)*.7071,(x+y)*.7071,26)))
teeth=np.clip(np.cos(an*9)*3.2,-1,1)*5; mask('i_cog',np.maximum(np.maximum(r-47-teeth,17-r),-np.maximum(np.maximum(r-36,26-r),-np.ones_like(r)*99)*0+r-60))
mask('i_close',np.minimum(seg(x,y,-34,-34,34,34,6),seg(x,y,-34,34,34,-34,6))); mask('i_next',np.minimum(seg(x,y,-16,-36,20,0,6.5),seg(x,y,-16,36,20,0,6.5))); mask('i_tick',np.minimum(seg(x,y,-40,4,-12,34,7),seg(x,y,-12,34,42,-36,6)))
mask('i_play',np.maximum(np.maximum(-x-26,(x*.5+abs(y)*.866-18)),x-60)); mask('i_stop',box(x,y,64,64,5)); mask('i_plus',np.minimum(seg(x,y,-36,0,36,0,7),seg(x,y,0,-36,0,36,7))); mask('i_eye',np.minimum(abs(np.maximum(np.hypot(x,y+42)-70,np.hypot(x,y-42)-70))-5,r-15)); mask('i_dot',r-30)
note=np.minimum(np.hypot((x+18)*.9-(y-38)*.2,(y-38)*1.15)-19,np.minimum(seg(x,y,0,36,0,-46,4.5),seg(x,y,0,-44,30,-20,8)-2)); mask('i_note',note)
post=np.minimum(abs(box(x,y,108,76,4))-3.5,np.minimum(abs(box(x-34,y+16,20,24))-2.2,np.minimum(seg(x,y,4,-28,4,28,2),np.minimum(seg(x,y,16,12,42,12,2),seg(x,y,16,23,42,23,2))))); mask('i_post',post)
book=np.minimum(np.minimum(abs(box(x-25,y,50,78,5)),abs(box(x+25,y,50,78,5)))-3.4,np.minimum(seg(x,y,-38,-18,-12,-18,2),np.minimum(seg(x,y,-38,0,-12,0,2),seg(x,y,12,-18,38,-18,2)))); mask('i_book',book)
let=np.minimum(abs(box(x,y,104,72,3))-3.5,np.minimum(seg(x,y,-50,-34,0,8,3),seg(x,y,50,-34,0,8,3))); mask('i_letter',let)
cy=np.minimum(np.minimum(abs(box(x,y,96,54,4))-3.5,np.hypot((x-48)*2.2,y)-27),np.minimum.reduce([np.hypot(x-a,y-b)-3.6 for a,b in ((-34,-12),(-22,6),(-10,-4),(2,14),(10,-14),(22,2),(-28,16))])); mask('i_cyl',cy)
def tool(name,d,H,tone=1.,W=None,seed=8,sh=True):
  X=d.shape[1]//SS; c=brass(H,seed,tone,.03); a=cov(d)
  if sh: c,a=over(np.broadcast_to(col('060302'),c.shape).copy(),shadow(d,3,.6,3),c,a)
  save(name,c,a)
def rnd(d,b): return b*np.sqrt(np.clip(1-np.clip(1+d/b,0,1)**2,0,1))
# the winding key: two wings, a stem, a square foot
wing=np.maximum(np.minimum(np.hypot((x-29)*.86,y+22)-27,np.hypot((x+29)*.86,y+22)-27),-np.minimum(np.hypot((x-32)*.9,y+22)-12,np.hypot((x+32)*.9,y+22)-12)); stem=np.minimum(seg(x,y,0,-28,0,48,7),np.minimum(box(x,y-46,22,12,2),box(x,y-6,20,8,3)))
kd=np.minimum(wing,stem); tool('key',kd,rnd(kd,7),1.05)
hk=np.minimum(np.minimum(seg(x,y,0,-50,0,2,6),np.maximum(abs(np.hypot(x-16,y-6)-16)-6,-(y-6))),np.minimum(np.hypot(x-32,y-2)-8,abs(np.hypot(x,y+46)-9)-4)); tool('hook',hk,rnd(hk,6))
wx,wy=grid(256,128); hd=np.maximum(np.hypot(wx/1.5,(wy+34))-66,-(wy+34)); hd=np.minimum(hd,box(wx,wy+38,216,20,4)); hh=rnd(hd,16)+np.where(wy>-28,8*np.clip(1-abs(wy+4)/40,0,1),0); 
for sx in (-1,1): rr=np.hypot(wx-sx*96,wy+38); hh=np.where(rr<7,3+4*np.sqrt(np.clip(1-(rr/8)**2,0,1)),hh)
tool('handle',hd,hh,1.0)
# the cylinder of a music box, lying down
cx,cyy=grid(512,256); cd=box(cx,cyy,470,190,6); vv=np.clip(cyy/95,-1,1); nz=np.sqrt(1-vv**2*.98); H=95*nz; 
c=brass(H*.55,15,1.,.02); lines=np.exp(-((((cx+235)%47)-23.5)/.8)**2)*.18; c*=(1-lines)[...,None]; endc=sm(214,222,abs(cx)); c*=(1-.35*endc*(.5+.5*np.sin(abs(cx)*.9)))[...,None]; a=cov(cd); c,a=over(np.broadcast_to(col('060302'),c.shape).copy(),shadow(cd,8,.7,8),c,a); save('cylinder',c,a)
# soft dark: behind scenes and under things
save('dim',ink(x,'060305'),sm(20,92,r)*.55+.42); save('glow',np.ones(x.shape+(3,)),np.clip(1-r/62,0,1)**2.2)
dd=box(x,y,64,64,8); save('soft',np.ones(x.shape+(3,)),gf(cov(dd),12*SS))
st=np.minimum(abs(circ(x,y,50))-3,abs(circ(x,y,41))-1.6); tk=np.minimum(seg(x,y,-20,2,-6,17,5),seg(x,y,-6,17,22,-18,4.5)); wear=(noise(*x.shape,2.5,2.5,41)>-1.25)*1.; save('stamp',np.ones(x.shape+(3,)),cov(np.minimum(st,tk))*(.35+.65*wear)*(.8+.2*np.clip(noise(*x.shape,8,8,42),-1,1)))
