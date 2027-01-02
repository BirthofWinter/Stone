using System;
using FateInHand.Core;

namespace FateInHand.Play {
 public partial class Table {
  public event Action<string> PlaySound;
  public bool battleAudio=true,timerAudio=true;
  public static readonly string[] Sounds={"Reveal","Tick","Last","Critical","Arcane","Heal","Veil","Venom","Fire","Strike","Fall","Fizzle","Chime","Growl","Roar","Singularity","VortexWeak","VortexNormal","VortexGold","GelLeap","GelHit","Weave","Reform","Scalpel","BladeHit","Phial","Shatter","VenomMist","ChainDrag","Arrival"};
  public static float SoundLevel(string id)=>id=="Arrival"?.56f:id=="ChainDrag"?.61f:id=="Reveal"?.115f:id=="Shatter"?.28f:id=="BladeHit"?.36f:id=="Roar"?.82f:id=="Singularity"?.68f:id.StartsWith("Vortex",StringComparison.Ordinal)?.48f:.44f;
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
  bool impactPlayed,warned,released;
  public void Tick(long ms){
   Sample(ms);
   if(link==null&&!browsing)StepFrame(ms);
   else try{PollLan(ms);StepFrame(ms);}
   catch(TimeoutException){ReturnLan("等待同步超时，对局已终止，请重新匹配");}
   catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex);ReturnLan("同步失败，对局已终止，请重新连接");}
   sky.SyncMarkers();WorldMagic();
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
   impactPlayed=released=false;
   if(beat.failed&&beat.kind!=Fx.Poison){Emit("Fizzle");return;}
   switch(beat.kind){
    case Fx.Transform:
     var form=game.d.Fighters[beat.a].Form;
     Emit(form==Form.Complete?"VortexGold":form==Form.Normal?"VortexNormal":"VortexWeak");
     break;
    case Fx.Breath:Emit("Fire");break;
    case Fx.Pull:Emit("Singularity");break;
    case Fx.Bolt:Emit("Arcane");break;
    case Fx.Blade:Emit("Scalpel");break;
    case Fx.Bounce:if(roster[beat.a]==Hero.Mimic)Emit("GelLeap");break;
    case Fx.Copy:Emit("Weave");break;
    case Fx.Silence:Emit("ChainDrag");break;
    case Fx.Poison:if(roster[beat.a]!=Hero.Mort)Emit("Venom");break;
    case Fx.Collapse:Emit("Venom");break;
    case Fx.Cleanse:Emit("Heal");break;
    case Fx.Rebirth:Emit("Reform");break;
    case Fx.Death:Emit("Fall");break;
   }
  }
  void BeatAudio(){
   bool bottle=beat.kind==Fx.Poison&&sky.pawns[beat.a]!=null&&roster[beat.a]==Hero.Mort;
   if(bottle&&!released&&progress>=(sky.pawns[beat.a].clip==Sky.Motion.Venom?.30f:.25f)){
    released=true;
    if(progress<Beat.Contact)Emit("Phial");
   }
   if(progress<Beat.Contact||impactPlayed)return;
   impactPlayed=true;
   if(bottle){
    Emit("Shatter");
    if(!beat.failed)Emit("VenomMist");
   }
   if(!beat.failed&&beat.Attack)Emit(beat.kind==Fx.Blade?"BladeHit":
    beat.kind==Fx.Bounce&&roster[beat.a]==Hero.Mimic?"GelHit":"Strike");
   if(beat.b!=game.Seat-1)return;
   var me=game.d.Me;
   if(me.HP.Empty||!me.HP.Critical){warned=false;return;}
   if(beat.kind!=Fx.Rebirth&&System.Linq.Enumerable.Any(sequence,x=>x.kind==Fx.Rebirth&&x.b==game.Seat-1))return;
   if(!warned){warned=true;Emit("Critical");}
  }
 }
}
