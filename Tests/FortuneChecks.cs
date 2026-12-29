using System;
using System.Linq;
using FateInHand.Core;
static class FortuneChecks
{
    const Hero M=Hero.Mimic, A=Hero.Aurien, P=Hero.Mort;
    static void Check(bool ok,string reason)
    {
        if(!ok) throw new Exception("Favor: "+reason);
    }
    static void Draw(Duel d,string s,long now=0)
    {
        var seats=d.Participants;
        int window=d.Window;
        Check(seats.Count==s.Length,"contestants "+s);
        for(int i=0;i<s.Length;i++)
            Check(d.Submit(window,seats[i],(Hand)"-RPS".IndexOf(s[i]),now),"draw");
    }
    static void Pass(Duel d,long now=0)
    {
        Check(d.Act(d.Window,d.Actor,Move.End,now),"end");
    }
    public static void Run()
    {
        foreach(int t in new[]{3,4,5})
        {
            var g=Duel.WithFavor(new Coin(0),t,A,A);
            for(int j=0;j<t;j++)
            {
                Draw(g,"RR");Check(g.Two.Fortune==j,"tie");
                Draw(g,"RS");Check(g.Two.Fortune==j+1,"one point");
                Pass(g);
            }
            Check(g.Actor==2 && g.Round==t+1 && g.Two.Fortune==0 && g.Two.FavoredRound==t+1,"threshold");
            g.Tick(g.Deadline);
            Check(g.Round==t+2 && g.Two.Fortune==0 && g.One.Fortune==1,"action timeout");
        }
        var d=Duel.WithFavor(new Coin(0),5,A,A);
        Draw(d,"RS");Pass(d);
        d.Submit(d.Window,1,Hand.Rock,0);d.Tick(15000);
        Check(d.Two.Fortune==1,"timeout does not charge");
        Pass(d,15000);
        d.Tick(30000);
        Check(d.Two.Fortune==1 && d.One.Fortune==0,"all timeout");

        d=Duel.WithFavor(new Coin(0),5,A,A);
        for(int i=0;i<4;i++){Draw(d,"RS");Pass(d);}
        Draw(d,"RS");
        Check(d.Act(d.Window,1,Move.Silence,0,2),"silence on fifth");
        Draw(d,"RS");Draw(d,"RS");
        for(int i=6;i<=7;i++)
        {
            Check(d.Round==i && d.Actor==1 && d.Two.Frozen(i) && d.Two.Fortune==5,"freeze");
            Pass(d);
        }
        Check(d.Actor==2 && d.Round==8 && d.Two.FavoredRound==8 && d.Two.Fortune==0,"resume");

        d=Duel.WithFavor(new Coin(0),5,A,A,A,M);
        Draw(d,"RRSS");Draw(d,"RS");
        d.Fighters[2].Fortune=5;d.Fighters[2].ReadySince=1;
        d.Fighters[2].FrozenFrom=2;d.Fighters[2].FrozenUntil=2;
        Pass(d);Pass(d);
        Draw(d,"RRS");Draw(d,"RS");Pass(d);Pass(d);
        Check(d.DrawState.Qualified.SequenceEqual(new[]{3}) && d.Participants.SequenceEqual(new[]{1,2,4}),"reserved slot");
        Draw(d,"RSS");
        Check(d.DrawState.Stage==Phase.Order && d.Participants.SequenceEqual(new[]{3,1}),"order not guaranteed");
        Draw(d,"SR");
        Check(d.Actor==1 && !d.Act(d.Window,1,Move.Silence,0,3),"guard before payout");
        Pass(d);Check(d.Actor==3 && !d.Fighters[2].ProtectedAfterFreeze,"guard released");
        Pass(d);
        Draw(d,"RRSS");Draw(d,"RS");
        Check(d.SilenceTargets().Any(f=>f.Seat==3),"targetable again");

        d=Duel.WithFavor(new Coin(0),3,A,A,A,M);
        Draw(d,"RRSS");Draw(d,"RS");
        foreach(var f in d.Fighters.Skip(1)){f.Fortune=3;f.ReadySince=1;}
        Pass(d);Pass(d);
        Check(d.Participants.SequenceEqual(new[]{2,3,4}),"only due");
        Draw(d,"RRS");Draw(d,"RS");
        Check(d.Fighters[3].Fortune==3 && d.One.Fortune==1,"carry");
        Pass(d);Pass(d);
        Check(d.DrawState.Qualified.Single()==4,"priority next");
        Draw(d,"RSS");Draw(d,"RS");
        d.Two.Fortune=3; d.Two.ReadySince=d.Round;
        d.One.Fortune=3; d.One.ReadySince=d.Round-1;
        d.Fighters[2].HP=new Health(0,1);
        Pass(d);Pass(d);
        Check(d.Actor==1 && d.Two.Fortune==3,"older priority");

        d=Duel.WithFavor(new Coin(0),5,P,M);
        d.One.Place=d.Two.Place;
        Draw(d,"RS");Check(d.Act(d.Window,1,Move.Poison,0,2),"poison");
        for(int j=0;j<4;j++){Draw(d,"RS");Pass(d);}
        Check(d.Round==6 && d.Actor==2 && d.CanDetox,"five losses include application round");
        Check(d.Act(d.Window,2,Move.Detox,0) && d.Round==7 && !d.Two.Poisoned,"no extra action");

        d=Duel.WithFavor(new Coin(0),5,P,M);
        d.One.Place=d.Two.Place;
        d.Two.HP=new Health(1,1);
        Draw(d,"RS");d.Act(d.Window,1,Move.Attack,0,2);
        Check(d.Two.Revived && d.Two.Fortune==1,"revive");
        Draw(d,"RS");d.Act(d.Window,1,Move.Attack,0,2);
        Check(d.Two.HP.Empty && d.Two.Fortune==0,"true death");
        Console.WriteLine("PASS: thresholds, expiry, timeouts, shield, capacity, priority, poison and revival");
    }
}
