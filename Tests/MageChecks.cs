using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;

static class MageChecks
{
    const Hero M=Hero.Aurien, I=Hero.Ignis;
    static void Check(bool ok,string message)
    {
        if(!ok) throw new Exception("Aurien: "+message);
    }
    static void Draw(Duel d,string hands)
    {
        int w=d.Window;
        var seats=d.Participants;
        Check(hands.Length==seats.Count,"count");
        for(int i=0;i<seats.Count;i++)
            Check(d.Submit(w,seats[i],(Hand)"-RPS".IndexOf(hands[i]),0),"hand");
    }
    static void Act(Duel d,Move m,int target=0)
    {
        Check(d.Act(d.Window,d.Actor,m,0,target),"move "+m);
    }
    public static void Run()
    {
        var d=Duel.Create(new Coin(0),M,I);
        var log=new List<string>();
        d.BattleEvent+=log.Add;
        Check(d.Submit(d.Window,1,Hand.Rock,0) && log.Count==0,"hidden");
        d.Submit(d.Window,2,Hand.Scissors,0);
        Check(!d.CanTransform && !d.Act(d.Window,1,Move.Silence,0,1),"invalid");
        Act(d,Move.Silence,2);
        Draw(d,"RR"); Draw(d,"RS"); Draw(d,"RS");
        Check(d.Round==2 && d.Actor==1 && d.Two.Frozen(2) && !d.CanAttack,"no solo remote");
        Check(d.One.Cooldown(SkillKind.Silence,2)==3,"3 turns");
        var origin=d.One.Place;
        Act(d,Move.Pull);
        Check(d.Actor==1 && d.Round==3 && d.One.Place==origin && d.Two.Place==origin && !d.CanPull,"solo pull");
        Check(!d.Act(d.Window,1,Move.Pull,0),"once");
        Act(d,Move.Attack,2);
        Draw(d,"RS");
        Check(d.Round==4 && !d.Two.Frozen(4) && !d.SilenceTargets().Any(),"last cooldown");
        Act(d,Move.End); Draw(d,"RS");
        Check(d.Round==5 && d.SilenceTargets().Single()==d.Two,"solo ready");
        Act(d,Move.Silence,2); Draw(d,"SR"); Draw(d,"SR");
        Check(d.Round==6 && d.One.Frozen(6) && d.Actor==2,"backfire");
        Act(d,Move.Transform);
        Draw(d,"RS"); Draw(d,"SR");
        Check(d.Two.Form==Form.Normal && d.Round==7 && !d.One.Frozen(7),"frozen judgment");

        d=Duel.Create(new Coin(0),M,M,M,I);
        Draw(d,"RSRS"); Draw(d,"RS");
        Check(!d.Act(d.Window,1,Move.Silence,0,2),"ally");
        Act(d,Move.Silence,3);
        Check(d.Skill.Target==3,"same enemy");
        Draw(d,"RS"); Check(d.Skill.Target==3,"same twice"); Draw(d,"RS");
        Check(d.Actor==3 && !d.Fighters[2].Frozen(1),"current action");
        Act(d,Move.End);
        Check(d.DrawState.Slots==2 && d.Participants.SequenceEqual(new[]{1,2,4}),"3 for 2");
        Draw(d,"RRS"); Draw(d,"SR");
        Check(!d.Act(d.Window,2,Move.Silence,0,3),"no repeat");
        Act(d,Move.Attack,3);
        Check(d.Fighters[2].HP.ToString()=="3" && d.Actor==1 && !d.SilenceTargets().Any(),"remote by teammate");
        Act(d,Move.Pull);
        Check(d.One.Place!=Location.A && d.Fighters.Skip(1).All(f=>f.Place==Location.A),"group pull");
        Draw(d,"RRS"); Draw(d,"RS");
        Check(!d.CanPull && !d.SilenceTargets().Any() && d.CanAttack,"2 turn cooldown");
        Act(d,Move.End); Act(d,Move.End);
        Draw(d,"RRSS"); Draw(d,"RS");
        Check(d.Round==4 && d.SilenceTargets().Count()==2 && !d.CanAttack,"team ready");

        d=Duel.Create(new Coin(0),M,I,I,I);
        Draw(d,"RRSS"); Draw(d,"RS");
        d.Two.HP=new Health(0,1);
        d.Fighters[3].HP=new Health(0,1);
        Act(d,Move.Silence,3); Draw(d,"RS"); Draw(d,"SR");
        Check(d.Round==2 && d.Actor==1 && d.CanAttack && d.Fighters[2].Frozen(2),"team mode endgame");
        Act(d,Move.Attack,3);
        Check(!d.Fighters[2].Frozen(3) && d.Participants.Count==2,"one turn");

        d=Duel.Create(new Coin(0),M,M);
        Draw(d,"RS");
        foreach(var f in d.Fighters) { f.FrozenFrom=2;f.FrozenUntil=2; }
        Act(d,Move.End);
        Check(d.Round==3 && d.Stage==DuelPhase.Draw,"empty round");
        Console.WriteLine("PASS: Aurien cooldown, statuses, targeting, forced moves, hidden hands and 2v2 endgame");
        int games=0, pulls=0, casts=0;
        foreach(int size in new[]{2,4})
        for(int mask=0;mask<(1<<size);mask++)
        for(int seed=0;seed<50;seed++)
        {
            var rng=new Random(seed);
            d=Duel.Create(rng,Enumerable.Range(0,size).Select(i=>(mask&(1<<i))==0?I:M).ToArray());
            while(d.Stage!=DuelPhase.Finished)
            {
                Check(d.Window<2000,"stalled");
                if(d.Stage==DuelPhase.Act)
                {
                    Check(!d.Fighters[d.Actor-1].Frozen(d.Round),"frozen actor");
                    var msg=TeamPlay.BotMove(d,rng,0,true);
                    if(msg.Contains("牵引"))pulls++;
                    if(msg.Contains("沉默"))casts++;
                }
                else
                {
                    int window=d.Window;
                    foreach(int seat in d.Participants)
                        Check(d.Submit(window,seat,(Hand)rng.Next(1,4),0),"simulation");
                }
            }
            Check(d.Fighters.Where(f=>!f.HP.Empty).Select(f=>f.Team).Distinct().Single()==d.WinningTeam,"winner");
            games++;
        }
        Console.WriteLine($"PASS: {games} matches across all 20 lineups; silence {casts}, pull {pulls}");
    }
}
