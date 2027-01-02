using System;
using System.Text;
namespace FateInHand.Play {
 public partial class Table {
  const int PageSize=6;
  // A pinned range is measured from the beginning, not from the moving tail.
  int pinnedEnd=-1,publicBeforeRoll;
  public int PublicCount=>game==null?0:Showing&&!Revealed?publicBeforeRoll:
   Performing||Showing&&(draw.Source!=0||sequence.Count>0)?Math.Min(presentedLog,game.log.Count):game.log.Count;
  internal int HistoryEnd=>End;
  int End=>pinnedEnd<0?PublicCount:Math.Min(pinnedEnd,PublicCount);
  public void ScrollHistory(int rows){
   if(gear)return;
   if(!records||game==null)return;
   Pin(End+rows);
  }
  void Pin(int end){
   int firstEnd=Math.Min(PageSize,PublicCount);
   pinnedEnd=Math.Max(firstEnd,end)>=PublicCount?-1:Math.Max(firstEnd,end);
  }
  void RecordButton(){
   Button(878,13,121,37,records?"关闭记录":"战斗记录",()=>records=!records,records,16);
  }
  static string WrapEntry(string text){
   // Break between players, not in the middle of a gesture.
   int mark=text.IndexOf('　');
   if(mark>=0 && (text.Contains("资格　")||text.Contains("排序　")||text.Contains("技能判定　"))){
    var tokens=text.Split('　');
    if(tokens.Length>=4)return tokens[0]+"  "+tokens[1]+"\n"+string.Join("   ",tokens,2,2)+(tokens.Length>4?"\n"+string.Join("   ",tokens,4,tokens.Length-4):"");
   }
   var s=new StringBuilder();
   int width=0;
   foreach(char ch in text){
    int next=ch<128?1:2;
    if(width+next>32){s.Append('\n');width=0;}
    s.Append(ch);width+=next;
   }
   return s.ToString();
  }
  void History(){
   if(!records)return;
   int count=PublicCount,end=End,first=Math.Max(0,end-PageSize);
   hits.RemoveAll(h=>h.Item1<282&&h.Item2<552&&h.Item2+h.Item4>149);
   Frame(7,149,274,402,0x536D88,0x0B182D);
   g.Label(13,153,262,26,"战斗记录   "+(first+1)+"–"+end+" / "+count,16,gold);
   g.Label(13,178,262,21,pinnedEnd<0?"最新在下  ·  滚轮浏览":"已固定位置  ·  下方可回到最新",13,sub);
   for(int i=first;i<end;i++){
    int y=201+(i-first)*50;
    if((i-first)%2==0)g.Box(12,y,264,49,0x152841);
    g.Label(16,y,256,49,WrapEntry(game.log[i]),14,i==count-1?pale:white);
   }
   Button(13,507,58,34,"开局",()=>Pin(0),false,14);
   Button(75,507,65,34,"更早",()=>ScrollHistory(-PageSize),false,14);
   Button(144,507,65,34,"较新",()=>ScrollHistory(PageSize),false,14);
   Button(213,507,61,34,"最新",()=>Pin(count),pinnedEnd<0,14);
  }
 }
}
