using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
 internal static class Reports {
  public static readonly string[] Skills={"变身","龙息","沉默","复制","下毒","牵引"};
  public static string Rate(int n,int d)=>d<=0?"—":(100.0*n/d).ToString("0.#",CultureInfo.InvariantCulture)+"%";
  static string Csv(params object[] cells)=>string.Join(",",cells.Select(x=>Convert.ToString(x,CultureInfo.InvariantCulture)));
  static string Sec(long ms)=>ms<0?"":(ms/1000.0).ToString("0.000",CultureInfo.InvariantCulture);
  static void Save(string dir,string file,List<string> rows)=>File.WriteAllLines(Path.Combine(dir,file+".csv"),rows,new UTF8Encoding(true));
  public static string Lineup(MatchRecord r,int team)=>string.Join(" + ",r.Heroes.Skip((team-1)*r.Heroes.Length/2)
    .Take(r.Heroes.Length/2).OrderBy(h=>h).Select(h=>Table.Names[(int)h]));
  public static string Export(string root,IEnumerable<MatchRecord> inputs){
   var all=inputs.ToList();
   var records=Journal.Unique(all);
   if(records.Count==0)throw new InvalidOperationException();
   string folder=Path.Combine(root,"Exports",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
   Directory.CreateDirectory(folder);
   var matches=new List<string>{"对局编号,版本,本地开始时间,模式,裁判席位,蓝队,红队,结果,回合,局长秒,蓝队存活席位回合,红队存活席位回合,出拳超时,行动超时"};
   var seats=new List<string>{"对局编号,模式,席位,控制,队伍,角色,结果,存活回合,可参争回合,静止回合,正常落败,最长连续落败,资格超时回合,获得资格,行动机会,实际操作含结束,行动前阵亡,行动超时,命中,剪刀,石头,布,出拳胜,出拳负,出拳平,仅本人提交,出拳胜率,出拳超时,命运值满,保底获权,保底轮到行动,复生,复制队友,复制两胜,下毒成功,排毒机会,排毒,毒发,五回合无排毒机会,对敌静止回合,反噬次数,完全形态,普通形态,弱化形态,龙息命中,牵引移位人次"};
   var skills=new List<string>{"对局编号,模式,席位,角色,来源,技能,可选行动次数,施放次数,使用率,有效判定,判定胜,判定成功率"};
   var waits=new List<string>{"对局编号,席位,本端结果,入房至开战秒,本端局长秒,首次行动等待秒,最长行动间隔秒,演出秒,公示确认秒,同步秒,己方出拳秒,等待他人出拳秒,本人行动秒,等待他人行动秒,阵亡观战秒"};
   var heroes=new List<string>{"模式,角色,完成局数,选用席次,席位选择率,胜,负,平,席位胜率,平均存活回合,平均行动机会"};
   var teams=new List<string>{"模式,己方阵容,对方阵容,出场队次,胜,负,平,胜率"};
   var modes=new List<string>{"模式,完成局数,中断局数,未结算,中断率,平均完成局长秒,平均完成回合"};
   foreach(var r in records){
    int n=r.Heroes.Length;
    matches.Add(Csv(r.Id,r.Version,r.Date,r.Mode,"P"+r.Server,Lineup(r,1),Lineup(r,2),r.Outcome,r.Round,Sec(r.Duration),
     r.Players.Take(n/2).Sum(x=>x.AliveRounds),r.Players.Skip(n/2).Sum(x=>x.AliveRounds),r.Players.Sum(x=>x.HandTimeout),r.Players.Sum(x=>x.ActionTimeout)));
    for(int i=0;i<n;i++){
     var p=r.Players[i];string hero=Table.Names[(int)r.Heroes[i]];int team=i<n/2?1:2;
     seats.Add(Csv(r.Id,r.Mode,"P"+(i+1),r.Lan||i+1==r.Seat?"真人":"电脑",team==1?"蓝":"红",hero,
      !r.Done?r.Outcome:r.Winner==0?"平":r.Winner==team?"胜":"负",p.AliveRounds,p.Eligible,p.Frozen,p.Misses,p.Longest,p.QualTimeout,
      p.Granted,p.Turns,p.Played,p.SkippedDead,p.ActionTimeout,p.Hits,p.Scissors,p.Rock,p.Paper,p.Wins,p.Losses,p.Ties,p.Unopposed,
      Rate(p.Wins,p.Wins+p.Losses+p.Ties),p.HandTimeout,p.FavorFull,p.FavorGranted,p.FavorTurns,p.Revives,p.AllyCopy,p.Copied,
      p.Poisoned,p.DetoxChances,p.Detox,p.PoisonDeaths,p.NoDetoxTurn,p.EnemyFreeze,p.SelfFreeze,p.Complete,p.Normal,p.Weak,p.BreathHits,p.PullMoves));
     for(int j=0;j<12;j++)if(p.Available[j]+p.Used[j]+p.Checks[j]>0)
      skills.Add(Csv(r.Id,r.Mode,"P"+(i+1),hero,j<6?"原生":"复制",Skills[j%6],p.Available[j],p.Used[j],Rate(p.Used[j],p.Available[j]),p.Checks[j],p.Passed[j],Rate(p.Passed[j],p.Checks[j])));
    }
   }
   foreach(var group in all.GroupBy(r=>new{r.Id,r.Seat})){
    var r=Journal.Unique(group)[0];
    waits.Add(Csv(r.Id,"P"+r.Seat,r.Outcome,Sec(r.Lobby),Sec(r.Duration),Sec(r.First),Sec(r.Gap))+","+string.Join(",",r.Times.Select(Sec)));
   }
   foreach(var mode in records.GroupBy(r=>r.Mode)){
    var done=mode.Where(x=>x.Done).ToArray();int count=done.Length,unknown=mode.Count(x=>x.End==5),quit=mode.Count()-count-unknown;
    modes.Add(Csv(mode.Key,count,quit,unknown,Rate(quit,quit+count),count==0?"":Sec(done.Sum(r=>r.Duration)/count),
      count==0?"":done.Average(r=>r.Round).ToString("0.00",CultureInfo.InvariantCulture)));
    if(count==0)continue;
    var rows=done.SelectMany(r=>r.Heroes.Select((h,i)=>new{h,p=r.Players[i],win=r.Winner==(i<r.Heroes.Length/2?1:2),tie=r.Winner==0})).ToArray();
    for(int j=0;j<4;j++){
     var picks=rows.Where(x=>(int)x.h==j).ToArray();int n=picks.Length,w=picks.Count(x=>x.win),ties=picks.Count(x=>x.tie);
     heroes.Add(Csv(mode.Key,Table.Names[j],count,n,Rate(n,rows.Length),w,n-w-ties,ties,Rate(w,n),
      n==0?"":picks.Average(x=>x.p.AliveRounds).ToString("0.00",CultureInfo.InvariantCulture),
      n==0?"":picks.Average(x=>x.p.Turns).ToString("0.00",CultureInfo.InvariantCulture)));
    }
    foreach(var pair in done.SelectMany(r=>new[]{1,2}.Select(t=>new{a=Lineup(r,t),b=Lineup(r,3-t),win=r.Winner==t,tie=r.Winner==0})).GroupBy(x=>new{x.a,x.b})){
     int n=pair.Count(),w=pair.Count(x=>x.win),ties=pair.Count(x=>x.tie);
     teams.Add(Csv(mode.Key,pair.Key.a,pair.Key.b,n,w,n-w-ties,ties,Rate(w,n)));
    }
   }
   Save(folder,"01-对局",matches);Save(folder,"02-席位",seats);Save(folder,"03-技能",skills);
   Save(folder,"04-等待",waits);Save(folder,"05-角色",heroes);Save(folder,"06-阵容",teams);Save(folder,"07-模式",modes);
   var notes=new List<string>{"对局编号,版本,模式,记录席位,角色,本端结果,回合,类型,具体表现"};
   var skipped=new List<string>();
   var issues=new List<Tuple<string,int,int,string>>();
   foreach(var group in all.GroupBy(x=>new{x.Id,x.Seat})){
    var r=Journal.Unique(group)[0];
    SortedSet<int> marks;
    try{marks=RoundNotes.Read(root,r);}
    catch(Exception){skipped.Add(r.Id+" P"+r.Seat+" 无法读取反馈");continue;}
    foreach(int code in marks){
     int tag=code%100;
     notes.Add(Csv(r.Id,r.Version,r.Mode,"P"+r.Seat,Table.Names[(int)r.Heroes[r.Seat-1]],r.Outcome,code/100,RoundNotes.Groups[tag/3],RoundNotes.Tags[tag]));
     issues.Add(Tuple.Create(r.Mode,tag,code/100,r.Id));
    }
   }
   var counts=new List<string>{"模式,类型,具体表现,涉及对局数,标记次数,示例对局编号,示例回合"};
   foreach(var group in issues.GroupBy(x=>new{x.Item1,x.Item2}).OrderByDescending(z=>z.Select(x=>x.Item4).Distinct().Count()).ThenByDescending(z=>z.Count())){
    var first=group.First();
    counts.Add(Csv(first.Item1,RoundNotes.Groups[first.Item2/3],RoundNotes.Tags[first.Item2],group.Select(x=>x.Item4).Distinct().Count(),group.Count(),first.Item4,first.Item3));
   }
   if(skipped.Count>0)File.WriteAllLines(Path.Combine(folder,"读取提示.txt"),skipped);
   Save(folder,"08-回合反馈",notes);Save(folder,"09-问题汇总",counts);
   return folder;
  }
 }
}
