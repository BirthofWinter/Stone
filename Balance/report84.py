import json,csv,sys
from pathlib import Path
from collections import Counter
out=Path(sys.argv[1]);d=json.loads((out/'summary.json').read_text('utf8'))
assert d['changed']==0
c=Counter((r['lineup'],r['winner']) for r in csv.DictReader(open(sys.argv[2])) if r['seat']=='1')
assert sum(c.values())==20000
heroes=dict(zip('IAMP',['伊格尼斯','奥瑞恩','米米克','莫尔特']))
s="""<!doctype html><html lang=zh><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>命运在手 · 平衡复核</title>
<style>body{background:#0a1423;color:#dbe6ed;max-width:940px;margin:auto;padding:5%;font:16px/1.8 system-ui}h1,h2,strong,small,summary{color:#f1ce8e}h2{margin-top:40px;font-size:21px}article{overflow:auto}table{width:100%;white-space:nowrap;border-collapse:collapse;font-variant-numeric:tabular-nums}td,th{padding:9px;text-align:right;border-bottom:1px solid #263c51}td:first-child,th:first-child{text-align:left}th{color:#92cada}tr:hover,section{background:#15283e}section{padding:20px;border-left:3px solid #edc983}summary{cursor:pointer}p{color:#b2c4d7}</style>
<small>FATE IN HAND　 /　 V0.8.4　 /　 电脑模拟</small><h1>角色平衡复核</h1>
<section><strong>建议保留五回合眷顾和当前数值。</strong> 优先复测莫尔特对奥瑞恩，以及双奥瑞恩对双米米克。电脑采用固定行动策略和随机出拳，无法模拟真人预判、约定出拳和主动配合。</section>"""
def table(title,cols,rows):
 global s
 s+='<h2>'+title+'</h2><article><table><tr>'+''.join('<th>'+t+'</th>' for t in cols.split())+'</tr>'
 for row in rows:s+='<tr>'+''.join('<td>'+str(v)+'</td>' for v in row)+'</tr>'
 s+='</table></article>'
def rate(v,n):return f'{100*v/n:.2f}%'
def win(k):
 a=d[k];return rate(a['wins'],a['n'])
table('01　复测结果','对位 目标方在蓝队 目标方在红队 合计胜率',[(name,rate(c[a,'1'],5000),rate(c[b,'2'],5000),rate(c[a,'1']+c[b,'2'],10000)) for name,a,b in [('莫尔特 对 奥瑞恩','PA','AP'),('双奥瑞恩 对 双米米克','AAMM','MMAA')]])
s+='<p>胜率均指左侧。每组使用新种子，双方换边各 5,000 局。建议同一批玩家交换角色和阵营，标记排毒机会、连续静止、复制目标及复生前的行动空档。</p>'
table('02　全部角色','角色 单挑 关闭眷顾 团队 关闭眷顾 单挑场均行动 团队场均行动',[[name]+[win(k+h) for k in ['单挑','对照单挑','团队','对照团队']]+[round(d[k+h]['acts']/d[k+h]['n'],2) for k in ('单挑','团队')] for h,name in heroes.items()])
s+='<p>每个角色在单挑出场 20,000 席次，团队出场 102,400 席次。包括镜像，胜场除以出场席次，平局不计胜。</p>'
table('03　眷顾与行动等待','模式 眷顾 平均回合 连续至少6回合未行动 获权后轮到行动',[(m,label,round(a['rounds']/a['games'],2),rate(a['gap6'],a['n']),str(a['converted'])+' / '+str(a['grants']) if a['grants'] else '—') for m in ['单挑','团队'] for k,label in [('control84','关闭'),('review84','5 回合')] for a in [d[k+m]]])
s+='<p>等待占比按经历过长等待的席次计算，含开局、静止和阵亡前的回合。获权不保证一定能行动，例如可能先被击败。回合数不代表现实等待秒数。</p>'
table('04　单挑对位 · 行角色胜率',['角色'][0]+' '+' '.join(heroes.values()),[[name]+[win('对位'+h+i) for i in heroes] for h,name in heroes.items()])
table('05　团队组合','阵容 出场队次 胜率', [(' + '.join(heroes[h] for h in k[2:]),d[k]['n']//2,win(k)) for k in sorted([k for k in d if k.startswith('组合')],key=lambda k:-d[k]['wins']/d[k]['n'])])
table('06　团队残局','幸存角色 一打二局数 翻盘率 一打一席次 胜率',[(name,d['少打多'+h]['n'],win('少打多'+h),d['残局'+h]['n'],win('残局'+h)) for h,name in heroes.items()])
s+='<p>按首次以该人数开始新回合时的幸存席位统计。残局保留之前的生命、形态和技能状态，样本存在幸存偏差，不能直接解释为单挑强弱。</p>'
for m in ['单挑','团队']:
 i,a,j,p=[d[m+h] for h in heroes]
 table(m+'技能观察','角色 指标 结果', [('伊格尼斯','完全 / 普通 / 弱化次数',f"{i['complete']} / {i['normal']} / {i['weak']}"),('奥瑞恩','沉默两胜 / 反噬次数',f"{a['sil2']} / {a['sil0']}"),('米米克','复制两胜率 / 复生率',rate(j['copy2'],j['copy'])+' / '+rate(j['revived'],j['n'])),('莫尔特','下毒成功率 / 成功后毒发率',rate(p['landed'],p['poison'])+' / '+rate(p['expired'],p['landed'])),('莫尔特','五回合无排毒机会次数',p['grace'])])
s+='<details open><summary>复核方法及范围</summary>共 304,800 局。现行组与关闭眷顾组各 40,000 局单挑和 102,400 局团队，按席位穷举 16 和 256 种有序配置。同种子开局，后续随机序列可能随行动分化。现行组 489,600 条席位记录的原始字段与 V0.4.4 完全一致。另有 20,000 局重点复测，不计入总体。全部数字由模拟生成，未使用个人记录。技能指标按初始角色归类。</details></html>'
(out/'Balance.html').write_text(s,'utf8')
(out/'Play'/'Balance.html').write_text(s,'utf8')
