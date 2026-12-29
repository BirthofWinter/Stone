using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;

class Coin : Random { readonly int bit; public Coin(int bit){this.bit=bit;} public override int Next(int maxValue) => bit; }
class Checks
{
    static Contest Draw(Contest c, string input, Random rng=null)
    {
        return c.Reveal(c.Participants.Select((s,i)=>(s,h:(Hand)"-RPS".IndexOf(input[i])))
            .ToDictionary(x=>x.s,x=>x.h),rng);
    }
    static void Check(bool ok, string reason)
    {
        if(!ok) throw new Exception(reason);
    }
    static void Expect(Contest c, Phase phase, string locked, string active="")
    {
        Check(c.Stage==phase && string.Concat(c.Qualified)==locked &&
              string.Concat(c.Participants)==active,phase+" "+locked+" "+active);
    }
    static void Main(string[] args)
    {
        if(args.Contains("--teams")) { TeamPlay.Run(); return; }
        if(args.Contains("--play")) { TeamPlay.Run(false); return; }
        int cases=0;
        for(int n=2;n<=4;n++)
        {
            var start=Contest.Start(Enumerable.Range(1,n).ToArray());
            for(int code=0;code<(1<<(2*n));code++)
            {
                var input=new string(Enumerable.Range(0,n).Select(i=>"-RPS"[(code>>(2*i))&3]).ToArray());
                var result=Draw(start,input);
                var live=start.Participants.Where(s=>input[s-1]!='-').ToArray();
                int slots=n==4?2:1;
                var valid=live.Where(s=>!live.Any(o=>new[]{"RP","PS","SR"}.Contains(""+input[s-1]+input[o-1]))).ToArray();
                var won=valid.Length==0?live:valid;
                string all=string.Concat(live), winners=string.Concat(won);
                if(live.Length<=slots) Expect(result,live.Length==2?Phase.Order:Phase.Complete,all,live.Length==2?all:"");
                else if(won.Length>slots) Expect(result,Phase.Qualify,"",winners);
                else if(won.Length<slots) Expect(result,Phase.Qualify,winners,string.Concat(live.Except(won)));
                else Expect(result,slots==2?Phase.Order:Phase.Complete,winners,slots==2?winners:"");
                cases++;
            }
        }
        Console.WriteLine("PASS: "+cases+" opening combinations");
        var four=Contest.Start(1,2,3,4);
        var first=Draw(four,"RSSS");
        Expect(Draw(Draw(first,"PPR"),"SP"),Phase.Complete,"12");
        Expect(Draw(first,"---"),Phase.Complete,"1");
        var order=Draw(four,"RRSS");
        Expect(Draw(Draw(order,"PP"),"RP"),Phase.Complete,"21");
        Expect(Draw(order,"-S"),Phase.Complete,"21");
        Expect(Draw(order,"S-"),Phase.Complete,"12");
        Expect(Draw(order,"--",new Coin(0)),Phase.Complete,"12");
        Expect(Draw(order,"--",new Coin(1)),Phase.Complete,"21");
        Expect(Draw(Draw(Draw(four,"RPPP"),"RSS"),"RP"),Phase.Complete,"24");
        Expect(Draw(Draw(four,"-RPS"),"RR-"),Phase.Order,"23","23");
        Expect(Draw(first,"--P"),Phase.Complete,"14");
        Expect(Draw(Contest.Start(2,4),"RP"),Phase.Complete,"4");
        Console.WriteLine("PASS: 11 follow-up and seat identity cases");
        DuelChecks.Run();
        TeamChecks.Run();
        SkillChecks.Run();
        MageChecks.Run();
        MimicChecks.Run();
        MortChecks.Run();
        FortuneChecks.Run();
        var solo=Duel.Standard(new Coin(0),Hero.Aurien,Hero.Mimic);
        var teams=Duel.Standard(new Coin(0),Hero.Ignis,Hero.Aurien,Hero.Mimic,Hero.Mort);
        foreach(var game in new[]{solo,teams})
        {
            var m=game.Fighters.Single(f=>f.Hero==Hero.Mimic);
            Check(game.FavorLimit==5 && m.HP.ToString()=="3" && m.MaxHP==3 && m.Reserve.ToString()=="1","standard");
        }
        void Roll(Duel game,string input)
        {
            var window=game.Window;
            foreach(var pair in game.Participants.Zip(input,(i,ch)=>(i,ch)))
                Check(game.Submit(window,pair.i,pair.ch=='R'?Hand.Rock:Hand.Scissors,0),"roll");
        }
        Roll(solo,"RS");
        TeamPlay.BotMove(solo,new Random(1),0,true);
        Check(solo.Skill.Kind==SkillKind.Silence && !teams.SilenceFirst,"solo mage");
        Roll(teams,"RRSS");Roll(teams,"RS");
        Check(teams.Act(teams.Window,1,Move.Transform,0),"transform");
        Roll(teams,"SR");Roll(teams,"SR");
        Check(teams.One.Form==Form.Weak && teams.One.Power.ToString()=="1/2" && teams.One.MaxHP==4 && teams.One.HP.ToString()=="4","weak");
        var duel=Duel.Standard(new Coin(0),Hero.Ignis,Hero.Mort);
        Roll(duel,"RS");
        Check(duel.Act(duel.Window,1,Move.Transform,0),"solo transform");
        Roll(duel,"SR");Roll(duel,"SR");
        Roll(duel,"RS");
        Check(duel.Act(duel.Window,1,Move.Travel,0),"solo move");
        Roll(duel,"RS");
        Check(duel.Act(duel.Window,1,Move.Attack,0,2) && duel.Two.HP.ToString()=="7/2","half hit");
        foreach(var hero in new[]{Hero.Ignis,Hero.Mimic})
        foreach(var hp in new[]{new Health(5,2),new Health(1,2),new Health(1,16)})
        {
            var injured=Duel.Standard(new Coin(0),hero,Hero.Ignis);
            if(hero==Hero.Mimic)
            {
                Roll(injured,"RS");
                Check(injured.Act(injured.Window,1,Move.Copy,0,2),"copy trigger");
                Roll(injured,"RS");Roll(injured,"RS");
            }
            injured.One.HP=hp;
            Roll(injured,"RS");
            Check(injured.Act(injured.Window,1,Move.Transform,0),"injured transform");
            Roll(injured,"SR");Roll(injured,"SR");
            Check(injured.One.Form==Form.Weak && injured.One.HP.ToString()==hp.ToString()
                && injured.One.MaxHP==(hero==Hero.Ignis?4:3) && injured.One.Power.ToString()=="1/2","preserve life");
        }
        Console.WriteLine("PASS: V0.4.4 full and injured Ignis, copied form, half damage and solo AI");
    }
}




