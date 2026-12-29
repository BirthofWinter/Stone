using System;
using System.Linq;
using FateInHand.Core;

static class TeamChecks
{
    static void Require(bool pass,string reason)
    {
        if(!pass) throw new Exception(reason);
    }

    static void Draw(Duel d,string hands,long now=0)
    {
        var seats=d.DrawState.Participants;
        int w=d.Window;
        Require(seats.Count==hands.Length,"participant count");
        for(int i=0;i<seats.Count;i++)
            Require(d.Submit(w,seats[i],(Hand)"-RPS".IndexOf(hands[i]),now),"submit");
    }

    public static void Run()
    {
        var d=Duel.Teams(new Coin(0));
        Require(d.Fighters.Select(f=>f.Place).Distinct().Count()==4,"spawn");
        Require(d.Neighbors(Location.A).SequenceEqual(new[]{Location.B,Location.C}) &&
            d.Neighbors(Location.D).SequenceEqual(new[]{Location.C,Location.B}),"board");
        Draw(d,"RRSS");
        Require(!d.Submit(d.Window,3,Hand.Rock,0),"outsider");
        Draw(d,"RS");
        Require(d.Actor==1 && !d.Act(d.Window,1,Move.Travel,0,destination:Location.D),"diagonal");
        Require(!d.Act(d.Window,1,Move.Attack,0,3),"range");
        Require(d.Act(d.Window,1,Move.Travel,0,destination:Location.C) && d.Actor==2,"team actions");
        Require(d.Act(d.Window,2,Move.Travel,0,destination:Location.D),"travel");
        for(int i=0;i<4;i++)
        {
            Draw(d,"RRSS"); Draw(d,"RS");
            Require(d.Act(d.Window,1,Move.Attack,0,3),"hit P3");
            Require(d.Actor==2 && d.Round==i+2,"keep ally slot");
            Require(d.Act(d.Window,2,Move.Attack,0,4),"hit P4");
        }
        Require(d.WinningTeam==1 && d.Winner==2 && d.Stage==DuelPhase.Finished,"team win");
        Require(!d.Act(d.Window,2,Move.End,0),"end locked");

        d=Duel.Teams(new Coin(0));
        foreach(var f in d.Fighters) f.Place=Location.A;
        d.Fighters[2].HP=new Health(1,1);
        Draw(d,"RSRS"); Draw(d,"RS");
        Require(!d.Act(d.Window,1,Move.Attack,0,2) && !d.Act(d.Window,1,Move.Attack,0,1),"friendly fire");
        Require(d.Targets().Count()==2 && d.Act(d.Window,1,Move.Attack,0,3),"target");
        Require(d.Round==2 && d.DrawState.Slots==1 && d.DrawState.Participants.SequenceEqual(new[]{1,2,4}),"dead actor skipped");
        Require(!d.Submit(d.Window,3,Hand.Paper,0),"dead player");
        d.One.HP=new Health(1,1);
        Draw(d,"SSR");
        Require(d.Act(d.Window,4,Move.Attack,0,1) && d.Round==3 && d.DrawState.Slots==1,"last pair");
        Draw(d,"RS");
        Require(!d.Act(d.Window,2,Move.Attack,0,3),"dead target");
        Require(d.Act(d.Window,2,Move.End,0),"pass");
        for(int i=0;i<4;i++)
        {
            Draw(d,"SR");
            Require(d.Act(d.Window,4,Move.Attack,0,2),"attack remaining ally");
        }
        Require(d.WinningTeam==2 && d.Winner==4,"opposing win");

        d=Duel.Teams(new Coin(0));
        Draw(d,"RSSS");
        d.Tick(15000);
        Require(d.Actor==1 && d.DrawState.Qualified.Count==1,"locked");
        d.Tick(30000);
        Require(d.Round==2,"actor timeout");
        Draw(d,"SSRR",30000);
        d.Submit(d.Window,4,Hand.Rock,30000);
        d.Tick(45000);
        Require(d.Actor==4,"timeout order");
        d.Tick(60000);
        Require(d.Actor==3 && d.Deadline==75000,"new action clock");
        d.Tick(75000);
        Draw(d,"RRSS",75000);
        d.Tick(90000);
        Require(d.Actor==1 && d.DrawState.Qualified.Count==2,"random order");
        Console.WriteLine("PASS: scripted team victory, casualties, targeting, order and timeouts");
        int team1=0,longest=0;
        for(int seed=0;seed<1000;seed++)
        {
            var random=new Random(seed);
            d=Duel.Teams(random);
            while(d.Stage!=DuelPhase.Finished)
            {
                Require(d.Window<2500,"did not finish at seed "+seed);
                if(d.Stage==DuelPhase.Draw)
                {
                    int window=d.Window;
                    foreach(var seat in d.DrawState.Participants)
                        Require(d.Submit(window,seat,(Hand)random.Next(1,4),0),"bot draw");
                }
                else
                {
                    Require(!d.Fighters[d.Actor-1].HP.Empty,"dead actor");
                    TeamPlay.BotMove(d,random,0);
                }
            }
            Require(d.Fighters.Where(f=>!f.HP.Empty).Select(f=>f.Team).Distinct().Single()==d.WinningTeam,"winner");
            if(d.WinningTeam==1)team1++;
            longest=Math.Max(longest,d.Round);
        }
        Console.WriteLine($"PASS: 1000 simulated matches, wins {team1}/{1000-team1}, longest {longest} rounds");
    }
}
