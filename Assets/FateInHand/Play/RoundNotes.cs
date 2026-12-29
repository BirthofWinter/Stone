using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace FateInHand.Play {
 // A separate file per observer keeps the original match and all combat data immutable.
 internal static class RoundNotes {
  internal static readonly string[] Groups={"规则疑问","界面困惑","等待过久","连接异常"};
  internal static readonly string[] Tags={"行动权不明","技能结果不明","感觉不公平","找不到操作","状态看不懂","提示消失太快","等行动机会","等出拳或确认","等演出结束","同步卡住","操作没响应","意外断开"};
  static string FileName(string root,MatchRecord r)=>Path.Combine(root,r.Id+"-P"+r.Seat+".marks");
  internal static SortedSet<int> Read(string root,MatchRecord r){
   var result=new SortedSet<int>();var path=FileName(root,r);
   if(!File.Exists(path))return result;
   if(new FileInfo(path).Length>1048576)throw new InvalidDataException();
   foreach(var line in File.ReadLines(path)){
    if(!int.TryParse(line,out int code)||code<100||code/100>r.Round||code%100>=Tags.Length)throw new InvalidDataException();
    result.Add(code);
   }
   return result;
  }
  internal static void Save(string root,MatchRecord r,SortedSet<int> marks){
   var file=FileName(root,r);var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    File.WriteAllLines(temp,marks.Select(x=>x.ToString()));
    if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
   }finally{if(File.Exists(temp))File.Delete(temp);}
  }
 }
 public partial class Table {
  bool marking;
  int noteRound;
  SortedSet<int> notes;
  void OpenNotes(MatchRecord r){
   marking=true;noteRound=r.Round;feedback="";
   if(r.Round>int.MaxValue/100-1){notes=null;feedback="回合数异常，无法标记";return;}
   try{notes=RoundNotes.Read(journal.Root,r);}
   catch(Exception){notes=null;feedback="反馈文件无法读取，原始对局仍可查看";}
  }
  void ToggleNote(MatchRecord r,int code){
   var next=new SortedSet<int>(notes);
   bool added=next.Add(code);if(!added)next.Remove(code);
   try{
    RoundNotes.Save(journal.Root,r,next);notes=next;
    feedback=(added?"已保存":"已撤销")+"    ·    第 "+noteRound+" 回合    "+RoundNotes.Tags[code%100];
    exportFolder="";
   }catch(Exception){feedback="未能保存，请检查记录目录权限和磁盘空间";}
  }
  void PaintNotes(MatchRecord r){
   g.Label(135,139,1010,39,r.Mode+"     /     "+r.Id.Substring(0,8)+"     /     P"+r.Seat+"  "+Names[(int)r.Heroes[r.Seat-1]]+"     ·     选择回合后点击标记，再点撤销",17,sub);
   void Jump(int n){noteRound=Math.Max(1,Math.Min(r.Round,n));feedback="";}
   Button(158,191,122,42,"首回合",()=>Jump(1),false,16);
   Button(292,191,126,42,"上一回合",()=>Jump(noteRound-1),false,16);
   g.Label(426,185,428,52,"第 "+noteRound+" 回合    /    共 "+r.Round+" 回合",24,gold);
   Button(862,191,126,42,"下一回合",()=>Jump(noteRound+1),false,16);
   Button(1000,191,122,42,"末回合",()=>Jump(r.Round),false,16);
   if(notes!=null){
    for(int i=0;i<4;i++){
     int y=256+i*61;
     g.Label(142,y,168,47,RoundNotes.Groups[i],19,pale);
     for(int j=0;j<3;j++){
      int tag=i*3+j,code=checked(noteRound*100+tag);
      Button(320+j*271,y,257,47,RoundNotes.Tags[tag],()=>ToggleNote(r,code),notes.Contains(code),18);
     }
    }
    var rounds=notes.Select(x=>x/100).Distinct().ToArray();
    g.Label(144,510,695,43,"本局已标记 "+rounds.Length+" 个回合    ·    共 "+notes.Count+" 条反馈",17,sub);
    if(rounds.Length>0)Button(857,510,243,43,"跳到下一处标记",()=>Jump(rounds.Where(n=>n>noteRound).DefaultIfEmpty(rounds[0]).First()),false,16);
   }
   g.Box(128,578,1024,1,0x415474);
   g.Label(135,586,760,60,feedback!=""?feedback:"仅保存到本机    ·    可在对局历史中补标和导出",17,pale);
   Button(918,596,222,45,"查看对局摘要",()=>{marking=false;feedback="";},true,18);
  }
 }
}
