using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;

static class MimicChecks
{
    const Hero M=Hero.Mimic, A=Hero.Aurien, I=Hero.Ignis;
    static void Check(bool ok,string message)
    {
        if(!ok)throw new Exception("Mimic: "+message);
    }
    static void Draw(Duel d,string hands)
    {
        var seats=d.Participants;
        int w=d.Window;
        Check(seats.Count==hands.Length,"count");
        for(int i=0;i<seats.Count;i++)
            Check(d.Submit(w,seats[i],(Hand)"-RPS".IndexOf(hands[i]),0),"submit");
    }
    static void Act(Duel d,Move move,int target=0)
    {
        Check(d.Act(d.Window,d.Actor,move,0,target),"act "+move);
    }
    static void Earn(Duel d)
    {
        Draw(d,"RRSS");Draw(d,"RS");
    }
    public static void Run()
    {
        var d=Duel.Create(new Coin(0),M,A,I,A);
        d.Two.PullUsed=true;
        d.Two.StartCooldown(SkillKind.Silence,1,2);
        Earn(d);
        Check(d.CopyTargets().Count()==3 && !d.Act(d.Window,1,Move.Copy,0,1),"targets");
        Act(d,Move.Copy,2);
        Check(d.Skill.Targets.SequenceEqual(new[]{2,2}) && !d.Submit(d.Window,3,Hand.Rock,0),"teammate twice");
        Draw(d,"RR");Draw(d,"RS");Draw(d,"RS");
        Check(d.One.Has(A) && d.One.Reserve.ToString()=="2" && d.Actor==2 && !d.CanPull,"learn");
        Act(d,Move.End);
        Earn(d);
        Check(!d.CopyTargets().Any() && d.CanPull && d.SilenceTargets().Count()==2,"independent resources");
        Act(d,Move.Pull);Act(d,Move.End);
        Earn(d);Check(!d.CopyTargets().Any(),"second cooldown");Act(d,Move.End);Act(d,Move.End);
        Earn(d);Check(d.CopyTargets().Count()==2 && !d.Act(d.Window,1,Move.Copy,0,2),"lock successful target");
        d.Fighters[2].Form=Form.Complete;
        Act(d,Move.Copy,3);Draw(d,"RS");Draw(d,"RS");Act(d,Move.End);
        Earn(d);
        Check(d.One.Has(A) && d.CanTransform && d.One.Has(M) && d.One.Form==Form.Initial && !d.CanPull,"multiple kits");
        Act(d,Move.Transform);Draw(d,"RS");Draw(d,"RS");
        Check(d.One.Form==Form.Complete && d.One.Has(A),"learned transformation");
        d.One.ApplyCopy(d.Fighters[3],2);
        Check(d.One.PullUsed && d.One.Reserve.ToString()=="4","no refresh");
        d.One.ApplyCopy(d.Two,1);
        Check(d.One.Reserve.ToString()=="4","cap");
        var other=Duel.Create(new Coin(0),M,M);
        other.One.ApplyCopy(d.One,2);
        Check(other.One.Has(A) && other.One.Has(I) && !other.One.PullUsed && other.One.Form==Form.Initial,"transitive");

        d=Duel.Create(new Coin(0),M,I);
        Draw(d,"RS");Act(d,Move.Copy,2);Draw(d,"RS");Draw(d,"SR");
        Check(!d.One.Has(I) && d.One.Reserve.ToString()=="3/2","one win");
        for(int i=0;i<2;i++){Draw(d,"RS");Act(d,Move.End);}
        Draw(d,"RS");Act(d,Move.Copy,2);Draw(d,"SR");Draw(d,"SR");
        Check(!d.One.Copied(2) && d.One.HP.ToString()=="2","retry and loss");
        for(int i=0;i<5;i++)d.One.ApplyCopy(d.Two,0);
        Check(d.One.HP.ToString()=="1/16","fraction");
        d.Two.Place=d.One.Place;
        Draw(d,"SR");Act(d,Move.Attack,1);
        Check(d.One.Revived && d.One.MaxHP==1.5m && d.One.HP.ToString()=="3/2" && d.WinningTeam==0,"overkill");
        Draw(d,"RS");
        Check(!d.CopyTargets().Any() && !d.CanTransform && !d.CanPull && d.CanAttack,"plain second life");
        Act(d,Move.Travel);
        d.Two.Place=d.One.Place;
        for(int i=0;i<2;i++){Draw(d,"SR");Act(d,Move.Attack,1);}
        Check(d.WinningTeam==2 && d.One.HP.Empty && d.Stage==DuelPhase.Finished,"true death");

        d=Duel.Create(new Coin(0),I,A,M,A);
        var slime=d.Fighters[2];
        slime.ApplyCopy(d.One,2);slime.ApplyCopy(d.Two,2);
        slime.HP=new Health(1,2);slime.Form=Form.Normal;slime.Power=new Health(3,2);
        slime.FrozenFrom=2;slime.FrozenUntil=3;
        slime.StartCooldown(SkillKind.Silence,1,2);
        d.One.Form=Form.Complete;d.One.Power=new Health(2,1);
        var trace=new List<int>();
        d.Hit+=(s,t)=>trace.Add(t);
        d.Rebirth+=i=>trace.Add(-i);
        Draw(d,"RSRS");Draw(d,"RS");Act(d,Move.Attack,3);
        Draw(d,"RS");
        Check(d.Skill.Target==4 && slime.Revived && slime.Place==Location.C && slime.HP.ToString()=="3","continue breath");
        Draw(d,"RS");
        Check(trace.SequenceEqual(new[]{3,-3,4}) && d.Actor==3 && d.Round==1,"preserve action");
        Check(slime.Power.ToString()=="1" && slime.Form==Form.Initial && !slime.Frozen(2) && slime.Cooldown(SkillKind.Silence,2)==0 && !d.CanTransform && !d.CanPull && !d.SilenceTargets().Any() && !d.CopyTargets().Any(),"reset");
        Check(d.Act(d.Window,3,Move.Travel,0,destination:Location.A) && d.Participants.Contains(3),"movable");
        d=Duel.Create(new Coin(0),M,I,A,I);
        d.One.ApplyCopy(d.Fighters[2],2);d.Fighters[2].FrozenFrom=1;d.Fighters[2].FrozenUntil=2;
        d.Fighters[3].HP=new Health(0,1);
        Earn(d);
        Check(d.Targets().Single().Seat==3 && !d.CopyTargets().Any(f=>f.Seat==4),"remote and dead target");
        Act(d,Move.Attack,3);
        Console.WriteLine("PASS: copy, cooldown, independent kits, fractional health, revival, action queue and breath order");

        int games=0,copies=0,revivals=0;
        foreach(int count in new[]{2,4})
        for(int mask=0;mask<(count==2?9:81);mask++)
        {
            int n=mask;
            var heroes=new Hero[count];
            for(int j=0;j<count;j++){heroes[j]=(Hero)(n%3);n/=3;}
            for(int seed=0;seed<25;seed++)
            {
                var rng=new Random(seed);
                d=Duel.Create(rng,heroes);
                var revived=new HashSet<int>();
                d.Rebirth+=i=>{Check(revived.Add(i) && heroes[i-1]==M,"duplicate revival");revivals++;};
                while(d.Stage!=DuelPhase.Finished)
                {
                    Check(d.Window<2000,"stuck game");
                    if(d.Stage==DuelPhase.Act)
                    {
                        TeamPlay.BotMove(d,rng,0,true);
                        if(d.Skill?.Kind==SkillKind.Copy)copies++;
                    }
                    else
                    {
                        int w=d.Window;
                        foreach(int seat in d.Participants)
                            Check(d.Submit(w,seat,(Hand)rng.Next(1,4),0),"simulation");
                    }
                }
                Check(d.Fighters.Where(f=>!f.HP.Empty).Select(f=>f.Team).Distinct().Single()==d.WinningTeam,"winner");
                games++;
            }
        }
        Console.WriteLine($"PASS: {games} matches across 90 lineups, {copies} copy casts, {revivals} revivals");
    }
}
