using System;
using System.Linq;
using FateInHand.Core;

namespace FateInHand.Play {
 public partial class Table {
  public const int CelebrationMs=5600,SettlementMs=15000;
  public bool Ending{get;private set;}
  public bool Settling{get;private set;}
  long finishAt;
  readonly int[] opportunities=new int[4],landed=new int[4];
  readonly int[,] choices=new int[4,4];
  void ResetResults(){
   Ending=Settling=false;
   Array.Clear(opportunities,0,4);Array.Clear(landed,0,4);
   Array.Clear(choices,0,choices.Length);
  }
  void EnterEnding(){
   if(Ending)return;
   Ending=true;finishAt=now;hits.Clear();cam.mode=-1;

   Place();moved=now-1000;ResetPose();
   victoryCamera=new Pt(cam.x,cam.zoom,cam.z);
   foreach(var actor in sky.pawns)if(actor!=null)actor.yaw=0;
  }
  void TickEnding(){
   if(!Settling&&now-finishAt>=CelebrationMs){
    Settling=true;finishAt=now;hits.Clear();ResetPose();cam.Reset(roster.Length);
    foreach(var actor in sky.pawns)if(actor!=null)actor.yaw=0;
   }
   if(Settling){
    if(now-finishAt>=SettlementMs){hits.Clear();ReturnToRoom();}
    return;
   }
   ResetPose();
   float elapsed=(now-finishAt)*.001f;
   float left=float.MaxValue,right=float.MinValue,front=float.MaxValue,back=float.MinValue;
   int count=0;
   foreach(var f in game.d.Fighters){
    if(f.HP.Empty||f.Team!=game.d.WinningTeam)continue;
    int i=f.Seat-1;
    var pawn=sky.pawns[i];if(pawn==null)continue;
    Pt c=to[i];
    left=Math.Min(left,c.x);right=Math.Max(right,c.x);
    front=Math.Min(front,c.z);back=Math.Max(back,c.z);
    float t=Math.Max(0,elapsed-.19f*count++);
    float face=Window(t,0,.75f,4.46f,5.36f);
    pawn.yaw=-pawn.bindYaw*face;
    switch(roster[i]){
     case Hero.Ignis:
      // Draw back, unfurl, hold the crest of the roar, then fold the wings.
      bool adult=f.Form==Form.Complete,egg=f.Form==Form.Weak;
      pawn.clip=Sky.Motion.Transform;
      pawn.phase=.48f*Ease((t-.26f)/1.32f)+.52f*Ease((t-2.29f)/2.37f);
      pawn.clipWeight=Window(t,.08f,.71f,3.7f,4.93f);
      pawn.yaw+=face*(egg?.29f*Sin(5*t):.18f*Sin(1.7*t));
      if(!adult) pawn.y+=(egg?10:17)*Sin(Math.PI*Unit((t-.94f)/.83f));
      break;
     case Hero.Aurien:
      pawn.clip=Sky.Motion.Pull;
      pawn.phase=.45f*Ease((t-.22f)/1.55f)+.55f*Ease((t-2.48f)/2.12f);
      pawn.clipWeight=Window(t,.1f,.82f,3.39f,4.78f);
      pawn.y+=12*Window(t,.61f,1.94f,2.68f,4.17f);
      pawn.yaw+=face*.24f*Sin(t*1.8);
      break;
     case Hero.Mimic:
      // Two jumps of different heights, a full airborne turn and damped recovery.
      float a=Unit((t-.57f)/1.14f),b=Unit((t-2.11f)/.69f);
      float flight=4*a*(1-a),hop=4*b*(1-b);
      float squash=Window(t,.13f,.46f,.49f,.68f)+Window(t,1.59f,1.76f,1.83f,2.16f);
      float settle=Math.Max(0,t-2.8f);
      pawn.y+=50*flight+24*hop;
      pawn.sy=1+.27f*flight+.14f*hop-.31f*squash-.22f*Sin(15*settle)*(float)Math.Exp(-3*settle);
      pawn.sx=pawn.sz=1/(float)Math.Sqrt(pawn.sy);
      pawn.yaw+=(float)tau*(Ease(a)-(a==1?1:0))+.23f*Sin(t*5)*face;
      break;
     case Hero.Mort:
      pawn.salute=.41f*Window(t,.31f,1.46f,2.09f,3.46f)-.14f*Window(t,3,3.67f,3.8f,4.81f);
      pawn.bow=-.21f*Window(t,.6f,1.44f,1.97f,2.56f)+.38f*Window(t,2.48f,3.24f,3.65f,4.59f);
      pawn.yaw-=.21f*Window(t,.26f,1.25f,1.96f,3.28f);
      break;
    }
   }
   if(count==0)return;
   float zoom=Math.Min(2.22f,Math.Min(1000/(right-left+195),369/(.6f*(back-front)+151)));
   float pan=Ease(elapsed/1.08f);
   cam.x=victoryCamera.x+((right+left)*.5f-victoryCamera.x)*pan;
   cam.z=victoryCamera.z+((front+back)*.5f-82-victoryCamera.z)*pan;
   cam.zoom=victoryCamera.y+(zoom-victoryCamera.y)*pan;
  }
  Pt victoryCamera;
  void VictoryLights(){
   int index=0;
   foreach(var f in game.d.Fighters){
    if(f.HP.Empty||f.Team!=game.d.WinningTeam)continue;
    int i=f.Seat-1;
    var pawn=sky.pawns[i];if(pawn==null)continue;
    float t=(now-finishAt)*.001f-.19f*index++;
    float life=Window(t,.25f,1.12f,3.44f,5.07f);
    if(life<=0)continue;
    var p=new Pt(pawn.x,pawn.y+8,pawn.z);
    bool mage=roster[i]==Hero.Aurien,gel=roster[i]==Hero.Mimic;
    int tint=mage?3:gel?6:roster[i]==Hero.Mort?4:0;
    var tip=mage?Sky.StaffTip(pawn):Offset(p,0,gel?24:53,0);
    void Light(Pt q,LightShape shape,int color,float size,float alpha){
     float w=size*cam.zoom;
     g.Light(shape,color,cam.X(q.x),cam.Y(q.y,q.z),w,w,life*alpha,t*46);
    }
    if(mage){
     Light(tip,LightShape.Glow,3,72,.88f);
     Light(tip,LightShape.Star,5,32,.96f);
    }
    for(int j=0;j<24;j++){
     float v=(t*.43f+j*.618f)%1,r=gel?29+v*13:39+9*Sin(v*Math.PI);
     double angle=j*2.4+t*(mage?2.4:1.23);
     Pt q=Offset(p,r*Cos(angle),v*(gel?57:103),r*Sin(angle));
     if(mage)q=Along(q,tip,Ease(v));
     Light(q,gel?LightShape.Drop:j%4==0?LightShape.Star:LightShape.Pearl,j%4==0?1:tint,gel?8:6+j%4,Sin(v*Math.PI));
    }
   }
  }
  string Verdict=>game.d.WinningTeam==0?"平 局":game.d.WinningTeam==game.d.Me.Team?"胜 利":"战 败";
  int VerdictColor=>game.d.WinningTeam==0?white:game.d.WinningTeam==game.d.Me.Team?gold:red;
  void PaintEnding(){
   if(Settling&&summary){PaintStats();return;}
   var d=game.d;
   string team=d.WinningTeam==0?"双方同时阵亡":d.WinningTeam==1?"蓝队获胜":"红队获胜";
   string mode=roster.Length==2?"1v1 单挑":"2v2 团队";
   int elapsed=(int)(now-finishAt);
   if(!Settling){
    VictoryLights();
    g.Label(300,0,680,64,mode+"    /    第 "+d.Round+" 回合",20,sub);
    int y=79-(int)(125*(1-Ease(elapsed/920f)));
    Frame(456,y,368,86,0x947C54,dark,2);
    g.Box(478,y+42,68,2,VerdictColor);g.Box(734,y+42,68,2,VerdictColor);
    g.Label(550,y,180,86,Verdict,43,VerdictColor);
    g.Box(0,570,1280,150,dark);
    g.Label(100,580,1080,45,team,25,d.WinningTeam==0?white:d.WinningTeam==1?blue:red);
    string survivors=string.Join("     ",d.Fighters.Where(f=>!f.HP.Empty).Select(f=>"P"+f.Seat+" "+Names[(int)f.Hero]));
    g.Label(100,627,1080,36,survivors,21,white);
    g.Label(100,675,1080,26,"即将进入结算",15,sub);
    g.Box(0,716,(int)(1280*Unit(elapsed/(float)CelebrationMs)),4,VerdictColor);
   }else{
    g.Dim();g.Box(0,0,1280,64,dark);
    g.Label(18,0,240,64,"命 运 在 手",29,gold);
    g.Label(290,0,580,64,"对 局 结 算",23,white);

    int x=records?302:170;
    int y=roster.Length==2?146:88;
    int bottom=y+168+roster.Length*75;
    Frame(x,y,940,bottom-y+127,0x756445,0x0C192D,2);
    g.Label(x+22,y+12,178,76,Verdict,41,VerdictColor);
    g.Label(x+201,y+12,210,76,team,23,white);
    g.Label(x+505,y+12,414,76,mode+"     ·     共 "+d.Round+" 回合",20,sub);
    g.Box(x+28,y+92,884,1,0x514B42);
    string[] headers={"角色","终局状态","行动机会","攻击命中","剪刀","石头","布"};
    int[] centers={159,343,478,606,718,793,868};
    for(int j=0;j<headers.Length;j++)g.Label(x+centers[j]-60,y+100,120,48,headers[j],17,sub);
    foreach(var f in d.Fighters){
     int i=f.Seat-1,row=y+151+i*75,teamColor=f.Team==1?blue:red;
     g.Box(x+24,row,892,70,f.Team==1?0x122B44:0x2A2132);
     g.Box(x+24,row,4,70,teamColor);
     Portrait(f.Seat,x+69,row+6);
     g.Label(x+101,row,190,70,"P"+f.Seat+"  "+Names[(int)f.Hero]+(f.Seat==game.Seat?"（你）":""),18,teamColor);
     g.Label(x+284,row,118,70,f.HP.Empty?"阵亡":f.Revived?"复生存活":"存活",18,f.HP.Empty?sub:positive);
     int[] values={opportunities[i],landed[i],choices[i,(int)Hand.Scissors],choices[i,(int)Hand.Rock],choices[i,(int)Hand.Paper]};
     for(int j=0;j<values.Length;j++)g.Label(x+centers[j+2]-34,row,68,70,values[j].ToString(),21,white);
    }
    g.Label(x+12,bottom-6,916,33,"出拳统计包含行动权争夺、排序与技能判定，超时不计入。",15,sub);
    int remaining=Math.Max(0,SettlementMs-elapsed);
    g.Label(x+14,bottom+44,302,45,(remaining+999)/1000+(online==null?" 秒后返回选角":RoomAvailable?" 秒后回到原房间":" 秒后返回联机页"),18,pale);
    Button(x+353,bottom+40,228,51,online==null?"确认结算":"返回大厅",Menu,!RoomAvailable,20);
    if(online==null)Button(x+607,bottom+40,228,51,"原阵容再来一局",Begin,false,19);
    else if(RoomAvailable)Button(x+607,bottom+40,228,51,"回到原房间",ReturnToRoom,true,19);
    g.Box(x+30,bottom+111,880,3,panel);
    g.Box(x+30,bottom+111,880*remaining/SettlementMs,3,gold);
   }
   if(Settling&&lastStats!=null){
    Button(743,13,124,37,"标记回合",()=>{summary=true;exportFolder="";OpenNotes(lastStats);},false,16);
    Button(1010,13,124,37,"对局摘要",()=>{summary=true;marking=false;feedback=journal.Error;exportFolder="";},false,16);
   }
   RecordButton();History();
  }
 }
}
