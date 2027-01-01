using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace FateInHand.Play {
 // Discovery carries only capacity, occupied seats and the public matching flag.
 // Connections always go back to the responding IP, never a supplied destination.
 internal sealed class LanDirectory:IDisposable {
  const int Port=5073;
  static readonly byte[] Query={70,73,72,94};
  internal sealed class Listing {
   internal IPAddress Address;
   internal int Count,Size;
   internal bool Match;
   internal long Seen;
  }
  readonly IPAddress local;
  readonly bool hosting;
  UdpClient udp;
  long next;
  internal bool Failed;
  readonly Dictionary<IPAddress,Listing> entries=new Dictionary<IPAddress,Listing>();
  internal LanDirectory(IPAddress ip,bool server){
   local=ip;hosting=server;
   try{
    udp=new UdpClient(AddressFamily.InterNetwork);
    udp.Client.Bind(new IPEndPoint(server&&!IPAddress.IsLoopback(ip)?IPAddress.Any:ip,server?Port:0));
    udp.EnableBroadcast=true;udp.Client.Blocking=false;
   }catch(SocketException){Failed=true;Dispose();}
  }
  internal Listing[] Rooms(int size)=>entries.Values.Where(e=>e.Size==size)
   .OrderByDescending(e=>e.Count).ThenBy(e=>e.Address.ToString()).ToArray();
  internal void Tick(long ms,LanLink.Room room=null){
   if(udp==null)return;
   foreach(var key in entries.Keys.ToArray())if(ms-entries[key].Seen>3500)entries.Remove(key);
   try{
    if(!hosting&&ms>=next){
     next=ms+450;
     udp.Send(Query,Query.Length,new IPEndPoint(local,Port));
     if(!IPAddress.IsLoopback(local))udp.Send(Query,Query.Length,new IPEndPoint(IPAddress.Broadcast,Port));
    }
    for(int i=0;i<24&&udp.Available>0;i++){
     IPEndPoint remote=null;
     byte[] data=udp.Receive(ref remote);
     if(!LanLink.Allowed(remote.Address)||IPAddress.IsLoopback(local)!=IPAddress.IsLoopback(remote.Address))continue;
     if(hosting){
      if(room==null||room.Hidden||room.Started||!data.SequenceEqual(Query))continue;
      byte[] reply={70,73,72,94,(byte)room.Picks.Length,(byte)room.Mask,(byte)(room.Matching?1:0)};
      reply=reply.Concat(local.GetAddressBytes()).ToArray();
      udp.Send(reply,reply.Length,remote);
     }else if(remote.Port==Port&&data.Length==11&&data.Take(4).SequenceEqual(Query)&&data.Skip(7).SequenceEqual(remote.Address.GetAddressBytes())){
      int n=data[4],mask=data[5];
      if((n!=2&&n!=4)||mask<1||mask>=(1<<n))continue;
      if(entries.Count<100||entries.ContainsKey(remote.Address))
       entries[remote.Address]=new Listing{Address=remote.Address,Size=n,Count=Enumerable.Range(0,n).Count(j=>(mask&(1<<j))!=0),Match=data[6]==1,Seen=ms};
     }
    }
   }catch(SocketException){/* Direct TCP joining stays available if broadcast is blocked. */}
  }
  public void Dispose(){udp?.Close();udp=null;}
 }
}
