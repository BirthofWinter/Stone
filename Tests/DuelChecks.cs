using System;
using FateInHand.Core;
static class DuelChecks
{
    static int count;
    static void Assert(bool ok,string label)
    {
        if(!ok)throw new Exception(label);
        count++;
    }
    public static void Run()
    {
        var hp=new Health(4,1);
        for(int i=0;i<6;i++)hp=hp.Half();
        Assert(hp.ToString()=="1/16" && hp.Critical,"fraction");
        Assert(hp.Damage(new Health(1,2)).Empty,"clamp");
        Assert(new Health(3,2).Damage(new Health(1,2)).Critical,"threshold");
        var t=new Duel(new Coin(1));
        Assert(t.One.Place==Location.B && t.Two.Place==Location.A,"spawn");
        t.Tick(15000);
        Assert(t.Round==2 && t.Stage==DuelPhase.Draw,"both timeout");
        int w=t.Window;
        Assert(t.Submit(w,2,Hand.Paper,15001) && t.Submitted(2),"submitted");
        Assert(!t.Submit(w,2,Hand.Rock,15002),"locked");
        Assert(!t.Submit(w,1,Hand.Rock,30000) && t.Actor==2,"deadline");
        t.Tick(45000);
        Assert(t.Round==3 && t.Stage==DuelPhase.Draw,"action timeout");
        t.Submit(t.Window,1,Hand.Rock,45001);
        t.Submit(t.Window,2,Hand.Rock,45002);
        Assert(t.Round==3 && t.Stage==DuelPhase.Draw && t.Deadline==60002,"tie");
        var d=new Duel(new Coin(0));
        for(int round=1;round<=6;round++)
        {
            int seat=round==2?2:1;
            w=d.Window;
            Assert(d.Round==round && d.Submit(w,seat,Hand.Rock,round*100),"first");
            Assert(round>1 || d.LastReveal==null,"private");
            Assert(d.Submit(w,3-seat,Hand.Scissors,round*100+1) && d.Actor==seat,"reveal");
            Assert(!d.Act(w,seat,Move.End,round*100+2),"stale");
            Assert(!d.Act(d.Window,3-seat,Move.End,round*100+3),"wrong player");
            w=d.Window;
            if(round==1)Assert(!d.Act(w,seat,Move.Attack,104) && d.Window==w,"range");
            var move=round==1?Move.Travel:Move.Attack;
            Assert(d.Act(w,seat,move,round*100+5),"act");
            Assert(!d.Act(w,seat,Move.Attack,round*100+6),"double");
            Console.WriteLine($"Round {round}: P{seat} {move} | P1 {d.One.Place} HP {d.One.HP} | P2 {d.Two.Place} HP {d.Two.HP}");
        }
        d.Tick(80000);
        Assert(d.Winner==1 && d.Stage==DuelPhase.Finished && d.One.HP.ToString()=="3" && d.Two.HP.Empty,"final");
        Assert(!d.Submit(d.Window,1,Hand.Rock,80001),"terminal");
        Console.WriteLine("PASS: P1 wins; "+count+" duel and health assertions");
    }
}
