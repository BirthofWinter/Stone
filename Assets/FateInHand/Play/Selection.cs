using System;
using FateInHand.Core;

namespace FateInHand.Play {
 public partial class Sky {
  public void Showcase(Hero hero,int team,int variant,bool reveal){
   string key=reveal?"lineup":$"select/{hero}/{team}/{variant}";
   if(signature==key)return;
   signature=key;parts.Clear();pawns.Clear();revision++;
   if(reveal)return;
   var pad=New(243,-9,-72);pad.sz=.76f;
   pad.Ring(navy,0,-34,0,86,119,33,16);
   pad.Ring(gold,0,-1,0,119,119,4,16);
   pad.Ring(stone,0,3,0,119,113,6,16);
   pad.Ring(navy,0,9,0,99,97,2,24);
   pad.Ring(team==1?0x57C6FF:0xFF8292,0,11,0,85,85,1,24);
   pad.Ring(stone,0,12,0,82,82,1,24);
   var form=hero==Hero.Ignis?(Form)variant:hero==Hero.Mimic&&variant>=3?Form.Complete:Form.Initial;
   var actor=Figure(hero,form,team,0,hero==Hero.Mimic&&variant==1,false,variant>=2?3:0,variant==4);
   actor.x=243;actor.z=pad.z=hero==Hero.Mimic?-28:hero==Hero.Mort?-55:hero==Hero.Aurien?14:-72;actor.sx=actor.sy=actor.sz=hero==Hero.Mimic?2.15f:1.78f;
   actor.y=4.6f-7*actor.sy;
   AttachMarker(actor,team,47*actor.sx);
   pawns.Add(actor);
  }
 }
 public partial class Table {
  public const int RevealMs=4000;
  public bool Lineup{get;private set;}
  long revealAt;
  int variant;
  bool reading;
  public bool Inspecting{get;private set;}
  void ExitInspect(){
   Inspecting=false;cam.Reset();hits.Clear();
  }
  void Inspect(int form){
   ShowHero(form);Inspecting=true;
   var body=sky.pawns[0];
   float left=float.MaxValue,right=float.MinValue,top=float.MinValue,bottom=float.MaxValue;
   foreach(var group in body.faces.Values)foreach(var point in group){
    float x=point.x*body.sx,h=point.y*body.sy*.8f-point.z*body.sz*.6f;
    left=Math.Min(left,x);right=Math.Max(right,x);
    top=Math.Max(top,h);bottom=Math.Min(bottom,h);
   }
   // Fit the projected vertices between the header and form switcher.
   cam.zoom=Math.Min(7f,Math.Min(920/Math.Max(1,right-left),493/Math.Max(1,top-bottom)));
   cam.x=body.x+(left+right)*.5f;
   cam.z=body.z+(31/cam.zoom-body.y*.8f-(top+bottom)*.5f)/.6f;
  }
  void InspectHud(){
   Hero hero=roster[select];
   g.Label(467,9,346,45,Names[(int)hero],25,gold);
   Button(992,13,168,38,"返回选角",ExitInspect,false,17);
   g.Box(0,612,1280,108,dark);
   var forms=hero==Hero.Ignis?dragonForms:hero==Hero.Mimic?mimicForms:new string[0];
   for(int i=0;i<forms.Length;i++){
    int k=i;Button(640-74*forms.Length+i*148,626,138,42,forms[i],()=>Inspect(k),variant==i,18);
   }
   g.Label(340,forms.Length==0?645:675,600,30,"右键或 Esc 返回选角",16,sub);
  }
  static readonly string[] epithets={"失落的龙王","星辰贤者","千变之灵","疫雾医师"};
  static readonly string[] mimicForms={"初始","复生","双核心","变身","沉默"};
  static readonly string[] dragonForms={"初始","弱化","普通","完全"};
  static readonly int[] artX={91,442,911,1318};
  static readonly int[] artY={116,155,168,133};
  static readonly System.Random picker=new System.Random();
  void Artwork(int hero,int x,int y,int w,int h){
   g.Art(x,y,w,h,artX[hero],artY[hero],286,328);
  }
  void ShowHero(int form=0){
   if(Inspecting)ExitInspect();
   Lineup=reading=false;variant=form;
   sky.Showcase(roster[select],select<roster.Length/2?1:2,variant,false);
  }
  void Pick(Hero hero){roster[select]=hero;ShowHero();}
  void SwitchMode(int size){
   if(roster.Length==size)return;
   roster=size==2?new[]{roster[0],roster[3]}:new[]{roster[0],Hero.Aurien,Hero.Mimic,roster[1]};
   localSeat=1;select=0;ShowHero();
  }
  void RevealTeams(){
   Lineup=true;Emit("Chime");revealAt=now;hits.Clear();
   sky.Showcase(roster[0],1,0,true);
  }
  void TickSetup(){
   if(screen!=Front.Selection||Inspecting)return;
   if(Lineup){
    if(now-revealAt>=RevealMs){hits.Clear();Begin();}
    return;
   }
   var pawn=sky.pawns[0];
   float wave=Sin(now*.003);
   if(roster[select]==Hero.Mimic){
    float stretch=1+.035f*wave+.009f*Sin(now*.006-.7);
    pawn.sy=2.15f*stretch;
    pawn.sx=pawn.sz=2.15f/(float)Math.Sqrt(stretch);
   }else pawn.sy=1.78f+.035f*wave;
  }
  void Area(int x,int y,int w,int h,Action a){hits.Add(Tuple.Create(x,y,w,h,a));}
  string Detail(Hero hero){
   switch(hero){
    case Hero.Ignis:
     return new[]{"每局可变身一次，连续判定两次。胜场决定本局形态。","零胜 · 攻击力降至 0.5，生命值不变。","一胜 · 攻击力升至 1.5，仍为同地点单体攻击。","两胜 · 龙息依次攻击所有敌人，异地目标需单独判定。"}[variant];
    case Hero.Aurien:
     return roster.Length==2?"沉默从下回合生效。牵引可将对手拉到自己身边。":"可远程普攻静止的敌人。牵引聚拢其他人后随机转移。";
    case Hero.Mimic:
     if(variant==2)return "示例 · 学会伊格尼斯和奥瑞恩的技能后，体内出现红、紫两颗核心。";
     if(variant==3)return "示例 · 学会变身后发动技能，米米克长出龙角、龙翼和火尾。";
     if(variant==4)return "示例 · 双核心米米克变身后施放沉默，短暂长出白须。";
     return variant==0?"复制目标时两胜可学习技能。胜场能增加复生储备。":"首次阵亡时原地复生，清除异常和技能，可移动与普攻。";
    default:return "同地点必定中毒，异地需判定获胜。目标有五回合排毒。";
   }
  }
  void Setup(){
   if(Lineup){PaintLineup();return;}
   if(Inspecting){InspectHud();return;}
   Area(735,147,305,230,()=>Inspect(variant));
   Button(1083,335,128,36,"放大查看",()=>Inspect(variant),false,16);
   Button(948,13,160,37,"返回主界面",()=>screen=Front.Home,false,16);
   int n=roster.Length;
   Hero hero=roster[select];int id=(int)hero;
   int tint=select<n/2?blue:red;
   Button(456,12,170,40,"1v1  单挑",()=>SwitchMode(2),n==2);
   Button(654,12,170,40,"2v2  团队",()=>SwitchMode(4),n==4);
   Frame(29,83,482,451,0x495A75,dark);
   g.Label(45,90,221,43,"角 色 选 择",25,gold);
   Button(352,95,136,34,"随机选择",()=>Pick((Hero)picker.Next(4)),false,16);
   for(int i=0;i<4;i++){
    int k=i,x=46+i%2*227,y=142+i/2*190;
    bool on=i==id;
    Frame(x,y,218,180,on?gold:0x364B68,on?0x30293A:panel,on?3:1);
    Artwork(i,x+8,y+8,141,164);
    g.Label(x+151,y+6,62,168,string.Join("\n",Names[i].ToCharArray()),21,on?gold:white);
    Area(x,y,218,180,()=>Pick((Hero)k));
   }
   g.Label(526,93,210,32,"P"+(select+1)+(select+1==localSeat?"  你":"  电脑"),18,tint);
   g.Label(526,128,210,44,Names[id],30,gold);
   g.Label(526,175,210,36,epithets[id],18,pale);
   if(hero==Hero.Ignis||hero==Hero.Mimic){
    var labels=hero==Hero.Ignis?dragonForms:mimicForms;
    for(int j=0;j<labels.Length;j++){
     int k=j;Button(883-55*labels.Length+110*j,386,103,36,labels[j],()=>ShowHero(k),variant==j,16);
    }
   }
   Frame(537,437,691,97,0x415474,dark);
   g.Label(549,444,667,36,Kit[id],22,gold);
   g.Label(549,482,667,40,Detail(hero),18,white);
   g.Box(0,553,1280,167,dark);
   g.Label(33,560,582,37,"点下方席位，再选角色或点击「由我控制」切换视角。",17,sub);
   Button(647,558,178,40,select+1==localSeat?"当前操控 P"+localSeat:"由我控制",()=>localSeat=select+1,select+1==localSeat,16);
   for(int i=0;i<n;i++){
    int k=i,x=35+(4-n)*102+i*204,c=i<n/2?blue:red;
    Frame(x,607,194,77,i==select?gold:0x3B4C66,i==select?0x27334B:panel,i==select?2:1);
    Portrait(i+1,x+40,616);
    g.Label(x+71,614,115,26,"P"+(i+1)+(i+1==localSeat?"  你":i<n/2?"  蓝队":"  红队"),16,c);
    g.Label(x+71,640,115,33,Names[(int)roster[i]],19,white);
    Area(x,607,194,77,()=>{select=k;ShowHero();});
   }
   Button(902,592,322,63,"确 认 阵 容",RevealTeams,true,23);
   g.Label(880,660,366,34,"形态仅供预览，开局使用初始形态",15,sub);
   Button(1083,445,128,32,"技能详情",()=>reading=true,false,16);
   if(reading)PaintSkills(id);
  }
  string[] SkillLines(int id){
   string[] lines;
   switch((Hero)id){
    case Hero.Ignis:
     lines=new[]{"变身    ·    每局一次","与敌方判定两次。若两名敌人存活，则各判定一次。",
      "零胜弱化，一胜普通，两胜完全。形态持续至本局结束。",
      "形态    ·    普攻变化","弱化和普通形态分别造成 0.5 和 1.5 伤害。弱化不扣生命。",
      "完全形态每次对所有敌人发动龙息，自选先后顺序。","同地点直接造成 2 点伤害，异地逐个判定，获胜才命中。"};break;
    case Hero.Aurien:
     lines=new[]{"沉默    ·    冷却 "+(roster.Length==2?3:2)+" 回合","指定一名可选敌人判定两次，不受距离限制。",
      "下回合起，两胜使其静止两回合，一胜静止一回合，零胜自己静止一回合。",
      "牵引    ·    每局一次","无需判定，发动后立即改变位置。",
      roster.Length==2?"牵引将对手拉至你的位置，自己留在原地。":"牵引将其他存活者拉至你的原位置，自己随机转移到另一地点。",
      roster.Length==2?"单挑时无法远程普攻静止目标。":"团队战可远程普攻静止的敌人。"};break;
    case Hero.Mimic:
     lines=new[]{"复制    ·    冷却两回合","与其他存活角色判定两次，可跨地点选择队友或敌人。",
      "两胜学习技能并增加复生储备，一胜仅增加储备，零胜当前生命减半。",
      "复生    ·    被动","初始生命 4，耗尽后原地复生。储备初始为 1，最高为 4。",
      "复生清除所有技能、形态和异常状态，保留尚未执行的行动资格。",
      "复生后可移动、普通攻击或结束行动。"};break;
    default:
     lines=new[]{"下毒    ·    成功后冷却两回合","指定一名未中毒的敌人。同地点直接中毒，异地判定一次。",
      "远程判定失败没有效果，也不会进入冷却。",
      "排毒    ·    消耗一次行动","从中毒的下一回合起，目标须在五回合内自行排毒，扣除 1 点生命。",
      "有过行动机会却未排毒，毒发时当前生命耗尽。",
      "若期间一直没有行动机会，则保留下一次排毒机会。"};break;
   }
   return lines;
  }
  void PaintSkills(int id){
   hits.Clear();g.Dim();
   var lines=SkillLines(id);
   Frame(220,99,840,522,0xA68B58,dark,2);
   g.Label(250,120,780,48,Names[id]+"    ·    "+epithets[id],26,gold);
   g.Box(272,180,736,1,0x4C5161);
   for(int i=0;i<lines.Length;i++){
    bool heading=i==0||i==3;
    g.Label(238,192+i*44+(i>=3?14:0),804,42,lines[i],heading?21:18,heading?gold:white);
   }
   Button(527,547,226,48,"返回选角",()=>reading=false,true);
  }
  void PaintLineup(){
   int n=roster.Length;
   float u=Unit((now-revealAt)/(float)RevealMs);
   int slide=(int)(410*Math.Pow(1-Unit(u*8),3));
   g.Label(330,0,620,64,(n==2?"1v1":"2v2")+"    /    阵 容 公 示",23,gold);
   for(int i=0;i<n;i++){
    bool left=i<n/2;
    int x=(n==2?(left?250:780):new[]{40,309,721,990}[i])+(left?-slide:slide);
    int c=left?blue:red,id=(int)roster[i];
    Frame(x,134,250,385,c,left?0x102542:0x301C30,2);
    Artwork(id,x+8,142,234,268);
    g.Label(x,419,250,30,"P"+(i+1)+(i+1==localSeat?"   你":left?"   蓝队":"   红队"),18,c);
    g.Label(x,450,250,37,Names[id],25,white);
    g.Label(x,486,250,26,Kit[id],16,sub);
   }
   g.Label(564,260,152,108,"VS",58,gold);
   g.Box(0,555,1280,165,dark);
   g.Label(340,571,600,44,"浮 空 遗 迹",27,gold);
   g.Label(341,626,598,35,"即将随机分配出生地点",17,sub);
   if(online!=null){Button(58,609,180,46,"退出对局",Menu);return;}
   Button(58,609,180,46,"返回选角",()=>ShowHero());
   if(now-revealAt>=500)Button(1042,609,180,46,"立即开战",Begin,true);
   g.Box(360,679,560,4,panel);g.Box(360,679,(int)(560*u),4,gold);
  }
 }
}
