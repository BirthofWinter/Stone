using System;
using System.Net;
using FateInHand.Core;

namespace FateInHand.Play {
 public partial class Table {
  public Action<string> CopyAddress;
  bool returningToRoom;
  long copiedUntil;
  string copyLabel;
  void CopyRoom(string ip){
   try{CopyAddress.Invoke(ip);copyLabel="地址已复制";}
   catch(Exception){copyLabel="请手动复制";}
   copiedUntil=now+2400;
  }
  bool RoomAvailable=>online!=null&&link!=null&&link.Error==null;
  void ReturnToRoom(){
   if(!RoomAvailable){Menu();return;}
   FinishStats(1);summary=false;ResetSelection();
   online=null;screen=Front.Lan;selectedSeat=0;queuedAt=now;
   returningToRoom=true;
  }
  LanLink link;
  LanCombat online;
  IPAddress[] interfaces;
  int adapter,lanSize=2,joinSeat=2;
  Hero chosen;
  string address="",notice="";
  long connectingAt,roomNoticeUntil;
  int lastOccupancy,matchFailures;
  string roomNotice="";
  internal int SlowSeat=>link?.SlowSeat??0;
  long MatchTime=>online?.Time??now-start;
  string LeaveText=>online==null?"返回选角":"退出对局";
  void OpenLan(){
   interfaces=LanLink.Addresses();adapter=0;notice="";screen=Front.Lan;
   chosen=roster[localSeat-1];lanSize=roster.Length;joinSeat=2;
  }
  bool privateRoom,matchOpen=true,editingPin,browsing,searching,autoJoin;
  string code="";
  int selectedSeat,page;
  long searchSince,createAfter;
  LanDirectory directory,competing;
  void StopListing(){competing?.Dispose();competing=null;directory?.Dispose();directory=null;browsing=searching=false;}
  public void CloseLan(){returningToRoom=false;copiedUntil=0;FinishStats(4);queuedAt=-1;lastOccupancy=0;roomNoticeUntil=0;StopListing();link?.Dispose();link=null;online=null;autoJoin=false;selectedSeat=0;}
  void ReturnLan(string message){
   FinishStats(message.Contains("同步")?3:2);
   CloseLan();Menu();hits.Clear();screen=Front.Lan;notice=message;
  }
  void Browse(bool quick,bool retry=false){
   if(!retry)matchFailures=0;queuedAt=quick?now:-1;
   StopListing();page=0;notice="";editingPin=false;
   directory=new LanDirectory(interfaces[adapter],false);
   browsing=true;searching=quick;searchSince=now;createAfter=now+3000+new Random(Guid.NewGuid().GetHashCode()).Next(2200);
  }
  void JoinListed(IPAddress ip,bool quick){
   if(!quick)queuedAt=now;StopListing();notice="";address=ip.ToString();autoJoin=quick;
   link=new LanLink(0,lanSize,ip,chosen,false,"",true,quick);
  }
  void Connect(bool host){
   if(host&&!privateRoom&&code.Length!=0){notice="设置密码请切换到私密房，或先清空密码";return;}
   var ip=interfaces[adapter];
   if(!host&&(!IPAddress.TryParse(address,out ip)||ip.ToString()!=address||!LanLink.Allowed(ip))){
    notice="请输入房主显示的完整局域网 IPv4 地址";return;
   }
   StopListing();editingPin=false;notice="";selectedSeat=0;
   queuedAt=now;link=new LanLink(host?1:joinSeat,lanSize,ip,chosen,privateRoom,code,matchOpen);code="";
  }
  void PollLan(long ms){
   if(link==null){
    if(!browsing)return;
    directory.Tick(ms);
    if(searching&&ms-searchSince>550){
     var target=Array.Find(directory.Rooms(lanSize),r=>r.Match&&r.Count<lanSize);
     if(target!=null)JoinListed(target.Address,true);
     else if(ms>=createAfter&&!directory.Failed){
      StopListing();autoJoin=true;link=new LanLink(1,lanSize,interfaces[adapter],chosen,false,"",true,true);
     }
    }
    return;
   }
   link.Pulse();
   if(online!=null&&(online.Done||link.FinalQueued))return;
   if(link.Error!=null){
    if(autoJoin&&(link.State==null||link.Host&&!link.Listening&&!link.Started)){
     if(++matchFailures>=3){ReturnLan("多次连接失败，请检查网络或改用地址加入");return;}
     CloseLan();Browse(true,true);return;
    }
    ReturnLan(link.Error);return;
   }
   if(returningToRoom){
    if(link.Started)return;
    link.Command(link.State,LanLink.Cmd.Return);
    returningToRoom=false;
   }
   if(!link.Started){
    link.PollRoom();
    var state=link.State;
    if(state!=null){
     int left=lastOccupancy&~state.Mask;
     if(left!=0&&(state.Mask&~lastOccupancy)==0){
      selectedSeat=0;roomNoticeUntil=ms+4500;
      roomNotice="有玩家离开，席位已开放，请重新准备";
     }
     lastOccupancy=state.Mask;
    }
    if(link.Host&&link.Listening&&link.State.Returning==0&&!link.State.Hidden){
     if(directory==null)directory=new LanDirectory(interfaces[adapter],true);
     directory.Tick(ms,link.State);
     if(autoJoin&&link.State.Mask==1&&link.State.Matching){
      var local=interfaces[adapter];
      if(competing==null)competing=new LanDirectory(local,false);
      competing.Tick(ms);
      var other=Array.Find(competing.Rooms(lanSize),r=>r.Match&&r.Count<lanSize&&!r.Address.Equals(local)
       &&(r.Count>1||string.CompareOrdinal(r.Address.ToString(),local.ToString())<0));
      if(other!=null&&link.YieldEmptyHost())JoinListed(other.Address,true);
     }else{competing?.Dispose();competing=null;}
    }
    return;
   }
   if(game!=null||Lineup)return;
   if(online==null){
    StopListing();connectingAt=ms;
    localSeat=link.Seat;select=localSeat-1;
    roster=link.Heroes;chosen=roster[select];
    online=new LanCombat(link,roster);
   }
   online.Initialize();
   if(online.d!=null){screen=Front.Selection;now=ms;RevealTeams();}
   else if(ms-connectingAt>10000)ReturnLan("等待房主超时，请重新加入");
  }
  public void TypeAddress(char key){
   if(gear)return;
   if(screen!=Front.Lan||link!=null||browsing)return;
   if(key=='\b')KeyLan("删除");
   else if(key=='.'||key>='0'&&key<='9')KeyLan(key.ToString());
  }
  void KeyLan(string key){
   notice="";
   string v=editingPin?code:address;
   if(key=="删除"){if(v.Length>0)v=v.Substring(0,v.Length-1);}
   else if(key=="清空")v="";
   else if(v.Length<(editingPin?6:15)&&(!editingPin||key!="."))v+=key;
   if(editingPin)code=v;else address=v;
  }
  void PaintDirectory(){
   g.Label(200,146,880,44,searching?"正在匹配 …    "+Math.Max(0,(now-searchSince)/1000)+" 秒":"公 开 房 间",24,gold);
   var rooms=directory.Rooms(lanSize);
   if(searching)rooms=Array.FindAll(rooms,r=>r.Match&&r.Count<r.Size);
   page=Math.Min(page,Math.Max(0,(rooms.Length-1)/5));
   if(rooms.Length==0)g.Label(145,260,990,95,directory.Failed?"无法查找公开房间，请返回并使用地址加入":
    searching?"优先加入同模式的公开房间，若暂无空位，将自动创建公开房。":"暂未找到房间。请检查网卡，或返回后使用地址加入。",20,sub);
   for(int j=0;j<5&&page*5+j<rooms.Length;j++){
    var item=rooms[page*5+j];int y=207+j*61;
    g.Box(164,y,952,54,panel);
    g.Label(172,y,300,54,item.Address.ToString(),20,pale);
    g.Label(475,y,180,54,item.Count+" / "+item.Size+" 人",19,white);
    g.Label(648,y,217,54,item.Match?"接受匹配":"仅手动加入",17,sub);
    if(!searching&&item.Count<item.Size)Button(918,y+7,166,40,"加入",()=>JoinListed(item.Address,false),true,18);
    else g.Label(918,y,166,54,searching?"匹配中":"已满",18,sub);
   }
   if(page>0)Button(173,526,132,39,"上一页",()=>page--);
   if((page+1)*5<rooms.Length)Button(975,526,132,39,"下一页",()=>page++);
   g.Label(316,524,648,40,"本机地址    "+interfaces[adapter]+"     ·     自动刷新",16,sub);
   Button(501,584,278,51,searching?"取消匹配":"返回大厅",StopListing,true,20);
  }
  void PaintRoom(){
   var room=link.State;
   if(room==null){
    g.Label(180,292,920,54,"正在连接    "+address,25,pale);
    Button(516,569,248,55,"取消",CloseLan);return;
   }
   if(link.Started){g.Label(170,310,940,58,"正在同步阵容…",25,pale);return;}
   void Send(LanLink.Cmd action,int arg=0){link.Command(room,action,arg);selectedSeat=0;}
   string ip=link.Host?interfaces[adapter].ToString():address;
   string status=link.Host&&!link.Listening?"正在创建对局…":link.Host?"连接地址    "+ip:"已加入    "+ip;
   Button(968,134,156,36,now<copiedUntil?copyLabel:"复制地址",()=>CopyRoom(ip),false,16);
   g.Label(145,133,814,38,status+"     ·     "+(room.Hidden?"私密房":room.Matching?"公开房   /   匹配开启":"公开房   /   匹配关闭"),18,pale);
   for(int i=0;i<lanSize;i++){
    int seat=i+1,x=640-lanSize*120+i*240;bool joined=room.Has(seat),mine=seat==room.Seat;
    int tint=i<lanSize/2?blue:red;
    Frame(x+16,181,208,228,mine?gold:selectedSeat==seat?pale:0x415474,panel,2);
    g.Label(x+18,187,204,33,"P"+seat+(i<lanSize/2?"  蓝队":"  红队")+(seat==room.Leader?"  房主":"")+(mine?"  你":""),17,tint);
    if(joined){
     int id=(int)room.Picks[i];Artwork(id,x+66,224,108,124);
     g.Label(x+20,348,200,27,Names[id],17,pale);
     g.Label(x+20,375,200,28,room.Returning!=0?((room.Returning&(1<<i))!=0?"结算中":"已返回"):room.Prepared(seat)?"已准备":"未准备",17,room.Prepared(seat)?positive:sub);
    }else g.Label(x+20,246,200,88,"空席    ·    入座",18,sub);
    if(!mine&&room.From==0&&room.Returning==0)Area(x+16,181,208,228,()=>{if(!joined)Send(LanLink.Cmd.Seat,seat);else selectedSeat=seat;});
   }
   if(room.Returning!=0){
    g.Label(140,442,1000,55,"等待其他玩家完成结算    ·    全员返回后请重新准备",20,pale);
    Button(144,568,192,51,room.Owner||link.Host?"解散房间":"离开房间",CloseLan,false,19);
    return;
   }
   if(room.From!=0){
    g.Label(140,431,1000,44,"P"+room.From+" 请求与 P"+room.To+" 交换席位    ·    20 秒内有效",21,gold);
    if(room.To==room.Seat){
     Button(438,495,182,46,"同意",()=>Send(LanLink.Cmd.Accept),true);
     Button(660,495,182,46,"拒绝",()=>Send(LanLink.Cmd.Reject));
    }else if(room.From==room.Seat)Button(530,495,220,46,"撤回请求",()=>Send(LanLink.Cmd.Withdraw));
   }else if(selectedSeat!=0&&selectedSeat!=room.Seat&&room.Has(selectedSeat)){
    int other=selectedSeat;
    g.Label(160,426,960,39,"席位 P"+other+"    /    "+Names[(int)room.Picks[other-1]],20,gold);
    Button(229,481,192,47,"申请换座",()=>Send(LanLink.Cmd.Seat,other),true);
    if(room.Owner){
     Button(438,481,192,47,"转交房主",()=>Send(LanLink.Cmd.Transfer,other));
     if(other!=room.Server)Button(647,481,192,47,"移出房间",()=>Send(LanLink.Cmd.Kick,other));
    }
    Button(856,481,192,47,"返回",()=>selectedSeat=0);
   }else{
    g.Label(139,419,1002,33,"点击席位换座或管理    ·    更换角色、换座或人员变动后需重新准备",16,sub);
    for(int j=0;j<4;j++){
     int id=j;Button(232+207*j,461,194,44,Names[j],()=>Send(LanLink.Cmd.Hero,id),room.Picks[room.Seat-1]==(Hero)id);
    }
    g.Label(132,515,1016,36,room.CanStart?"全员已准备，等待房主开始游戏":!room.Filled?"等待其他玩家加入":"等待全员准备",19,pale);
   }
   Button(144,568,192,51,autoJoin&&room.Mask==1?"取消匹配":room.Owner||link.Host?"解散房间":"离开房间",CloseLan,false,19);
   if(room.Owner&&!room.Hidden)Button(348,568,184,51,room.Matching?"关闭匹配":"开启匹配",()=>Send(LanLink.Cmd.Match,room.Matching?0:1),false,18);
   if(room.From==0){
    bool ready=room.Prepared(room.Seat);
    Button(551,568,252,51,ready?"取消准备":"准 备",()=>Send(LanLink.Cmd.Ready,ready?0:1),!ready,20);
    if(room.Owner&&room.CanStart)Button(819,568,292,51,"开始游戏",()=>Send(LanLink.Cmd.Start),true,20);
    else if(room.Owner){g.Box(819,568,292,51,0x101C2D);g.Label(819,568,292,51,"开始游戏",20,0x697B91);}
   }
   g.Label(122,624,1036,30,now<roomNoticeUntil?roomNotice:directory?.Failed==true?"公开发现不可用，请用地址加入":"P"+room.Server+" 提供连接    ·    开局前房主或连接提供者离开将解散房间",15,sub);
  }

  void PaintLan(){
   if(link==null&&!browsing){
    g.Label(318,64,277,55,"局 域 网",27,gold);
    Button(608,72,153,40,"1v1  单挑",()=>{lanSize=2;joinSeat=2;notice="";},lanSize==2);
    Button(775,72,153,40,"2v2  团队",()=>{lanSize=4;notice="";},lanSize==4);
   }else g.Label(300,64,680,55,lanSize==4?"局 域 网    /    2v2":"局 域 网    /    1v1",28,gold);
   g.Label(935,73,210,38,"联机版本  V0.9.3",16,sub);
   Button(132,73,146,38,"返回主界面",()=>{CloseLan();screen=Front.Home;},false,16);
   g.Box(128,129,1024,1,0x655942);
   if(link!=null){PaintRoom();return;}
   if(browsing){PaintDirectory();return;}
   Button(173,140,214,39,"公开房间",()=>Browse(false),false,18);
   g.Label(401,140,478,39,"选择角色    ·    进房后可更换",18,pale);
   Button(892,140,214,39,"快速匹配",()=>Browse(true),true,18);
   for(int i=0;i<4;i++){
    int k=i,x=179+i*240;bool on=(int)chosen==i;
    Frame(x,189,202,118,on?gold:0x415474,on?0x273852:panel,2);
    Artwork(i,x+5,194,94,108);g.Label(x+99,190,100,116,Names[i],18,on?gold:white);
    Area(x,189,202,118,()=>chosen=(Hero)k);
   }
   g.Box(632,337,1,245,0x415474);
   g.Label(145,328,459,42,"创建房间    /    P1 蓝队",22,blue);
   Button(168,374,195,38,privateRoom?"私密房":"公开房",()=>{privateRoom=!privateRoom;editingPin=privateRoom;},false,17);
   if(!privateRoom)Button(376,374,202,38,matchOpen?"匹配  开":"匹配  关",()=>matchOpen=!matchOpen,false,17);
   else g.Label(376,374,202,38,"下方可设数字密码",16,sub);
   Button(168,420,410,48,interfaces[adapter]+(interfaces.Length>1?"    切换":""),()=>adapter=(adapter+1)%interfaces.Length,false,20);
   Button(168,517,410,46,"创建房间",()=>Connect(true),true,21);
   Button(168,472,410,38,code.Length==0?"房间密码    ·    可选，最多 6 位数字":"房间密码    "+new string('●',code.Length),()=>editingPin=true,editingPin,16);
   if(lanSize==2){
    g.Label(666,328,246,42,"加入席位",19,pale);
    Button(917,330,198,38,joinSeat==-1?"P1 蓝队    切换":"P2 红队    切换",()=>joinSeat=joinSeat==-1?2:-1,false,17);
   }
   else{
    Button(655,330,102,38,"P1 蓝队",()=>joinSeat=-1,joinSeat==-1,16);
    for(int i=2;i<=4;i++){
     int seat=i;
     Button(765+(i-2)*119,330,112,38,i==2?"P2 蓝队":"P"+i+" 红队",()=>{joinSeat=seat;notice="";},joinSeat==i,17);
    }
   }
   g.Box(675,377,440,42,editingPin?panel:0x253C56);
   Area(675,377,440,42,()=>editingPin=false);
   g.Label(675,377,440,42,address==""?"输入房主地址，可用键盘或下方数字":address,19,address==""?sub:white);
   string[] keys={"1","2","3","4","5","6","7","8","9","0",".","删除"};
   for(int i=0;i<keys.Length;i++){string key=keys[i];Button(675+i%6*74,427+i/6*45,69,40,key,()=>KeyLan(key),false,17);}
   Button(675,520,110,43,"清空",()=>KeyLan("清空"),false,17);
   Button(793,520,322,43,"加入房间",()=>Connect(false),true,19);
   g.Label(155,566,440,26,"127.0.0.1 仅限本机多开",15,sub);
   g.Label(124,596,1032,45,notice!=""?notice:"同一局域网、相同版本和模式    ·    创建后分享地址，好友选空席加入，全员准备后由房主开始",18,notice!=""?red:sub);
  }
 }
}
