using System;
using FateInHand.Core;

namespace FateInHand.Play {
 public enum Front { Home, Codex, Guide, Settings, Selection, Lan, Archive }
 public partial class Table {
  public Front screen=Front.Home;
  public bool revealSound=true,followStart,openLog;
  public int Preferences {
   get=>(music?1:0)|(revealSound?2:0)|(followStart?4:0)|(openLog?8:0)|(battleAudio?0:16)|(timerAudio?0:32);
   set{
    if(value<0||value>63)return;
    music=(value&1)!=0;revealSound=(value&2)!=0;followStart=(value&4)!=0;openLog=(value&8)!=0;
    battleAudio=(value&16)==0;timerAudio=(value&32)==0;
   }
  }
  int heroPage,lesson;
  Hand practice,opponent=Hand.Rock;
  static readonly string[] tales={
   "伊格尼斯想解除古老的诅咒。\n他坚信自己是龙王，哪怕头顶还扣着半块蛋壳。",
   "奥瑞恩来研究命运魔法。\n他带了厚厚一摞笔记，第一页写着「先出布试试」。",
   "米米克本来只是路过。\n看见大家都往遗迹里走，它也悄悄跟了进来。",
   "莫尔特四处寻找万能药。\n他随身带了两只瓶子，建议先看清标签。"
  };
  void FrontButton(int x,int y,int w,int h,string text,Action run,bool main=false,int size=21){
   Frame(x,y,w,h,main?0xFFE1A1:0xB89A67,main?0xEDBD64:0x101C35,2);
   g.Label(x,y,w,h,text,size,main?0x211932:pale);
   Area(x,y,w,h,run);
  }
  void EnterSelection(){
   screen=Front.Selection;select=localSeat-1;ShowHero();
  }
  void PaintHome(){
    g.Home();
    Frame(21,309,397,318,0xA58959,0x0C172E,2);
    g.Label(36,318,367,50,"浮 空 遗 迹",24,gold);
    Button(44,380,169,50,"1v1  单挑",()=>SwitchMode(2),roster.Length==2,20);
    Button(225,380,169,50,"2v2  团队",()=>SwitchMode(4),roster.Length==4,20);
    FrontButton(44,452,350,72,"开 始 试 炼",EnterSelection,true,28);
    FrontButton(44,537,350,52,"局域网   1v1  /  2v2",OpenLan,false,21);
    g.Label(31,590,376,32,"本地试炼  ·  局域网真人对战",16,sub);
    FrontButton(1020,6,256,71,"游 戏 设 置",()=>screen=Front.Settings);
    if(journal!=null)FrontButton(683,642,184,67,"对局历史",OpenArchive);
    FrontButton(880,642,184,67,"角色图鉴",()=>{heroPage=(int)roster[localSeat-1];screen=Front.Codex;});
    FrontButton(1077,642,192,67,"玩法说明",()=>{screen=Front.Guide;lesson=0;practice=0;opponent=Hand.Rock;});
    g.Label(12,673,168,35,"V0.8.5",16,white);
  }
  void PaintFront(){
   PaintHome();
   if(screen==Front.Home)return;
   hits.Clear();g.Dim();
   Frame(95,46,1090,628,0xBA995F,dark,2);
   if(screen==Front.Archive){PaintStats();return;}
   if(screen==Front.Lan){PaintLan();return;}
   g.Label(300,64,680,55,screen==Front.Codex?"角 色 图 鉴":screen==Front.Guide?"玩 法 说 明":"游 戏 设 置",30,gold);
   g.Box(128,129,1024,1,0x655942);
   Button(132,73,146,38,"返回主界面",()=>screen=Front.Home,false,16);
   if(screen==Front.Codex)Codex();
   else if(screen==Front.Guide)Guide();
   else Settings();
  }
  void Codex(){
   for(int i=0;i<4;i++){
    int k=i;
    Button(139+253*i,150,242,48,Names[i],()=>heroPage=k,heroPage==i,20);
   }
   int id=heroPage;
   Frame(143,220,256,292,0xAB8B54,panel,2);Artwork(id,151,228,240,276);
   g.Label(132,519,278,44,epithets[id],21,gold);
   Button(141,577,261,54,"选为 P"+localSeat+" 并进入选角",()=>{roster[localSeat-1]=(Hero)heroPage;EnterSelection();},true,18);
   int x=415;
   var lines=SkillLines(id);
   for(int j=0;j<lines.Length;j++){
    bool head=j==0||j==3;
    g.Label(x,219+40*j+(j>=3?15:0),740,40,lines[j],head?21:17,head?gold:white);
   }
   g.Box(458,531,655,1,0x42516B);
   g.Label(x,546,740,80,tales[id],18,sub);
  }
  void Guide(){
   string[] topics={"猜拳练习","行动顺序","移动与战斗","状态与胜负"};
   for(int i=0;i<4;i++){
    int k=i;Button(139+253*i,150,242,48,topics[i],()=>lesson=k,lesson==i,19);
   }
   if(lesson==0){
    g.Label(135,221,1010,38,"石头胜剪刀     ·     剪刀胜布     ·     布胜石头",22,gold);
    g.Label(130,267,1020,40,"对手出了「"+handNames[(int)opponent]+"」。点选能赢它的手势。",19,white);
    for(int i=0;i<3;i++){
     int x=347+205*i;Hand h=new[]{Hand.Scissors,Hand.Rock,Hand.Paper}[i];
     Frame(x,326,176,152,h==practice?gold:0x475B77,panel,2);
     Gesture(h,x+42,337,92,102);g.Label(x,440,176,30,handNames[(int)h],18,white);
     Area(x,326,176,152,()=>practice=h);
    }
    bool win=practice!=0&&Contest.Beats(practice,opponent);
    string result=practice==0?"练习不限时，可随时改选。":practice==opponent?"平局，再试一次。":win?"答对了！"+handNames[(int)practice]+"胜"+handNames[(int)opponent]+"。":"这次输了，换一个手势试试。";
    g.Label(245,495,790,40,result,20,win?positive:pale);
    Button(538,548,204,41,"换一题",()=>{practice=0;opponent=(Hand)((int)opponent%3+1);});
    g.Label(140,603,1000,41,"实战中请在 15 秒内点击「确认出拳」。提交后无法更改，未确认按超时处理。",17,sub);
    return;
   }
   string[] lines=lesson==1?new[]{
    "争夺行动权","单挑每回合一人行动。团队战四人存活时两人行动，剩两人或三人时一人行动。",
    "同队也能拿到两个名额。超时者本轮淘汰，剩余人数不超过空缺时直接晋级。",
    "多人猜拳","只有一种或同时出现三种手势时重猜。胜者过多时由胜者继续争夺。",
    "胜者不足时先锁定名额，其余人争夺剩余名额。同时晋级时再猜拳决定先后。"
   }:lesson==2?new[]{
    "移动与攻击","先点底栏，再点人物或头像攻击，点相邻平台移动。右键或 Esc 取消，共用 15 秒。",
    "只能移动到相邻地点。通常只能攻击同地点的敌人，部分角色有远程能力。",
    "技能判定","需要猜拳的技能会开启独立的 15 秒判定，平局重猜。动画不消耗操作时间。",
    "点地点字母拉近镜头。猜拳时也能查看战场和战斗记录，倒计时仍会继续。"
   }:new[]{
    "状态提示","黄色血条表示生命值不超过 1。静止期间跳过行动权争夺，仍能参与技能判定。",
    "中毒后从下回合起有五回合排毒。若一直没有行动机会，将保留下一次排毒机会。",
    "对局胜负","敌方全员真正阵亡即获胜。米米克首次生命耗尽时原地复生。",
    "阵亡后可继续观战，无需确认公示。结算页保留 15 秒，可返回选角或再来一局。"
   };
   for(int i=0;i<6;i++)g.Label(149,236+53*i+(i>=3?16:0),982,51,lines[i],i%3==0?23:19,i%3==0?gold:white);
   Button(527,585,226,48,"进入选角",EnterSelection,true);
  }
  void Settings(){
   string[] labels={"背景音乐","猜拳揭晓音效","战斗与阵容音效","最后五秒提示","开局镜头","开局战斗记录"};
   int[] flags={1,2,16,32,4,8};
   for(int i=0;i<labels.Length;i++){
    int mask=flags[i],y=149+i*62;
    bool negative=mask>=16;
    bool enabled=((Preferences&mask)!=0)!=negative;
    g.Box(221,y,838,56,panel);
    g.Label(249,y,301,56,labels[i],20,white);
    Button(704,y+7,149,42,i==4?"全景":"关闭",()=>Preferences=negative?Preferences|mask:Preferences&~mask,!enabled);
    Button(870,y+7,149,42,i==4?"跟随":"开启",()=>{
     Preferences=negative?Preferences&~mask:Preferences|mask;
     if(mask==16)Emit("Chime");
     if(mask==32)Emit("Tick");
    },enabled);
   }
   g.Label(200,521,880,44,"声音设置立即生效，镜头与记录设置在下次开局时生效。",17,sub);
   Button(300,584,236,48,"恢复默认",()=>Preferences=3);
   Button(744,584,236,48,"完成",()=>screen=Front.Home,true);
  }
 }
}
