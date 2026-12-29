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
  }
  void TickEnding(){
   if(!Settling&&now-finishAt>=CelebrationMs){
    Settling=true;finishAt=now;hits.Clear();ResetPose();
   }
   if(Settling){
    if(now-finishAt>=SettlementMs){hits.Clear();ReturnToRoom();}
    return;
   }
   cam.Tick(game,now,true);
   ResetPose();
   float elapsed=(now-finishAt)*.001f;
   foreach(var f in game.d.Fighters){
    if(f.HP.Empty||f.Team!=game.d.WinningTeam)continue;
    int i=f.Seat-1;
    var pawn=sky.pawns[i];if(pawn==null)continue;
    Pt c=to[i];
    float t=Math.Max(0,elapsed-.14f*i);
    float u=t%.92f/.92f;
    float lift=t<2.76f?4*u*(1-u):0;
    pawn.y=c.y+lift*24;
    pawn.sx=pawn.sz=1-.055f*lift;pawn.sy=1+.11f*lift;
    for(int j=0;j<19;j++){
     float s=(elapsed*.54f+j*.38197f)%1;
     float a=j*2.4f+elapsed*.85f;
     float radius=40+15*Sin(s*3.14);
     Dot(j%3==0?5:1,c.x+radius*Cos(a),c.y+6+105*s,c.z+radius*Sin(a),3.6f*Sin(s*Math.PI),1.8f);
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
    g.Label(300,0,680,64,mode+"    /    第 "+d.Round+" 回合",20,sub);
    int y=79-(int)(125*Math.Pow(1-Unit(elapsed/460f),3));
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
    Button(1148,13,112,37,music?"音乐  开":"音乐  关",()=>music=!music,false,15);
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
