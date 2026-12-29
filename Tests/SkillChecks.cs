using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;

static class SkillChecks
{
    static void Check(bool ok,string message)
    {
        if (!ok) throw new Exception(message);
    }

    static void Draw(Duel d, string hands, long now=0)
    {
        var seats=d.Participants;
        int w=d.Window;
        Check(seats.Count==hands.Length,"seat count");
        for(int i=0;i<seats.Count;i++)
            Check(d.Submit(w,seats[i],(Hand)"-RPS".IndexOf(hands[i]),now),"submit");
    }

    public static void Run()
    {
        for(int wins=0;wins<=2;wins++)
        {
            var match=new Duel(new Coin(0));
            Draw(match,"RS");
            Check(match.Act(match.Window,1,Move.Transform,100),"transform");
            int w=match.Window;
            Check(match.Deadline==15100 && !match.Act(w,1,Move.End,100),"independent clock");
            Draw(match,"SS",200);
            Check(match.Deadline==15200 && match.Skill.Index==0 && match.Round==1,"tie");
            Check(!match.Submit(w,1,Hand.Paper,201),"stale");
            Draw(match,wins>0?"RS":"SR",300);
            Check(match.Skill.Target==2 && match.Skill.Index==1,"single enemy twice");
            Draw(match,wins==2?"RS":"SR",400);
            Check(match.Round==2 && match.One.Form==(Form)(wins+1) &&
                match.One.Power.ToString()==new[]{"1/2","3/2","2"}[wins] &&
                match.One.MaxHP==(wins==0?2:4) && match.One.HP.ToString()==(wins==0?"2":"4"),"form");
            Draw(match,"RS",500);
            Check(!match.Act(match.Window,1,Move.Transform,500),"once only");
            if(wins!=2)
            {
                Check(match.Act(match.Window,1,Move.Travel,500),"travel");
                Draw(match,"RS",500);
                Check(match.Act(match.Window,1,Move.Attack,500) &&
                    match.Two.HP.ToString()==(wins==0?"7/2":"5/2"),"fractional hit");
            }
        }
        var d=Duel.Teams(new Coin(0));
        Draw(d,"RRSS"); Draw(d,"RS");
        d.One.HP=new Health(3,2);
        Check(d.Act(d.Window,1,Move.Transform,0) && d.Skill.Target==3,"first target");
        Check(!d.Submit(d.Window,2,Hand.Paper,0),"outsider");
        d.Tick(15000);
        Check(d.Skill.Target==4 && d.Skill.Wins==0,"next target");
        d.Submit(d.Window,4,Hand.Rock,15001);
        d.Tick(30000);
        Check(d.One.HP.ToString()=="3/2" && d.One.Form==Form.Weak && d.Actor==2,"no heal");
        d.Act(d.Window,2,Move.Transform,30000);
        d.Submit(d.Window,2,Hand.Rock,30001);
        d.Tick(45000);
        Check(d.Skill.Wins==1,"defender timeout");

        for(int mask=0;mask<4;mask++)
        {
            d=Duel.Teams(new Coin(0));
            Draw(d,"RRSS"); Draw(d,"RS");
            d.Act(d.Window,1,Move.Transform,0);
            Draw(d,"RS"); Draw(d,"PR");
            Check(d.Actor==2 && d.One.Form==Form.Complete,"queue");
            d.Act(d.Window,2,Move.End,0);
            Draw(d,"RRSS"); Draw(d,"RS");
            var hits=new List<int>();
            d.Hit+=(attacker,target)=>hits.Add(target);
            if((mask&1)!=0)d.Fighters[2].Place=d.One.Place;
            if((mask&2)!=0)d.Fighters[3].Place=d.One.Place;
            Check(!d.Act(d.Window,1,Move.Attack,0,2),"reject ally");
            Check(d.Act(d.Window,1,Move.Attack,0,4),"order");
            if((mask&2)==0)
            {
                Check(d.Skill.Target==4,"remote first");
                Draw(d,"RR"); Draw(d,"RS");
            }
            if((mask&1)==0)
            {
                Check(d.Skill.Target==3,"remote second");
                Draw(d,"SR");
            }
            Check(hits.SequenceEqual((mask&1)!=0?new[]{4,3}:new[]{4}) && d.Actor==2 && d.Round==2,"once in order");
        }
        d=Duel.Teams(new Coin(0));
        Draw(d,"RRSS"); Draw(d,"RS");
        d.Fighters[2].Place=d.One.Place;
        d.Fighters[2].HP=new Health(1,1);
        d.Act(d.Window,1,Move.Attack,0,3);
        d.Act(d.Window,2,Move.Transform,0);
        Check(d.Skill.Targets.SequenceEqual(new[]{4,4}),"one remaining");
        Console.WriteLine("PASS: transformations, clocks, precision, 4 breath layouts and surviving opponent");
        for(int count=2;count<=4;count+=2)
        {
            int longest=0;
            for(int i=0;i<500;i++)
            {
                var rng=new Random(i);
                d=count==2?new Duel(rng):Duel.Teams(rng);
                while(d.Stage!=DuelPhase.Finished)
                {
                    Check(d.Window<3000,"stuck "+i);
                    if(d.Stage==DuelPhase.Act) TeamPlay.BotMove(d,rng,0,true);
                    else
                    {
                        int window=d.Window;
                        foreach(int seat in d.Participants)
                            Check(d.Submit(window,seat,(Hand)rng.Next(1,4),0),"simulation draw");
                    }
                }
                Check(d.Skill==null && d.Fighters.Where(f=>!f.HP.Empty).All(f=>f.Team==d.WinningTeam),"finish");
                longest=Math.Max(longest,d.Round);
            }
            Console.WriteLine($"PASS: 500 Ignis matches with {count} players; longest {longest} rounds");
        }
    }
}
