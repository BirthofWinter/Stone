import sys,json,csv
from collections import Counter
from pathlib import Path
from decimal import Decimal, ROUND_HALF_UP
o=Path(sys.argv[1]);z=json.loads((o/'results.json').read_text())
heroes=dict(zip("IAMP",['伊格尼斯','奥瑞恩','米米克','莫尔特']))
def pct(a,n):return str((Decimal(a)*100/n).quantize(Decimal('0.01'),rounding=ROUND_HALF_UP))+'%'
def name(v):return '＋'.join(heroes[x] for x in v)
def num(x):return f'{x:,}'
def t(head,rows):
 return '<div class="wide"><table><tr>'+''.join('<th>'+h+'</th>' for h in head.split())+'</tr>'+''.join('<tr>'+''.join('<td>'+str(c)+'</td>' for c in row)+'</tr>' for row in rows)+'</table></div>'
labels=['关闭','3 回合','4 回合','5 回合']
html='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>命运在手 · 命运眷顾实测</title>
<style>
body{background:#101b2c;color:#e3ecfc;font:16px/1.8 "Microsoft YaHei",sans-serif;margin:0 auto;padding:36px 5%;max-width:1060px}h1,h2,b{font-family:SimSun,serif;color:#f7dca6}h2{margin-top:35px;border-top:1px solid #485672;padding-top:22px}small,aside{color:#b6c4d9}article{background:#192b43;padding:18px;border-radius:10px;margin:20px 0}table{border-collapse:collapse;width:100%;white-space:nowrap;font-size:14px;font-variant-numeric:tabular-nums}.wide{overflow:auto;margin:12px 0 20px}td,th{text-align:right;padding:8px;border-bottom:1px solid #32445b}th{background:#253751}td:first-child,th:first-child{text-align:left;position:sticky;left:0;background:#18283c}tr:hover{background:#253751}strong{color:#84dfcd}label{display:inline-block;cursor:pointer;margin:4px 12px 4px 0}input{accent-color:#84dfcd}section{display:grid;grid-template-columns:74px auto 76px;align-items:center;margin:9px 0}i{display:block;background:#70cabb;height:14px;border-radius:2px}section:last-child i{background:#f7cf8d}.chart{padding-right:12px}section strong{text-align:right} @media print{body{background:white;color:#152852}h1,h2,b,strong,aside,small{color:#11274a}article,td:first-child,th,th:first-child{background:#edf1f7}tr,article{break-inside:avoid}}
</style><small>FATE IN HAND　/　V0.4.1　/　569,600 局</small><h1>命运眷顾能减少多少等待？</h1>
<p>试玩默认 5 回合。建议单挑先保留 5 回合，团队战重点对比 4 和 5 回合。四组均沿用 V0.3.4 角色属性与电脑策略，只改变眷顾门槛。</p>
<article><b>2v2 · 每次角色出场，最长连续未行动达到多少回合？</b><br>
<label><input type="radio" name="wait" value="g5">至少 5 回合</label>
<label><input type="radio" name="wait" value="g6" checked>至少 6 回合</label>
<label><input type="radio" name="wait" value="g8">至少 8 回合</label>
<div class="chart" id="chart"></div><small>以 30% 为满格，越短表示该类等待越少。下表列出完整结果。</small></article>
<p>5 回合组从第 6 个有效回合开始补偿。连续等待至少 6 回合的占比从 13.58% 降到 5.79%，但至少 5 回合的占比从 24.05% 升至 25.27%。保底会占用正常名额，不能保证其他人的等待也同步减少。</p>
<p>4 回合组把两项降至 3.84% 与 9.61%。代价是 75.88% 的团队对局触发过眷顾。3 回合组更频繁，94.76% 的团队对局至少触发一次。</p>'''
chart={k:[100*z[x]['4']['g'][k]/z[x]['4']['g']['seats'] for x in z] for k in ('g5','g6','g8')}
html+='<script>const values='+json.dumps(chart)+''';function show(k){document.getElementById("chart").innerHTML=values[k].map((x,i)=>'<section>'+['关闭','3 回合','4 回合','5 回合'][i]+'<div><i style="width:'+x/0.30+'%"></i></div><strong>'+x.toFixed(2)+'%</strong></section>').join('')}document.querySelectorAll('input').forEach(el=>el.onchange=()=>show(el.value));show('g6')</script>'''
with (o/'comparison.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.writer(f);w.writerow('模式 门槛 对局数 角色出场 ≥5回合 ≥6回合 ≥7回合 ≥8回合 全局未行动 最长等待 触发对局比例 眷顾名额 实际行动 平均回合 平均猜拳 伊格尼斯 奥瑞恩 米米克 莫尔特'.split())
 for n in ['4','2']:
  mode='2v2' if n=='4' else '1v1'
  html+=f'<h2>{mode} · 等待与节奏</h2>'
  wait=[];pace=[];cross=[]
  for label,x in zip(labels,z):
   a=z[x][n];g=Counter(a['g']);nn=g['games'];s=g['seats']
   r=[label]+[pct(g[k],s) for k in ['g5','g6','g7','g8','none']]+[g['max']]
   wait.append(r)
   q=[label,pct(g['any'],nn),num(g['grants']),num(g['converted']),f"{g['rounds']/nn:.2f}",f"{g['throws']/nn:.2f}",pct(g['first'],nn)]
   pace.append(q)
   cross.append([label,num(g['fr']),num(g['grace']),num(g['toxic']),num(g['draw'])])
   w.writerow([mode,label,nn,s]+r[1:]+q[1:6]+[pct(a[h]['wins'],a[h]['n']) for h in heroes])
  html+=t('门槛 ≥5回合 ≥6回合 ≥7回合 ≥8回合 全局未行动 最长等待',wait)
  html+=t('门槛 触发过的对局 眷顾名额 实际行动 平均回合 平均猜拳 先动方胜率',pace)
  html+=t('门槛 满值静止观察人次 排毒保底次数 毒发真死亡 平局',cross)
  html+='<aside>满值静止按有操作窗口的回合计人次。眷顾名额与实际行动的差额来自未轮到就阵亡或对局结束。排毒保底与毒发为次数，含复制技能。</aside>'
  rows=[]
  for h in list(heroes)+sorted(key for key in a if key.startswith('team') and n=='4'):
   rates=[z[k][n][h]['wins']/z[k][n][h]['n'] for k in z]
   rows.append([name(h.removeprefix('team')),num(a[h]['n'])]+[pct(z[k][n][h]['wins'],z[k][n][h]['n']) for k in z]+[f"{(rates[-1]-rates[0])*100:+.2f}"])
  html+='<h3>角色及阵容胜率</h3>'+t('本方 每组样本 关闭 3回合 4回合 5回合 5回合变化（百分点）',rows)
  if n=='2':html+='<aside>单挑电脑奥瑞恩优先牵引，贴身后普攻。此策略下未观察到沉默，单挑静止保留由脚本另测。不能用这里的单挑最长等待预测真人上限。</aside>'
html+='''<h2>规则与复核</h2>
<p>有效回合内未晋级加一分，同回合只加一次。超时不加，静止冻结，复生保留。晋级清零，主动放弃或超时也不返还。满值从下个可参与回合起优先占用已有名额，两名入围者正常猜拳排顺序。超额优先较早积满者，同期再猜拳。解除静止的满值者在轮到其行动前受保护，不能再成为沉默目标。</p>
<p>每组单挑 40,000 局，团队 102,400 局。16 种单挑排位各 2,500 局，256 种团队排位各 400 局。每局按相同阵容和种子配对，分歧后随机序列会随猜拳次数变化。关闭组原有逐席指标与上轮基线逐行一致。无超时、掉线或人为配合。胜率以出场角色或队伍为分母，包含镜像与平局。小幅差异不能直接说明角色强弱变化。</p>
<p>每个角色每局记录一次最长等待。计入静止、开局至首次行动之前、真死亡当回合和终局未获行动的尾段。保底保证资格优先级，不保证先手或存活，故 5 回合组仍可能出现更长等待。按同局配对、以对局为单位，2v2 的 5 回合组相对关闭组，≥6 回合等待减少约 7.80 个百分点，近似 95% 误差半宽 0.09 个百分点。此误差不含电脑策略与真人差异。</p>
<p>推荐真人测试分两轮。先用 5 回合，再用同一阵容测试 4 回合，交换座位，记录是否愿意用更频繁的自动晋级换取更少连续等待。两者都保留排毒保底。</p></html>'''
(o/'Fortune-v0.4.1.html').write_text(html,encoding='utf8')
