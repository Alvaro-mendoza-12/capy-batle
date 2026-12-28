#include <cmath>
#include <algorithm>
using namespace std;
typedef unsigned char byte0;
extern "C" void brillo(int w,int h,byte0* src,byte0* out,byte0* halo,byte0* nube,byte0* rayo,float* conf){
 const int sw=w/4,sh=h/4;
 float charge=conf[0],f=conf[1],boom=conf[2],shock=conf[3],x0=conf[4]*w,y0=conf[5]*h,radio=conf[6],golpe=conf[7];
 #pragma omp parallel for schedule(static)
 for(int y=0;y<h;y++)for(int x=0;x<w;x++){
  float dx=(x-x0)/h,dy=(y-y0)/h,d=sqrtf(dx*dx+dy*dy);
  float a=(d-radio)*14.f;
  float b=max(0.f,1.f-a*a);
  float lente=1.f-b*(.026f+.016f*b)*golpe+.013f*shock;
  int i=(y*w+x)*4;
  int sy=clamp((int)(y+(y-y0)*(lente-1)+.5f),0,h-1);
  int sx=clamp((int)(x+(x-x0)*(lente-1)+.5f),0,w-1);
  int s0=(sy*w+sx)*4;
  float xx=(x+.5f)*.25f-.5f,yy=(y+.5f)*.25f-.5f;
  int x1=clamp((int)xx,0,sw-2),y1=clamp((int)yy,0,sh-2),t=(y1*sw+x1)*3;
  float wx=clamp(xx-x1,0.f,1.f),wy=clamp(yy-y1,0.f,1.f);
  float xx2=x*1.f/w-.5f,yy2=y*1.f/h-.5f,vi=(xx2*xx2+yy2*yy2);
  float at=1.f-(.16f+.23f*f)*vi;
  float glu=1.f-min(1.f, 5.4f*d*d);
  float pen=0;
  if((boom>.035f||charge>.08f)&&d>.16f){
   float theta=atan2f(dy,dx);float tr=.5f+.5f*cosf(153.f*theta+4.2f*sinf(61.f*theta)+5.2f*sinf(21.f*theta));
   tr*=tr;tr*=tr;tr*=tr;tr*=tr;
   pen=tr*min(1.f,(d-.16f)*1.8f)*min(1.f,vi*3.4f)*(boom+.43f*charge);
  }
  for(int j=0;j<3;j++){
   auto interp=[&](byte0 *arr){
    byte0 *p=arr+t+j,*q=p+sw*3;
    return (1.f-wy)*((1.f-wx)*p[0]+wx*p[3])+wy*((1.f-wx)*q[0]+wx*q[3]);
   };
   float p=src[s0+j];
   if(boom>.06f||charge>.07f){
    float smear=(.067f*boom+.028f*charge);
    float r=0;
    for(int l=1;l<=5;l++){
     float d0=smear*(.18f*l+(j-1)*.042f);
     r+=src[4*(clamp(int(sy-(sy-y0)*d0+.5f),0,h-1)*w+clamp(int(sx-(sx-x0)*d0+.5f),0,w-1))+j];
    }
    p+=(.2f*r-p)*min(.67f,smear*13.f*d);
   }
   float c=conf[8+j];
   float illum=(.227f*interp(halo)+.183f*interp(nube)+.074f*interp(rayo))*(.38f+.62f*f);
   float color=p+illum*(.54f+.69f*c)+c*(b*golpe*(19.f+42.f*b)+pen*106.f);
   color+=shock*(6.f+glu*(12.f+23.f*c));
   color=at*((color-76.f)*1.06f+76.f);
   if(color>232.f)color=232.f+23.f*(color-232.f)/(color-212.f);
   out[i+j]=clamp(int(color+.5f),0,255);
  }
  out[i+3]=255;
 }
}
