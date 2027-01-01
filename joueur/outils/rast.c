// petit rendu logiciel pour contrôler les prises en main hors moteur ; gcc -O3 -shared -fPIC -o rast.so rast.c -lm
#include <math.h>
#include <stdlib.h>
// P: n*9 (x écran, y écran, profondeur 1/z), N: n*9 normales, U: n*6 uv, tex rgb tw*th
void tri(int n,const float*P,const float*N,const float*U,const unsigned char*tex,int tw,int th,const float*teinte,const float*lum,int w,int h,float*zb,unsigned char*out,int id,int*ids,int cull){
 for(int t=0;t<n;t++){const float*p=P+t*9;const float*nn=N+t*9;const float*u=U+t*6;
  if(p[2]<=0||p[5]<=0||p[8]<=0)continue;
  float x0=p[0],y0=p[1],x1=p[3],y1=p[4],x2=p[6],y2=p[7];float A=(x1-x0)*(y2-y0)-(x2-x0)*(y1-y0);if(fabsf(A)<1e-9)continue; if(cull&&A>0)continue;
  int ax=fmaxf(0,floorf(fminf(x0,fminf(x1,x2)))),bx=fminf(w-1,ceilf(fmaxf(x0,fmaxf(x1,x2)))),ay=fmaxf(0,floorf(fminf(y0,fminf(y1,y2)))),by=fminf(h-1,ceilf(fmaxf(y0,fmaxf(y1,y2))));
  for(int y=ay;y<=by;y++)for(int x=ax;x<=bx;x++){float X=x+.5f,Y=y+.5f;float a=((x1-X)*(y2-Y)-(x2-X)*(y1-Y))/A,b=((x2-X)*(y0-Y)-(x0-X)*(y2-Y))/A,c=1-a-b;if(a<0||b<0||c<0)continue;
   float iz=a*p[2]+b*p[5]+c*p[8];int k=y*w+x;if(iz<=zb[k])continue;zb[k]=iz;ids[k]=id;
   float wa=a*p[2]/iz,wb=b*p[5]/iz,wc=c*p[8]/iz;
   float U0=wa*u[0]+wb*u[2]+wc*u[4],V0=wa*u[1]+wb*u[3]+wc*u[5];U0-=floorf(U0);V0-=floorf(V0);
   const unsigned char*q=tex+3*(((int)(V0*th)%th)*tw+((int)(U0*tw)%tw));
   float nx=wa*nn[0]+wb*nn[3]+wc*nn[6],ny=wa*nn[1]+wb*nn[4]+wc*nn[7],nz=wa*nn[2]+wb*nn[5]+wc*nn[8];float l=sqrtf(nx*nx+ny*ny+nz*nz)+1e-9;
   float d=(nx*lum[0]+ny*lum[1]+nz*lum[2])/l;float s=0.42f+0.75f*fmaxf(d,0)+0.12f*(0.5f+0.5f*d);
   for(int c3=0;c3<3;c3++){float v=powf(q[c3]/255.f,2.2f)*teinte[c3]*s;out[3*k+c3]=(unsigned char)(255*powf(fminf(1,v),1/2.2f));}
  }}}
static float pt(const float*p,const float*a,const float*b,const float*c,float*o){
 float ab[3],ac[3],ap[3];for(int i=0;i<3;i++){ab[i]=b[i]-a[i];ac[i]=c[i]-a[i];ap[i]=p[i]-a[i];}
#define D(x,y) (x[0]*y[0]+x[1]*y[1]+x[2]*y[2])
 float d1=D(ab,ap),d2=D(ac,ap),v,w;
 if(d1<=0&&d2<=0){v=w=0;goto f;} {float bp[3];for(int i=0;i<3;i++)bp[i]=p[i]-b[i];float d3=D(ab,bp),d4=D(ac,bp);if(d3>=0&&d4<=d3){v=1;w=0;goto f;}
 float vc=d1*d4-d3*d2;if(vc<=0&&d1>=0&&d3<=0){v=d1/(d1-d3);w=0;goto f;}
 float cp[3];for(int i=0;i<3;i++)cp[i]=p[i]-c[i];float d5=D(ab,cp),d6=D(ac,cp);if(d6>=0&&d5<=d6){v=0;w=1;goto f;}
 float vb=d5*d2-d1*d6;if(vb<=0&&d2>=0&&d6<=0){v=0;w=d2/(d2-d6);goto f;}
 float va=d3*d6-d5*d4;if(va<=0&&d4-d3>=0&&d5-d6>=0){w=(d4-d3)/((d4-d3)+(d5-d6));v=1-w;goto f;}
 float dn=1/(va+vb+vc);v=vb*dn;w=vc*dn;}
 f:;float s=0;for(int i=0;i<3;i++){o[i]=a[i]+ab[i]*v+ac[i]*w;s+=(o[i]-p[i])*(o[i]-p[i]);}return s;}
// distance signée (négative = derrière la face la plus proche) de m points à n triangles
void dist(int m,const float*Q,int n,const float*T,float*out){for(int i=0;i<m;i++){float best=1e9,sg=1;const float*p=Q+3*i;for(int t=0;t<n;t++){const float*a=T+9*t,*b=a+3,*c=a+6;float o[3];float d=pt(p,a,b,c,o);if(d<best+1e-12f){float e[3],f[3],nn[3];for(int k=0;k<3;k++){e[k]=b[k]-a[k];f[k]=c[k]-a[k];}nn[0]=e[1]*f[2]-e[2]*f[1];nn[1]=e[2]*f[0]-e[0]*f[2];nn[2]=e[0]*f[1]-e[1]*f[0];float g=(p[0]-o[0])*nn[0]+(p[1]-o[1])*nn[1]+(p[2]-o[2])*nn[2];if(d<best-1e-12f||g>0)sg=g>=0?1:-1;best=fminf(best,d);}}out[i]=sg*sqrtf(best);}}
