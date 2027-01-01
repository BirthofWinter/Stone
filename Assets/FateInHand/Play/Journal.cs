using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Runtime.Serialization.Json;
using FateInHand.Core;
namespace FateInHand.Play {
 [Serializable] internal sealed class MatchRecord {
  public string Id,Version="0.9.3";
  public int Seat,Server,Round,Winner,Cursor,End; // End: 0 complete, 1 leave, 2 link, 3 sync, 4 close, 5 incomplete
  public long Utc,Duration,Lobby,First=-1,Gap=-1;
  public bool Lan;
  public Hero[] Heroes;
  public SeatTotals[] Players;
  public long[] Times=new long[8];
  public string Mode=>(Lan?"联机":"人机")+(Heroes.Length==2?" 1v1":" 2v2");
  public bool Done=>End==0;
  public string Outcome=>Done?(Winner==0?"平局":Winner==1?"蓝队胜":"红队胜"):
   new[]{"","主动退出","连接中断","同步异常","关闭游戏","未结算"}[End];
  public string Date=>new DateTime(Utc,DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
  public bool Valid(){
   Guid guid;
   return Guid.TryParseExact(Id,"N",out guid)&&(Version=="0.8.0"||Version=="0.8.1"||Version=="0.8.2"||Version=="0.8.3"||Version=="0.8.4"||Version=="0.8.5"||Version=="0.8.6"||Version=="0.8.7"||Version=="0.8.8"||Version=="0.8.9"||Version=="0.9.0"||Version=="0.9.1"||Version=="0.9.2"||Version=="0.9.3")&&Heroes!=null&&(Heroes.Length==2||Heroes.Length==4)
    &&Players!=null&&Players.Length==Heroes.Length&&Heroes.All(h=>(uint)h<4)&&Players.All(p=>p!=null&&
    new[]{p.Available,p.Used,p.Checks,p.Passed}.All(x=>x!=null&&x.Length==12))
    &&Times!=null&&Times.Length==8&&Seat>=1&&Seat<=Heroes.Length&&Server>=1&&Server<=Heroes.Length&&
    (uint)End<=5&&(uint)Winner<=2&&Utc>0&&Utc<DateTime.MaxValue.Ticks&&Duration>=0&&Round>=1;
  }
 }
 internal sealed class Journal {
  public readonly string Root;
  public string Error="";
  public Journal(string path){Root=path;}
  readonly DataContractJsonSerializer json=new DataContractJsonSerializer(typeof(MatchRecord));
  public bool Save(MatchRecord r){
   try{
    Directory.CreateDirectory(Root);
    string key=Path.Combine(Root,r.Id+"-P"+r.Seat);
    string pending=key+".pending",file=r.End==5?pending:key+".json";
    string temp=file+".tmp";
    using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))json.WriteObject(stream,r);
    File.Move(temp,file);
    if(r.End!=5&&File.Exists(pending))File.Delete(pending);
    Error="";return true;
   }catch(Exception){Error="无法保存对局，请检查本地目录权限和磁盘空间";return false;}
  }
  public List<MatchRecord> Load(){
   var rows=new List<MatchRecord>();int bad=0;
   try{
    if(!Directory.Exists(Root))return rows;
    foreach(var path in Directory.EnumerateFiles(Root)){
     if(!path.EndsWith(".json")&&!path.EndsWith(".pending"))continue;
     try{
      using(var stream=File.OpenRead(path)){
       if(stream.Length>262144){bad++;continue;}
       var r=(MatchRecord)json.ReadObject(stream);if(r.Valid())rows.Add(r);else bad++;
      }
     }catch(Exception){bad++;}
    }
    Error=bad==0?"":"跳过 "+bad+" 份无法读取的记录";
   }catch(Exception){Error="暂时无法读取历史记录";}
   return rows;
  }
  // Never add together referee counters repeated by different clients.
  internal static List<MatchRecord> Unique(IEnumerable<MatchRecord> rows){
   return rows.GroupBy(x=>x.Id).Select(g=>g.OrderByDescending(x=>x.Done)
    .ThenByDescending(x=>x.End!=5).ThenByDescending(x=>x.Cursor)
    .ThenByDescending(x=>x.Server==x.Seat).ThenBy(x=>x.Seat).First())
    .OrderByDescending(x=>x.Utc).ToList();
  }
 }
 public partial class Table {
  Journal journal;
  MatchRecord activeStats,lastStats;
  long queuedAt=-1,previousAction=-1;
  int measuredWindow;
  public void EnableHistory(string path=null){
   journal=new Journal(path??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FateInHand","Statistics","0.8.0"));
  }
  void BeginStats(){
   if(journal==null)return;
   previousAction=-1;measuredWindow=-1;lastStats=null;
   activeStats=new MatchRecord{Id=game.d.MatchId,Seat=game.Seat,Lan=online!=null,Server=link?.State?.Server??game.Seat,
    Utc=DateTime.UtcNow.Ticks,Heroes=(Hero[])roster.Clone(),Lobby=online!=null&&queuedAt>=0?Math.Max(0,now-queuedAt):0,
    Round=game.d.Round,End=5,Players=game.d.Totals};
   queuedAt=-1;journal.Save(activeStats);
  }
  // Sample the phase visible during the interval. The categories are exclusive.
  void Sample(long ms){
   var r=activeStats;
   if(r==null||game==null)return;
   long dt=Math.Max(0,ms-now);
   int index=game.d.Me.HP.Empty?7:Playing||Showing&&!Revealed||draw!=null&&!Showing&&now-opened<OpenMs?0:
    Showing?1:online?.Waiting==true||online?.Expired==true?2:game.Draw?(game.Ask?3:4):game.Mine?5:6;
   r.Times[index]+=dt;r.Duration+=dt;
  }
  void Observe(){
   var r=activeStats;
   if(r==null||game==null)return;
   if(game.Done){FinishStats(0);return;}
   if(game.Mine&&!Playing&&draw==null&&measuredWindow!=game.d.Window){
    if(previousAction<0)r.First=r.Duration;
    else r.Gap=Math.Max(r.Gap,r.Duration-previousAction);
    previousAction=r.Duration;measuredWindow=game.d.Window;
   }
  }
  void FinishStats(int reason){
   var r=activeStats;if(r==null||game==null)return;
   var d=game.d;
   r.End=game.Done?0:reason;r.Round=d.Round;r.Cursor=d.Cursor;r.Winner=game.Done?d.WinningTeam:0;r.Players=d.Totals;
   activeStats=null;lastStats=r;journal.Save(r);
  }
 }
}
