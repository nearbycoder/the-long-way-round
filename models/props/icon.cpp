// The game icon, traced by hand: a brass sun in a glass dish, one comet on one bent wire. Built and run by models/props/icon.sh
// icon <out> <size> <samples> <0 all, 1 sun wire and comet only, 2 dish only> [span]: writes out.ppm (picture), out.pgm (alpha), out.pfm (before the glow)
#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <thread>
#include <vector>
#include <atomic>
#include <string>
#include <algorithm>
using namespace std; typedef float F;
struct V{F x,y,z;}; static inline V v(F a,F b,F c){return{a,b,c};} static inline V operator+(V a,V b){return{a.x+b.x,a.y+b.y,a.z+b.z};} static inline V operator-(V a,V b){return{a.x-b.x,a.y-b.y,a.z-b.z};} static inline V operator*(V a,F k){return{a.x*k,a.y*k,a.z*k};} static inline V operator*(V a,V b){return{a.x*b.x,a.y*b.y,a.z*b.z};}
static inline F dot(V a,V b){return a.x*b.x+a.y*b.y+a.z*b.z;} static inline F len(V a){return sqrtf(dot(a,a));} static inline V nor(V a){return a*(1/len(a));} static inline V cross(V a,V b){return{a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x};}
static inline F cl(F x,F a,F b){return x<a?a:x>b?b:x;} static inline F ss(F a,F b,F x){F t=cl((x-a)/(b-a),0,1);return t*t*(3-2*t);} static inline V mix(V a,V b,F t){return a+(b-a)*t;} static inline F mixf(F a,F b,F t){return a+(b-a)*t;}
struct R{unsigned s; F f(){s^=s<<13;s^=s>>17;s^=s<<5;return (s&0xffffff)/16777216.f;}};
static F h3(int x,int y,int z){unsigned h=x*374761393u+y*668265263u+z*2147483647u*3u;h=(h^(h>>13))*1274126177u;return ((h^(h>>16))&0xffff)/65535.f;}
static F n3(V p){F fx=floorf(p.x),fy=floorf(p.y),fz=floorf(p.z);int X=fx,Y=fy,Z=fz;F a=p.x-fx,b=p.y-fy,c=p.z-fz;a=a*a*(3-2*a);b=b*b*(3-2*b);c=c*c*(3-2*c);auto L=[&](int k){return mixf(mixf(h3(X,Y,Z+k),h3(X+1,Y,Z+k),a),mixf(h3(X,Y+1,Z+k),h3(X+1,Y+1,Z+k),a),b);};return mixf(L(0),L(1),c);}
static F fb(V p,int o){F s=0,a=.5;for(int i=0;i<o;i++){s+=a*n3(p);p=p*2.03f+v(7.1,3.3,9.7);a*=.5;}return s;}
int MODE=0; const V SUN=v(-.165,-.125,.02); const F EA=.70,EB=.575,CX=.030,CY=.020,CO=.777,SI=.629; const F HEAD=-40*.0174533f;
static V loopAt(F a){F x=cosf(a)*EA,y=sinf(a)*EB;return v(CX+x*CO-y*SI,CY+x*SI+y*CO,.10f+.05f*cosf(a));}
// nearest angle on the wire
static F wireA(V p){F x=p.x-CX,y=p.y-CY;F X=x*CO+y*SI,Y=-x*SI+y*CO;F px=fabsf(X),py=fabsf(Y),tx=.7071f,ty=.7071f;for(int i=0;i<4;i++){F ex=(EA*EA-EB*EB)*tx*tx*tx/EA,ey=(EB*EB-EA*EA)*ty*ty*ty/EB;F rx=EA*tx-ex,ry=EB*ty-ey,qx=px-ex,qy=py-ey;F r=sqrtf(rx*rx+ry*ry),q=sqrtf(qx*qx+qy*qy)+1e-6f;tx=cl((qx*r/q+ex)/EA,0,1);ty=cl((qy*r/q+ey)/EB,0,1);F t=sqrtf(tx*tx+ty*ty)+1e-9f;tx/=t;ty/=t;}return atan2f(copysignf(ty,Y),copysignf(tx,X));}
static F tailT(F a){F d=a-HEAD;while(d<0)d+=6.2831853f;while(d>6.2831853f)d-=6.2831853f;return d/(172*.0174533f);}
struct H{F d;int m;F t;};
static F bowl(F r){F k=r/.91f;return -.33f+.33f*powf(k,2.3f);}
static H map(V p){H h{1e9,0,0};auto U=[&](F d,int m,F t=0){if(d<h.d)h={d,m,t};};
 F r=sqrtf(p.x*p.x+p.y*p.y);
 if(MODE!=1){U((p.z+.62f)*.9f,1); if(r<.93f)U((p.z-bowl(min(r,.91f)))*.72f,2);else U(max(r-.96f,p.z+.02f),1); F a=r-.955f,b=p.z-.005f;U(sqrtf(a*a+b*b)-.056f,3);U(max(fabsf(a)-.056f,max(p.z-.0f,-.62f-p.z)),3);}
 if(MODE!=2){V q=p-SUN;F l=len(q);if(l>.62f)U(l-.50f,9);else{U(l-.275f,4);F rr=sqrtf(q.x*q.x+q.y*q.y);F a=rr-.312f;U(sqrtf(a*a+q.z*q.z)-.034f,3);
   F an=atan2f(q.y,q.x)-.26f;F k=roundf(an/.5235988f);an-=k*.5235988f;F far=(int(k)&1)?.415f:.465f;F px=rr*cosf(an),py=rr*sinf(an);F u=cl((px-.32f)/(far-.32f),0,1);F w=mixf(.055f,.005f,u);F dx=px-mixf(.32f,far,u);U((sqrtf(dx*dx+py*py+q.z*q.z)-w)*.86f,3);}
  F x=p.x-CX,y=p.y-CY;F X=(x*CO+y*SI)/EA,Y=(-x*SI+y*CO)/EB;F e=sqrtf(X*X+Y*Y);F bd=max(fabsf(e-1)*EB*.9f,fabsf(p.z-.1f)-.05f)-.20f;
  if(bd>.06f)U(bd,9);else{F a=wireA(p);V c=loopAt(a);V dd=p-c;F dl=len(dd);U((dl-.034f)*.95f,5);F t=tailT(a);if(t<1){V tg=nor(loopAt(a+.01f)-c);V sd=cross(tg,v(0,0,1));F su=dot(dd,sd),sv=dd.z-.03f;F phi=atan2f(sv*1.6f,su);F st=n3(v(phi*3.2f+20,t*2.2f,3));F st2=n3(v(phi*8.f+50,t*4.f,8));F w=.128f*powf(1-t,.62f)*(1-.55f*t*st-.30f*t*st2)+.002f;F ell=sqrtf(su*su+sv*sv*2.6f);U((ell-w)*.55f,6,t);}
   V hc=loopAt(HEAD)+v(0,0,.05);V hq=p-hc;F hl=len(hq);if(hl<.30f){F n=fb(hq*9.f+v(4,2,1),3)-.45f;F cr=fabsf(n3(hq*6.f+v(9,9,9))-.5f);U((hl-.165f-n*.075f+max(0.f,.06f-cr)*.18f)*.7f,7);}else U(hl-.22f,9);}
 }return h;}
static V nrm(V p){const F e=.0012f;V k1=v(1,-1,-1),k2=v(-1,-1,1),k3=v(-1,1,-1),k4=v(1,1,1);return nor(k1*map(p+k1*e).d+k2*map(p+k2*e).d+k3*map(p+k3*e).d+k4*map(p+k4*e).d);}
static bool march(V o,V d,F mx,F&t,H&h){for(int i=0;i<150;i++){V p=o+d*t;if(p.z>.55f&&d.z>=0)return false;h=map(p);if(h.d<.0009f&&h.m!=9)return true;t+=max(h.d,.0009f);if(t>mx)return false;}return h.m!=9&&h.d<.01f;}
static F box(V d,V c,V u,F w,F hh){c=nor(c);V r=nor(cross(u,c));V up=cross(c,r);F k=dot(d,c);if(k<=0)return 0;F a=dot(d,r)/k,b=dot(d,up)/k;return (1-ss(w*.8f,w,fabsf(a)))*(1-ss(hh*.8f,hh,fabsf(b)));}
static V env(V d){V c=mix(v(.010,.016,.020),v(.05,.09,.11),ss(-.2f,1.f,d.y));c=c+v(1.0,.9,.76)*(6.5f*box(d,v(-.62,.86,.62),v(0,1,0),.34,.26));c=c+v(.30,.72,1.0)*(2.4f*box(d,v(1,-.35,.42),v(0,1,0),.12,.8));c=c+v(1.,.86,.66)*(1.5f*box(d,v(.05,.42,1),v(0,1,0),.55,.13));c=c+v(1.,.62,.3)*(.9f*box(d,v(-.5,-.9,.4),v(0,1,0),.5,.10));return c;}
static V sunCol(V q){V n=nor(q);F a=fb(n*4.2f+v(3,1,7),5),g=fb(n*11.f+v(1,8,2),4);F k=cl(.10f+1.25f*a*.95f+.55f*(g-.45f),0,1);F lim=.62f+.38f*powf(cl(n.z,0,1),.55f);F e=powf(cl(n.z,0,1),.8f);return v(2.6,1.02*(.35f+.65f*k)*(.55f+.45f*e),.20f*k*k*e)*((.55f+.75f*k)*(.72f+.40f*e));}
static V cosd(V n,R&r){F a=r.f()*6.2831853f,b=r.f()*2-1;F s=sqrtf(1-b*b);return nor(n+v(cosf(a)*s,sinf(a)*s,b)*.999f);}
static V rough(V d,V n,F al,R&r){for(int i=0;i<4;i++){V h;{F a=r.f()*6.2831853f,u=r.f();F t=al*sqrtf(u/(1-u*.98f));V t1=nor(fabsf(n.z)<.9f?cross(n,v(0,0,1)):cross(n,v(1,0,0)));V t2=cross(n,t1);h=nor(n+t1*(cosf(a)*t)+t2*(sinf(a)*t));}V o=d-h*(2*dot(d,h));if(dot(o,n)>0)return o;}return n;}
static V trace(V o,V d,R&r,F&alpha){V L=v(0,0,0),T=v(1,1,1);alpha=0;for(int b=0;b<5;b++){F t=0;H h;if(b){o=o+d*.004f;}if(!march(o,d,b?4.f:12.f,t,h)){if(b){V e=T*env(d);F m=max(e.x,max(e.y,e.z));if(m>2.6f)e=e*(2.6f/m);L=L+e;}break;}if(!b)alpha=1;V p=o+d*t,n=nrm(p);F ao=1;
  if(h.m==4){L=L+T*sunCol(p-SUN);break;}
  if(h.m==6){F u=h.t;V c=loopAt(wireA(p));V dd=p-c;V tg=nor(loopAt(wireA(p)+.01f)-c);V sd=cross(tg,v(0,0,1));F phi=atan2f((dd.z-.03f)*1.6f,dot(dd,sd));F st=n3(v(phi*3.2f+20,u*2.2f,3)),s2=n3(v(phi*14.f+50,u*5.f,8));F a=powf(1-u,2.3f);F edge=cl(1-dot(dd,dd)/(.128f*.128f*powf(1-min(u,.99f),1.24f)+1e-5f),0,1);F f=(.35f+.75f*st+.75f*(s2-.42f))*(.62f+.55f*edge);V e=mix(mix(v(.006,.05,.30),v(.015,.36,.95),ss(1.f,.45f,u)),v(.75,1.45,1.70),powf(1-u,4.f))*f;L=L+T*e;T=T*v(.05,.10,.14);d=rough(d,n,.3f,r);o=p;continue;}
  if(h.m==7){V q=p-loopAt(HEAD);F k=fb(q*14.f,3);L=L+T*mix(v(.50,1.15,1.45),v(1.45,1.75,1.75),ss(.30,.62,k));F fr=.06f+.94f*powf(1-max(0.f,-dot(d,n)),5);if(r.f()<.35f+fr*.5f){d=rough(d,n,.12f,r);o=p;T=T*.5f;continue;}break;}
  if(h.m==3||h.m==5){V f0=h.m==3?v(.98,.62,.235):v(1.0,.68,.29);F c=powf(1-max(0.f,-dot(d,n)),5);F m=fb(p*9.f,3);T=T*mix(f0*(.80f+.35f*m),v(1,1,1),c);d=rough(d,n,.11f+.13f*m,r);o=p;continue;}
  // dish and ground
  F rr=sqrtf(p.x*p.x+p.y*p.y);V alb=v(.006,.013,.016);bool dish=h.m==2;if(dish){alb=mix(mix(v(.020,.165,.225),v(.008,.080,.120),ss(.08,.60,rr)),v(.004,.032,.052),ss(.52,.92,rr));
    F an=atan2f(p.y,p.x);F k=72/6.2831853f;F ai=roundf(an*k);bool big=((int)ai%6+6)%6==0;F da=fabsf(an-ai/k)*rr;bool tick=rr<.872f&&rr>.872f-(big?.085f:.040f)&&da<(big?.0085f:.0042f);bool line=fabsf(rr-.884f)<.0045f||fabsf(rr-.62f)<.003f;
    if(tick||line){T=T*v(.95,.60,.24);d=rough(d,n,.30f,r);o=p;continue;}
    F fr=.05f+.95f*powf(1-max(0.f,-dot(d,n)),5);F pr=.35f;if(r.f()<pr){T=T*v(.30,.42,.46)*(fr/pr);d=rough(d,n,.008f,r);o=p;continue;}T=T*((1-fr)/(1-pr));}
  // sunlight: sample the sphere
  {V to=SUN-p;F d2=dot(to,to),dl=sqrtf(d2);V w=to*(1/dl);V s=nor(w*-1.f+cosd(w*-1.f,r)*.9f);V q=SUN+s*.276f-p;F ql=len(q);V qd=q*(1/ql);F nl=dot(n,qd);if(nl>0){F tt=.01f;H hh;bool hit=march(p+n*.004f,qd,ql-.02f,tt,hh);if(!hit||hh.m==4)L=L+T*alb*v(4.2,2.15,.62)*(nl*.0756f*1.9f/max(d2,.05f));}}
  {V hc=loopAt(HEAD)+v(0,0,.05);V q=hc-p;F ql=len(q);V qd=q*(1/ql);F nl=dot(n,qd);if(nl>0)L=L+T*alb*v(.55,1.25,1.7)*(nl*.030f/max(ql*ql,.03f));}
  T=T*alb;d=cosd(n,r);o=p;}
 return L;}
static F tone(F x){x*=.98f;return cl((x*(2.51f*x+.03f))/(x*(2.43f*x+.59f)+.14f),0,1);}
int main(int c,char**a){string out=a[1];int N=atoi(a[2]),S=atoi(a[3]);MODE=atoi(a[4]);F span=c>5?atof(a[5]):2.06f;vector<V>I(N*N);vector<F>A(N*N);atomic<int>row{0};vector<thread>th;for(int k=0;k<14;k++)th.emplace_back([&]{for(int y;(y=row++)<N;)for(int x=0;x<N;x++){R r{(unsigned)(y*N+x)*2654435761u|1u};for(int i=0;i<5;i++)r.f();V s=v(0,0,0);F al=0;for(int i=0;i<S;i++){F u=((x+r.f())/N-.5f)*span,w=(.5f-(y+r.f())/N)*span;V o=v(0,-.55f,6.5f);V d=nor(v(u,w,0)-o);F q;V l=trace(o,d,r,q);F m=max(l.x,max(l.y,l.z));if(m>5)l=l*(5/m);if(m==m){s=s+l;al+=q;}}I[y*N+x]=s*(1.f/S);A[y*N+x]=al/S;}});for(auto&t:th)t.join();
 FILE*f=fopen((out+".pfm").c_str(),"wb");fprintf(f,"PF\n%d %d\n-1.0\n",N,N);for(int y=N-1;y>=0;y--)fwrite(&I[y*N],12,N,f);fclose(f);
 // glow: three wide blurs of what is brighter than white
 if(MODE!=1||1){vector<V>B(N*N);for(int i=0;i<N*N;i++){V l=I[i];F m=max(l.x,max(l.y,l.z));B[i]=l*(m>.9f?(m-.9f)/m:0.f);}F ks[3]={.012f,.035f,.10f},ws[3]={.10f,.10f,.11f};vector<V>G(N*N,v(0,0,0));for(int q=0;q<3;q++){vector<V>P=B,Q(N*N);int rad=max(1,int(ks[q]*N));for(int pass=0;pass<3;pass++){for(int ax=0;ax<2;ax++){for(int j=0;j<N;j++){V s=v(0,0,0);auto at=[&](vector<V>&Z,int i)->V&{return ax?Z[i*N+j]:Z[j*N+i];};for(int i=-rad;i<N;i++){if(i+rad<N)s=s+at(P,i+rad);if(i-rad-1>=0)s=s-at(P,i-rad-1);if(i>=0)at(Q,i)=s*(1.f/(2*rad+1));}}P.swap(Q);}}for(int i=0;i<N*N;i++)G[i]=G[i]+P[i]*ws[q];}for(int i=0;i<N*N;i++)I[i]=I[i]+G[i];}
 f=fopen((out+".ppm").c_str(),"wb");fprintf(f,"P6\n%d %d\n255\n",N,N);for(int i=0;i<N*N;i++){F q=MODE==1&&A[i]>.01f?1:1;F e[3]={I[i].x,I[i].y,I[i].z};for(F z:e){int o8=(int)(255*powf(tone(z*q),1/2.2f)+.5f);fputc(o8,f);};}fclose(f);
 f=fopen((out+".pgm").c_str(),"wb");fprintf(f,"P5\n%d %d\n255\n",N,N);for(int i=0;i<N*N;i++){int o8=(int)(A[i]*255+.5f);fputc(o8,f);};fclose(f);}
