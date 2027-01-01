using System;
using System.Linq;
using FateInHand.Core;

namespace FateInHand.Play {
 public partial class Table {
  // A private match without a running clock, journal or network connection.
  Combat lessonFight;
  Hand lessonHand;
  bool lessonPicked;
  int lessonStep;
  string lessonNote;
  static readonly Move[] curriculum={Move.Travel,Move.Attack,Move.Transform};
  void StartTraining(){
   screen=Front.Training;
   lessonFight=new Combat(new[]{Hero.Ignis,Hero.Mort},87);
   lessonStep=0;lessonHand=0;lessonPicked=false;
   lessonNote="演练不限时，不计入战绩。正式对战每次选择限时 15 秒。";
  }
  void LeaveTraining(bool play){
   lessonFight=null;lessonHand=0;lessonPicked=false;
   if(play)EnterSelection();else screen=Front.Home;
  }
  void TrainingKey(char key){
   if(lessonStep>=3)return;
   if(lessonFight.Draw){
    int i="QWE".IndexOf(key);
    if(i>=0)lessonHand=drawKeys[i];
    if(key=='\r')TrainingVote();
   }else if("MA1"[lessonStep]==key)lessonPicked=true;
   hits.Clear();
  }
  void TrainingVote(){
   var c=lessonFight;
   if(!c.Ask||lessonHand==0||lessonStep>=3)return;
   int w=c.d.Window;var h=lessonHand;
   if(!c.Submit(w,h,0))return;
   lessonHand=0;
   var r=c.Rules;
   r.Submit(w,2,Hand.Rock,0);
   bool passed=r.Stage==DuelPhase.Act&&r.Actor==2;
   if(passed)r.Act(r.Window,2,Move.End,0);
   c.Refresh();
   lessonNote=h==Hand.Rock?"石头对石头，平局。换出布再试一次。":
    passed?"剪刀输给石头，陪练已让过本轮。":h==Hand.Paper?"布包住石头，判定获胜。":"剪刀输给石头，本次判定失败。";
   if(c.d.Me.Form!=Form.Initial){
    lessonStep=3;
    lessonNote=c.d.Me.Form==Form.Complete?"两胜 · 完全形态，龙息攻击所有敌人，异地目标需判定。":
     c.d.Me.Form==Form.Weak?"零胜 · 弱化形态，生命不变，攻击力变为 0.5。":"一胜 · 普通形态，攻击力提升至 1.5。";
   }
  }
  void TrainingAct(){
   var c=lessonFight;
   if(!lessonPicked||lessonStep>=3||!c.Mine)return;
   var op=c.Options().FirstOrDefault(a=>a.move==curriculum[lessonStep]);
   if(op==null||!c.Act(c.d.Window,op,0))return;
   lessonPicked=false;
   lessonNote=new[]{"已移动到陪练所在平台。移动消耗一次行动，下轮再攻击。","普攻命中。观察陪练的红色血条，它已减少四分之一。","已发动变身。连续完成两次判定，平局重猜。"}[lessonStep];
   if(lessonStep<2)lessonStep++;
  }
  void TrainingPanel(){
   var c=lessonFight;var d=c.d;bool done=lessonStep==3;
   Button(130,75,134,39,"返回主界面",()=>LeaveTraining(false),false,16);
   Button(1016,75,134,39,"重新演练",StartTraining,false,16);
   g.Label(300,63,680,56,"新 手 演 练    ·    第 "+d.Round+" 回合",26,gold);
   string[] steps={"靠近对手","普通攻击","变身判定"};
   for(int i=0;i<3;i++){
    int x=155+i*329;
    Frame(x,142,312,43,i==lessonStep?gold:bronze,i==lessonStep?0x483820:inkBlack);
    g.Label(x,142,312,43,(i<lessonStep?"已完成    ":"0"+(i+1)+"    ")+steps[i],18,i<lessonStep?positive:i==lessonStep?gold:sub);
   }
   var enemy=d.Fighters[1];
   bool travel=c.Mine&&lessonPicked&&lessonStep==0,attack=c.Mine&&lessonPicked&&lessonStep==1;
   for(int j=0;j<2;j++){
    int x=160+488*j;bool target=j==1&&travel;
    Plate(x,209,472,156,target?aqua:bronze);
    var place=j==1?enemy.Place:(enemy.Place==Location.A?Location.B:Location.A);
    g.Label(x+10,215,452,29,place+" 区"+(target?"    ·    点击移动":""),17,target?aqua:pale);
    if(target)Area(x,209,472,156,TrainingAct);
    var group=d.Fighters.Where(f=>f.Place==place).ToArray();
    if(group.Length==0)g.Label(x,262,472,57,"无人",18,sub);
    for(int k=0;k<group.Length;k++){
     var f=group[k];bool mine=f.Seat==1;
     int cx=x+236+(2*k-group.Length+1)*94;
     bool lit=attack&&!mine;
     Frame(cx-42,245,84,79,lit?gold:mine?blue:red,inkBlack,lit?3:1);
     Artwork((int)f.Hero,cx-37,250,74,69);
     Meter(cx-39,316,f.HealthFill,mine?blue:red);
     g.Label(cx-90,326,180,27,mine?"我 · 伊格尼斯":"陪练 · 莫尔特",15,lit?gold:white);
     if(lit)Area(cx-88,245,176,108,TrainingAct);
    }
   }
   g.Label(138,369,1004,40,lessonNote,17,pale);
   g.Box(160,413,960,1,bronze);
   if(done){
    g.Label(150,430,980,58,"演练完成",27,positive);
    g.Label(150,491,980,38,"实战中对手的手势会保密，所有人提交后同时揭晓。",18,white);
    FrontButton(390,552,231,52,"再练一次",StartTraining);
    FrontButton(659,552,231,52,"进入选角",()=>LeaveTraining(true),true);return;
   }
   if(c.Draw){
    string phase=d.Stage==DuelPhase.Judge?"变身判定 "+(d.Skill.Index+1)+" / 2    ·    已胜 "+d.Skill.Wins+" 次":"争夺行动权";
    g.Label(140,425,1000,39,phase+"    ·    陪练固定出石头，试试布",19,white);
    for(int i=0;i<3;i++){
     int x=375+i*182;var h=drawKeys[i];
     Frame(x,476,166,90,h==lessonHand?gold:bronze,h==lessonHand?0x293952:inkBlack,2);
     Gesture(h,x+9,482,69,76);
     g.Label(x+75,476,86,90,"QWE"[i]+"  "+handNames[(int)h],16,h==lessonHand?gold:white);
     Area(x,476,166,90,()=>lessonHand=h);
    }
    if(lessonHand!=0)FrontButton(518,582,244,49,"确认出拳  ·  Enter",TrainingVote,true,18);
    else g.Label(150,581,980,49,"点击手势或按 Q / W / E，确认前可改选",17,sub);
    return;
   }
   string hint=lessonPicked?new[]{"点击右侧亮起的平台","点击金框中的陪练头像","点击确认变身，进入两次独立判定"}[lessonStep]:
    new[]{"异地无法普通攻击。先选择移动。","现在已在同一地点，选择普攻。","选择变身，尝试获得完全形态。"}[lessonStep];
   g.Label(140,429,1000,44,hint,20,pale);
   for(int i=0;i<3;i++){
    int x=375+182*i;bool active=i==lessonStep;var m=curriculum[i];
    Frame(x,487,166,78,active?gold:bronze,active&&lessonPicked?0x47391D:inkBlack,2);
    g.Icon(glyph[(int)m],x+12,501,48,active);
    g.Label(x+63,487,95,78,"MA1"[i]+"  "+labels[(int)m],18,active?gold:sub);
    if(active)Area(x,487,166,78,()=>lessonPicked=!lessonPicked);
   }
   if(lessonPicked&&lessonStep==2)FrontButton(518,582,244,49,"确认变身",TrainingAct,true,18);
   else g.Label(150,581,980,49,"只开放本步操作    ·    右键或 Esc 取消选择",16,sub);
  }
 }
}
