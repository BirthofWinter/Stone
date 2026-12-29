import { test } from 'node:test';
import assert from 'node:assert/strict';
import { characters, versions, game } from './check.mjs';

const dates = ['261226'];
const roles = new Set(['wt', 'wj', 'mc']);
const sample = {
  对局ID: 'test', 规则版本: '261226', 游戏大小: '2v2', 游戏类型: '人工+AI',
  角色选择: ['wt','wj','wt','mc'].map((角色代号, i) => ({
    玩家ID: 'P' + (i + 1), 角色代号, 控制方: i ? 'AI' : '人类', 队伍: i < 2 ? 'A' : 'B'
  })),
  战果: {
    总回合数: 10, 获胜队伍: 'A', 获胜者: ['P1','P2'],
    获胜时状态: [
      {玩家ID:'P1', 存活:true, 地点:'L1', 血量:1.5, 状态:{}},
      {玩家ID:'P2', 存活:false, 地点:null, 血量:0, 状态:{}}
    ]
  }
};
const validate = (g, seen = new Set()) => game(g, dates, roles, seen);

test('分队战允许重复角色，胜队包含阵亡队友', () => {
  validate(sample);
  const g = structuredClone(sample);
  g.战果.获胜者.pop();
  assert.throws(() => validate(g), /胜队/);
});

test('个人战允许全 AI，支持多个独立个体', () => {
  const g = structuredClone(sample);
  g.游戏类型 = '全AI';
  g.游戏大小 = '4人局';
  for (const p of g.角色选择) {
    p.控制方 = 'AI';
    p.队伍 = null;
  }
  g.战果.获胜队伍 = null;
  g.战果.获胜者 = ['P1'];
  g.战果.获胜时状态 = ['a','b'].map(个体ID => ({...g.战果.获胜时状态[0], 个体ID}));
  validate(g);
  g.战果.获胜时状态[1].个体ID = 'a';
  assert.throws(() => validate(g), /个体ID/);
});

test('重复对局、错误玩家、未知角色和错误人数', () => {
  const seen = new Set();
  validate(sample, seen);
  assert.throws(() => validate(sample, seen), /对局ID/);
  const g = structuredClone(sample);
  g.战果.获胜者 = ['P9'];
  assert.throws(() => validate(g), /获胜者/);
  g.角色选择[0].角色代号 = 'unknown';
  assert.throws(() => validate(g), /角色代号/);
  assert.throws(() => validate({...sample, 游戏大小:'3v3'}), /人数/);
});

test('更新记录跳过示例，校验增加项空值和日期', () => {
  const change = {修改类型:'增加', 调整技能:null, 调整内容:'测试', 修改前:null, 修改后:'新值', 修改原因:null};
  const log = '## 261227\n```json\n' + JSON.stringify(change) + '\n```\n## 261226\n基准\n## 格式示例\n示例';
  assert.deepEqual(versions(log), ['261227','261226']);
  assert.throws(() => versions(log.replace('null,"修改后"', '"旧值","修改后"')), /修改前后/);
  assert.throws(() => versions(log.replace('261227','261332')), /日期/);
});

test('角色代号与标题一致，拒绝损坏的 JSON 和重复角色', () => {
  const block = '## wt\n```json\n{"角色代号":"wt","基础属性":null,"角色技能":null,"备注":""}\n```\n';
  const check = body => characters('# 角色｜261226版\n' + body, dates);
  assert.throws(() => check(block.replace('## wt','## mc')), /代号/);
  assert.throws(() => check(block.replace('null','?')), /格式错误/);
  assert.throws(() => check(block + block), /重复/);
});
