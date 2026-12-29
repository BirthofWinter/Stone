using FateInHand.Core;
using System.Globalization;
using System.Diagnostics;

// Compiled only into the simulation executable. Change one variable for the control arm.
namespace FateInHand.Core {
 public sealed partial class Duel {
  internal void DisableTrialFavor(){FavorLimit=0;}
 }
}

class Balance
{
    class Stats
    {
        public int grants,converted,protectedTurns,frozenFull;
        public int hands,acts, last, gap, dead, transform, silence, pull, copy, poison, remote, landed, detox, revived, attack, walk, hits;
        public int sil0,sil1,sil2,copy0,copy1,copy2, grace,expired,fatal,afterRevival;
        public void Act(int round)
        {
            if(last==round)throw new Exception("Duplicate action");
            gap=Math.Max(gap, round-last-1);
            acts++; last=round;
        }
    }

    static void Play(int seed, Hero[] heroes, StreamWriter output,string policy)
    {
        int n=heroes.Length;
        var rng=new Random(seed);
        int limit=policy.StartsWith("favor")?int.Parse(policy.Substring(5)):0;
        bool audit=policy=="review84"||policy=="control84";
        var d=(audit||policy=="paired84"||policy=="v44") ? Duel.Standard(rng,heroes) : policy=="v43" ? Duel.Trial(rng,heroes,false,true,true) : policy.StartsWith("v42_")
            ? Duel.Trial(rng,heroes,policy.Contains("dragon"),policy.Contains("mage"),policy.Contains("slime"))
            : Duel.WithFavor(rng,limit,heroes);
        int trio=0,pair=0,round3=0,round2=0;
        if(audit){
            if(policy=="control84")d.DisableTrialFavor();
            d.EnableStatistics();
        }
        if(policy=="weak3")d.WeakLifeLimit=3;
        if(policy=="mimic35" || policy=="mimic3")
            foreach(var f in d.Fighters.Where(f=>f.Hero==Hero.Mimic))
            {
                f.MaxHP=policy=="mimic35"?3.5m:3m;
                f.HP=new Health(policy=="mimic35"?7:6,2);
            }
        var seats=Enumerable.Range(0,n).Select(_=>new Stats()).ToArray();
        d.FavorGranted+=i=>seats[i-1].grants++;
        int observed=0;
        int draws=0,judges=0,orders=0,first=0,round=1;
        int[] poisonOwner=new int[n];
        d.Hit+=(a,b)=>seats[a-1].hits++;
        d.Rebirth+=i=>seats[i-1].revived=1;
        // Public poison notices are emitted before the next phase, even at round boundaries.
        d.PoisonEvent+=text=>{
            int i=text[1]-'1';
            if(text.Contains("下毒成功"))
            {
                int victim=d.Fighters.Single(f=>f.PoisonSource==i+1 && f.PoisonRound==d.Round).Seat-1;
                poisonOwner[victim]=i;
                seats[i].landed++;
            }
            if(text.Contains("保留下一次"))seats[poisonOwner[i]].grace++;
            if(text.Contains("毒发，"))
            {
                var owner=seats[poisonOwner[i]];
                owner.expired++;
                if(d.Fighters[i].HP.Empty)owner.fatal++;
            }
        };
        while(d.Stage!=DuelPhase.Finished)
        {
            if(d.Window>3000)throw new Exception("Stalled "+seed);
            round=d.Round;
            if(round!=observed)
            {
                observed=round;
                if(audit&&n==4){
                    int mask=0;
                    foreach(var member in d.Fighters)if(!member.HP.Empty)mask|=1<<(member.Seat-1);
                    int living=System.Numerics.BitOperations.PopCount((uint)mask);
                    if(living==3&&trio==0){trio=mask;round3=round;}
                    if(living==2&&pair==0){pair=mask;round2=round;}
                }
                if(d.FavorLimit>0)foreach(var f in d.Fighters)
                {
                    if(f.ProtectedAfterFreeze && !f.Frozen(round))seats[f.Seat-1].protectedTurns++;
                    if(f.Frozen(round) && f.Fortune==d.FavorLimit)seats[f.Seat-1].frozenFull++;
                }
            }
            if(d.Stage==DuelPhase.Act)
            {
                if(first==0)first=d.Actor;
                var actor=d.Fighters[d.Actor-1];
                var s=seats[actor.Seat-1];
                if(actor.Frozen(round)||actor.HP.Empty)throw new Exception("Ineligible");
                if(actor.FavoredRound==round)s.converted++;
                if(d.DrawState.Qualified.Count>d.DrawState.Slots || d.DrawState.Qualified.Distinct().Count()!=d.DrawState.Qualified.Count)
                    throw new Exception("Invalid quota");
                s.Act(round);
                if(actor.Revived)s.afterRevival++;

                var msg=Decide(d,rng,policy);
                if(msg.Contains("发动变身"))s.transform++;
                else if(msg.Contains("发动沉默"))s.silence++;
                else if(msg.Contains("发动牵引"))s.pull++;
                else if(msg.Contains("发动复制"))s.copy++;
                else if(msg.Contains("发动下毒")){s.poison++;if(d.Skill?.Kind==SkillKind.Poison)s.remote++;}
                else if(msg.Contains("选择排毒"))s.detox++;
                else if(msg.Contains("移动到"))s.walk++;
                else if(msg.Contains("攻击"))s.attack++;
                else throw new Exception(msg);
            }
            else
            {
                var skill=d.Skill;
                if(skill==null && d.DrawState.Stage==Phase.Order)orders++;
                if(skill==null)draws++;else judges++;
                int w=d.Window;
                foreach(int i in d.Participants)
                {
                    seats[i-1].hands++;
                    if(!d.Submit(w,i,(Hand)rng.Next(1,4),0))throw new Exception("Invalid draw");
                }
                if(skill!=null && skill.Done)
                {
                    var s=seats[skill.Source-1];
                    if(policy=="weakAtk" && skill.Kind==SkillKind.Transform && skill.Wins==0 &&
                        d.Fighters[skill.Source-1].Form==Form.Weak)
                        d.Fighters[skill.Source-1].Power=new Health(1,1);
                    if(skill.Kind==SkillKind.Copy)
                    {
                        if(skill.Wins==0)s.copy0++;else if(skill.Wins==1)s.copy1++;else s.copy2++;
                    }
                    if(skill.Kind==SkillKind.Silence)
                    {
                        if(skill.Wins==0)s.sil0++;else if(skill.Wins==1)s.sil1++;else s.sil2++;
                    }
                }
            }
            for(int i=0;i<n;i++)
                if(seats[i].dead==0 && d.Fighters[i].HP.Empty)seats[i].dead=round;
        }
        if(d.WinningTeam!=d.Fighters.Where(f=>!f.HP.Empty).Select(f=>f.Team).Distinct().SingleOrDefault())
            throw new Exception("Wrong winner");
        var totals=audit?d.Statistics():null;
        var codes=string.Concat(heroes.Select(h=>"IAMP"[(int)h]));
        for(int i=0;i<n;i++)
        {
            var s=seats[i];var f=d.Fighters[i];
            int alive=s.dead==0?d.Round:s.dead;
            s.gap=Math.Max(s.gap,alive-s.last);
            if(s.copy!=s.copy0+s.copy1+s.copy2 || s.silence!=s.sil0+s.sil1+s.sil2 || s.poison<s.landed || s.expired>s.landed)
                throw new Exception("Event mismatch");
            string extra="";
            if(audit){
                var t=totals[i];
                extra=$",{trio},{pair},{round3},{round2},{t.Longest},{t.Frozen},{t.SkippedDead},{t.Weak},{t.Normal},{t.Complete},{t.BreathHits},{t.AllyCopy},{t.DetoxChances},{t.NoDetoxTurn},{t.EnemyFreeze},{t.SelfFreeze}";
            }
            output.WriteLine($"{seed},{codes},{d.WinningTeam},{d.Round},{draws},{judges},{first},{i+1},{alive},{s.acts},{s.gap},{s.walk},{s.attack},{s.hits},{s.transform},{(int)f.Form},{s.silence},{s.sil0},{s.sil1},{s.sil2},{s.pull},{s.copy},{s.copy0},{s.copy1},{s.copy2},{s.revived},{s.afterRevival},{s.poison},{s.remote},{s.landed},{s.grace},{s.expired},{s.fatal},{s.detox},{s.hands},{orders},{s.grants},{s.converted},{s.frozenFull},{s.protectedTurns}{extra}");
        }
    }
    static string Decide(Duel d,Random rng,string policy)
    {
        var f=d.Fighters[d.Actor-1];
        // Single-variable bot experiments for the solo mode, never patch the game.
        if(policy=="silence" && f.Hero==Hero.Aurien && !d.CanAttack && !d.CanDetox)
        {
            var enemy=d.SilenceTargets().FirstOrDefault();
            if(enemy!=null)
            {
                if(!d.Act(d.Window,f.Seat,Move.Silence,0,enemy.Seat))throw new Exception();
                return "发动沉默";
            }
        }
        if(policy=="noCopy" && f.Hero==Hero.Mimic) return TeamPlay.BotMove(d,rng,0,false);
        if(policy=="noTransform" && f.Hero==Hero.Ignis) return TeamPlay.BotMove(d,rng,0,false);
        if(policy=="noPoison" && f.Hero==Hero.Mort) return TeamPlay.BotMove(d,rng,0,false);
        return TeamPlay.BotMove(d,rng,0,true);
    }
    static void Main(string[] args)
    {
        var timer=Stopwatch.StartNew();
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        string folder=args[0], policy=args.Length>1?args[1]:"baseline";
        Directory.CreateDirectory(folder);
        using var output=new StreamWriter(Path.Combine(folder,policy+".csv"));
        output.WriteLine("seed,lineup,winner,rounds,draws,judges,first,seat,alive,acts,gap,walk,attack,hits,transform,form,silence,sil0,sil1,sil2,pull,copy,copy0,copy1,copy2,revived,afterRevival,poison,remote,landed,grace,expired,fatal,detox,hands,orders,grants,converted,frozenFull,protectedTurns"+(policy=="review84"||policy=="control84"?",trio,pair,round3,round2,longest,frozen,skipped,weak,normal,complete,breathHits,allyCopy,detoxChances,noDetox,enemyFreeze,selfFreeze":""));
        int games=0;
        if(policy=="paired84"){
            foreach(var codes in new[]{"PA","AP","AAMM","MMAA"}){
                var heroes=codes.Select(ch=>(Hero)"IAMP".IndexOf(ch)).ToArray();
                for(int k=0;k<5000;k++)Play(970000000+k,heroes,output,policy);
            }
            return;
        }
        foreach(int n in new[]{2,4})
        {
            if(n==4 && policy!="review84" && policy!="control84" && policy!="v44" && policy!="v43" && !policy.StartsWith("v42_") && !policy.StartsWith("favor") && policy!="baseline" && policy!="weak3" && policy!="mimic35" && policy!="mimic3" && policy!="weakAtk")break;
            int count=n==2?2500:400;
            for(int mask=0;mask<(1<<(2*n));mask++)
            {
                Hero[] roster=Enumerable.Range(0,n).Select(i=>(Hero)((mask>>(2*i))&3)).ToArray();
                for(int k=0;k<count;k++)
                {
                    int seed=(int)(((long)(1000000*n+mask*3000+k)*48271)%2147483647);
                    Play(seed,roster,output,policy);
                    games++;
                }
            }
            output.Flush();
            Console.WriteLine($"{policy} {games} games in {timer.Elapsed.TotalSeconds:F1}s");
        }
    }
}

