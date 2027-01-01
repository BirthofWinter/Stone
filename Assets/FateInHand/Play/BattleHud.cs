using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Table {
  const int brass=0xB49058,bronze=0x70563C,inkBlack=0x0E1119,ember=0xFF893D,aqua=0x50E5EC;
  Move? pick;
  int selectionWindow=-1;
  bool gear,foldLog;
  string hover;
  static readonly string[] labels={"普攻","移动","结束回合","变身","沉默","牵引","复制","下毒","排毒"};
  static readonly int[] glyph={0,1,10,2,4,5,6,7,3};
  void ResetHud(){pick=null;selectionWindow=-1;foldLog=false;}
  public void CancelAction(){
   if(Inspecting){ExitInspect();return;}
   if(gear)return;
   if(game==null&&screen==Front.Training){lessonPicked=false;lessonHand=0;hits.Clear();return;}
   if(game==null||Ending||Playing)return;
   if(pick.HasValue)pick=null;else if(peek)peek=false;
   hits.Clear();
  }
  static bool ConfirmMove(Move m)=>m==Move.Transform||m==Move.Pull||m==Move.Detox;
  const int CardW=92,CardH=120;
  bool InDrawPanel=>draw!=null&&!peek&&!Playing&&!Ending;
  int Side(PlayerInfo f)=>f.Team==1?14:1280-14-CardW;
  int Row(PlayerInfo f)=>roster.Length==2?146:80+(f.Seat-1)%2*136;
  int PawnX(PlayerInfo f)=>cam.X(sky.pawns[f.Seat-1].x);
  int PawnY(PlayerInfo f){var p=sky.pawns[f.Seat-1];return cam.Y(p.y,p.z);}
  bool OnFighter(PlayerInfo f){
   if(Over(Side(f),Row(f),CardW,CardH))return true;
   if(sky.pawns[f.Seat-1]==null)return false;
   int w=(int)(41*cam.zoom);
   return Over(PawnX(f)-w,PawnY(f)-2*w,2*w,2*w+9);
  }
  bool OnIsland(int i){
   Pt p=Sky.Island(i,roster.Length);
   double r=Sky.Radius(roster.Length)*cam.zoom;
   double dx=(pointerX-cam.X(p.x))/r,dy=(pointerY-cam.Y(0,p.z))/(r*.6*Sky.Depth(roster.Length));
   return dx*dx+dy*dy<=1.03;
  }
  void Choose(Move m,int window){
   if(game==null||!game.Mine||game.d.Window!=window||!game.Options().Any(o=>o.move==m))return;
   records=false;
   if(pick==m){pick=null;return;}
   pick=m;selectionWindow=window;
   if(!ConfirmMove(m))cam.Reset(roster.Length);
  }
  void CommitHud(Option o,int window){
   if(o==null||game==null||game.d.Window!=window||!game.Mine||Playing||draw!=null||Ending)return;
   if(o.move!=Move.End&&(pick!=o.move||selectionWindow!=window))return;
   var legal=game.Options().FirstOrDefault(v=>v.move==o.move&&v.target==o.target&&v.place==o.place);
   if(legal==null)return;
   pick=null;game.Act(window,legal,now-start);
  }
  void Plate(int x,int y,int w,int h,int edge=brass){
   Frame(x,y,w,h,0x120F11,inkBlack,2);
   Frame(x+2,y+2,w-4,h-4,edge,0x332A25,2);
   Frame(x+5,y+5,w-10,h-10,bronze,inkBlack);
  }
  void Gem(int x,int y,int hue){
   for(int j=-6;j<=6;j++)g.Box(x-6+Math.Abs(j),y+j,13-2*Math.Abs(j),1,brass);
   for(int j=-4;j<=4;j++)g.Box(x-4+Math.Abs(j),y+j,9-2*Math.Abs(j),1,hue);
   g.Box(x-1,y-2,2,2,white);
  }
  void Meter(int x,int y,float ratio,int c){
   g.Box(x,y,78,8,bronze);g.Box(x+1,y+1,76,6,0x08090D);
   if(ratio<=0)return;
   int len=Math.Min(76,Math.Max(1,(int)Math.Round(76*ratio)));
   g.Box(x+1,y+1,len,6,c);g.Box(x+1,y+1,len,1,pale);
  }
  string statusTitle,statusLine,statusRule;
  int statusX,statusY,statusId;
  void DescribeBadge(PlayerInfo f,int id,int bx,int by){
   statusId=id;statusX=bx;statusY=by;
   int round=InDrawPanel&&!Revealed?draw.Round:game.d.Round;
   string name;
   switch(id){
    case 7:
     name="中毒　·　来源 P"+f.PoisonSource;
     if(f.GraceTurn){
      statusLine="五回合内没有行动机会，已保留排毒机会。";
      statusRule="下次行动须排毒，否则立即毒发。排毒扣 1 点生命。";
     }else{
      statusLine=f.PoisonDeadline<=0?"排毒消耗一次行动，并扣 1 点生命。":
       (round==f.PoisonRound?"下回合起可排毒":"排毒还剩 "+(f.PoisonDeadline-round+1)+" 回合（含本轮）")+"，第 "+f.PoisonDeadline+" 回合结束时到期。";
      statusRule="排毒耗一次行动并扣 1 点生命。"+(f.HadDetoxTurn?"逾期毒发。":"始终无机会则顺延。");
     }
     break;
    case 13:
     name=f.Marked?"静止　·　下回合生效":"静止";
     statusLine=(f.Marked?"本轮行动资格保留。":"无法争夺行动权或行动。")+
      (f.FrozenUntil>0?"第 "+f.FrozenUntil+" 回合结束后解除。":"");
     statusRule="仍可参与技能判定、触发被动，也可被强制移动。";
     break;
    case 12:
     name=f.Revived?"已复生":"复生　·　被动";
     statusLine=f.Revived?"已消耗复生机会，再次阵亡将退出战斗。":"首次生命耗尽时原地复生，青色副条显示储备。";
     statusRule=f.Revived?"仅可移动和普攻，攻击力为 1。":"复生时移除复制技能、变身及异常状态。";
     break;
    default:
     bool weak=f.Form==Form.Weak,full=f.Form==Form.Complete;
     name="变身　·　"+(full?"完全":weak?"弱化":"普通")+"形态";
     statusLine=full?"攻击力 2，龙息依次攻击所有敌人。":weak?"攻击力降至 0.5，生命值与上限不变。":"攻击力提升至 1.5，普通攻击仍为单体。";
     statusRule=full?"先选首个目标。同地点直接命中，异地需判定。":"当前形态持续至本条生命结束。";
     break;
   }
   statusTitle="P"+f.Seat+"  "+Names[(int)f.Hero]+"    /    "+name;
  }
  void StatusPopup(){
   if(statusTitle==null||gear)return;
   if(InDrawPanel){
    Plate(290,615,700,102);
    g.Icon(statusId,309,627,26);
    g.Label(341,622,596,32,statusTitle,17,gold);
    g.Label(300,654,680,24,statusLine,15,white);
    g.Label(300,679,680,26,statusRule,15,pale);
    return;
   }
   int x=statusX<640?statusX-16:statusX-398,y=statusY+23;
   if(records&&x+414>987)x=570;
   Plate(x,y,414,110);
   g.Icon(statusId,x+15,y+12,26);
   g.Label(x+42,y+9,355,31,statusTitle,17,gold);
   g.Box(x+15,y+42,384,1,bronze);
   g.Label(x+10,y+46,394,25,statusLine,15,white);
   g.Label(x+10,y+72,394,26,statusRule,14,pale);
  }
  void HudCard(PlayerInfo f,Option op,int window,float? animated=null,bool danger=false){
   int x=Side(f),y=Row(f),team=f.Team==1?blue:red;
   bool mine=f.Seat==game.Seat,lit=op!=null,hot=OnFighter(f);
   int rim=lit?(hot?gold:ember):mine?gold:brass;
   if(mine||lit)Frame(x-3,y-3,CardW+6,CardH+6,rim,inkBlack,2);
   Plate(x,y,CardW,CardH,rim);
   Artwork((int)f.Hero,x+7,y+7,78,87);
   bool dead=animated.HasValue?animated.Value<=0:f.HP.Empty;
   bool forming=dead&&animated.HasValue&&f.Hero==Hero.Mimic&&((beat!=null&&beat.kind==Fx.Rebirth&&beat.b==f.Seat-1)||sequence.Any(e=>e.kind==Fx.Rebirth&&e.b==f.Seat-1));
   if(dead&&!forming)g.Box(x+7,y+7,78,87,0x232637);
   g.Box(x+7,y+75,78,19,inkBlack);
   g.Label(x+6,y+74,80,21,forming?"复生中":dead?"阵亡":"P"+f.Seat+" "+Names[(int)f.Hero],12,team);
   Meter(x+7,y+95,animated??f.HealthFill,(animated.HasValue?danger:f.HP.Critical)?0xFFCA36:f.Team==1?0x228CE9:0xD93C37);
   if(f.ReserveFill>0)Meter(x+7,y+105,f.ReserveFill,0x29C5AD);
   Gem(x+46,y+3,team);
   if(mine){Frame(x-3,y-4,28,26,gold,0x193C63,2);g.Label(x-3,y-4,28,26,"我",15,white);}
   if(!f.HP.Empty){
    int k=0;
    void Badge(int id){
     int dir=f.Team==1?1:-1;
     int bx=x+(dir==1?CardW+20:-20)+dir*36*k++,by=y+22;
     bool hot=Over(bx-16,by-16,32,32)&&!gear&&!(records&&!InDrawPanel&&bx>=987&&by>=131);
     g.Oval(bx,by,16,16,hot?gold:brass);g.Oval(bx,by,hot?13:14,hot?13:14,inkBlack);
     if(id==13)ChainBadge(bx,by);else g.Icon(id,bx-10,by-10,20);
     // Badges are read-only, even if a zoomed unit is behind them.
     Area(bx-16,by-16,32,32,()=>{});
     if(hot)DescribeBadge(f,id,bx,by);
    }
    if(f.Poisoned)Badge(7);
    if(f.Frozen||f.Marked)Badge(13);
    if(f.Form!=Form.Initial)Badge(f.Form==Form.Complete?8:2);
    if(f.Has(Hero.Mimic)||f.Revived)Badge(12);
    if(!Playing&&!Ending&&draw==null&&game.d.Stage==DuelPhase.Act&&game.d.Actor==f.Seat){
     Frame(x+CardW-43,y+5,41,21,gold,0x65421B,2);
     g.Label(x+CardW-43,y+5,41,21,"行动",13,white);
     g.Box(x+6,y+CardH-5,80,3,gold);
    }
    if(Over(x,y+CardH,CardW,16)&&!gear&&!(records&&!InDrawPanel&&x>980))FavorTip(f,x,y);
    {
     g.Label(x,y+118,CardW,18,new string('◆',f.Fortune)+new string('◇',5-f.Fortune),13,gold);
    }
   }
   if(Over(x,y,CardW,CardH)&&!lit)hover="P"+f.Seat+"  "+Names[(int)f.Hero]+"    "+f.Place+" 区    "+f.Status+"    眷顾 "+f.Fortune+"/5";
   if(lit)Area(x,y,CardW,CardH,()=>CommitHud(op,window));
  }
  void Field(Actions a,int window){
   int n=roster.Length;var d=game.d;
   for(int i=0;i<n;i++){
    int zone=i;var p=Sky.Island(i,n);
    int x=cam.X(p.x),y=cam.Y(0,p.z),r=(int)(Sky.Radius(n)*cam.zoom);
    var dest=pick==Move.Travel?a.items.FirstOrDefault(v=>v.move==Move.Travel&&v.Destination==zone):null;
    int ry=(int)(r*.6f*Sky.Depth(n));
    if(dest!=null){
     g.Oval(x,y,r,ry,aqua,3);
     g.Oval(x,y,r-5,ry-3,OnIsland(i)?white:0x247CB1,2);
     Area(x-r,y-ry,r*2,ry*2,()=>{if(OnIsland(zone))CommitHud(dest,window);});
    }
    int ly=y+ry+6;
    if(x>155&&x<1125&&ly>72&&ly<510){
     Frame(x-24,ly-14,48,28,0x9E5322,0xFFE5C2,2);
     Frame(x-22,ly-12,44,24,dest!=null?aqua:0xFAC773,0xFFF0CF);
     g.Label(x-22,ly-13,44,26,((Location)i).ToString(),19,0x53291D);
     if(dest!=null)Area(x-24,ly-14,48,28,()=>CommitHud(dest,window));
     else if(!pick.HasValue)Area(x-24,ly-14,48,28,()=>cam.mode=zone);
    }
   }
   DrawRoute(a.zone);
   foreach(var f in d.Fighters.Where(v=>!v.HP.Empty&&sky.pawns[v.Seat-1]!=null).OrderBy(PawnY)){
    int x=PawnX(f),y=PawnY(f),w=(int)(41*cam.zoom);
    var op=a.items.FirstOrDefault(v=>v.move==pick&&v.target==f.Seat);
    int c=op!=null?(OnFighter(f)?gold:ember):f.Team==1?blue:red;
    g.Oval(x,y,w,w/3,c,op!=null?4:2);
    if(op!=null){
     Area(x-w,y-2*w,w*2,w*2+9,()=>CommitHud(op,window));
     g.Oval(x,y,w+6,w/3+4,ember,2);
    }
    int ty=Math.Max(60,y-2*w-20-(cam.zoom>2.1f?(int)((cam.zoom-2.1f)*63):0));
    int labelX=x;
    if(f.Hero==Hero.Mort&&d.Fighters.Count(v=>v.Place==f.Place&&!v.HP.Empty)<=2){
     ty=Math.Max(60,ty-(int)(21*cam.zoom));
     if(ty==60)labelX+=f.Team==1?-w-12:w+12;
    }
    if(d.Fighters.Count(v=>v.Place==f.Place&&!v.HP.Empty)>2&&(f.Hero==Hero.Ignis||f.Hero==Hero.Mort)){
     int cx=cam.X(Sky.Island((int)f.Place,n).x);
     if(y>cam.Y(0,Sky.Island((int)f.Place,n).z)){
      labelX+=x<cx?-w:w;
      ty+=w/2;
     }else if(ty<=61){
      labelX+=x<cx?-w-18:w+18;
      ty+=16;
     }
    }
    string label=a.tags[f.Seat-1]??("P"+f.Seat);
    if(ty<454&&x>128&&x<1152){
     Frame(labelX-27,ty,54,22,c,inkBlack);
     g.Label(labelX-27,ty,54,22,label,13,c);
     if(op!=null)Area(labelX-27,ty,54,22,()=>CommitHud(op,window));
    }
   }
   foreach(var f in d.Fighters)HudCard(f,a.items.FirstOrDefault(o=>o.move==pick&&o.target==f.Seat),window);
  }
  IEnumerable<Move> Skills(PlayerInfo me){
   if(me.Has(Hero.Ignis))yield return Move.Transform;
   if(me.Has(Hero.Aurien)){yield return Move.Silence;yield return Move.Pull;}
   if(me.Has(Hero.Mimic))yield return Move.Copy;
   if(me.Has(Hero.Mort))yield return Move.Poison;
  }
  int Slot(Move m)=>m==Move.Attack?0:m==Move.Travel?1:m==Move.Detox?9:4+Skills(game.d.Me).ToList().IndexOf(m);
  const int TrayX=174,TrayY=555,Pitch=65;
  void Tray(Actions a,int window){
   var me=game.d.Me;
   Plate(162,544,804,173);
   for(int j=0;j<3;j++){
    int x=477+j*66;
    Plate(x,504,64,45);
    g.Icon(j==0?0:j==1?9:10,x+17,511,30);
    if(Over(x,504,64,45))hover=new[]{"普通行动　·　普攻 / 移动","主动技能　·　含复制获得的技能","特殊行动　·　满足条件时出现"}[j];
   }
   for(int j=0;j<3;j++)for(int i=0;i<12;i++){
    int x=TrayX+i*Pitch,y=TrayY+j*50;
    Frame(x,y,60,47,0x504A41,0x151A23);g.Box(x+6,y+2,48,1,0x2A3039);
   }
   foreach(int i in new[]{4,9}){
    int x=TrayX+i*Pitch-3;g.Box(x-1,554,3,149,brass);Gem(x,557,aqua);Gem(x,702,aqua);
   }
   void Skill(Move m){
    int x=TrayX+Slot(m)*Pitch,y=TrayY;
    bool enabled=a.items.Any(v=>v.move==m),hot=Over(x,y,60,47);
    var id=(int)m;bool breath=m==Move.Attack&&me.Form==Form.Complete;
    Frame(x,y,60,47,pick==m?0xFFCE54:hot?gold:enabled?brass:0x514C46,pick==m?0x68461D:inkBlack,pick==m?3:1);
    g.Icon(breath?8:glyph[id],x+10,y+4,39,enabled);
    SkillBadge(m,x,y,hot,enabled);
    if(hot&&pick!=m&&enabled)hover=(breath?"龙息":labels[id])+(enabled?"    ·    点击选择":!game.Mine?"    ·    等待行动":"    ·    当前不可用    "+me.Status);
    if(enabled)Area(x,y,60,47,()=>Choose(m,window));
   }
   Skill(Move.Attack);Skill(Move.Travel);
   foreach(var skill in Skills(me))Skill(skill);
   if(a.items.Any(o=>o.move==Move.Detox))Skill(Move.Detox);
   var end=a.items.FirstOrDefault(v=>v.move==Move.End);
   int color=end==null?bronze:Over(1043,554,142,142)?gold:brass;
   g.Oval(1114,625,80,80,inkBlack);g.Oval(1114,625,76,76,color,4);
   g.Oval(1114,625,69,69,0x172234);g.Oval(1114,625,68,68,color,1);
   Gem(1040,625,aqua);Gem(1188,625,aqua);
   g.Label(1054,565,120,36,"✦",21,color);
   g.Label(1048,600,132,49,"结束回合",24,end==null?sub:gold);
   g.Label(1054,649,120,36,"✦",21,color);
   if(end!=null&&Over(1044,555,140,140))hover=me.GraceTurn?"结束行动将立即毒发":"结束回合　·　放弃本次行动机会";
   if(end!=null)Area(1038,549,152,152,()=>{if(Math.Pow(pointerX-1114,2)+Math.Pow(pointerY-625,2)<=5776)CommitHud(end,window);});
  }
  void BattleHud(){
   var d=game.d;int window=d.Window;hover=null;
   tipMove=null;var a=Plan();
   Field(a,window);Tray(a,window);
   Plate(374,7,532,46);
   int sec=(int)Math.Max(0,(d.Deadline-MatchTime+999)/1000);
   OrderBar();
   g.Icon(15,797,16,27);
   g.Label(826,9,70,42,online?.Waiting==true?"同步中":sec+" 秒",17,sec<=5?red:white);
   Button(16,13,76,34,"全景",()=>cam.mode=-1,cam.mode==-1,15);
   Button(98,13,76,34,"跟随",()=>{if(pick!=Move.Travel)cam.mode=-2;},cam.mode==-2,15);
   if(cam.mode!=-1&&!pick.HasValue){
    for(int i=0;i<roster.Length;i++){
     int place=i;
     Button(181+i*43,13,39,34,((Location)i).ToString(),()=>cam.mode=place,cam.target==place,15);
    }
   }
   Button(1006,13,122,36,LeaveText,Menu,false,16);
   string info=hover??a.hint;
   if(online?.Waiting==true)info=online.WaitText;
   if(info==null&&pick.HasValue)info=(pick==Move.Attack&&d.Me.Form==Form.Complete?"龙息　·　选择首个敌人":labels[(int)pick]+(pick==Move.Travel?"　·　选择亮起的地点":"　·　请选择角色或头像"))+"　　右键取消";
   if(info==null)info=online?.Waiting==true?online.WaitText:d.Me.HP.Empty?"已阵亡　·　观战中":d.Me.Guidance;
   if(pick.HasValue&&d.Me.GraceTurn&&pick!=Move.Detox&&a.hint==null)info+="　·　未排毒将毒发";
   if(!string.IsNullOrEmpty(info)){
    int w=Math.Min(788,Math.Max(280,info.Length*16+46));
    Frame(562-w/2,468,w,35,brass,inkBlack,2);
    g.Label(570-w/2,469,w-16,33,info,15,pale);
   }
   if(pick.HasValue&&ConfirmMove(pick.Value)){
    var op=a.items.FirstOrDefault(v=>v.move==pick);
    Button(680,506,142,35,"确认"+labels[(int)pick],()=>CommitHud(op,window),true,17);
    Button(830,506,92,35,"取消",CancelAction,false,16);
   }
   if(draw!=null)Button(694,505,208,37,"返回猜拳",()=>peek=false,true,17);
   BattleLog();
   if(tipMove.HasValue&&!gear)SkillPanel(tipMove.Value);
  }
  void PassiveHud(string title){
   pick=null;hover=null;
   var d=game.d;
   Plate(374,7,532,46);g.Label(383,8,514,43,title,19,gold);
   Button(1006,13,122,36,LeaveText,Menu,false,16);
   for(int i=0;i<d.Fighters.Count;i++){
    var f=d.Fighters[i];bool danger=critical[i];
    float ratio=before[i];
    if(!RoundIntro&&!Holding&&i==beat.b&&progress>=Beat.Contact){
     float next=beat.kind!=Fx.Rebirth&&sequence.Any(e=>e.kind==Fx.Rebirth&&e.b==i)?0:Fraction(f);
     ratio+=(next-ratio)*Math.Min(1,(progress-Beat.Contact)*4);danger=f.HP.Critical;
    }
    HudCard(f,null,d.Window,RoundIntro?null:(float?)ratio,danger);
   }
   Tray(new Actions{items=new List<Option>()},d.Window);
   BattleLog();
  }
  void BattleLog(){
   bool besideDraw=InDrawPanel;
   int left=besideDraw?996:987;
   int bottom=besideDraw&&records?711:539;
   int y=records?(besideDraw?350:131):foldLog?497:403;
   int step=besideDraw?46:53;
   Area(left,y,1273-left,bottom-y,()=>{});
   Plate(left,y,1273-left,bottom-y);
   g.Label(left+8,y+4,190,28,"对决记录   "+PublicCount,16,gold);
   Button(1193,y+5,31,26,"−",()=>{foldLog=!records;records=false;},false,16);
   Button(1229,y+5,31,26,"+",()=>{records=!records;foldLog=false;},records,16);
   if(!records&&foldLog)return;
   int end=records?End:PublicCount,first=Math.Max(0,end-(records?6:3));
   for(int i=first;i<end;i++){
    int row=i-first;
    string text=game.log[i];
    if(!records&&text.Length>18)text=text.Substring(0,17)+"…";
    g.Label(left+10,y+34+row*(records?step:31),1273-left-20,records?step-1:30,records?WrapEntry(text):text,besideDraw&&records?13:14,i+1==PublicCount?pale:sub);
   }
   if(records){
    Button(left+10+0*(besideDraw?65:68),bottom-48,62,34,"开局",()=>Pin(0),false,14);
    Button(left+10+1*(besideDraw?65:68),bottom-48,62,34,"更早",()=>ScrollHistory(-6),false,14);
    Button(left+10+2*(besideDraw?65:68),bottom-48,62,34,"较新",()=>ScrollHistory(6),false,14);
    Button(left+10+3*(besideDraw?65:68),bottom-48,62,34,"最新",()=>Pin(PublicCount),false,14);
   }
  }
 }
}
