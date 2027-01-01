using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Diagnostics;
using FateInHand.Core;

namespace FateInHand.Play {
 // One room, explicitly selected private interface, bounded frames and queues.
 internal sealed class LanLink:IDisposable {
  internal const int Port=5071;
  const int Version=0x46490903;
  readonly IPAddress address;
  readonly Stopwatch clock=Stopwatch.StartNew();
  readonly object gate=new object();
  TcpListener listener;
  TcpClient client;
  volatile bool stopped;
  internal volatile string Error;
  internal volatile bool Listening;
  internal const byte FinalSnapshot=11;
  const int WarnMs=3000,LostMs=10000;
  int failedSeat;
  long nextPulse;
  volatile bool decided;
  internal bool FinalQueued=>decided;
  int returning;
  void NewMatch(){
   while(incoming.TryTake(out var unused)){}
   decided=false;
  }
  static readonly byte[] Heartbeat=Array.Empty<byte>();
  internal void Pulse(){
   long now=clock.ElapsedMilliseconds;
   if(now<nextPulse||State==null)return;
   nextPulse=now+900;
   Send(Heartbeat);
  }
  internal int SlowSeat {
   get{
    if(stopped)return 0;
    long now=clock.ElapsedMilliseconds;
    lock(gate){
     foreach(var p in peers)if(p!=null&&p.Active&&now-Interlocked.Read(ref p.LastFrame)>=WarnMs)
      return Host?p.Id:State?.Server??1;
    }
    return 0;
   }
  }
  // Queue every seat's terminal state together. Once decided, a normal
  // settlement exit cannot cancel another player's buffered final animation.
  internal bool Commit(byte[][] frames){
   lock(gate){
    if(!Host||stopped||Error!=null||decided)return false;
    foreach(var p in peers)if(p!=null&&p.Out.Count>=p.Out.BoundedCapacity-1){
     Error="结算同步失败，对局已终止";return false;
    }
    decided=true;
    foreach(var p in peers)if(p!=null)p.Out.TryAdd(frames[p.Id]);
    // FIFO ensures every client sees the outcome before the lobby. Keep
    // seats reserved until each player acknowledges or disconnects.
    started=false;returning=occupied;PublishRoom(true);
    return true;
   }
  }

  internal static bool Allowed(IPAddress ip){
   if(ip==null||ip.AddressFamily!=AddressFamily.InterNetwork)return false;
   var a=ip.GetAddressBytes();
   return ip.Equals(IPAddress.Loopback)||a[0]==10||a[0]==192&&a[1]==168||a[0]==172&&a[1]>=16&&a[1]<=31;
  }
  internal static IPAddress[] Addresses(){
   try{
    var active=NetworkInterface.GetAllNetworkInterfaces()
     .Where(n=>n.OperationalStatus==OperationalStatus.Up&&n.NetworkInterfaceType!=NetworkInterfaceType.Loopback)
     .Select(n=>n.GetIPProperties()).OrderByDescending(p=>p.GatewayAddresses.Count>0)
     .SelectMany(p=>p.UnicastAddresses).Select(u=>u.Address).Where(Allowed).Distinct().ToArray();
    if(active.Length>0)return active.Concat(new[]{IPAddress.Loopback}).ToArray();
   }catch(NetworkInformationException){}catch(NotSupportedException){}
   try{return Dns.GetHostAddresses(Dns.GetHostName()).Where(Allowed).Concat(new[]{IPAddress.Loopback}).Distinct().ToArray();}
   catch(SocketException){return new[]{IPAddress.Loopback};}
  }
  internal enum Cmd:byte { Ready,Hero,Seat,Accept,Reject,Withdraw,Start,Kick,Match,Transfer,Return }
  internal sealed class Room {
   internal int Returning,Server,Epoch,Seat,Mask,Ready,Leader,From,To;
   internal bool Matching,Hidden,Started;
   internal Hero[] Picks;
   internal bool Owner=>Leader==Seat;
   internal bool Filled=>Mask==(1<<Picks.Length)-1;
   internal bool CanStart=>Returning==0&&Filled&&Ready==Mask&&From==0;
   internal bool Has(int s)=>(Mask&(1<<(s-1)))!=0;
   internal bool Prepared(int s)=>(Ready&(1<<(s-1)))!=0;
  }
  internal volatile Room State;
  internal bool Started=>State!=null&&State.Started;
  internal int Seat=>State?.Seat??initialSeat;
  internal readonly int Size;
  internal readonly bool Host;
  readonly int initialSeat;
  readonly bool hidden,automatic;
  readonly string pin;
  bool matching,started;
  int localSeat=1,leader=1,occupied=1,prepared,epoch,from,to;
  long until;
  readonly Hero[] heroes;
  internal Hero[] Heroes=>(Hero[])State.Picks.Clone();
  sealed class Peer {
   internal TcpClient Client;
   internal int Id;
   internal long LastFrame;
   internal volatile bool Active;
   internal readonly BlockingCollection<byte[]> Out=new BlockingCollection<byte[]>(64);
  }
  readonly Peer[] peers;
  readonly BlockingCollection<Tuple<int,byte[]>> incoming=new BlockingCollection<Tuple<int,byte[]>>(128);
  internal LanLink(int seat,int count,IPAddress ip,Hero chosen,bool privateRoom=false,string password="",bool match=true,bool quick=false){
   if(!Allowed(ip)||(count!=2&&count!=4)||seat< -1||seat>count)throw new ArgumentException();
   initialSeat=seat;Host=seat==1;Size=count;address=ip;peers=new Peer[count+1];heroes=new Hero[count];
   hidden=privateRoom;pin=password;matching=match&&!hidden;automatic=quick;
   heroes[Math.Max(0,seat-1)]=chosen;
   if(Host)PublishRoom();
   new Thread(Open){IsBackground=true,Name="Fate LAN"}.Start();
  }
  internal void Send(byte[] packet,int to=0){
   lock(gate){
    if(stopped||Error!=null||decided&&packet.Length>0&&packet[0]<=7)return;
    foreach(var p in peers)if(p!=null&&(to==0||to==p.Id)&&!p.Out.TryAdd(packet))
     Error="网络发送超时，请重新连接";
   }
  }
  internal bool Receive(out int seat,out byte[] packet){
   if(incoming.TryTake(out var item)){seat=item.Item1;packet=item.Item2;return true;}
   seat=0;packet=null;return false;
  }
  public void Dispose(){
   lock(gate){
    if(stopped)return;
    stopped=true;listener?.Stop();listener=null;
    client?.Close();
    foreach(var p in peers)if(p!=null){
     if(Host&&Started&&!decided&&p.Active){
      // The socket pump is the only writer. Let it send the reason, then close.
      p.Out.TryAdd(new byte[]{13,(byte)(failedSeat==0?localSeat:failedSeat)});
     }else if(!Host||!decided)p.Client.Close();
    }
   }
  }
  Room View(int id)=>new Room{Returning=returning,Server=localSeat,Epoch=epoch,Seat=id,Mask=occupied,Ready=prepared,Leader=leader,From=from,To=to,
   Matching=matching,Hidden=hidden,Started=started,Picks=(Hero[])heroes.Clone()};
  void PublishRoom(bool reset=false){
   if(reset){epoch++;prepared=from=to=0;}
   foreach(var p in peers)if(p!=null){
    var data=new byte[Size+14];
    data[0]=8;data[1]=(byte)p.Id;data[2]=(byte)occupied;data[3]=(byte)prepared;
    data[4]=(byte)leader;data[5]=(byte)from;data[6]=(byte)to;
    data[7]=(byte)((returning<<1)|(started?1:0));data[8]=(byte)(matching?1:0);data[9]=(byte)(localSeat*2+(hidden?1:0));
    BitConverter.GetBytes(epoch).CopyTo(data,10);
    for(int i=0;i<Size;i++)data[14+i]=(byte)heroes[i];
    Send(data,p.Id);
   }
   State=View(localSeat);
  }
  void ReadRoom(byte[] b){
   if(b.Length!=Size+14||b[1]<1||b[1]>Size||(b[2]&(1<<(b[1]-1)))==0||b[4]<1||b[4]>Size||b[5]>Size||b[6]>Size)
    throw new InvalidDataException();
   for(int i=0;i<Size;i++){
    if(b[14+i]>3)throw new InvalidDataException();
    heroes[i]=(Hero)b[14+i];
   }
   if((b[7]&1)!=0)NewMatch();
   State=new Room{Returning=b[7]>>1,Epoch=BitConverter.ToInt32(b,10),Seat=b[1],Mask=b[2],Ready=b[3],Leader=b[4],From=b[5],To=b[6],
    Started=(b[7]&1)!=0,Matching=b[8]==1,Hidden=(b[9]&1)==1,Server=b[9]/2,Picks=(Hero[])heroes.Clone()};
  }
  internal void Command(Room view,Cmd cmd,int value=0){
   lock(gate){
    if(stopped||Error!=null||Started||view==null)return;
    if(Host){Manage(localSeat,view.Epoch,cmd,value);return;}
    var data=new byte[]{9,(byte)cmd,(byte)value,0,0,0,0};
    BitConverter.GetBytes(view.Epoch).CopyTo(data,3);Send(data);
   }
  }
  void Exchange(int a,int b){
   var p=peers[a];peers[a]=peers[b];peers[b]=p;
   if(peers[a]!=null)peers[a].Id=a;
   if(peers[b]!=null)peers[b].Id=b;
   var h=heroes[a-1];heroes[a-1]=heroes[b-1];heroes[b-1]=h;
   if((occupied&(1<<(b-1)))==0)occupied^=(1<<(a-1))|(1<<(b-1));
   if(localSeat==a)localSeat=b;else if(localSeat==b)localSeat=a;
   if(leader==a)leader=b;else if(leader==b)leader=a;
   PublishRoom(true);
  }
  void Manage(int id,int revision,Cmd cmd,int v){
   if(stopped||Error!=null||started)return;
   if(returning!=0){
    // A simultaneous departure changes the revision but not who has returned.
    int pending=1<<(id-1);
    if(cmd==Cmd.Return&&(returning&pending)!=0){returning&=~pending;PublishRoom();}
    return;
   }
   if(revision!=epoch)return;
   bool target=v>0&&v<=Size&&v!=id;
   int bit=1<<(id-1);
   switch(cmd){
    case Cmd.Ready:
     if(from!=0)return;
     prepared=v==1?prepared|bit:prepared&~bit;break;
    case Cmd.Hero:
     if(v<0||v>3||heroes[id-1]==(Hero)v||from!=0)return;
     heroes[id-1]=(Hero)v;PublishRoom(true);return;
    case Cmd.Seat:
     if(!target||from!=0)return;
     if((occupied&(1<<(v-1)))==0){Exchange(id,v);return;}
     from=id;to=v;until=clock.ElapsedMilliseconds+20000;epoch++;break;
    case Cmd.Accept:
     if(id!=to||clock.ElapsedMilliseconds>=until)return;
     Exchange(from,to);return;
    case Cmd.Reject:case Cmd.Withdraw:
     if((cmd==Cmd.Reject?to:from)!=id)return;
     from=to=0;epoch++;break;
    case Cmd.Kick:
     if(id!=leader||!target||v==localSeat||peers[v]==null)return;
     var removed=peers[v];peers[v]=null;occupied&=~(1<<(v-1));heroes[v-1]=0;
     removed.Out.TryAdd(new byte[]{10});PublishRoom(true);return;
    case Cmd.Transfer:
     if(id!=leader||!target||!State.Has(v))return;
     leader=v;PublishRoom(true);return;
    case Cmd.Match:
     if(id!=leader||hidden)return;
     matching=v==1;break;
    case Cmd.Start:
     if(id!=leader||!State.CanStart)return;
     NewMatch();started=true;break;
    default:return;
   }
   PublishRoom();
  }
  // Two simultaneous quick searches can each offer an empty room. Only the
  // higher address yields, and never after a second player has joined.
  internal bool YieldEmptyHost(){
   lock(gate){
    if(!Host||!automatic||started||stopped||occupied!=1||client!=null||epoch!=0||!matching||prepared!=0)return false;
    Dispose();return true;
   }
  }
  internal void PollRoom(){
   if(!Host||Started)return;
   lock(gate){
    if(from!=0&&clock.ElapsedMilliseconds>=until){from=to=0;epoch++;PublishRoom();}
   }
  }

  void Open(){
   try{
    if(!Host){Join();return;}
    var server=new TcpListener(address,Port);
    lock(gate){if(stopped)return;listener=server;server.Start(4);Listening=true;}
    while(!stopped){
     if(!server.Pending()){Thread.Sleep(15);continue;}
     var socket=server.AcceptTcpClient();
     lock(gate){if(stopped){socket.Close();return;}client=socket;}
     try{
      if(!Allowed(((IPEndPoint)socket.Client.RemoteEndPoint).Address))continue;
      Configure(socket);
      var stream=socket.GetStream();var r=new BinaryReader(stream);var w=new BinaryWriter(stream);
      int version=r.ReadInt32();
      if(version!=Version){w.Write(-1);continue;}
      int count=r.ReadInt32(),id=r.ReadInt32(),hero=r.ReadInt32(),pass=r.ReadInt32(),kind=r.ReadInt32();
      lock(gate){
       if(stopped||Error!=null)return;
       if(count!=Size){w.Write(-2);continue;}
       if(started||returning!=0){w.Write(-3);continue;}
       if((hidden&&pass!=PinCode)||(kind!=0&&hidden)){w.Write(-4);continue;}
       if(kind==2&&!matching){w.Write(-5);continue;}
       if(id==-1)id=1;
       else if(id==0){
        id=Enumerable.Range(1,Size).FirstOrDefault(i=>!State.Has(i));
        if(id==0){w.Write(-3);continue;}
       }
       if(id<1||id>Size||hero<0||hero>3){w.Write(-1);continue;}
       if(State.Has(id)){w.Write(-3);continue;}
       w.Write(Version);
       var peer=new Peer{Client=socket,Id=id};peers[id]=peer;client=null;
       heroes[id-1]=(Hero)hero;
       occupied|=1<<(id-1);PublishRoom(true);
       new Thread(()=>Pump(peer)){IsBackground=true,Name="Fate P"+id}.Start();
      }
     }catch(IOException){}catch(SocketException){}
     finally{lock(gate){if(client==socket){socket.Close();client=null;}}}
    }
    lock(gate){listener?.Stop();listener=null;Listening=false;}
   }catch(Exception){
    if(!stopped&&Error==null)Error=Host?"无法创建对局，请检查本机地址或端口占用":"连接失败，请检查房主地址、版本和网络";
   }
  }
  static void Configure(TcpClient socket){
   socket.NoDelay=true;socket.ReceiveTimeout=5000;socket.SendTimeout=5000;
  }
  int PinCode=>pin.Length==0?0:int.Parse("1"+pin);
  void Join(){
   var socket=new TcpClient(AddressFamily.InterNetwork);
   lock(gate){if(stopped){socket.Close();return;}client=socket;}
   var attempt=socket.BeginConnect(address,Port,null,null);
   using(var wait=attempt.AsyncWaitHandle)if(!wait.WaitOne(6000))throw new TimeoutException();
   socket.EndConnect(attempt);Configure(socket);
   var stream=socket.GetStream();var w=new BinaryWriter(stream);
   w.Write(Version);w.Write(Size);w.Write(initialSeat);w.Write((int)heroes[Math.Max(0,initialSeat-1)]);w.Write(PinCode);w.Write(automatic?2:initialSeat==0?1:0);
   var status=new BinaryReader(stream).ReadInt32();
   if(status!=Version){
    Error=status==-4?"私密房间密码不正确":status==-5?"该房间已关闭匹配":status==-3?"该席位已有人，请选择其他席位":status==-2?"对战模式不符，请和房主选择相同模式":"请确认双方游戏版本一致";return;
   }
   var peer=new Peer{Id=1,Client=socket};
   lock(gate){if(stopped)return;peers[1]=peer;client=null;}
   Pump(peer);
  }
  void Pump(Peer peer){
   var c=peer.Client;
   try{
    using(var stream=c.GetStream()){
     var r=new BinaryReader(stream);var w=new BinaryWriter(stream);
     long seen=clock.ElapsedMilliseconds;
     Interlocked.Exchange(ref peer.LastFrame,seen);peer.Active=true;
     while(true){
      long t=clock.ElapsedMilliseconds;
      // A live socket alone does not imply the game loop is running.
      if(peer.Out.TryTake(out var packet)){
       w.Write(packet.Length);w.Write(packet);
       if(packet.Length!=0&&(packet[0]==10||packet[0]==13))return;
       if(stopped)continue;
      }else if(stopped)return;
      if(c.Client.Poll(5000,SelectMode.SelectRead)){
       int n=r.ReadInt32();
       if(n<0||n>(Host?32:65536))throw new InvalidDataException();
       if(n==0){
        seen=clock.ElapsedMilliseconds;
        Interlocked.Exchange(ref peer.LastFrame,seen);
       }else{
        var bytes=r.ReadBytes(n);if(bytes.Length!=n)throw new EndOfStreamException();
        lock(gate){
         if(Host&&peers[peer.Id]!=peer)return;
         if(stopped){if(Host)continue;return;}
         if(!Host&&bytes[0]==13&&n==2){
          Error="P"+bytes[1]+" 已退出或连接中断，对局已终止";return;
         }
         if(!Host&&bytes[0]==10){Error="你已被房主移出房间";return;}
         if(!Host&&bytes[0]==8&&(!Started||decided))ReadRoom(bytes);
         else if(Host&&bytes[0]==9&&n==7)Manage(peer.Id,BitConverter.ToInt32(bytes,3),(Cmd)bytes[1],bytes[2]);
         else if(Host&&decided&&bytes[0]<=7)continue;
         else if(!Started||!incoming.TryAdd(Tuple.Create(peer.Id,bytes)))throw new InvalidDataException();
         if(!Host&&bytes[0]==FinalSnapshot)decided=true;
        }
       }
      }
      if(t-seen>LostMs)throw new TimeoutException();
     }
    }
   }catch(Exception ex){
    lock(gate){
     if(stopped||Error!=null)return;
     if(Host&&peers[peer.Id]!=peer)return;
     if(Host&&!Started&&peer.Id!=leader){
      peers[peer.Id]=null;heroes[peer.Id-1]=0;
      occupied&=~(1<<(peer.Id-1));returning&=occupied;PublishRoom(true);
     }else{
      failedSeat=Host?peer.Id:State?.Server??1;
      string reason=ex is TimeoutException?" 长时间未响应":" 已退出或连接中断";
      Error=Started?"P"+failedSeat+reason+"，对局已终止":"房间已解散或连接中断";
     }
    }
   }finally{peer.Active=false;c.Close();}
  }
 }
}
