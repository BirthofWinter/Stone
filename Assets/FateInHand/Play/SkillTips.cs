using System;
using System.Linq;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Table {
  Move? tipMove;
  bool tipEnabled;
  char Hotkey(Move m)=>m==Move.Attack?'A':m==Move.Travel?'M':m==Move.Detox?'D':(char)('1'+Slot(m)-4);
  public void Shortcut(char key){
   if(gear)return;
   if(game==null&&screen==Front.Training){TrainingKey(key);return;}
   if(game==null||Playing||Ending)return;
   if(draw!=null){
    if(Showing){
     if(key=='\r'&&CanConfirm&&!peek){CloseResult();Sync();Observe();}
     return;
    }
    if(peek||!Choosing||MatchTime>=game.d.Deadline)return;
    if(key=='\r'){SubmitChoice(draw);return;}
    int index="QWE".IndexOf(key);
    if(index>=0){hand=drawKeys[index];hits.Clear();}
    return;
   }
   if(!game.Mine)return;
   foreach(var o in game.Options()){
    if(o.move==Move.End||Hotkey(o.move)!=key)continue;
    if(pick!=o.move){Choose(o.move,game.d.Window);hits.Clear();}
    return;
   }
  }
  void OrderBar(){
   var d=game.d;
   if(draw!=null||d.Stage!=DuelPhase.Act){
    g.Label(385,9,410,42,"第 "+d.Round+" 回合   ·   "+TurnCaption(),17,gold);return;
   }
   g.Label(381,9,110,42,"第 "+d.Round+" 回合",17,pale);
   int next=d.DrawState.Qualified.SkipWhile(s=>s!=d.Actor).Skip(1).FirstOrDefault(s=>!d.Fighters[s-1].HP.Empty);
   Frame(494,15,134,30,gold,0x49351D);
   g.Label(494,15,134,30,"P"+d.Actor+(game.Seat==d.Actor?"  你的行动":"  行动中"),16,gold);
   if(next!=0){
    g.Label(629,9,38,42,"→",19,brass);
    Frame(667,15,118,30,bronze,inkBlack);
    g.Label(667,15,118,30,"P"+next+"  待行动",15,pale);
   }else g.Label(640,9,144,42,"本轮最后行动",14,sub);
  }
  void FavorTip(PlayerInfo f,int x,int y){
   statusX=x+46;statusY=y+126;statusId=9;
   statusTitle="P"+f.Seat+"    命运眷顾    "+f.Fortune+" / 5";
   statusLine=f.Favored?"本回合已获得眷顾，进度重新累计。":f.Frozen?"静止期间保留进度，解除后继续。":f.Fortune>=5?"已蓄满，下次可争夺时优先获得行动资格。":"参与争夺但未获得资格时累积，超时不计。";
   statusRule="满五格优先行动。先满者优先，同轮满且超额时猜拳。";
   Area(x,y+CardH,CardW,16,()=>{});
  }
  int Remaining(Move m){
   var f=VisibleMe;
   return m==Move.Silence?f.SilenceCD:m==Move.Copy?f.CopyCD:m==Move.Poison?f.PoisonCD:0;
  }
  int Blocked(Move m)=>m==Move.Silence&&roster.Length==2?3:2;
  void SkillBadge(Move m,int x,int y,bool hot,bool enabled){
   if(hot){tipMove=m;tipEnabled=enabled;}
   g.Label(x+1,y+1,15,17,Hotkey(m).ToString(),13,enabled?gold:sub);
   int cd=Remaining(m);
   if(cd>0){
    Frame(x+36,y+23,23,23,brass,0x48261E);
    g.Label(x+36,y+23,23,23,Math.Min(cd,Blocked(m)).ToString(),16,gold);
   }
  }
  string Availability(Move m){
   var f=game.d.Me;int cd=Remaining(m);
   if(f.HP.Empty)return "已阵亡，正在观战";
   if(cd>0)return "冷却中    ·    第 "+(game.d.Round+cd)+" 回合恢复";
   if(m==Move.Transform&&f.Form!=Form.Initial)return "已变身，本条生命内无法再次使用";
   if(m==Move.Pull&&f.PullUsed)return "本局已使用牵引";
   if(f.Frozen)return "静止中，本回合无法行动";
   if(draw!=null)return "请先完成猜拳";
   if(!game.Mine)return online?.Waiting==true?"等待同步":"尚未轮到你行动";
   if(!tipEnabled){
    switch(m){
     case Move.Attack:return "没有可攻击的敌人，请先移动";
     case Move.Silence:return "敌人均处于静止或保护期";
     case Move.Copy:return "已复制所有其他存活角色";
     case Move.Poison:return "存活敌人均已中毒";
     default:return "当前没有可选目标";
    }
   }
   return "点击或按 "+Hotkey(m)+" 选择    ·    "+(ConfirmMove(m)?"再次确认后发动":m==Move.Travel?"点击亮起的地点":"点击地图角色或头像");
  }
  void SkillPanel(Move m){
   var f=game.d.Me;bool team=roster.Length==4,breath=m==Move.Attack&&f.Form==Form.Complete;
   string line,rule;
   switch(m){
    case Move.Attack:
     line=breath?"选定首个目标，依次攻击全部存活敌人。":"攻击同一地点的一名敌人。";
     rule=breath?"同地点直接命中，异地逐一猜拳判定。":team&&f.Has(Hero.Aurien)?"可跨地点直接攻击静止的敌人。":"无法对队友使用。";break;
    case Move.Travel:line="前往一个亮起的相邻地点。";rule="悬停查看目的地的角色，点击地点完成移动。";break;
    case Move.Transform:line="判定两次，按胜场变为弱化、普通或完全形态。";rule="攻击力分别为 0.5、1.5、2，完全形态普攻变为龙息。";break;
    case Move.Silence:line="指定任意地点的一名敌人，判定两次。冷却 "+Blocked(m)+" 回合。";rule="两胜或一胜使对方静止两轮或一轮，零胜自己静止一轮。";break;
    case Move.Pull:line="所有其他存活角色移至你所在的地点。";rule=(team?"自己随机移至其他地点。":"自己留在原地。")+"每局一次，无需判定。";break;
    case Move.Copy:line="指定其他存活角色判定两次，两胜学习技能。冷却 2 回合。";rule="两胜或一胜增加 1 或 0.5 复生储备，零胜当前生命减半。";break;
    case Move.Poison:line="同地点直接中毒，异地判定一次。成功冷却 2 回合。";rule="失败无冷却。目标须从下轮起五轮内排毒，否则毒发。";break;
    default:line="消耗本次行动，清除中毒并扣除 1 点生命。";rule=f.HP.Critical?(f.Has(Hero.Mimic)?"将触发复生。":"将导致阵亡。"):"排毒后本次行动结束。";break;
   }
   int x=Math.Min(475,TrayX+Slot(m)*Pitch-30),y=306;
   Plate(x,y,506,153);
   g.Icon(breath?8:glyph[(int)m],x+18,y+11,30);
   g.Label(x+53,y+8,398,36,(breath?"龙息":labels[(int)m])+"    ·    消耗一次行动",18,gold);
   g.Box(x+17,y+46,472,1,bronze);
   g.Label(x+9,y+50,488,28,line,15,white);
   g.Label(x+9,y+78,488,28,rule,15,pale);
   g.Label(x+9,y+108,488,34,Availability(m),16,tipEnabled?aqua:ember);
  }
 }
}
