using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Table {
  int pointerX=-1,pointerY=-1;
  public void PointAt(int x,int y){pointerX=x;pointerY=y;TrackSettings();}
  bool Over(int x,int y,int w,int h)=>pointerX>=x&&pointerX<x+w&&pointerY>=y&&pointerY<y+h;
  internal string TurnCaption(){
   var d=game.d;
   if(d.Stage==DuelPhase.Draw)return d.DrawState.Stage==Phase.Order?"行动排序":"争夺行动权";
   var order=d.DrawState.Qualified;
   int next=order.SkipWhile(s=>s!=d.Actor).Skip(1).FirstOrDefault(s=>!d.Fighters[s-1].HP.Empty);
   string current=d.Stage==DuelPhase.Judge?"P"+d.Actor+" 判定 "+(d.Skill.Index+1):(d.Actor==game.Seat?"你的行动":"P"+d.Actor+" 行动");
   return current+(next==0?"":"   →   P"+next+" 待行动");
  }
  sealed class Actions {
   public List<Option> items;
   public Option focus;
   public string hint;
   public int zone=-1;
   public string[] tags=new string[4];
  }
  Actions Plan(){
   var a=new Actions();var d=game.d;
   a.items=draw==null&&game.Mine?game.Options().ToList():new List<Option>();
   if(selectionWindow!=d.Window||a.items.Count==0)pick=null;
   if(pick.HasValue){
    a.focus=a.items.FirstOrDefault(o=>o.move==pick&&
     (o.move==Move.Travel?OnIsland(o.Destination):o.target>0?OnFighter(d.Fighters[o.target-1]):true));
   }
   if(a.focus==null)return a;
   var op=a.focus;var me=d.Me;
   var others=d.Fighters.Where(f=>f.Seat!=game.Seat&&!f.HP.Empty).ToArray();
   var enemies=others.Where(f=>f.Team!=me.Team).ToArray();
   var target=op.target==0?me:d.Fighters[op.target-1];
   string Who(PlayerInfo f)=>"P"+f.Seat+" "+Names[(int)f.Hero]+"（"+f.Place+" 区）";
   if(op.target!=0)a.tags[target.Seat-1]="目标";
   switch(op.move){
    case Move.Attack:
     if(me.Form==Form.Complete){
      var list=d.Targets().OrderByDescending(f=>f.Seat==op.target).ToArray();
      for(int i=0;i<list.Length;i++)a.tags[list[i].Seat-1]="第 "+(i+1)+" 位";
      a.hint="龙息    "+string.Join("    →    ",list.Select(f=>Who(f)+(f.Place==me.Place?"直接命中":"猜拳判定")));
     }else a.hint=(target.Place==me.Place?"近战攻击    ":"远程攻击静止目标    ")+Who(target);
     break;
    case Move.Travel:
     a.zone=(int)op.place.Value;
     var here=others.Where(f=>f.Place==op.place).ToArray();
     a.hint="移动    "+me.Place+" 区  →  "+op.place+" 区    ·    "+(here.Length==0?"当前无人":string.Join("    ",here.Select(f=>(f.Team==me.Team?"队友 ":"敌方 ")+"P"+f.Seat+" "+Names[(int)f.Hero])));
     break;
    case Move.Poison:
     a.hint="下毒    "+Who(target)+(target.Place==me.Place?"同地点，直接中毒":"异地判定一次，失败无冷却");break;
    case Move.Silence:
     a.hint="沉默    "+Who(target)+"判定两次，下一回合生效。零胜时自己静止一回合。";break;
    case Move.Copy:
     a.hint="复制    "+(target.Team==me.Team?"队友 ":"敌方 ")+Who(target)+"两胜学习技能并增加储备，一胜只增加储备，零胜当前生命减半。";break;
    case Move.Transform:
     foreach(var f in enemies)a.tags[f.Seat-1]="判定";
     a.hint="变身    "+(enemies.Length==1?"与 P"+enemies[0].Seat+" 判定两次":"与两名敌人各判定一次")+"    ·    零胜弱化，一胜普通，两胜完全";break;
    case Move.Pull:
     foreach(var f in others)a.tags[f.Seat-1]="牵引";
     a.hint="牵引    其他存活者移至 "+me.Place+" 区，"+(roster.Length==2?"自己留在原地":"自己随机移至其他地点")+"    ·    每局一次";break;
    case Move.Detox:
     a.hint="排毒    清除中毒并扣除 1 点生命"+(me.HP.Critical?(me.Has(Hero.Mimic)?"，将触发复生":"，将导致阵亡"):"");break;
    case Move.End:
     a.hint="结束行动    放弃本次行动机会"+(me.GraceTurn?"，未排毒将立即毒发":"");break;
   }
   if(me.GraceTurn&&op.move!=Move.Detox&&op.move!=Move.End)a.hint+="    ·    未排毒将毒发";
   return a;
  }
  void DrawRoute(int zone){
   if(zone<0)return;
   int n=roster.Length;
   var src=Sky.Island((int)game.d.Me.Place,n);var dst=Sky.Island(zone,n);
   float dx=cam.X(dst.x)-cam.X(src.x),dy=cam.Y(0,dst.z)-cam.Y(0,src.z);
   int steps=Math.Max(1,(int)(Math.Sqrt(dx*dx+dy*dy)/14));
   for(int j=0;j<steps;j++){
    float u=(j+(now%500)/500f)/steps;
    if(u<.21f||u>.79f)continue;
    int x=cam.X(src.x)+(int)(dx*u),y=cam.Y(0,src.z)+(int)(dy*u);
    if(y<151||y>549||x<5||x>1274)continue;
    g.Box(x-3,y-3,7,7,dark);g.Box(x-2,y-2,5,5,gold);
   }
  }
 }
}
