import sys,json,math
from decimal import Decimal, ROUND_HALF_UP
from pathlib import Path
from collections import Counter
o=Path(sys.argv[1])
data=json.loads((o/'summary.json').read_text())
m=data['modes']; modes=list(m.values())
names=dict(zip("IAMP","伊格尼斯 奥瑞恩 米米克 莫尔特".split()))
short=dict(zip("IAMP","龙法史医"))
def name(k):return '＋'.join(names[c] for c in k)
def lab(k):return ''.join(short[c] for c in k)
def pct(a,b=1):return str((Decimal(str(a))*100/Decimal(str(b))).quantize(Decimal("0.01"),rounding=ROUND_HALF_UP))+"%" if b else "—"
def wr(z):return pct(z['w'],z['n'])
def table(head,rows):
 return '<div class="scroll"><table><thead><tr>'+''.join('<th>'+v+'</th>' for v in head.split())+'</tr></thead><tbody>'+''.join('<tr>'+''.join('<td>'+str(c)+'</td>' for c in r)+'</tr>' for r in rows)+'</tbody></table></div>'
def hero(h):return [Counter(z['heroes'][h]) for z in modes]
def line(title,fn):return [title]+[fn(z) for z in modes]
def heat(z):
 keys=sorted(z['teams'],key=lambda k:-z['teams'][k]['w']/z['teams'][k]['n'])
 rows=[]
 for a in keys:
  row=[lab(a) if len(a)>1 else name(a),'<b>'+wr(z['teams'][a])+'</b>']
  for b in keys:
   v=z['vs'][a+'-'+b];n=v['n']//(2 if a==b else 1)
   delta=v['w']/v['n']-.5
   color='47,202,165' if delta>=0 else '255,122,110'
   row.append(f'<span class="cell" title="{name(a)} 对 {name(b)} · {n:,} 局" style="background:rgba({color},{min(.65,abs(delta)*5):.2f})">{100*(delta+.5):.1f}</span>')
  rows.append(row)
 return table('本方 总胜率 '+' '.join(lab(k) if len(k)>1 else name(k) for k in keys),rows)
html='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>命运在手 · V0.4.0 数值平衡测试</title>
<style>
*{box-sizing:border-box}body{background:#0d1625;color:#e6edf7;margin:auto;max-width:1150px;padding:40px 4%;font:16px/1.8 "Microsoft YaHei",sans-serif}h1,h2,h3,b,strong{color:#f7d793;font-family:SimSun,serif}h1{font-size:clamp(28px,4vw,48px);line-height:1.3;margin:14px 0}h2{border-top:1px solid #374459;padding-top:30px;margin-top:46px;scroll-margin-top:10px}small,aside{color:#afc5db;font-size:14px}nav{display:flex;flex-wrap:wrap;gap:18px}a{color:#7fe0cb;text-decoration:none}article,.box{background:#18263c;border-radius:12px;padding:18px;margin:18px 0}.cards{display:grid;grid-template-columns:repeat(auto-fit,minmax(212px,1fr));gap:12px}article{margin:0}article strong{display:block;font-size:30px}article p{margin:6px 0}.scroll{overflow:auto;margin:15px 0}table{width:100%;border-collapse:collapse;font-size:14px;font-variant-numeric:tabular-nums;white-space:nowrap;text-align:right}th,td{padding:8px 10px;border-bottom:1px solid #2b3d55}th{background:#20324c;color:#b7cde7}td:first-child,th:first-child{text-align:left;position:sticky;left:0;background:#142238}tbody tr:hover{background:#233752}.cell{display:block;padding:7px;margin:-7px;text-align:center;border-radius:4px}input{accent-color:#87d5be;vertical-align:middle}label{margin-right:24px;display:inline-block}output{color:#80e6ce} @media print{body{background:white;color:#172035;padding:0}b,small,aside,h1,h2,h3,strong,output{color:#242e45}article,.box,th,td:first-child,th:first-child{background:#f5f6fa;color:#172035}.scroll{overflow:visible}table{font-size:11px}th,td{padding:7px}.cell{padding:5px;margin:-5px}nav{display:none}tr,h2,h3{break-inside:avoid}h2,h3{break-after:avoid}}
</style>
<small>FATE IN HAND　 /　 V0.4.0　 /　 独立模拟报告</small>
<h1>命运在手 · 首轮平衡测试</h1>
<p>以 V0.3.4 为基线。共 872,000 局，其中 142,400 局用于评价现有规则，729,600 局用于独立对照。所有结果来自电脑对战，未改变试玩版。</p>
<nav><a href="#match">对阵矩阵</a><a href="#test">参数与策略对照</a><a href="#flow">节奏与等待</a><a href="#skill">技能明细</a><a href="#method">统计方法</a></nav><br>
<div class="cards"><article>米米克 · 单挑<strong>56.70%</strong><p>首条生命降至 3 后变为 50.74%。在团队战中沿用这一调整会降到 48.21%。</p></article><article>奥瑞恩 · 单挑<strong>0 次沉默</strong><p>20,000 次出场中从未施放。当前电脑策略先牵引，贴身后一直普攻。</p></article><article>伊格尼斯 · 弱化后单挑<strong>3.77%</strong><p>3,578 次弱化只赢 135 次。弱化攻击调到 1 后赢了 631 次，仍有明显代价。</p></article><article>团队战 · 连续等待<strong>24.05%</strong><p>近四分之一的角色出场记录出现连续五回合或更久没行动，含静止。</p></article></div>
<h2 id="match">01　谁占优势</h2>
<p>单挑最悬殊的是米米克对奥瑞恩，米米克胜率 63.9%。团队战最高为双米米克，最低为伊格尼斯搭配奥瑞恩。小幅领先的阵容不宜直接排强弱。</p>'''
html+=table('角色 1v1胜率 2v2所在队胜率 单挑平均行动 团队平均行动',[[name(h)]+[wr(t) for t in hero(h)]+[f"{t['acts']/t['n']:.2f}" for t in hero(h)] for h in names])
html+='<aside>每名角色单挑 20,000 席、团队 102,400 席。两种模式均含镜像，团队按角色出场席位计算。同队重复角色分别计入。</aside>'
for j,z in enumerate(modes,1):
 html+=f'<h3>{j}v{j}　行对列的胜率（%）</h3>'
 if j==2:html+='<p>龙 = 伊格尼斯　法 = 奥瑞恩　史 = 米米克　医 = 莫尔特。双字代表一支队伍，队内顺序已合并。</p>'
 html+=heat(z)
html+='''<aside>绿高于 50%，红低于 50%。悬停查看对阵局数。每组非镜像单挑 5,000 局，非镜像团队对阵 800 至 3,200 局。胜率接近 50% 时，单组随机误差约 ±1.4 或 ±1.7～3.5 个百分点（95%）。对角线从双方视角合计。总胜率按四个角色独立均匀抽取计算，混合阵容比双同角色阵容更常见。</aside>
<h2 id="test">02　只改一个参数，结果如何</h2>
<p>每个参数组复用基线的 142,400 个阵容和种子。下表只列受测角色。数值为胜率，括号内为相对基线的百分点变化与约 95% 误差半宽。</p>'''
rows=[]
for k,title in zip(['mimic35','mimic3','weak3','weakAtk'],['米米克首条生命及上限 4 → 3.5','米米克首条生命及上限 4 → 3','弱化龙生命上限 2 → 3','弱化龙攻击力 0.5 → 1']):
 v=data['variants'][k]
 rows.append([title]+[f"{pct(r['win'])} （{100*r['delta']:+.2f} ± {100*r['half']:.2f}）" for r in v.values()])
html+=table('独立调整 1v1 2v2',rows)
html+='''<p>首条生命从 4 调到 3.5 时，面对每次 1 点的攻击仍要挨四次。相比之下，降至 3 会直接少一次承伤机会。下一轮建议单挑单独试 3，团队保留 4。在两个模式都试弱化攻击 1，先保留生命上限 2。</p>
<h3>电脑决策对照 · 每组 40,000 局单挑</h3>'''
rows=[]
for key,title in zip(['silence','noCopy','noTransform','noPoison'],['奥瑞恩异地优先沉默','米米克不主动复制，保留复生','伊格尼斯不变身','莫尔特不下毒']):
 v=data['paired'][key];g=hero(v['hero'])[0]
 rows.append([title,wr(g),pct(g['w']/g['n']+v['delta']),f"{100*v['delta']:+.2f} ± {100*v['half']:.2f}"])
html+=table('策略 基线 变更后 差值（百分点）',rows)
html+='''<p>米米克禁用主动复制仍有 55.87% 胜率，不能只靠延长复制冷却来解决单挑强势。莫尔特放弃下毒损失 6.24 个百分点，毒发击杀率并不能体现逼迫对手花行动排毒的全部价值。建议保留成功冷却两回合、失败无冷却。</p>
<h2 id="flow">03　对局节奏与行动机会</h2>'''
rows=[]
for key,title in [('rounds','回合'),('actions','行动'),('hands','全场猜拳窗口')]:
 rows.append(line(title+' · 平均 / 中位 / P90 / 最大',lambda z:f"{z[key][0]:.2f} / {z[key][1]} / {z[key][2]} / {z[key][3]}"))
rows.extend([line('每席平均出拳次数',lambda z:round(z['all']['hands']/z['all']['n'],2)),line('率先行动的一方获胜',lambda z:pct(z['seats']['first'],z['games'])),line('第一队胜率',lambda z:pct(z['seats']['team1'],z['games'])),line('有连续 ≥5 回合没行动',lambda z:pct(z['all']['g5'],z['all']['n'])),line('全局未实际行动',lambda z:pct(z['all']['none'],z['all']['n'])),line('每席最长等待 · 中位 / P90 / 最大',lambda z:' / '.join(map(str,z['gap'][1:]))),line('平局数',lambda z:z['seats']['draw'])])
html+=table('指标 1v1 2v2',rows)
html+='''<aside>等待按每名角色开局至真正死亡或终局计算，含被击败当回合、静止与已获资格但未行动。P90 表示约九成记录不超过此值。先行动一方的统计为相关性。团队平均约 61 次全场猜拳，包含重猜、排序与技能判定，同一窗口多人同时操作仅计一次。</aside>
<div class="box"><b>时间估算器</b>　模拟未等待真人输入，以下为可调假设。<br>
<label>每次猜拳含公示 <input type="range" id="r" min="1" max="20" value="5"><output id="rv">5</output> 秒</label>
<label>每次行动含动画 <input type="range" id="a" min="1" max="20" value="5"><output id="av">5</output> 秒</label>
<p>单挑 <output id="solo">2 分 13 秒</output>　团队 <output id="team">7 分 12 秒</output></p>
<aside>平均时长 = 猜拳窗口 × 猜拳秒数 + 实际行动 × 行动秒数 + 回合 × 1.2 秒。不含匹配、选角、结算。建议用真人实测值替换滑块默认值。</aside></div>
<script>
const by=id=>document.getElementById(id);
function recalc(){let r=+by('r').value,a=+by('a').value;by('rv').value=r;by('av').value=a;
for(const [id,h,t,n] of [['solo',16.0851,8.477175,8.477175],['team',60.70165,22.01616,15.03886]]){
let s=Math.round(h*r+t*a+n*1.2);by(id).value=Math.floor(s/60)+' 分 '+s%60+' 秒'}}
document.addEventListener('input',recalc);recalc();
</script>
<h2 id="skill">04　技能使用与收益</h2><p>仅统计原始角色。使用率为至少使用一次的出场占比，次数为每次出场平均发动次数。米米克复制而来的施法不混入原角色。</p>'''
rows=[]
for h,k,title in [('I','transform','变身'),('A','silence','沉默'),('A','pull','牵引'),('M','copy','复制'),('M','revived','复生'),('P','poison','下毒')]:
 rows.append([title]+[f"{pct(g['used'+k],g['n'])} / {g[k]/g['n']:.2f}" for g in hero(h)])
html+=table('技能 1v1使用率及次数 2v2使用率及次数',rows)
rows=[]
for idx,title in enumerate(['伊格尼斯未变身','弱化形态','普通形态','完全形态']):
 rows.append(line(title+' · 胜率 / 样本',lambda z:wr(z['forms'][str(idx)])+' / '+format(z['forms'][str(idx)]['n'],',')))
for h,title,fn in [('A','沉默两胜 / 一胜 / 反噬',lambda g:' / '.join(pct(g['sil'+str(i)],g['silence']) for i in [2,1,0])),('M','复制两胜 / 一胜 / 减半',lambda g:' / '.join(pct(g['copy'+str(i)],g['copy']) for i in [2,1,0])),('M','触发复生后所在方胜率',lambda g:pct(g['rw'],g['revived'])),('P','下毒成功 / 总施放',lambda g:pct(g['landed'],g['poison'])),('P','远程下毒成功率',lambda g:pct(g['landed']-g['poison']+g['remote'],g['remote'])),('P','毒发耗尽当前生命 / 成功中毒',lambda g:pct(g['expired'],g['landed'])),('P','毒发真正死亡 / 成功中毒',lambda g:f"{pct(g['fatal'],g['landed'])} （{g['fatal']:,} / {g['landed']:,}）"),('P','触发保底 / 成功中毒',lambda g:pct(g['grace'],g['landed']))]:
 rows.append([title]+[fn(g) for g in hero(h)])
html+=table('结果 1v1 2v2',rows)
html+='''<aside>形态和复生胜率都以事件发生为条件，不能视为因果效果。毒发死亡不含主动排毒扣血致死。分母包含终局尚未到期、先被击败等中毒事件。“—”表示无样本。</aside>
<h2 id="method">05　复现与限制</h2>
<p>以 .NET 8 调用 V0.3.4 的 C# 对局逻辑与 TeamPlay.BotMove。16 种单挑席位排列各 2,500 局，256 种团队排列各 400 局。每个实验组复用相同初始种子，不同决策会改变后续随机序列。对照差值按对局配对，按同局内该角色胜利席位数之差估算误差。四舍五入可能造成末位差异。</p>
<p>随机出拳，无掉线或超时。位置、目标优先级及队友出拳都受电脑策略影响。平局保留在分母。模拟反映当前策略下的差异，不能外推为玩家水平、真人时长或正式平衡结论。所有参数对照单独运行，尚未测试组合修改。</p>
<p>建议下一步先用相同阵容交换玩家和座位，记录沉默使用时机、弱化后的翻盘机会、连续等待时长，再决定是否改动正式版本。</p></html>'''
(o/'Balance-v0.4.0.html').write_text(html,encoding='utf8')
