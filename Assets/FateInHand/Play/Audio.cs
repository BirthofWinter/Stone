using System;
using FateInHand.Core;

namespace FateInHand.Play {
 public partial class Table {
  public event Action<string> PlaySound;
  public bool battleAudio=true,timerAudio=true;
  public static readonly string[] Sounds={"Reveal","Tick","Last","Critical","Arcane","Heal","Veil","Venom","Fire","Strike","Fall","Fizzle","Chime"};
  // Only a decisive match interrupts the main loop. Use team outcome even for spectators.
  public const string ThemeKey="Theme";
  public string MusicTrack=>!Ending||game==null||game.d.WinningTeam==0?ThemeKey:
   game.d.WinningTeam==game.d.Me.Team?"Victory":"Defeat";
  public bool LoopMusic=>MusicTrack==ThemeKey;
  public float MusicLevel=>!music?0:draw!=null?.14f:.32f;
  public bool SoundEnabled(string id)=>id=="Reveal"?revealSound:
   id=="Tick"||id=="Last"?timerAudio:battleAudio;
  void Emit(string id){
   if(SoundEnabled(id))PlaySound?.Invoke(id);
  }
  int tickWindow=-1,secondsLeft;
  bool impactPlayed,warned;
  public void Tick(long ms){
   Sample(ms);
   if(link==null&&!browsing)StepFrame(ms);
   else try{PollLan(ms);StepFrame(ms);}
   catch(TimeoutException){ReturnLan("等待同步超时，对局已终止，请重新匹配");}
   catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex);ReturnLan("同步失败，对局已终止，请重新连接");}
   Observe();
   if(game==null||Playing||Ending||Showing||game.d.Me.HP.Empty)return;
   if(!Choosing&&!(draw==null&&game.Mine))return;
   if(tickWindow!=game.d.Window){tickWindow=game.d.Window;secondsLeft=16;}
   int left=(int)((game.d.Deadline-MatchTime+999)/1000);
   if(left<=0||left>=secondsLeft)return;
   secondsLeft=left;
   if(left<=5)Emit(left==1?"Last":"Tick");
  }
  void StartBeatAudio(){
   impactPlayed=false;
   if(beat.failed){Emit("Fizzle");return;}
   switch(beat.kind){
    case Fx.Transform:case Fx.Breath:Emit("Fire");break;
    case Fx.Bolt:case Fx.Copy:case Fx.Pull:Emit("Arcane");break;
    case Fx.Silence:Emit("Veil");break;
    case Fx.Poison:case Fx.Collapse:Emit("Venom");break;
    case Fx.Cleanse:case Fx.Rebirth:Emit("Heal");break;
    case Fx.Death:Emit("Fall");break;
   }
  }
  void BeatAudio(){
   if(progress<.52f||impactPlayed)return;
   impactPlayed=true;
   if(!beat.failed){
    switch(beat.kind){
     case Fx.Claw:case Fx.Bolt:case Fx.Bounce:case Fx.Blade:case Fx.Breath:
      Emit("Strike");break;
    }
   }
   if(beat.b!=game.Seat-1)return;
   var me=game.d.Me;
   if(me.HP.Empty||!me.HP.Critical){warned=false;return;}
   if(beat.kind!=Fx.Rebirth&&System.Linq.Enumerable.Any(sequence,x=>x.kind==Fx.Rebirth&&x.b==game.Seat-1))return;
   if(!warned){warned=true;Emit("Critical");}
  }
 }
}
