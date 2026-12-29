using System;
using System.Linq;
using FateInHand.Core;

static class MortChecks
{
    const Hero P=Hero.Mort, M=Hero.Mimic, I=Hero.Ignis;
    static void Test(bool result,string label)
    {
        if(!result)throw new Exception("Mort: "+label);
    }
    static void Draw(Duel d,string str)
    {
        int w=d.Window;
        var seats=d.Participants;
        Test(str.Length==seats.Count,"draw seats");
        for(int i=0;i<seats.Count;i++) Test(d.Submit(w,seats[i],(Hand)"-RPS".IndexOf(str[i]),0),"draw");
    }
    static void Act(Duel d,Move m,int target=0)
    {
        Test(d.Act(d.Window,d.Actor,m,0,target),"act "+m);
    }
    static Duel Start(Hero victim=I)
    {
        var d=Duel.Create(new Coin(0),P,victim);
        d.Two.Place=d.One.Place;
        Draw(d,"RS");Act(d,Move.Poison,2);
        Test(d.Round==2 && d.Two.Poisoned && d.Two.PoisonDeadline==6 && d.Two.HP.ToString()=="4","direct");
        return d;
    }
    static void Skip(Duel d,int n)
    {
        for(int i=0;i<n;i++){Draw(d,"RS");Act(d,Move.End);}
    }
    public static void Run()
    {
        foreach(bool teams in new[]{false,true})
        {
            int target=teams?3:2;
            var d=teams?Duel.Create(new Coin(0),P,I,I,I):Duel.Create(new Coin(0),P,I);
            void First()
            {
                if(teams)Draw(d,"RRSS");
                Draw(d,"RS");
            }
            void Second(){if(teams)Act(d,Move.End);}
            First();
            Test(!d.Act(d.Window,1,Move.Poison,0,1),"self");
            if(teams) Test(!d.Act(d.Window,1,Move.Poison,0,2),"ally");
            Act(d,Move.Poison,target);
            Draw(d,"SS");Test(d.Stage==DuelPhase.Judge && d.Skill.Index==0,"tie");
            Draw(d,"SR");
            Test(d.One.Cooldown(SkillKind.Poison,1)==0 && !d.Fighters[target-1].Poisoned && d.Actor!=1,"failed no cooldown");
            Second();First();Act(d,Move.Poison,target);Draw(d,"RS");Second();
            Test(d.Fighters[target-1].Poisoned && d.One.Cooldown(SkillKind.Poison,3)==2,"ranged success");
            First();Test(!d.PoisonTargets().Any(),"cooldown1");Act(d,Move.End);Second();
            First();Test(!d.PoisonTargets().Any(),"cooldown2");Act(d,Move.End);Second();
            First();Test(d.One.Cooldown(SkillKind.Poison,5)==0 && !d.Act(d.Window,1,Move.Poison,0,target),"repeat");
            if(teams)
            {
                d.Fighters[3].Place=d.One.Place;
                Act(d,Move.Poison,4);Second();
                Test(d.One.Cooldown(SkillKind.Poison,6)==2 && d.Fighters[3].Poisoned,"team direct");
            }
        }
        var g=Start();
        Test(g.One.Cooldown(SkillKind.Poison,2)==2,"solo direct cooldown");
        Draw(g,"SR");Act(g,Move.End);Skip(g,3);
        Test(g.Round==6 && g.Two.Poisoned,"not early");
        Draw(g,"SR");Act(g,Move.Detox);
        Test(g.Round==7 && !g.Two.Poisoned && g.Two.HP.ToString()=="3","last chance");
        g=Start();Draw(g,"SR");Act(g,Move.End);Skip(g,4);
        Test(g.Stage==DuelPhase.Finished && g.WinningTeam==1 && g.Round==6,"lethal");
        g=Start();Skip(g,6);
        Test(g.Two.Grace(g.Round) && !g.Two.HadDetoxTurn,"grace wait");
        Draw(g,"SR");Act(g,Move.Detox);Test(!g.Two.Poisoned && !g.Two.HP.Empty,"grace saved");
        g=Start();Skip(g,5);Draw(g,"SR");g.Tick(15000);
        Test(g.WinningTeam==1 && g.Two.HP.Empty,"grace timeout");
        g=Start();Skip(g,5);Draw(g,"SR");Act(g,Move.Travel);
        Test(g.WinningTeam==1 && g.Two.HP.Empty,"grace declined");
        g=Start();g.Two.HP=new Health(1,2);Draw(g,"SR");Act(g,Move.Detox);
        Test(g.WinningTeam==1 && g.Two.HP.Empty,"low hp");
        g=Start(M);Draw(g,"SR");Act(g,Move.End);Skip(g,4);
        Test(g.Two.Revived && !g.Two.Poisoned && g.Two.HP.ToString()=="1" && g.Round==7,"revival");
        g=Start(M);g.Two.HP=new Health(1,1);Draw(g,"SR");Act(g,Move.Detox);
        Test(g.Two.Revived && !g.Two.Poisoned && g.WinningTeam==0,"detox revival");
        g=Start();g.Two.FrozenFrom=3;g.Two.FrozenUntil=6;
        Draw(g,"SR");Act(g,Move.End);
        for(int i=0;i<4;i++)Act(g,Move.End);
        Test(g.Round==6 && g.WinningTeam==1,"frozen expiry");
        g=Duel.Create(new Coin(0),P,I,I,I);
        Draw(g,"RSRS");Draw(g,"RS");Act(g,Move.Poison,3);Draw(g,"RS");
        Test(g.Actor==3 && !g.CanDetox && !g.Act(g.Window,3,Move.Detox,0),"same round");
        Act(g,Move.End);Draw(g,"SSRR");Draw(g,"SR");
        Test(g.Actor==4 && !g.Act(g.Window,4,Move.Detox,0,3),"no assistance");
        Act(g,Move.End);Act(g,Move.Detox);
        g=Duel.Create(new Coin(0),M,P);
        Draw(g,"RS");Act(g,Move.Copy,2);Draw(g,"RS");Draw(g,"RS");
        Draw(g,"RS");Act(g,Move.Poison,2);Draw(g,"RS");
        Test(g.Two.Poisoned && g.One.Cooldown(SkillKind.Poison,g.Round)==2,"copied");
        Console.WriteLine("PASS: Mort, range, both cooldowns, eligibility, grace, death, revival, copy");

        int games=0, draws=0, casts=0, detox=0, grace=0;
        foreach(int n in new[]{2,4})
        for(int mask=0;mask<(n==2?16:256);mask++)
        for(int seed=0;seed<20;seed++)
        {
            var rng=new Random(seed);
            g=Duel.Create(rng,Enumerable.Range(0,n).Select(i=>(Hero)((mask>>(i*2))&3)).ToArray());
            g.PoisonEvent+=s=>{if(s.Contains("保留"))grace++;};
            while(g.Stage!=DuelPhase.Finished)
            {
                Test(g.Window<2000,"stalled");
                if(g.Stage==DuelPhase.Act)
                {
                    string msg=TeamPlay.BotMove(g,rng,0,true);
                    if(msg.Contains("下毒"))casts++;
                    if(msg.Contains("排毒"))detox++;
                }
                else
                {
                    int w=g.Window;
                    foreach(int seat in g.Participants)
                        Test(g.Submit(w,seat,(Hand)rng.Next(1,4),0),"bot input");
                }
            }
            var alive=g.Fighters.Where(f=>!f.HP.Empty).Select(f=>f.Team).Distinct().ToArray();
            Test(alive.SingleOrDefault()==g.WinningTeam,"result");
            if(alive.Length==0)draws++;
            games++;
        }
        Console.WriteLine($"PASS: {games} matches / 272 lineups, {casts} casts, {detox} detox, {grace} grace, {draws} draws");
    }
}
