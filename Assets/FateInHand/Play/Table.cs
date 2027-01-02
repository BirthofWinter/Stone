using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
public abstract class Ink {
 public virtual void Light(LightShape shape,int color,float x,float y,float w,float h,float opacity,float rotation){}
 public virtual void Icon(int id,int x,int y,int size,bool enabled=true){}
 public virtual void Oval(int x,int y,int rx,int ry,int color,int line=0){}
 public virtual void Art(int x,int y,int w,int h,int a,int b,int sw,int sh){}
 public virtual void Home(){}
 public virtual void BeginFade(float alpha){}
 public virtual void EndFade(){}
 public virtual void Wash(bool white,float opacity){}
 public virtual void Dim(){}
 public virtual void Sprite(int x,int y,int w,int h,int a,int b,int sw,int sh){}
 public abstract void Box(int x,int y,int w,int h,int color);
 public abstract void Label(int x,int y,int w,int h,string value,int size,int color);
}
public partial class Table {
 public readonly BoardCamera cam=new BoardCamera();
 public readonly Sky sky=new Sky();
 public int localSeat{get;private set;}=1;
 public Hero[] roster={Hero.Ignis,Hero.Mort};
 public ICombatSession game {get;private set;}
 readonly Func<Hero[],int,int,ICombatSession> createSession;
 public bool music=true,records;


 long moved;
 readonly Pt[] from=new Pt[4],to=new Pt[4];
 void Place(int caster=0){
  int version=sky.revision;var old=sky.pawns.ToArray();
  int pending=0;
  foreach(var next in sequence)if(next.kind==Fx.Death)pending|=1<<next.b;
  sky.Build(game,roster,caster,pending);
  if(sky.revision==version)return;
  moved=now;
  for(int i=0;i<sky.pawns.Count;i++){
   var p=sky.pawns[i];
   if(p==null)continue;
   to[i]=new Pt(p.x,p.y,p.z);
   from[i]=last>=0&&i<old.Length&&old[i]!=null?new Pt(old[i].x,old[i].y,old[i].z):to[i];
  }
  Animate();
 }
 void Animate(){
  float u=Math.Min(1,(now-moved)/520f);
  float v=u*u*(3-2*u);
  for(int i=0;i<sky.pawns.Count;i++){
   var p=sky.pawns[i];if(p==null)continue;
   Pt a=from[i],b=to[i];p.x=a.x+(b.x-a.x)*v;p.z=a.z+(b.z-a.z)*v;
   p.y=b.y+((a.x==b.x&&a.z==b.z)?0:90*u*(1-u));
  }
 }
 int last=-1,lastPage=-1;
 long pageSince;
 long start,now;
 public Hand hand;
 public int select;
 const int gold=0xF3D59A,white=0xF0F1ED,sub=0xACC5DB,panel=0x16253B,dark=0x0A1424,blue=0x56C8FF,red=0xFF8190;
 public static readonly string[] Names={"伊格尼斯","奥瑞恩","米米克","莫尔特"};
 public static readonly string[] Kit={"变身 · 龙息","沉默 · 牵引","复制 · 复生","下毒"};
 public readonly List<Tuple<int,int,int,int,Action>> hits=new List<Tuple<int,int,int,int,Action>>();
 public Table():this((heroes,seed,seat)=>new Combat(heroes,seed,seat)){}
 public Table(Func<Hero[],int,int,ICombatSession> factory){
  createSession=factory??throw new ArgumentNullException(nameof(factory));
  ShowHero();
 }
 public void Menu(){FinishStats(1);summary=false;if(link!=null){ReturnLan(online?.Done==true?"对局已结束":"已退出对局");return;}ResetSelection();}
 void ResetSelection(){ResetHud();screen=Front.Selection;sequence.Clear();ResetPresentation();draw=null;hand=0;peek=false;hits.Clear();cam.Reset();game=null;last=-1;records=false;ShowHero();}
 public void Begin(){ResetHud();
  FinishStats(1);summary=false;
  screen=Front.Selection;Lineup=false;hits.Clear();draw=null;pinnedEnd=-1;cam.Reset(roster.Length);game=(ICombatSession)online??createSession((Hero[])roster.Clone(),Guid.NewGuid().GetHashCode(),localSeat);last=-1;start=now;cam.mode=followStart?-2:-1;records=openLog;Attach();BeginStats();Sync();Observe();
 }
 public void Click(int x,int y){
  PointAt(x,y);
  if(gear){ChangeSetting();return;}
  foreach(var a in hits.ToArray().Reverse())if(x>=a.Item1&&y>=a.Item2&&x<a.Item1+a.Item3&&y<a.Item2+a.Item4){
   a.Item5();hits.Clear();Sync();Observe();break;
  }
 }
 Ink g;
 void Button(int x,int y,int w,int h,string label,Action click,bool on=false,int font=18){
  g.Box(x,y,w,h,on?gold:0x334961);g.Box(x+1,y+1,w-2,h-2,on?0xE4C28A:panel);
  g.Label(x,y,w,h,label,font,on?dark:white);
  if(click!=null)hits.Add(Tuple.Create(x,y,w,h,click));
 }
 public void Paint(Ink ink){
  statusTitle=null;
  PaintBody(ink);
  StatusPopup();
  int late=SlowSeat;
  if(late!=0&&!Ending){
   int y=game==null&&!Lineup?624:66;
   ink.Box(392,y,496,31,0x392536);
   ink.Label(392,y,496,31,"P"+late+" 暂无响应，正在等待连接恢复…",16,0xFFE070);
  }
  // Briefly soften hard cuts between menus and result screens. Never gate input.
  int page=game==null?(Lineup?20:(int)screen):Ending?(Settling?23:22):21;
  if(page!=lastPage){lastPage=page;pageSince=now;}
  if(page!=21&&now-pageSince<440)ink.Wash(false,.34f*(1-Ease((now-pageSince)/440f)));
  PaintSettings();
  float flash=RoarFlash;
  if(flash!=0)ink.Wash(flash>0,Math.Abs(flash));
 }
 void PaintBody(Ink ink){
  hits.Clear();g=ink;
  if(game==null&&screen!=Front.Selection){PaintFront();return;}
  if(game!=null&&!Ending){
   StatusMist();
   if(Playing){PaintBeat();return;}
   if(draw==null||peek){BattleHud();return;}
  }
  g.Box(0,0,1280,64,dark);
  g.Label(18,0,240,64,"命 运 在 手",29,gold);
  if(game==null)g.Label(258,0,200,64,"FATE IN HAND   /   0.9.16.14",14,sub);

  if(game==null){Setup();return;}
  if(Ending){PaintEnding();return;}
  if(draw!=null&&!peek){
   g.Label(310,0,680,64,"第 "+draw.Round+" 回合    /    "+draw.Title,20,sub);
   DrawPanel();
   hover=null;
   for(int i=0;i<draw.BeforeRoll.Length;i++)HudCard(VisibleFighter(i),null,draw.Window);
   BattleLog();
   if(!Showing)Button(250,13,121,37,"查看战场",()=>peek=true,false,16);
   Button(1010,13,124,37,LeaveText,Menu,false,16);

   return;
  }
 }
}
}
