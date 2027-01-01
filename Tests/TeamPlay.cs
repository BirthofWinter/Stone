using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using FateInHand.Core;

static class TeamPlay
{
    static string Seats(System.Collections.Generic.IEnumerable<int> ids) =>
        string.Join(" → ", ids.Select(i => "P"+i));
    static string HandName(Hand hand) => new[]{"超时","石头","布","剪刀"}[(int)hand];

    static string FormName(Form form) => new[]{"初始","弱化","普通","完全"}[(int)form];
    static string Name(Hero hero) => hero==Hero.Ignis?"伊格尼斯":hero==Hero.Aurien?"奥瑞恩":hero==Hero.Mimic?"米米克":"莫尔特";
    static string Bar(Health value,decimal max)
    {
        // Round only the drawing. A living unit always has a visible sliver.
        int capacity=(int)Math.Ceiling(max);
        int units=(int)((value.Numerator*8+value.Denominator-1)/value.Denominator);
        int full=units/8;
        string part=units%8==0?"":" ▏▎▍▌▋▊▉"[units%8].ToString();
        return "["+new string('█',full)+part+new string('░',capacity-full-part.Length)+"]";
    }
    static string State(Duel d,Fighter f)
    {
        string info=Name(f.Hero);
        if(d.FavorLimit>0 && !f.HP.Empty)
        {
            info+=" "+new string('◆',f.Fortune)+new string('◇',d.FavorLimit-f.Fortune);
            if(f.ProtectedAfterFreeze && !f.Frozen(d.Round))info+=" 防连续沉默";
            if(f.FavoredRound==d.Round)info+=" 眷顾";
        }
        if(f.Revived)info+=" 已复生";
        if(f.Has(Hero.Mimic))
        {
            int wait=f.Cooldown(SkillKind.Copy,d.Round);
            info+=" 复生"+Bar(f.Reserve,4)+(wait>0?$" 复制冷却 {wait}":" 复制就绪");
        }
        if(f.Has(Hero.Ignis)) info+=f.Form==Form.Initial?" 可变身":" "+FormName(f.Form)+"形态";
        if(f.Has(Hero.Aurien))
        {
            int cd=f.Cooldown(SkillKind.Silence,d.Round);
            info+=cd>0?$" 沉默冷却 {cd}":" 沉默就绪";
            info+=f.PullUsed?" 牵引已用":" 牵引就绪";
        }
        if(f.Has(Hero.Mort))
        {
            int cd=f.Cooldown(SkillKind.Poison,d.Round);
            info+=cd>0?$" 下毒冷却 {cd}":" 下毒就绪";
        }
        if(f.Poisoned)info+=f.Grace(d.Round)?" 中毒·保底排毒":f.PoisonRound==d.Round?" 中毒·下回合起算":$" 中毒剩 {f.PoisonDeadline-d.Round+1} 回合";
        if(f.Frozen(d.Round))info+=$" 静止 {f.FrozenUntil-d.Round+1} 回合";
        else if(f.FrozenFrom>d.Round) info+=" 下回合静止";
        return info;
    }

    static void Board(Duel d)
    {
        Console.WriteLine($"\n════ 第 {d.Round} 回合　·　行动名额 {d.DrawState.Slots} ════");
        if(d.Fighters.Count==2) Console.WriteLine(" A ── B      P1 你　P2 对手");
        else {
        Console.WriteLine(" A ── B      我方  P1 你　P2 队友");
        Console.WriteLine(" │    │      敌方  P3、P4");
        Console.WriteLine(" C ── D"); }
        foreach (var f in d.Fighters)
        {
            Console.ForegroundColor = f.HP.Empty ? ConsoleColor.DarkGray :
                f.HP.Critical ? ConsoleColor.Yellow :
                f.Team==1 ? ConsoleColor.Cyan : ConsoleColor.Red;
            string state = f.HP.Empty ? "已阵亡" : f.Place+"  "+Bar(f.HP,f.MaxHP)+"  "+State(d,f);
            Console.WriteLine($" P{f.Seat}  {state}");
            Console.ResetColor();
        }
        if (d.One.HP.Empty) Console.WriteLine("你已阵亡，正在观战。");
    }

    public static string BotMove(Duel d, Random rng, long now, bool skills=false)
    {
        var self=d.Fighters[d.Actor-1];
        if(d.CanDetox && (!self.HP.Critical || self.Has(Hero.Mimic)) &&
            (self.Grace(d.Round) || self.PoisonDeadline-d.Round<=2 || !d.CanAttack))
        {
            if(!d.Act(d.Window,self.Seat,Move.Detox,now))throw new InvalidOperationException();
            return $"P{self.Seat} 选择排毒";
        }
        if(skills && self.Has(Hero.Mort))
        {
            var victim=d.PoisonTargets().OrderByDescending(f=>f.Place==self.Place)
                .ThenByDescending(f=>(double)f.HP.Numerator/(double)f.HP.Denominator).FirstOrDefault();
            if(victim!=null && (!d.CanAttack || (!victim.HP.Critical && self.Form!=Form.Complete &&
                !d.Targets().Any(f=>f.HP.Critical))))
            {
                if(!d.Act(d.Window,self.Seat,Move.Poison,now,victim.Seat))throw new InvalidOperationException();
                return $"P{self.Seat} 对 P{victim.Seat} 发动下毒";
            }
        }
        if(skills && d.SilenceFirst && self.Hero==Hero.Aurien && !d.CanAttack && !d.CanDetox)
        {
            var opponent=d.SilenceTargets().FirstOrDefault();
            if(opponent!=null)
            {
                if(!d.Act(d.Window,self.Seat,Move.Silence,now,opponent.Seat))
                    throw new InvalidOperationException();
                return $"P{self.Seat} 对 P{opponent.Seat} 发动沉默";
            }
        }
        if(skills && d.CanTransform && !d.CanAttack)
        {
            if(!d.Act(d.Window,self.Seat,Move.Transform,now))throw new InvalidOperationException();
            return $"P{self.Seat} 发动变身";
        }
        var target=d.Targets().OrderBy(f=>(double)f.HP.Numerator/(double)f.HP.Denominator).ThenBy(f=>f.Seat).FirstOrDefault();
        if(target!=null)
        {
            if(!d.Act(d.Window,self.Seat,Move.Attack,now,target.Seat)) throw new InvalidOperationException();
            return self.Form==Form.Complete ? $"P{self.Seat} 发动龙息，首先攻击 P{target.Seat}" : $"P{self.Seat} 攻击 P{target.Seat}";
        }
        if(skills && self.Has(Hero.Mimic))
        {
            var source=d.CopyTargets()
                .OrderByDescending(f=>f.Has(Hero.Ignis) && !self.Has(Hero.Ignis) ||
                        f.Has(Hero.Aurien) && !self.Has(Hero.Aurien) ||
                        f.Has(Hero.Mort) && !self.Has(Hero.Mort))
                .ThenBy(f=>f.Revived).FirstOrDefault();
            if(source!=null && self.Reserve.Numerator<4*self.Reserve.Denominator)
            {
                if(!d.Act(d.Window,self.Seat,Move.Copy,now,source.Seat))throw new InvalidOperationException();
                return $"P{self.Seat} 对 P{source.Seat} 发动复制";
            }
        }
        if(skills && self.Has(Hero.Aurien))
        {
            var victim=d.SilenceTargets().OrderByDescending(f=>f.Form==Form.Complete).ThenBy(f=>f.Seat).FirstOrDefault();
            if(victim!=null && (d.Fighters.Count==4 || !d.CanPull))
            {
                if(!d.Act(d.Window,self.Seat,Move.Silence,now,victim.Seat))throw new InvalidOperationException();
                return $"P{self.Seat} 对 P{victim.Seat} 发动沉默";
            }
            if(d.CanPull)
            {
                if(!d.Act(d.Window,self.Seat,Move.Pull,now))throw new InvalidOperationException();
                return $"P{self.Seat} 发动牵引，现位于 {self.Place}";
            }
        }
        var places=d.Neighbors(self.Place).ToArray();
        var nearby=places.Where(p=>d.Fighters.Any(f=>!f.HP.Empty && f.Team!=self.Team && f.Place==p)).ToArray();
        var choices=nearby.Length==0 ? places : nearby;
        var to=choices[rng.Next(choices.Length)];
        if(!d.Act(d.Window,self.Seat,Move.Travel,now,destination:to)) throw new InvalidOperationException();
        return $"P{self.Seat} 移动到 {to}";
    }

    // Only interactive decision time advances the referee clock.
    static bool Input(Duel d,ref long time)
    {
        bool draw=d.Stage!=DuelPhase.Act;
        if(draw) Console.WriteLine("1 石头　2 剪刀　3 布　可改选，回车提交");
        else
        {
            if(d.PoisonTargets().Any())Console.WriteLine("P 再按编号下毒 "+string.Join(" / ",d.PoisonTargets().Select(f=>"P"+f.Seat+(f.Place==d.One.Place?" 直接中毒":" 猜拳判定")))+"　再按 P 取消");
            if(d.CanDetox)
            {
                Console.WriteLine("X 排毒（消耗行动，扣一格生命）"+(d.One.HP.Critical?"　警告：会耗尽当前生命":""));
                if(d.One.Grace(d.Round))Console.WriteLine("保底机会：本次行动不排毒或超时将立即毒发。");
                else if(d.One.PoisonDeadline==d.Round)Console.WriteLine("最后期限：本回合结束时仍中毒将毒发。");
            }
            if(d.CopyTargets().Any())Console.WriteLine("F 再按编号复制 "+string.Join(" / ",d.CopyTargets().Select(f=>"P"+f.Seat))+"　再次按 F 取消");
            if(d.SilenceTargets().Any())Console.WriteLine("S 再按编号沉默 "+string.Join(" / ",d.SilenceTargets().Select(f=>"P"+f.Seat))+"　再次按 S 取消");
            if(d.CanPull)Console.WriteLine("Q 牵引（每局一次）");
            if(d.CanTransform)Console.WriteLine("T 变身（每局一次，占用行动）");
            if(d.One.Form==Form.Complete)Console.WriteLine("龙息攻击全部敌人，按编号指定首个目标");
            Console.WriteLine("按字母移动到 "+string.Join(" / ",d.Neighbors(d.One.Place))+
                (d.CanAttack?"　按敌方编号攻击 "+string.Join(" / ",d.Targets().Select(f=>"P"+f.Seat)):"")+"　E 结束行动");
        }
        var watch=Stopwatch.StartNew();
        int window=d.Window, last=-1;
        Move? selecting=null;
        Hand choice=Hand.Timeout;
        string status="";
        long start=time;
        while(d.Window==window)
        {
            time=start+watch.ElapsedMilliseconds;
            d.Tick(time);
            if(d.Window!=window) {Console.WriteLine("　超时");break;}
            int seconds=(int)((d.Deadline-time+999)/1000);
            if(last!=seconds)
            {
                Console.Write($"\r剩余 {seconds:00} 秒　{status}              ");
                last=seconds;
            }
            if(!Console.KeyAvailable) {Thread.Sleep(20);continue;}
            var key=Console.ReadKey(true);
            if(key.Key==ConsoleKey.Escape)return false;
            last=-1;
            if(draw)
            {
                if(key.KeyChar=='1')choice=Hand.Rock;
                if(key.KeyChar=='2')choice=Hand.Scissors;
                if(key.KeyChar=='3')choice=Hand.Paper;
                if(choice!=Hand.Timeout)status=HandName(choice);
                if(key.Key==ConsoleKey.Enter && choice!=Hand.Timeout)d.Submit(window,1,choice,time);
            }
            else
            {
                char c=char.ToUpperInvariant(key.KeyChar);
                if((c=='P' && d.PoisonTargets().Any()) || (c=='S' && d.SilenceTargets().Any()) || (c=='F' && d.CopyTargets().Any()))
                {
                    var kind=c=='P'?Move.Poison:c=='S'?Move.Silence:Move.Copy;
                    selecting=selecting==kind?(Move?)null:kind;
                    status=selecting==null?"已取消":kind==Move.Poison?"下毒目标编号":kind==Move.Copy?"复制目标编号":"沉默目标编号";
                    continue;
                }
                if(selecting.HasValue)
                {
                    string label=selecting==Move.Poison?"下毒":selecting==Move.Copy?"复制":"沉默";
                    if(c>='2' && c<='4' && d.Act(window,1,selecting.Value,time,c-'0'))
                        Console.WriteLine("对 P"+c+" 发动"+label);
                    else status="目标无效，重选或按原键取消";
                    continue;
                }
                if(c=='X' && d.Act(window,1,Move.Detox,time))continue;
                if(c=='Q' && d.Act(window,1,Move.Pull,time))
                {
                    Console.WriteLine("发动牵引");
                    continue;
                }
                if(c=='T')d.Act(window,1,Move.Transform,time);
                if(c=='E')d.Act(window,1,Move.End,time);
                if(c>='A' && c<='D')d.Act(window,1,Move.Travel,time,destination:(Location)(c-'A'));
                if(c>='2' && c<='4')d.Act(window,1,Move.Attack,time,c-'0');
                if(d.Window==window)status="无效，请按提示选择";
                else Console.WriteLine(c=='T'?"发动变身":c=='E'?"结束行动":c>='2' && c<='4'?"你攻击 P"+c:"你移动到 "+c);
            }
        }
        Console.WriteLine();
        return true;
    }

    static StreamWriter OpenLog()
    {
        try
        {
            var folder=Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,"Logs"));
            string path=Path.Combine(folder.FullName,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt");
            var writer=new StreamWriter(path,false,System.Text.Encoding.UTF8){AutoFlush=true};
            Console.WriteLine("战斗记录　"+path);
            return writer;
        }
        catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
        {
            Console.WriteLine("无法保存记录，本局继续。");
            return null;
        }
    }

    public static void Run(bool teams=true)
    {
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        var rng=new Random();
        Console.WriteLine("命运在手  V0.4.4  ·  "+(teams?"2v2":"1v1")+"　每次操作 15 秒　Esc 退出");
        Console.WriteLine($"命运眷顾　连续 {Duel.StandardFavor} 个有效回合未晋级，下个有效回合优先分配名额。静止冻结进度。");
        Console.WriteLine("本版试玩　弱化龙保留生命与上限，攻击 0.5　米米克首条生命 4　单挑电脑奥瑞恩异地优先沉默");
        Console.WriteLine("选择角色　1 伊格尼斯 · 变身　 2 奥瑞恩 · 沉默与牵引　 3 米米克 · 复制与复生　 4 莫尔特 · 下毒　 R 随机");
        var roster=new Hero[teams?4:2];
        for(int i=0;i<roster.Length;i++)
        {
            Console.Write($"P{i+1} "+(i==0?"你":teams && i==1?"电脑队友":"电脑对手")+"（1 / 2 / 3 / 4 / R）"+(i>0?"　回车随机":"")+"　");
            while(true)
            {
                var k=Console.ReadKey(true);
                if(k.Key==ConsoleKey.Escape)return;
                if(k.KeyChar=='1')roster[i]=Hero.Ignis;
                else if(k.KeyChar=='2')roster[i]=Hero.Aurien;
                else if(k.KeyChar=='3')roster[i]=Hero.Mimic;
                else if(k.KeyChar=='4')roster[i]=Hero.Mort;
                else if(k.Key==ConsoleKey.R || (i>0 && k.Key==ConsoleKey.Enter))roster[i]=(Hero)rng.Next(4);
                else continue;
                Console.WriteLine(Name(roster[i]));
                break;
            }
        }
        var d=Duel.Standard(rng,roster);
        using var log=OpenLog();
        if(log!=null)
        {
            foreach(var f in d.Fighters)log.WriteLine($"P{f.Seat} 队伍 {f.Team} {Name(f.Hero)} 出生于 {f.Place}");
            log.WriteLine($"V0.9.3　命运眷顾门槛 {d.FavorLimit}　弱化保留生命与上限，攻击 0.5　米米克初始生命 4");
            d.BattleEvent+=log.WriteLine;
        }
        var hits=new System.Collections.Generic.List<string>();
        d.Hit+=(a,b)=>hits.Add($"P{a} 命中 P{b}"+(d.Fighters[b-1].HP.Empty?"，目标阵亡":""));
        d.FavorNotice+=hits.Add;
        d.PoisonEvent+=hits.Add;
        d.Rebirth+=i=>hits.Add($"P{i} 原地复生，技能与异常状态已清除");
        long time=0;
        int round=0;
        while(d.Stage!=DuelPhase.Finished)
        {
            bool newRound=round!=d.Round;
            if(newRound){ Board(d); round=d.Round; }
            if(d.Stage==DuelPhase.Judge)
            {
                var skill=d.Skill;
                int index=skill.Index, target=skill.Target;
                var participants=d.Participants;
                Console.WriteLine($"{(skill.Kind==SkillKind.Transform?"变身":skill.Kind==SkillKind.Silence?"沉默":skill.Kind==SkillKind.Poison?"远程下毒":skill.Kind==SkillKind.Copy?"复制":"异地龙息")}判定 {index+1}/{skill.Targets.Count}　P{skill.Source} 对 P{target}　已胜 {skill.Wins} 次");
                foreach(int bot in participants.Where(i=>i!=1))
                    d.Submit(d.Window,bot,(Hand)rng.Next(1,4),time);
                if(participants.Contains(1) && !Input(d,ref time))return;
                var a=d.LastReveal[skill.Source];
                var b=d.LastReveal[target];
                bool win=a!=Hand.Timeout && (b==Hand.Timeout || Contest.Beats(a,b));
                string result=a==b && a!=Hand.Timeout?"平局，重猜":win?"发动者胜":"发动者失败";
                Console.WriteLine($"P{skill.Source} {HandName(a)}　P{target} {HandName(b)}　{result}");
                if(skill.Kind==SkillKind.Copy && skill.Done)
                {
                    var f=d.Fighters[skill.Source-1];
                    string resultText=skill.Wins==2?"复制成功":skill.Wins==1?"未习得技能，复生储备增加半格（上限四格）":"当前生命减半";
                    Console.WriteLine($"P{skill.Source} {resultText}　{State(d,f)}");
                }
                if(skill.Kind==SkillKind.Silence && skill.Done)
                    Console.WriteLine($"P{(skill.Wins==0?skill.Source:target)} 下回合起静止 {Math.Max(1,skill.Wins)} 回合");
                if(skill.Kind==SkillKind.Transform && skill.Done)
                    Console.WriteLine($"P{skill.Source} 变为{FormName(d.Fighters[skill.Source-1].Form)}形态");
            }
            else if(d.Stage==DuelPhase.Draw)
            {
                var state=d.DrawState;
                if(state.Stage==Phase.Qualify && state.Qualified.Count>0) Console.WriteLine("锁定名额　"+Seats(state.Qualified));
                Console.WriteLine((state.Stage==Phase.Order?"决定先后":"争夺资格")+"　"+
                    string.Join("、",state.Participants.Select(i=>"P"+i)));
                foreach(int bot in state.Participants.Where(i=>i!=1))
                    d.Submit(d.Window,bot,(Hand)rng.Next(1,4),time);
                if(state.Participants.Contains(1) && !Input(d,ref time))return;
                Console.WriteLine(string.Join("　",d.LastReveal.Select(k=>$"P{k.Key} {HandName(k.Value)}")));
                if(d.Round!=round)Console.WriteLine("本回合结束");
                else if(d.DrawState.Stage==Phase.Order && state.Stage==Phase.Qualify)Console.WriteLine("晋级者猜拳排先后");
                else if(d.Stage==DuelPhase.Act)Console.WriteLine("行动顺序　"+Seats(d.DrawState.Qualified));
                else if(d.DrawState.Stage==Phase.Qualify && d.DrawState.Qualified.Count>0)
                    Console.WriteLine("已晋级　"+Seats(d.DrawState.Qualified));
                else if(state.Participants.SequenceEqual(d.DrawState.Participants) && state.Stage==d.DrawState.Stage)
                    Console.WriteLine("平局，重猜");
            }
            else if(d.Actor==1)
            {
                if(!newRound) Board(d);
                if(!Input(d,ref time))return;
            }
            else Console.WriteLine(BotMove(d,rng,time,true));
            foreach(var hit in hits)Console.WriteLine(hit);
            hits.Clear();

            for(int i=0;i<12;i++)
            {
                Thread.Sleep(50);
                while(Console.KeyAvailable)if(Console.ReadKey(true).Key==ConsoleKey.Escape)return;
            }
        }
        Board(d);
        Console.WriteLine(d.WinningTeam==0?"双方同时阵亡，平局。":d.WinningTeam==1?"胜利！我方获胜。":"失败。敌方获胜。");
    }
}
