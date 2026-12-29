import assert from 'node:assert/strict';
import { readFileSync, createReadStream } from 'node:fs';
import { createInterface } from 'node:readline';
import { pathToFileURL } from 'node:url';

const text = v => typeof v === 'string' && v.trim().length > 0;
const object = v => v !== null && typeof v === 'object' && !Array.isArray(v);
const read = file => readFileSync(file, 'utf8').replace(/^\uFEFF/, '').replaceAll('\r\n', '\n');

function sections(md) {
  return [...md.matchAll(/^## (.+)\n([\s\S]*?)(?=^## |(?![\s\S]))/gm)]
    .map(([, title, body]) => [title.trim(), body]);
}

function blocks(body, label) {
  const matches = [...body.matchAll(/^```json\s*\n([\s\S]*?)^```[ \t]*$/gm)];
  assert(matches.length && matches.length * 2 === (body.match(/^```/gm) ?? []).length,
    label + ' 缺少 JSON 或代码围栏不匹配');
  return matches.map(([, raw], i) => {
    try { return JSON.parse(raw); }
    catch (e) { throw Error(label + ' 第' + (i + 1) + '个 JSON 格式错误：' + e.message); }
  });
}

export function versions(md) {
  const dates = [];
  for (const [title, body] of sections(md)) {
    if (title.startsWith('格式示例')) continue;
    assert(/^\d{6}$/.test(title), title + ' 版本须为六位日期');
    const iso = '20' + title.slice(0,2) + '-' + title.slice(2,4) + '-' + title.slice(4);
    assert(new Date(iso).toJSON()?.startsWith(iso), title + ' 日期无效');
    assert(!dates.length || title < dates.at(-1), '版本须倒序且不能重复：' + title);
    dates.push(title);
    if (title === '261226' && !body.includes('```')) continue;
    for (const block of blocks(body, title)) {
      const items = Array.isArray(block) ? block : [block];
      assert(items.length, title + ' 修改列表为空');
      for (const item of items) {
        const {修改类型: kind, 调整技能, 调整内容, 修改前, 修改后, 修改原因} = item;
        assert(Object.keys(item).length === 6 && ['增加','删去','调整'].includes(kind)
          && (调整技能 === null || text(调整技能)) && text(调整内容)
          && (修改原因 === null || text(修改原因)), title + ' 请核对六个修改字段');
        assert((kind === '增加' ? 修改前 === null : text(修改前))
          && (kind === '删去' ? 修改后 === null : text(修改后)), title + ' 修改前后与修改类型不符');
      }
    }
  }
  assert(dates.includes('261226'), '缺少基准版本 261226');
  return dates;
}

export function characters(md, dates) {
  const version = md.match(/^# 角色｜(\d{6})版$/m)?.[1];
  assert(dates.includes(version), '角色文档版本未登记');
  const ids = new Set();
  for (const [id, body] of sections(md)) {
    const data = blocks(body, id);
    assert(data.length === 1 && !ids.has(id), id + ' 角色重复');
    const role = data[0];
    assert.deepEqual(Object.keys(role), ['角色代号','基础属性','角色技能','备注'], id + ' 角色字段或顺序错误');
    assert(role.角色代号 === id && typeof role.备注 === 'string', id + ' 代号或备注错误');
    const stats = role.基础属性;
    if (stats !== null) {
      assert(Number.isFinite(stats.初始血量) && text(stats.普攻范围)
        && Number.isFinite(stats.普攻伤害), id + ' 基础属性错误');
    }
    const skills = role.角色技能;
    assert(skills === null || (Array.isArray(skills) && skills.every(s => text(s?.名称))),
      id + ' 技能须有名称');
    ids.add(id);
  }
  assert(ids.size, '未找到角色');
  return ids;
}

export function game(g, dates, roles, seen) {
  assert(text(g.对局ID) && !seen.has(g.对局ID), '对局ID缺失或重复');
  assert(dates.includes(g.规则版本), '未知规则版本');
  const players = g.角色选择, result = g.战果;
  assert(Array.isArray(players) && players.length >= 2, '至少需要两名玩家');
  const ids = new Set(), teams = new Map();
  const solo = g.游戏大小 === players.length + '人局';
  for (const p of players) {
    assert(text(p.玩家ID) && !ids.has(p.玩家ID), '玩家ID缺失或重复');
    ids.add(p.玩家ID);
    // 老版本可能使用已移除的角色。
    assert(text(p.角色代号) && (g.规则版本 !== dates[0] || roles.has(p.角色代号)), '未知角色代号');
    assert(['人类','AI'].includes(p.控制方), '控制方错误');
    assert(solo ? p.队伍 === null : text(p.队伍), '队伍与游戏大小不符');
    teams.set(p.队伍, (teams.get(p.队伍) ?? 0) + 1);
  }
  const ai = players.filter(p => p.控制方 === 'AI').length;
  assert(ai && g.游戏类型 === (ai === players.length ? '全AI' : '人工+AI'), '游戏类型与控制方不符');
  if (!solo) {
    assert(teams.size >= 2 && typeof g.游戏大小 === 'string'
      && g.游戏大小.split('v').sort().join('v') === [...teams.values()].sort().join('v'), '分队人数不符');
  }
  assert(Number.isInteger(result?.总回合数) && result.总回合数 >= 0, '总回合数错误');
  const winners = result.获胜者;
  assert(Array.isArray(winners) && winners.length && winners.every(id => ids.has(id))
    && new Set(winners).size === winners.length, '获胜者缺失、重复或不在本局');
  if (solo) assert(result.获胜队伍 === null && winners.length === 1, '个人战胜者错误');
  else assert.deepEqual(new Set(winners), new Set(players.filter(p => p.队伍 === result.获胜队伍)
    .map(p => p.玩家ID)), '获胜者须包含胜队全员且仅包含胜队成员');
  const states = result.获胜时状态;
  assert(Array.isArray(states), '缺少获胜时状态');
  assert.deepEqual(new Set(states.map(s => s.玩家ID)), new Set(winners), '状态与获胜者不匹配');
  for (const s of states) {
    assert((s.存活 === null || typeof s.存活 === 'boolean') && '地点' in s
      && (s.血量 === null || Number.isFinite(s.血量))
      && (s.状态 === null || object(s.状态)), '获胜时状态字段错误');
  }
  for (const id of winners) {
    const parts = states.filter(s => s.玩家ID === id).map(s => s.个体ID);
    if (parts.length > 1) assert(parts.every(text) && new Set(parts).size === parts.length,
      id + ' 的多个个体须有不同的个体ID');
  }
  seen.add(g.对局ID);
}

async function main() {
  let file = 'docs/update.md', line = 0;
  try {
    const dates = versions(read(file));
    file = 'docs/characters.md';
    const roles = characters(read(file), dates);
    file = 'simulations/games.jsonl';
    const seen = new Set();
    for await (const raw of createInterface({input: createReadStream(file), crlfDelay: Infinity})) {
      line++;
      game(JSON.parse(raw.replace(/^\uFEFF/, '')), dates, roles, seen);
    }
    console.log('检查通过：%d 个版本，%d 个角色，%d 局对战', dates.length, roles.size, seen.size);
  } catch (e) {
    console.error(file + (line ? ':' + line : '') + ' — ' + e.message);
    process.exitCode = 1;
  }
}

if (import.meta.url === pathToFileURL(process.argv[1]).href) await main();
