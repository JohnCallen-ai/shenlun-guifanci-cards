# -*- coding: utf-8 -*-
"""把已认可的 v5 预览打成可发布单文件 HTML：
- 去掉演示时间条与“演示”文案
- 持久化已抽词卡（openedHistory）
- 增加 进度备份/恢复、词卡图鉴、我的词库
- 统一 R/SR/SSR 卡包可见命名
输出：build/release/index.html
"""
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "UI预览" / "规范词抽卡UI预览_v5.html"
OUT = ROOT / "build" / "release" / "index.html"
OUT.parent.mkdir(parents=True, exist_ok=True)


def rep(s, old, new, count=1):
    n = s.count(old)
    assert n == count, f"expected {count} got {n}: {old[:80]!r}"
    return s.replace(old, new)


s = SRC.read_text(encoding="utf-8")

# ---------- 1. 文案：预览 -> 正式版 ----------
s = rep(s, "<title>申论规范词 · 词卡图鉴 — 卡包预览 v5</title>",
        "<title>申论规范词 · 词卡图鉴</title>")
s = rep(s, "<p>UI 预览 v5 · v4.1 卡包界面 × R/SR/SSR 同级卡包 × 艾宾浩斯复习</p>",
        "<p>v5 · R / SR / SSR 卡包 × 每日记忆 × 艾宾浩斯复习</p>")
s = rep(s, '<button class="tbtn" id="btnReseed" type="button">重置演示库存</button>',
        '<button class="tbtn" id="btnDex" type="button">词卡图鉴</button>\n'
        '      <button class="tbtn" id="btnData" type="button">进度备份</button>\n'
        '      <button class="tbtn" id="btnReseed" type="button">重置进度</button>')

# 去掉演示时间条
start = s.index('    <div class="daybar-demo">')
end = s.index('    </div>', start) + len('    </div>')
s = s[:start] + s[end:]
# 去掉该块前多余空行
s = s.replace('\n\n\n  <section class="stage"', '\n\n  <section class="stage"')

# ---------- 2. R/SR/SSR 卡包统一命名 ----------
for a, b in [("蓝卡包", "R 卡包"), ("紫卡包", "SR 卡包"), ("金卡包", "SSR 卡包"),
             ("蓝包", "R 卡包"), ("紫包", "SR 卡包"), ("金包", "SSR 卡包")]:
    s = s.replace(a, b)
# 修正替换后可能出现的双称呼
s = s.replace("R 卡包（蓝）", "R 卡包").replace("SR 卡包（紫）", "SR 卡包").replace("SSR 卡包（金）", "SSR 卡包")

# ---------- 3. 去掉演示时间偏移，持久化 openedHistory ----------
s = rep(s, "function v5Now(){ return Date.now() + (V5ST.clockOffset || 0); }",
        "function v5Now(){ return Date.now(); }")
s = rep(s,
        "    inventory: { blue: 2, purple: 2, gold: 1 },\n"
        "    pendingLearn: [],",
        "    inventory: { blue: 2, purple: 2, gold: 1 },\n"
        "    openedHistory: { blue: [], purple: [], gold: [] },\n"
        "    pendingLearn: [],")
s = rep(s,
        "    if(!s.inventory) s.inventory = {blue:2, purple:2, gold:1};\n"
        "    return s;",
        "    if(!s.inventory) s.inventory = {blue:2, purple:2, gold:1};\n"
        "    if(!s.openedHistory || typeof s.openedHistory !== 'object') s.openedHistory = {blue:[], purple:[], gold:[]};\n"
        "    ['blue','purple','gold'].forEach(t => { if(!Array.isArray(s.openedHistory[t])) s.openedHistory[t] = []; });\n"
        "    s.clockOffset = 0;\n"
        "    return s;")
s = rep(s,
        "function v5Save(){ try{ localStorage.setItem(V5_KEY, JSON.stringify(V5ST)); }catch(e){} }",
        "function v5Save(){\n"
        "  if(V5ST && typeof openedHistory !== 'undefined'){\n"
        "    if(!V5ST.openedHistory) V5ST.openedHistory = {blue:[], purple:[], gold:[]};\n"
        "    ['blue','purple','gold'].forEach(t => { if(openedHistory[t]) V5ST.openedHistory[t] = openedHistory[t]; });\n"
        "  }\n"
        "  try{ localStorage.setItem(V5_KEY, JSON.stringify(V5ST)); }catch(e){}\n"
        "}\n"
        "function v5SaveOpenedHistory(){\n"
        "  if(!V5ST.openedHistory) V5ST.openedHistory = {blue:[], purple:[], gold:[]};\n"
        "  ['blue','purple','gold'].forEach(t => { V5ST.openedHistory[t] = openedHistory[t] || []; });\n"
        "  v5Save();\n"
        "}")
s = rep(s,
        "    openedHistory[pack.tier].push({packNo, cards:pack.cards.slice()});\n"
        "    updateTrayUI();",
        "    openedHistory[pack.tier].push({packNo, cards:pack.cards.slice()});\n"
        "    if(typeof v5SaveOpenedHistory === 'function') v5SaveOpenedHistory();\n"
        "    updateTrayUI();")
s = rep(s,
        "  inventory.blue = V5ST.inventory.blue;\n"
        "  inventory.purple = V5ST.inventory.purple;\n"
        "  inventory.gold = V5ST.inventory.gold;\n"
        "  v5SyncDailyState();",
        "  inventory.blue = V5ST.inventory.blue;\n"
        "  inventory.purple = V5ST.inventory.purple;\n"
        "  inventory.gold = V5ST.inventory.gold;\n"
        "  ['blue','purple','gold'].forEach(t => { openedHistory[t] = (V5ST.openedHistory && V5ST.openedHistory[t]) ? V5ST.openedHistory[t] : []; });\n"
        "  v5SyncDailyState();")
# 重置进度需确认
s = rep(s,
        "  $('#btnReseed').addEventListener('click', resetInventory);",
        "  $('#btnReseed').addEventListener('click', () => {\n"
        "    if(confirm('确定重置全部学习进度、卡包库存和已抽词卡记录吗？此操作不可撤销（建议先做进度备份）。')) resetInventory();\n"
        "  });")

# ---------- 4. 帮助文案：预览 -> 正式版，删除演示条说明 ----------
old_help_start = s.index("      alert('玩法说明（v5 预览）")
old_help_end = s.index("');", old_help_start) + 3
new_help = """      alert('玩法说明\\n\\n1. 每日记忆包：每天新增 1 个蓝卡包，每包 5 张；蓝卡包只出 R 卡，紫卡包只出 SR 卡，金卡包只出 SSR 卡，绝不混装。\\n2. 词卡按 300 个核心词分为 R / SR / SSR 各 100 张；墨水屏词卡统一黑灰墨水样式，不按稀有度配色。\\n3. 领取后进入下方“卡包仓库”；点选小卡包才会切换，抽完不自动跳包。\\n4. 中央 3D 卡包按住封口向右拖动或点击撕开，开包和撕封特效沿用 100bcards 的彩色卡包效果；开包后左滑/右滑、圆点、上一张/下一张来回翻，点词卡可 3D 旋转查看。\\n5. 开包后点“收下并学习用法卡”，逐张看规范句、搭配、错用反例和边界提示，再选自评：没记住 5 分钟、模糊 30 分钟、记住了 12 小时。\\n6. 到期后在“今日复习”先做关联应用题（单选或四组配对），提交后看解析和用法卡再自评；每日复习上限 20 条，新学上限 5 张。\\n7. “词卡图鉴”查看 300 个核心词的学习状态和“我的词库”；“进度备份”可导出/复制备份，并在换设备或重装后恢复。');"""
s = s[:old_help_start] + new_help + s[old_help_end:]

# ---------- 5. 注入正式版样式、弹层与脚本 ----------
PROD_CSS = r"""
/* ============ 正式版：图鉴 / 备份弹层 ============ */
.prod-modal{position:fixed;inset:0;z-index:999;background:rgba(6,10,8,.72);backdrop-filter:blur(5px);display:flex;align-items:center;justify-content:center;padding:18px;}
.prod-modal[hidden]{display:none !important;}
.prod-panel{width:min(880px,96vw);max-height:88vh;display:flex;flex-direction:column;background:linear-gradient(180deg,#fbf5e8,#f1e6d1);border:1px solid rgba(70,52,26,.28);border-radius:18px;box-shadow:0 24px 60px -18px rgba(0,0,0,.7);color:#223c36;overflow:hidden;font-family:"Microsoft YaHei","PingFang SC",sans-serif;}
.prod-head{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:14px 18px;border-bottom:1px dashed rgba(112,84,44,.3);}
.prod-head b{font-family:var(--serif);font-size:21px;color:#174844;letter-spacing:.04em;}
.prod-head p{margin:2px 0 0;font-size:11.5px;color:#6b604c;}
.prod-close{border:1px solid rgba(23,72,68,.35);background:rgba(255,255,255,.55);color:#174844;border-radius:999px;padding:6px 13px;font-size:12px;cursor:pointer;}
.prod-body{padding:14px 18px 18px;overflow:auto;}
.prod-tabs{display:flex;gap:8px;margin-bottom:12px;flex-wrap:wrap;}
.prod-tab{border:1px solid rgba(23,72,68,.3);background:rgba(255,255,255,.5);color:#28544f;border-radius:999px;padding:6px 14px;font-size:12.5px;cursor:pointer;}
.prod-tab.on{background:#1f5c54;color:#fbf5e8;border-color:#1f5c54;}
.prod-note{font-size:11.5px;color:#6b604c;line-height:1.7;margin:0 0 10px;}
.prod-sec-title{font-size:13px;font-weight:800;color:#174844;margin:14px 0 6px;padding-left:8px;border-left:3px solid #1f5c54;}
.prod-card-row{display:flex;align-items:flex-start;gap:10px;padding:8px 10px;border-top:1px dashed rgba(112,84,44,.22);}
.prod-card-row:first-of-type{border-top:0;}
.prod-card-word{font-weight:800;font-size:14px;color:#1c3d37;min-width:96px;}
.prod-card-def{flex:1;font-size:12px;line-height:1.65;color:#4a4031;}
.prod-card-state{font-size:11px;white-space:nowrap;border-radius:999px;padding:3px 8px;background:rgba(23,72,68,.1);color:#28544f;}
.prod-card-state.due{background:rgba(182,61,47,.13);color:#9a2f25;}
.prod-card-state.mastered{background:rgba(31,92,84,.18);color:#174844;font-weight:700;}
.prod-form{display:flex;gap:8px;flex-wrap:wrap;margin:6px 0 10px;}
.prod-input{flex:1;min-width:130px;border:1px solid rgba(23,72,68,.28);background:rgba(255,255,255,.7);border-radius:10px;padding:8px 10px;font-size:12.5px;color:#223c36;font-family:inherit;}
.prod-btn{border:1px solid #1f5c54;background:#1f5c54;color:#fbf5e8;border-radius:10px;padding:8px 13px;font-size:12.5px;cursor:pointer;font-family:inherit;}
.prod-btn.ghost{background:rgba(255,255,255,.55);color:#174844;}
.prod-btn.danger{background:#9a2f25;border-color:#9a2f25;}
.prod-text{width:100%;box-sizing:border-box;min-height:116px;border:1px solid rgba(23,72,68,.28);background:rgba(255,255,255,.72);border-radius:12px;padding:10px;font-size:11.5px;line-height:1.55;color:#223c36;font-family:Consolas,monospace;resize:vertical;}
.prod-actions{display:flex;gap:8px;flex-wrap:wrap;margin-top:10px;}
.prod-foot{margin-top:14px;padding-top:10px;border-top:1px dashed rgba(112,84,44,.3);font-size:11px;color:#6b604c;line-height:1.7;}
@media(max-width:640px){
  .prod-panel{max-height:92vh;}
  .prod-head b{font-size:18px;}
  .prod-card-word{min-width:70px;font-size:13px;}
}
"""
_sidx = s.rfind("</style>")
assert _sidx > 0
s = s[:_sidx] + PROD_CSS + "\n" + s[_sidx:]

PROD_HTML = r"""
<!-- 正式版：图鉴 / 备份弹层 -->
<div class="prod-modal" id="prodModal" hidden>
  <div class="prod-panel" role="dialog" aria-modal="true" aria-labelledby="prodModalTitle">
    <div class="prod-head">
      <div><b id="prodModalTitle">词卡图鉴</b><p id="prodModalSub">300 个核心词 · R / SR / SSR 各 100 张</p></div>
      <button class="prod-close" id="prodModalClose" type="button">关闭</button>
    </div>
    <div class="prod-body" id="prodModalBody"></div>
  </div>
</div>
"""
s = rep(s, '<div class="v5-layer" id="v5Layer" aria-hidden="true"></div>',
        '<div class="v5-layer" id="v5Layer" aria-hidden="true"></div>' + PROD_HTML)

PROD_JS = r"""
/* ============================================================
   正式版：图鉴 / 我的词库 / 进度备份与恢复
   ============================================================ */
const PROD_CUSTOM_KEY = 'slcards_custom_v1';
let prodModalMode = 'dex';
let prodDexTab = 'core';

function prodEsc(v){ return String(v == null ? '' : v).replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c])); }
function prodLoadCustom(){
  try{ const a = JSON.parse(localStorage.getItem(PROD_CUSTOM_KEY) || '[]'); return Array.isArray(a) ? a.filter(x => x && x.word && x.def) : []; }catch(e){ return []; }
}
function prodSaveCustom(a){ try{ localStorage.setItem(PROD_CUSTOM_KEY, JSON.stringify(a)); }catch(e){} }
function prodCopyText(text){
  try{ if(window.SlNative && typeof window.SlNative.copyText === 'function'){ window.SlNative.copyText(text); return Promise.resolve(true); } }catch(e){}
  let ok = false;
  try{
    const ta = document.createElement('textarea');
    ta.value = text; ta.style.position = 'fixed'; ta.style.left = '-9999px'; ta.style.top = '0';
    document.body.appendChild(ta); ta.focus(); ta.select();
    ok = document.execCommand('copy');
    ta.remove();
  }catch(e){ ok = false; }
  if(!ok && navigator.clipboard && navigator.clipboard.writeText){
    return navigator.clipboard.writeText(text).then(() => true).catch(() => false);
  }
  return Promise.resolve(ok);
}
function prodModalEls(){
  return {
    modal: document.getElementById('prodModal'),
    title: document.getElementById('prodModalTitle'),
    sub: document.getElementById('prodModalSub'),
    body: document.getElementById('prodModalBody')
  };
}
function prodCloseModal(){
  const { modal } = prodModalEls();
  if(modal){ modal.hidden = true; }
  document.body.style.overflow = (revealState || (document.getElementById('v5Layer') && document.getElementById('v5Layer').classList.contains('open'))) ? 'hidden' : '';
}
function prodOpenModal(mode){
  prodModalMode = mode;
  const { modal, title, sub, body } = prodModalEls();
  if(!modal) return;
  modal.hidden = false;
  document.body.style.overflow = 'hidden';
  if(mode === 'data'){
    title.textContent = '进度备份与恢复';
    sub.textContent = '数据仅保存在本机 · 换设备或重装前请先备份';
    prodRenderData();
  } else {
    title.textContent = '词卡图鉴';
    sub.textContent = '核心 300 词 · R / SR / SSR 各 100 张 · 已学 ' + v5LearnedCount() + '/300';
    prodRenderDex();
  }
}
function prodRenderDex(){
  const { sub, body } = prodModalEls();
  if(sub) sub.textContent = '核心 300 词 · R / SR / SSR 各 100 张 · 已学 ' + v5LearnedCount() + '/300';
  const custom = prodLoadCustom();
  const now = v5Now();
  let html = '<div class="prod-tabs">'
    + '<button class="prod-tab ' + (prodDexTab === 'core' ? 'on' : '') + '" data-ptab="core" type="button">核心 300 词</button>'
    + '<button class="prod-tab ' + (prodDexTab === 'custom' ? 'on' : '') + '" data-ptab="custom" type="button">我的词库 ' + custom.length + '</button>'
    + '</div>';
  if(prodDexTab === 'custom'){
    html += '<p class="prod-note">自定义词独立保存，不进入每日记忆包，也不改变 300 个核心词的抽卡与复习。</p>'
      + '<div class="prod-form">'
      + '<input class="prod-input" id="prodCustomWord" maxlength="12" placeholder="规范词（2–12 字）">'
      + '<input class="prod-input" id="prodCustomDef" maxlength="120" placeholder="释义 / 用法">'
      + '<button class="prod-btn" id="prodCustomAdd" type="button">加入我的词库</button>'
      + '</div>';
    if(!custom.length){
      html += '<p class="prod-note">还没有自定义词。可以记录自己刷题时遇到的新规范词。</p>';
    } else {
      custom.forEach((c, i) => {
        html += '<div class="prod-card-row"><span class="prod-card-word">' + prodEsc(c.word) + '</span>'
          + '<span class="prod-card-def">' + prodEsc(c.def) + '</span>'
          + '<button class="prod-btn ghost" data-pdel="' + i + '" type="button">删除</button></div>';
      });
    }
  } else {
    html += '<p class="prod-note">状态由学习与复习记录自动生成；到期词优先在“今日复习”处理。</p>';
    const groups = [['blue', 'R 卡 · 基础规范词'], ['purple', 'SR 卡 · 高频规范词'], ['gold', 'SSR 卡 · 拔高规范词']];
    groups.forEach(([tier, label]) => {
      const list = CARDS.filter(c => c.tier === tier);
      html += '<div class="prod-sec-title">' + label + '（' + list.length + ' 张）</div>';
      list.forEach(c => {
        const rec = V5ST.review[c.word];
        let cls = '', txt = '未学';
        if(rec && rec.stage){
          if(rec.stage >= 10){ cls = 'mastered'; txt = '已掌握'; }
          else if(rec.dueAt <= now){ cls = 'due'; txt = '到期 · L' + rec.stage; }
          else { txt = '已学 · L' + rec.stage; }
        }
        html += '<div class="prod-card-row"><span class="prod-card-word">' + prodEsc(c.word) + '</span>'
          + '<span class="prod-card-def">' + prodEsc(c.def) + '</span>'
          + '<span class="prod-card-state ' + cls + '">' + txt + '</span></div>';
      });
    });
  }
  html += '<div class="prod-foot">申论规范词 · v5 · AGPL-3.0 · 全部内容离线保存在本机</div>';
  body.innerHTML = html;
}
function prodBackupPayload(){
  return JSON.stringify({ app: 'shenlun-cards', version: 5, exportedAt: new Date().toISOString(), state: V5ST }, null, 2);
}
function prodNormalizeState(raw){
  let s = raw && raw.state ? raw.state : raw;
  if(typeof s === 'string') s = JSON.parse(s);
  if(!s || typeof s !== 'object' || !s.daily) throw new Error('不是有效的进度备份');
  const today = v5DateStr(Date.now());
  const inv = { blue: 0, purple: 0, gold: 0 };
  ['blue','purple','gold'].forEach(t => {
    let n = Number(s.inventory && s.inventory[t]);
    inv[t] = Number.isFinite(n) ? Math.max(0, Math.min(99, Math.round(n))) : 0;
  });
  const out = {
    schemaVersion: 2,
    clockOffset: 0,
    daily: { lastAccrualDate: (s.daily && /^\d{4}-\d{2}-\d{2}$/.test(String(s.daily.lastAccrualDate))) ? String(s.daily.lastAccrualDate) : today,
             pending: Math.max(0, Math.min(3, Math.round(Number(s.daily && s.daily.pending) || 0))) },
    inventory: inv,
    openedHistory: { blue: [], purple: [], gold: [] },
    pendingLearn: Array.isArray(s.pendingLearn) ? s.pendingLearn.filter(w => typeof w === 'string' && V5_CARD_BY_WORD[w]).slice(0, 60) : [],
    review: {},
    dailyReview: { date: (s.dailyReview && /^\d{4}-\d{2}-\d{2}$/.test(String(s.dailyReview.date))) ? String(s.dailyReview.date) : today,
                   count: Math.max(0, Math.min(20, Math.round(Number(s.dailyReview && s.dailyReview.count) || 0))) },
    dailyLearn: { date: (s.dailyLearn && /^\d{4}-\d{2}-\d{2}$/.test(String(s.dailyLearn.date))) ? String(s.dailyLearn.date) : today,
                  count: Math.max(0, Math.min(5, Math.round(Number(s.dailyLearn && s.dailyLearn.count) || 0))) }
  };
  if(s.review && typeof s.review === 'object'){
    Object.keys(s.review).forEach(w => {
      const r = s.review[w];
      if(!V5_CARD_BY_WORD[w] || !r || typeof r !== 'object') return;
      const stage = Math.max(0, Math.min(10, Math.round(Number(r.stage) || 0)));
      const dueAt = Number(r.dueAt);
      out.review[w] = { stage, dueAt: Number.isFinite(dueAt) ? dueAt : Date.now() + 300000 };
    });
  }
  ['blue','purple','gold'].forEach(t => {
    const arr = s.openedHistory && Array.isArray(s.openedHistory[t]) ? s.openedHistory[t] : [];
    out.openedHistory[t] = arr.filter(p => p && Array.isArray(p.cards)).slice(-200).map((p, i) => ({
      packNo: Number(p.packNo) || (i + 1),
      cards: p.cards.filter(c => c && V5_CARD_BY_WORD[c.word]).map(c => V5_CARD_BY_WORD[c.word])
    })).filter(p => p.cards.length);
  });
  return out;
}
function prodRestoreFromText(text){
  let out;
  try{ out = prodNormalizeState(JSON.parse(String(text || '').trim())); }
  catch(e){ alert('恢复失败：' + (e && e.message ? e.message : '备份内容不是有效 JSON')); return; }
  if(!confirm('确定用这份备份覆盖当前进度吗？当前未备份的进度会丢失。')) return;
  V5ST = out;
  inventory.blue = V5ST.inventory.blue; inventory.purple = V5ST.inventory.purple; inventory.gold = V5ST.inventory.gold;
  ['blue','purple','gold'].forEach(t => { openedHistory[t] = V5ST.openedHistory[t] || []; });
  v5Save();
  location.reload();
}
function prodRenderData(){
  const { body } = prodModalEls();
  body.innerHTML = '<p class="prod-note">备份包含：卡包库存、每日领取、已抽词卡、待学习队列和艾宾浩斯复习记录。推荐先点“复制备份”保存到微信/备忘录，或“下载备份 JSON”存到本机。</p>'
    + '<textarea class="prod-text" id="prodBackupText" spellcheck="false" placeholder="点“生成备份”后这里会出现备份文本；也可以把之前的备份粘贴到这里再点“从文本恢复”"></textarea>'
    + '<div class="prod-actions">'
    + '<button class="prod-btn" id="prodGenBackup" type="button">生成备份</button>'
    + '<button class="prod-btn" id="prodCopyBackup" type="button">复制备份</button>'
    + '<button class="prod-btn ghost" id="prodDownloadBackup" type="button">下载备份 JSON</button>'
    + '<button class="prod-btn ghost" id="prodPickFile" type="button">选择备份文件</button>'
    + '<input type="file" id="prodFile" accept=".json,application/json,text/plain" style="display:none">'
    + '<button class="prod-btn danger" id="prodRestoreText" type="button">从文本恢复</button>'
    + '</div>'
    + '<div class="prod-foot">当前进度：已学 ' + v5LearnedCount() + '/300 · 待学习 ' + V5ST.pendingLearn.length + ' 张 · 存档只在本机，不上传网络。<br>申论规范词 · v5 · AGPL-3.0</div>';
  const ta = document.getElementById('prodBackupText');
  document.getElementById('prodGenBackup').addEventListener('click', () => { ta.value = prodBackupPayload(); ta.focus(); });
  document.getElementById('prodCopyBackup').addEventListener('click', () => {
    if(!ta.value.trim()) ta.value = prodBackupPayload();
    prodCopyText(ta.value).then(ok => v5Toast(ok ? '备份已复制，请粘贴到微信/备忘录保存' : '复制失败，请长按文本框全选复制'));
  });
  document.getElementById('prodDownloadBackup').addEventListener('click', () => {
    try{
      if(window.SlNative && typeof window.SlNative.saveFile === 'function'){
        const fn = '申论规范词_进度备份_' + v5DateStr(Date.now()) + '.json';
        const r = window.SlNative.saveFile(fn, prodBackupPayload());
        v5Toast(r ? ('备份已保存：' + r) : '保存失败，请改用“复制备份”');
        return;
      }
      const blob = new Blob([prodBackupPayload()], {type:'application/json'});
      const a = document.createElement('a');
      a.href = URL.createObjectURL(blob);
      a.download = '申论规范词_进度备份_' + v5DateStr(Date.now()) + '.json';
      document.body.appendChild(a); a.click(); a.remove();
      setTimeout(() => URL.revokeObjectURL(a.href), 1000);
      v5Toast('已生成备份文件；若设备不支持下载，请改用复制备份');
    }catch(e){ v5Toast('下载不可用，请改用“复制备份”'); }
  });
  document.getElementById('prodPickFile').addEventListener('click', () => document.getElementById('prodFile').click());
  document.getElementById('prodFile').addEventListener('change', ev => {
    const f = ev.target.files && ev.target.files[0];
    if(!f) return;
    const rd = new FileReader();
    rd.onload = () => { ta.value = String(rd.result || ''); v5Toast('已读入备份文件，请点“从文本恢复”'); };
    rd.onerror = () => alert('读取备份文件失败');
    rd.readAsText(f, 'utf-8');
  });
  document.getElementById('prodRestoreText').addEventListener('click', () => {
    if(!ta.value.trim()) ta.value = prodBackupPayload();
    prodRestoreFromText(ta.value);
  });
}
function prodBindEvents(){
  const close = document.getElementById('prodModalClose');
  const modal = document.getElementById('prodModal');
  if(close) close.addEventListener('click', prodCloseModal);
  if(modal) modal.addEventListener('click', e => { if(e.target === modal) prodCloseModal(); });
  document.addEventListener('keydown', e => { if(e.key === 'Escape' && modal && !modal.hidden) prodCloseModal(); });
  const body = document.getElementById('prodModalBody');
  if(body) body.addEventListener('click', e => {
    const tab = e.target.closest('[data-ptab]');
    if(tab){ prodDexTab = tab.dataset.ptab; prodRenderDex(); return; }
    const del = e.target.closest('[data-pdel]');
    if(del){
      const a = prodLoadCustom(); a.splice(Number(del.dataset.pdel), 1); prodSaveCustom(a); prodRenderDex(); return;
    }
    if(e.target && e.target.id === 'prodCustomAdd'){
      const w = (document.getElementById('prodCustomWord').value || '').trim();
      const d = (document.getElementById('prodCustomDef').value || '').trim();
      if(w.length < 2 || w.length > 12){ alert('规范词请填 2–12 个字'); return; }
      if(!d){ alert('请填写释义或用法'); return; }
      if(V5_CARD_BY_WORD[w] || prodLoadCustom().some(x => x.word === w)){ alert('“' + w + '”已经在核心词或我的词库中'); return; }
      const a = prodLoadCustom(); a.push({word:w, def:d}); prodSaveCustom(a); prodRenderDex();
      v5Toast('已加入我的词库');
    }
  });
  const dexBtn = document.getElementById('btnDex');
  if(dexBtn) dexBtn.addEventListener('click', () => { prodDexTab = 'core'; prodOpenModal('dex'); });
  const dataBtn = document.getElementById('btnData');
  if(dataBtn) dataBtn.addEventListener('click', () => prodOpenModal('data'));
}
window.slHandleBack = function(){
  const modal = document.getElementById('prodModal');
  if(modal && !modal.hidden){ prodCloseModal(); return true; }
  const rot = document.getElementById('rotateOverlay');
  if(rot && rot.classList.contains('open')){ const b = document.getElementById('rotateClose'); if(b) b.click(); return true; }
  const layer = document.getElementById('v5Layer');
  if(layer && layer.classList.contains('open')){ if(typeof v5CloseLayer === 'function') v5CloseLayer(); return true; }
  const rev = document.getElementById('reveal');
  if(rev && rev.classList.contains('open')){ const b = document.getElementById('revealBack'); if(b) b.click(); return true; }
  return false;
};
(function(){ try{ prodBindEvents(); }catch(e){} })();
"""
# 注入到最后一个 </script> 前，确保在 initV5 之后执行
idx = s.rfind("</script>")
assert idx > 0
s = s[:idx] + PROD_JS + "\n" + s[idx:]

# 额外收尾：去掉“演示”残留文案
s = s.replace("右上角“重置演示库存”", "右上角“重置进度”")
s = s.replace("重置演示库存", "重置进度")
s = s.replace("所有演示卡包都抽完了", "所有卡包都抽完了")
s = s.replace("v5 预览", "v5")

OUT.write_text(s, encoding="utf-8")
print("built", OUT, len(s))
