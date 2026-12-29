using System;
using System.Linq;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Table {
  // Drive the actual buttons and target areas for the player smoke test.
  sealed class Probe:Ink {
   public override void Box(int x,int y,int w,int h,int c){}
   public override void Label(int x,int y,int w,int h,string v,int s,int c){}
  }
  public void CheckAction(Option op,bool commit=true,bool model=false){
   var probe=new Probe();
   Paint(probe);
   if(op.move==Move.End){Click(1114,625);return;}
   int window=game.d.Window;
   Click(TrayX+Slot(op.move)*Pitch+30,TrayY+23);
   if(pick!=op.move||game.d.Window!=window)throw new Exception("selection failed "+op.move);
   int x=748,y=522;
   if(op.target>0){
    var f=game.d.Fighters[op.target-1];
    x=model?PawnX(f):Side(f)+52;y=model?PawnY(f)-25:Row(f)+60;
   }else if(op.move==Move.Travel){
    var dst=Sky.Island(op.Destination,roster.Length);
    x=cam.X(dst.x);y=cam.Y(0,dst.z);
   }
   PointAt(x,y);Paint(probe);
   if(commit){Click(x,y);if(pick!=null)throw new Exception("target failed "+op.title);}
  }
 }
 // Used by the standalone player with -fateSmoke and by the desktop regression suite.
 public sealed class PlayerCheck {
  readonly Table t;
  readonly Action<string> report;
  readonly Random rng=new Random(69);
  long ms;
  int mode=2,frames;
  bool selected,submitted,zoomed,rematch;
  public bool Complete{get;private set;}
  public static Table CreateTable()=>new Table((heroes,_,seat)=>new Combat(heroes,6900+heroes.Length,seat));
  public PlayerCheck(Table table,Action<string> log){
   t=table;report=log;t.Preferences=0;
  }
  public void Next(){
   if(Complete)return;
   if(++frames>16000)throw new Exception("Client check timed out");
   if(t.game==null){
    if(rematch){
     if(mode==4){Complete=true;return;}
     mode=4;rematch=selected=zoomed=false;
    }
    if(t.screen==Front.Home)t.Click(208,480);
    else if(!t.Lineup){
     if(t.roster.Length!=mode)t.Click(720,31);
     else if(mode==4&&t.select!=3)t.Click(720,635);
     else if(mode==4&&t.localSeat!=4)t.Click(710,575);
     else t.Click(1040,620);
    }
   }else if(t.Settling){
    if(t.game.Seat!=(mode==4?4:1)||t.game.d.Fighters.Count!=mode||!submitted||!zoomed)throw new Exception("Incomplete match "+mode);
    report(mode==2?"FIH_DUEL_OK":"FIH_TEAM_OK");
    rematch=true;submitted=false;
    t.Click(640,mode==2?530:620);
   }else if(t.RoundIntro&&!selected){
    t.cam.mode=1;selected=true;
   }else if(!t.Playing&&!t.Ending){
    if(!zoomed&&t.cam.target==1&&t.cam.zoom>(mode==2?1.6f:1.8f)){
     zoomed=true;t.cam.mode=-1;
    }
    if(t.CanConfirm)t.Click(640,535);
    else if(t.Choosing){
     if(t.hand==0)t.Click(444+184*rng.Next(3),400);
     else {t.Click(640,535);submitted=true;}
    }else if(t.game.Mine&&!t.Showing){
     var ops=t.game.Options().ToArray();
     int choice=Array.FindIndex(ops,o=>o.move!=Move.Travel&&o.move!=Move.End);
     if(choice<0)choice=rng.Next(ops.Length-1);
     t.CheckAction(ops[choice]);
    }
   }
   ms+=600;t.Tick(ms);
  }
 }

}

