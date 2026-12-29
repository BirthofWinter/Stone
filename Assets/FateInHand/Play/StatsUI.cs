using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace FateInHand.Play {
 public partial class Table {
  List<MatchRecord> raw=new List<MatchRecord>(),filtered=new List<MatchRecord>();
  MatchRecord detail;
  int filter,statPage;
  string feedback="",exportFolder="";
  bool summary,overview,compare;
  static string DurationText(long ms)=>ms<0?"—":(ms/60000).ToString("00")+":"+(ms/1000%60).ToString("00");
  void ApplyFilter(int choice){
   filter=choice;statPage=0;detail=null;
   filtered=Journal.Unique(raw.Where(r=>filter==0||filter==(r.Lan?3:1)+(r.Heroes.Length==4?1:0)));
  }
  void OpenArchive(){
   raw=journal.Load();
   if(lastStats!=null&&!raw.Any(x=>x.Id==lastStats.Id&&x.Seat==lastStats.Seat&&x.End!=5))raw.Add(lastStats);
   marking=false;overview=false;compare=false;feedback=journal.Error;exportFolder="";ApplyFilter(0);screen=Front.Archive;
  }
  void ExportStats(){
   try{
    var ids=new HashSet<string>(filtered.Select(r=>r.Id));
    var batch=summary?new[]{lastStats}.ToList():raw.Where(r=>detail==null?ids.Contains(r.Id):r.Id==detail.Id).ToList();
    exportFolder=Reports.Export(journal.Root,batch);
    feedback="已导出 "+Journal.Unique(batch).Count+" 局    ·    9 份 CSV 表格";
    if(File.Exists(Path.Combine(exportFolder,"读取提示.txt")))feedback="已导出，部分反馈无法读取，详见读取提示";
   }catch(Exception){feedback="导出失败，请检查磁盘空间或目录权限";exportFolder="";}
  }
  void OpenFolder(){
   try{
    var folder=exportFolder==""?journal.Root:exportFolder;
    Directory.CreateDirectory(folder);
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder){UseShellExecute=true});
   }catch(Exception){feedback="目录位置    "+journal.Root;}
  }
  void PaintStats(){
   var r=summary?lastStats:detail;
   if(summary){g.Dim();Frame(95,46,1090,628,0xBA995F,dark,2);}
   Button(132,73,146,38,summary?"返回结算":r==null?"返回主界面":"返回列表",()=>{
    marking=false;if(summary)summary=false;else if(detail!=null)detail=null;else screen=Front.Home;
    feedback="";
   },false,16);
   g.Label(319,61,642,61,r==null?"对 局 历 史":marking?"标 记 回 合":"对 局 摘 要",28,gold);
   if(!summary&&r==null)Button(955,73,190,38,overview?"历史列表":"角色统计",()=>{
    compare=false;overview=!overview;feedback="";if(overview&&filter==0)ApplyFilter(filtered.Count==0?1:(filtered[0].Lan?3:1)+(filtered[0].Heroes.Length==4?1:0));
   },overview,17);
   if(summary)g.Label(939,69,207,43,Math.Max(0,(finishAt+SettlementMs-now+999)/1000)+" 秒后结束结算",16,sub);
   g.Box(128,129,1024,1,0x655942);
   if(r!=null&&marking){
    PaintNotes(r);
    return;
   }
   if(r!=null){
    StatsDetail(r);
    if(!summary){
     var seats=raw.Where(x=>x.Id==r.Id).GroupBy(x=>x.Seat).Select(x=>Journal.Unique(x)[0]).OrderBy(x=>x.Seat).ToList();
     if(seats.Count>1)Button(955,73,190,38,"切换记录    P"+r.Seat,()=>{
      detail=seats[(seats.FindIndex(x=>x.Seat==r.Seat)+1)%seats.Count];feedback="";
     },false,16);
    }
    if(r.End!=5)Button(298,73,145,38,"标记回合",()=>OpenNotes(r),false,16);
   }else StatsList();
   g.Box(128,578,1024,1,0x415474);
   g.Label(130,587,614,64,feedback!=""?feedback:"仅保存在本机    ·    不含地址、密码或未揭晓的出拳",16,feedback!=""?pale:sub);
   Button(755,596,169,45,exportFolder==""?"记录目录":"打开导出目录",OpenFolder,false,17);
   if(r!=null||filtered.Count>0)Button(939,596,206,45,r==null?"导出筛选结果":"导出本局 CSV",ExportStats,true,18);
  }
  void StatsList(){
   string[] tabs={"全部","人机  1v1","人机  2v2","联机  1v1","联机  2v2"};
   for(int i=0;i<5;i++){int k=i;Button(142+201*i,148,192,42,tabs[i],()=>{if(k==0)overview=false;ApplyFilter(k);feedback="";},filter==i,18);}
   int total=filtered.Count,completed=filtered.Count(x=>x.Done),unknown=filtered.Count(x=>x.End==5);
   g.Label(139,198,1001,37,"共 "+total+" 局      完成 "+completed+"      中断 "+(total-completed-unknown)+"      未结算 "+unknown,17,pale);
   if(overview){
    Button(953,199,177,34,compare?"返回角色统计":"模拟对照",()=>compare=!compare,compare,16);
    if(compare){Comparison();return;}
   }
   if(total==0){g.Label(148,287,980,112,"暂无对局记录    ·    完成一局后可在这里查看",22,sub);return;}
   if(overview){HeroStats();return;}
   string[] cols={"开始时间","模式","回合","时长","结果","编号"};
   int[] left={144,340,504,604,738,894,1044};
   for(int i=0;i<6;i++)g.Label(left[i],232,left[i+1]-left[i],34,cols[i],16,sub);
   for(int j=0;j<5&&statPage*5+j<total;j++){
    var row=filtered[statPage*5+j];int y=269+48*j;
    g.Box(141,y,998,45,j%2==0?panel:0x101E32);
    string[] items={row.Date.Substring(5,11),row.Mode,row.Round.ToString(),DurationText(row.Duration),row.Outcome,row.Id.Substring(0,8)};
    for(int i=0;i<6;i++)g.Label(left[i],y,left[i+1]-left[i],45,items[i],17,i==4?(row.Done?(row.Winner==1?blue:row.Winner==2?red:white):gold):white);
    g.Label(1045,y,94,45,"详情 ›",16,pale);Area(141,y,998,45,()=>{detail=row;feedback="";});
   }
   if(statPage>0)Button(145,520,140,40,"上一页",()=>statPage--);
   if((statPage+1)*5<total)Button(991,520,140,40,"下一页",()=>statPage++);
   g.Label(374,519,532,41,(statPage+1)+"   /   "+((total+4)/5),18,sub);
  }
  // V0.8.4 fixed benchmark. These values never enter the journal or exports.
  static readonly int[,] simulationWins={{10014,9461,9937,10588},{51374,52633,48623,52166}};
  void Comparison(){
   int mode=filter==2||filter==4?1:0;
   int samples=mode==0?20000:102400;
   var entries=filtered.Where(x=>x.Done).SelectMany(x=>x.Heroes.Select((h,j)=>new{
    hero=(int)h,win=x.Winner==(j<x.Heroes.Length/2?1:2)})).ToArray();
   int[] x={140,332,525,721,914,1140};
   string[] head={"角色","本机出场席次","本机胜率","模拟胜率","相差百分点"};
   for(int j=0;j<5;j++)g.Label(x[j],237,x[j+1]-x[j],34,head[j],17,sub);
   for(int i=0;i<4;i++){
    int n=entries.Count(e=>e.hero==i),w=entries.Count(e=>e.hero==i&&e.win);
    double benchmark=100.0*simulationWins[mode,i]/samples;
    string[] cells={Names[i],n.ToString(),n==0?"—":(100.0*w/n).ToString("F2")+"%",benchmark.ToString("F2")+"%",
     n==0?"—":(100.0*w/n-benchmark).ToString("+0.00;-0.00;0.00")};
    int y=277+i*56;
    g.Box(140,y,1000,52,i%2==0?panel:0x101E32);
    for(int j=0;j<5;j++)g.Label(x[j],y,x[j+1]-x[j],52,cells[j],18,j==0||j==3?gold:white);
   }
   g.Label(132,510,1016,30,"电脑模拟    ·    "+(mode==0?"1v1 共 40,000 局":"2v2 共 102,400 局")+"    ·    含镜像与重复角色，按席位计算",16,pale);
   g.Label(132,541,1016,30,"本机仅统计所选模式的已完成对局，含双方席位。小样本仅供参考，模拟数据不计入战绩。",15,sub);
  }
  void HeroStats(){
   var players=filtered.Where(r=>r.Done).SelectMany(r=>r.Heroes.Select((hero,i)=>new{
    hero,win=r.Winner==(i<r.Heroes.Length/2?1:2),tie=r.Winner==0,totals=r.Players[i]})).ToArray();
   string[] names={"角色","出场席次","选择率","胜 / 负 / 平","胜率","场均获权","最长连败"};
   int[] x={140,342,456,576,738,862,1001,1140};
   for(int c=0;c<7;c++)g.Label(x[c],237,x[c+1]-x[c],34,names[c],17,sub);
   for(int i=0;i<4;i++){
    int y=277+56*i;
    var picks=players.Where(v=>(int)v.hero==i).ToArray();
    int n=picks.Length,w=picks.Count(v=>v.win),ties=picks.Count(v=>v.tie);
    string[] cells={Names[i],n.ToString(),Reports.Rate(n,players.Length),w+" / "+(n-w-ties)+" / "+ties,
     Reports.Rate(w,n),n==0?"—":picks.Average(v=>v.totals.Granted).ToString("0.0"),n==0?"—":picks.Max(v=>v.totals.Longest).ToString()};
    g.Box(140,y,1000,52,i%2==0?panel:0x101E32);
    for(int c=0;c<7;c++)g.Label(x[c],y,x[c+1]-x[c],52,cells[c],18,c==0||c==4?gold:white);
   }
   g.Label(137,511,1006,49,"仅统计正常结束的对局，重复角色按席位计算。点击「全部」返回历史列表。",16,sub);
  }
  void StatsDetail(MatchRecord r){
   g.Label(138,145,1004,47,r.Mode+"     ·     "+r.Outcome+"     ·     "+r.Round+" 回合     ·     "+DurationText(r.Duration),24,pale);
   g.Label(142,193,996,33,r.Date+"      /      "+r.Id.Substring(0,12)+"      /      记录席位 P"+r.Seat,16,sub);
   string[] names={"角色","获权","行动","命中","最长连败","静止","超时","保底行动"};
   int[] x={139,340,430,518,614,752,861,980,1141};
   for(int i=0;i<names.Length;i++)g.Label(x[i],237,x[i+1]-x[i],36,names[i],17,sub);
   for(int j=0;j<r.Players.Length;j++){
    var p=r.Players[j];int y=279+j*48;bool first=j<r.Players.Length/2;
    g.Box(139,y,1002,45,first?0x132B42:0x302137);
    string[] cells={"P"+(j+1)+"   "+Names[(int)r.Heroes[j]],p.Granted.ToString(),p.Played.ToString(),p.Hits.ToString(),
     p.Longest.ToString(),p.Frozen.ToString(),(p.HandTimeout+p.ActionTimeout).ToString(),p.FavorTurns.ToString()};
    for(int i=0;i<cells.Length;i++)g.Label(x[i],y,x[i+1]-x[i],45,cells[i],18,i==0?(first?blue:red):white);
   }
   int line=r.Players.Length==2?412:479;
   g.Label(140,line,1000,39,"首次行动等待    "+DurationText(r.First)+"         最长行动间隔    "+DurationText(r.Gap)+"         等待其他人出拳    "+DurationText(r.Times[4]),18,gold);
   g.Label(134,line+39,1012,36,"连败仅计算连续未获权的有效回合，静止和资格超时会中断计数。行动含主动结束。",16,sub);
  }
 }
}
