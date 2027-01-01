using System;
using System.Collections.Generic;
using FateInHand.Core;

namespace FateInHand.Play {
 public struct LinkPose {
  public Pt center,axis,side,normal;
  public int strand;
 }

 // One closed, round-ended steel link. Reuse the same geometry for every link and every player.
 public static class ChainSteel {
  const int Cap=12,Section=10;
  public static readonly List<Pt> vertices=new List<Pt>(),normals=new List<Pt>();
  public static readonly List<int> triangles=new List<int>();
  static ChainSteel(){
   int rings=2*(Cap+1);
   for(int i=0;i<rings;i++){
    double a=Math.PI*((i%(Cap+1))/(double)Cap-.5+(i>Cap?1:0));
    float x=(float)Math.Cos(a),y=(float)Math.Sin(a);
    for(int j=0;j<Section;j++){
     double t=2*Math.PI*j/Section;
     float c=(float)Math.Cos(t),s=(float)Math.Sin(t);
     float radius=3.58f+1.38f*c;
     vertices.Add(new Pt((i>Cap?-2.74f:2.74f)+radius*x,radius*y,1.38f*s));
     normals.Add(new Pt(c*x,c*y,s));
     int b=(i+1)%rings*Section,k=(j+1)%Section,h=i*Section;
     triangles.Add(h+j);triangles.Add(b+j);triangles.Add(b+k);
     triangles.Add(h+j);triangles.Add(b+k);triangles.Add(h+k);
    }
   }
  }
 }

 public partial class Table {
  public readonly List<LinkPose> links=new List<LinkPose>(320);
  readonly List<Pt> chainTips=new List<Pt>(4);
  const int PathSteps=80;
  readonly Pt[] chainPath=new Pt[PathSteps+1];
  readonly float[] arcLength=new float[PathSteps+1];
  // Sample by travelled distance, so links retain their size as the tip winds around the torso.
  void BindChains(Pt p,float s,float scale,Hero hero,Form form,bool casting){
   bool gel=hero==Hero.Mimic,dragon=hero==Hero.Ignis;
   float waist=gel?26:dragon?(form==Form.Complete?32:23):21;
   float top=gel?37:dragon?(form==Form.Complete?62:43):55;
   for(int strand=0;strand<4;strand++){
    bool upper=strand%2==0;
    float t=Unit((s-.055f-strand*.038f)/.78f);
    if(t<=0)continue;
    float growth=Ease(t/.82f);
    float cinch=Ease((t-.64f)/.33f);
    float swing=Sin(t*Math.PI)*(1-cinch);
    float sign=upper?1:-1;
    double baseAngle=.68+strand*Math.PI*.5;
    float maxAngle=upper?4.52f:2.8f;
    float band=upper?top:top*.68f;
    for(int k=0;k<=PathSteps;k++){
     float u=k/(float)PathSteps;
     float wrap=Ease(u/.42f);
     double angle=baseAngle+sign*(maxAngle*u*(.76+.24*cinch)+swing*1.38*wrap);
     float radius=(1-wrap)*45+wrap*(waist+(upper?0:3)+(1-cinch)*(10+7*Sin(3*u+t*6)));
     float height=band*(.65f*u+.35f*wrap)+swing*18*Sin(u*2.8)+3*Sin(u*5)*wrap;
     Pt point=new Pt(radius*Cos(angle),height,radius*Sin(angle));
     chainPath[k]=point;
     if(k==0)continue;
     Pt d=Plus(point,Times(chainPath[k-1],-1));
     arcLength[k]=arcLength[k-1]+(float)Math.Sqrt(d.x*d.x+d.y*d.y+d.z*d.z);
    }
    float length=arcLength[PathSteps];
    const float pitch=9.45f;
    int count=(int)Math.Ceiling(length/pitch);
    int segment=1;
    for(int j=0;j<=count;j++){
     float distance=pitch*j;
     float visible=Ease((growth*length-distance+pitch)/pitch);
     if(visible<.035f)break;
     distance=Math.Min(distance,length);
     while(segment<PathSteps&&arcLength[segment]<distance)segment++;
     Pt a=chainPath[segment-1],b=chainPath[segment];
     Pt q=Along(a,b,(distance-arcLength[segment-1])/(arcLength[segment]-arcLength[segment-1]));
     Pt tangent=Normalized(Plus(b,Times(a,-1)));
     Pt radial=Normalized(new Pt(q.x,0,q.z));
     Pt up=Normalized(Crossed(tangent,radial));
     Pt side=Crossed(up,tangent);
     double twist=j*Math.PI*.5+.38+sign*swing*.65;
     Pt shortAxis=Plus(Times(up,Cos(twist)),Times(side,Sin(twist)));
     float size=scale*visible*Ease(t/.095f);
     Pt center=Plus(p,Times(q,scale));
     links.Add(new LinkPose{center=center,axis=Times(tangent,size),side=Times(shortAxis,size),
      normal=Times(Crossed(tangent,shortAxis),size),strand=strand});
    }
    if(casting&&links.Count>0)chainTips.Add(links[links.Count-1].center);
   }
  }
 }
}
