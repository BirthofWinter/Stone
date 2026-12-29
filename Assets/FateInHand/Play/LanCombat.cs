using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Xml;
using FateInHand.Core;
namespace FateInHand.Play {
 internal sealed class LanCombat:ICombatSession {
  const byte Ready=1,Vote=2,ActionMove=3,Snapshot=4,Start=5,Clock=6,Progress=7;
  readonly LanLink link;
  readonly MatchHost referee;
  readonly MatchHost.SeatPort local;
  readonly DataContractSerializer serializer=new DataContractSerializer(typeof(SeatState));
  int readyWindow=-1,readyMask,lastMask=-1;
  // Readiness covers both animation playback and acknowledgement. No input is sent.
  internal string WaitText=>lastMask<0?"正在同步就绪状态…":WaitingFor(d.Fighters,Seat,readyMask);
  internal static string WaitingFor(IEnumerable<PlayerInfo> players,int seat,int mask){
   var ids=players.Where(f=>f.Seat!=seat&&!f.HP.Empty&&(mask&(1<<f.Seat))==0).Select(f=>"P"+f.Seat).ToArray();
   return ids.Length==0?"正在同步就绪状态…":"等待 "+string.Join("、",ids)+" 就绪";
  }
  long previous=-1,clock,lastSent;
  readonly System.Diagnostics.Stopwatch progress=new System.Diagnostics.Stopwatch();
  bool live,pending;
  public int Seat=>link.Seat;
  public SeatState d{get;private set;}
  public List<string> log{get;}=new List<string>();
  public event Action<PublicEvent> Occurred;
  public bool Done=>d!=null&&d.Stage==DuelPhase.Finished;
  bool CanSend=>live&&!pending&&link.Error==null&&clock<d.Deadline;
  public bool Mine=>CanSend&&d.Mine;
  public bool Draw=>d.Stage==DuelPhase.Draw||d.Stage==DuelPhase.Judge;
  public bool Ask=>CanSend&&d.Ask;
  internal bool Expired=>live&&clock>=d.Deadline;
  internal bool Pending=>pending;
  internal bool Waiting=>!live&&!Done;
  internal long Time=>clock;
  public IEnumerable<Option> Options()=>d.Actions;
  internal LanCombat(LanLink connection,Hero[] heroes){
   link=connection;
   if(link.Host){
    referee=new MatchHost(heroes,Guid.NewGuid().GetHashCode());
    local=referee.Bind(Seat);Publish();
   }
  }
  void Apply(SeatState s){
   if(s.Seat!=Seat||s.Fighters.Count!=link.Size||s.Cursor!=(d?.Cursor??0)+s.Events.Length)throw new InvalidDataException();
   if(d==null||s.Window!=d.Window||s.Stage==DuelPhase.Finished){
    live=false;pending=false;progress.Reset();previous=-1;readyWindow=-1;readyMask=0;lastMask=-1;
   }
   d=s;clock=s.ServerTime;
   if(live)progress.Restart();
   foreach(var e in s.Events)if(e.Kind=="log")log.Add(e.Text);else Occurred?.Invoke(e);
  }
  void Publish(){
   int cursor=d?.Cursor??0;
   bool final=referee.rules.Stage==DuelPhase.Finished;
   var frames=final?new byte[link.Size+1][]:null;
   for(int seat=1;seat<=link.Size;seat++){
    if(seat==Seat)continue;
    var view=referee.Bind(seat).Read(cursor);
    using(var stream=new MemoryStream()){
     stream.WriteByte(final?LanLink.FinalSnapshot:Snapshot);
     using(var writer=XmlDictionaryWriter.CreateBinaryWriter(stream,null,null,false))serializer.WriteObject(writer,view);
     if(final)frames[seat]=stream.ToArray();else link.Send(stream.ToArray(),seat);
    }
   }
   if(final&&!link.Commit(frames))return;
   Apply(local.Read(cursor));
  }
  void Send(byte kind,int value=0,int target=0,int place=-1){
   using(var stream=new MemoryStream()){
    var w=new BinaryWriter(stream);
    w.Write(kind);w.Write(d.Window);
    if(kind==Clock)w.Write(clock);
    if(kind==Progress)w.Write(readyMask);
    if(kind==Vote||kind==ActionMove){w.Write(value);w.Write(target);w.Write(place);}
    link.Send(stream.ToArray());
   }
  }
  internal void Initialize(){
   if(d==null&&link.Receive(out int sender,out var bytes))Read(sender,bytes);
  }
  void Read(int sender,byte[] bytes){
   using(var stream=new MemoryStream(bytes)){
    var r=new BinaryReader(stream);byte kind=r.ReadByte();
    if(!link.Host&&(kind==Snapshot||kind==LanLink.FinalSnapshot)){
     using(var reader=XmlDictionaryReader.CreateBinaryReader(stream,new XmlDictionaryReaderQuotas()))
      Apply((SeatState)serializer.ReadObject(reader));
     if(Done!=(kind==LanLink.FinalSnapshot))throw new InvalidDataException();
     return;
    }
    int window=r.ReadInt32();
    if(d==null)throw new InvalidDataException();
    if(window!=d.Window)return;
    if(!link.Host){
     if(kind==Progress){lastMask=readyMask=r.ReadInt32();}
     else if(kind==Start){live=true;progress.Restart();}
     else if(kind==Clock){clock=r.ReadInt64();progress.Restart();}
     else throw new InvalidDataException();
     return;
    }
    if(kind==Ready){readyMask|=1<<sender;return;}
    var remote=referee.Bind(sender);
    if(!live)return;
    int value=r.ReadInt32(),target=r.ReadInt32(),place=r.ReadInt32();
    if(kind==Vote&&remote.Submit(window,(Hand)value)||
       kind==ActionMove&&remote.Act(window,(Move)value,target,place==-1?(Location?)null:(Location)place))Publish();
   }
  }
  // The table calls Step only after finishing its local reveal and animation.
  // Only living players hold the presentation barrier. Spectators consume events in order.
  public void Step(long now){
   if(Done)return;
   long dt=previous<0?0:Math.Max(0,now-previous);previous=now;
   int window=d.Window;
   if(!live){
    if(!progress.IsRunning)progress.Start();
    if(!link.Host&&readyWindow!=window){Send(Ready);readyWindow=window;}
   }else{
    clock+=dt;
    if(link.Host){
     referee.Advance(clock);
     if(referee.rules.Window!=window||referee.rules.Stage==DuelPhase.Finished){Publish();return;}
     if(clock-lastSent>=300){Send(Clock);lastSent=clock;}
    }
   }
   while(link.Receive(out int sender,out var bytes)){
    Read(sender,bytes);
    if(d.Window!=window||Done)return;
   }
   // Timeout only after consuming queued updates. A projected countdown may
   // temporarily reach zero while a fresh host clock is in transit.
   if((!live&&progress.ElapsedMilliseconds>30000)||(!link.Host&&live&&progress.ElapsedMilliseconds>10000))throw new TimeoutException();
   if(link.Host&&!live){
    readyMask|=1<<Seat;
    if(d.Fighters.All(f=>f.HP.Empty||(readyMask&(1<<f.Seat))!=0)){live=true;Send(Start);}
    else if(lastMask!=readyMask){lastMask=readyMask;Send(Progress);}
   }
  }
  public bool Submit(int window,Hand h,long now){
   if(!Ask||window!=d.Window||h<Hand.Rock||h>Hand.Scissors)return false;
   if(link.Host){if(!local.Submit(window,h))return false;Publish();}
   else{pending=true;Send(Vote,(int)h);}
   return true;
  }
  public bool Act(int window,Option o,long now){
   if(!Mine||window!=d.Window||!d.Actions.Contains(o))return false;
   if(link.Host){if(!local.Act(window,o.move,o.target,o.place))return false;Publish();}
   else{pending=true;Send(ActionMove,(int)o.move,o.target,o.Destination);}
   return true;
  }
 }
}
