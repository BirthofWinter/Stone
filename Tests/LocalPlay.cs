using System;
using System.Diagnostics;
using System.Threading;
using FateInHand.Core;

static class LocalPlay
{
    static string Label(Hand hand) => new[]{"超时","石头","布","剪刀"}[(int)hand];
    static string Bar(Fighter f) => f.Place + " " + new string('■',(int)f.HP.Numerator)
        + new string('□',4-(int)f.HP.Numerator);
    public static void Run()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("命运在手 · 1v1 规则试玩　每次出拳和行动各限 15 秒，Esc 退出");
        var rng = new Random();
        var watch = Stopwatch.StartNew();
        var d = new Duel(rng);
        while (d.Stage != DuelPhase.Finished)
        {
            int w=d.Window;
            Console.WriteLine($"\n第 {d.Round} 回合　你 {Bar(d.One)}　对手 {Bar(d.Two)}");
            bool draw=d.Stage==DuelPhase.Draw;
            if (draw)
            {
                d.Submit(w,2,(Hand)rng.Next(1,4),watch.ElapsedMilliseconds);
                Console.WriteLine("1 石头　2 剪刀　3 布　可改选，按回车提交");
            }
            else if(d.Actor==2)
            {
                var move=d.CanAttack?Move.Attack:Move.Travel;
                Console.WriteLine(move==Move.Attack?"对手攻击":"对手移动");
                d.Act(w,2,move,watch.ElapsedMilliseconds);
                continue;
            }
            else Console.WriteLine((d.CanAttack?"A 攻击　":"")+"M 移动　E 结束");
            Hand choice=Hand.Timeout;
            int seconds=-1;
            while(w==d.Window)
            {
                long now=watch.ElapsedMilliseconds;
                d.Tick(now);
                if(w!=d.Window) { Console.WriteLine("　超时"); break; }
                int remaining=(int)((d.Deadline-now+999)/1000);
                if(seconds!=remaining)
                {
                    seconds=remaining;
                    Console.Write("\r剩余 "+seconds.ToString("00")+" 秒　"+(choice==Hand.Timeout?"　　　":Label(choice)+"　"));
                }
                if(!Console.KeyAvailable){Thread.Sleep(25);continue;}
                var key=Console.ReadKey(true);
                if(key.Key==ConsoleKey.Escape)return;
                if(draw)
                {
                    if(key.KeyChar=='1')choice=Hand.Rock;
                    if(key.KeyChar=='2')choice=Hand.Scissors;
                    if(key.KeyChar=='3')choice=Hand.Paper;
                    seconds=-1;
                    if(key.Key==ConsoleKey.Enter && choice!=Hand.Timeout)
                        d.Submit(w,1,choice,watch.ElapsedMilliseconds);
                }
                else if(key.Key==ConsoleKey.A || key.Key==ConsoleKey.M || key.Key==ConsoleKey.E)
                    d.Act(w,1,key.Key==ConsoleKey.A?Move.Attack:key.Key==ConsoleKey.M?Move.Travel:Move.End,watch.ElapsedMilliseconds);
            }
            Console.WriteLine();
            if(draw) Console.WriteLine($"你出 {Label(d.LastReveal[1])}，对手出 {Label(d.LastReveal[2])}。"+
                (d.Actor==1?"你行动":d.Actor==2?"对手行动":"平局，重新猜拳"));
        }
        Console.WriteLine(d.Winner==1?"胜利！":"失败。");
    }
}
