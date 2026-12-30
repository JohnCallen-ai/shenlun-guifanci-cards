'use strict';

const TIER_NAME = { blue: '蓝', purple: '紫', gold: '金' };
const DUP_DUST = { blue: 5, purple: 20, gold: 80 };
const SYNTH_COST = { blue: 25, purple: 120, gold: 400 };
const SAVE_KEY = 'shenlun_cards_save_v1';

let lib = null, terms = [], byId = {}, byRarity = { blue: [], purple: [], gold: [] }, expressions = [], domains = [];
let st = loadState();
let tab = 'draw';
let lastPack = [], packKind = 0;
let searchText = '', filterDomain = '', galleryLimit = 60;
let quiz = null, rw = null;
let modalId = null;

function loadState() {
  const def = { ink: 3, dust: 0, pity: 0, lastDailyDate: '', wishId: '', owned: [], earnDate: '', earnToday: 0, custom: [] };
  try {
    const raw = localStorage.getItem(SAVE_KEY);
    if (!raw) return def;
    const s = JSON.parse(raw);
    return Object.assign(def, s, { owned: Array.isArray(s.owned) ? s.owned : [], custom: Array.isArray(s.custom) ? s.custom : [] });
  } catch (e) { return def; }
}
function saveState() { try { localStorage.setItem(SAVE_KEY, JSON.stringify(st)); } catch (e) {} }
function today() {
  const d = new Date();
  return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
}
function esc(s) {
  return String(s == null ? '' : s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}
function rnd(arr) { return arr[Math.floor(Math.random() * arr.length)]; }
function toast(msg) {
  const el = document.getElementById('toast');
  el.textContent = msg;
  el.classList.add('show');
  clearTimeout(toast._t);
  toast._t = setTimeout(() => el.classList.remove('show'), 2200);
}
function owned(id) { return st.owned.includes(id); }
function isDailyAvailable() { return st.lastDailyDate !== today(); }

function initWithLibrary(data) {
  lib = data;
  terms = data.terms || [];
  expressions = data.expressions || [];
  byId = {};
  byRarity = { blue: [], purple: [], gold: [] };
  terms.forEach(t => { byId[t.id] = t; if (byRarity[t.rarity]) byRarity[t.rarity].push(t); });
  domains = Object.keys((data.meta && data.meta.domains) || {}).sort((a, b) => (data.meta.domains[b] || 0) - (data.meta.domains[a] || 0));
  render();
}

function renderStats() {
  const el = document.getElementById('stats');
  if (!el) return;
  const ownedCount = terms.filter(t => owned(t.id)).length;
  el.innerHTML =
    `<span class="stat">墨引 <b>${st.ink}</b></span>` +
    `<span class="stat">墨屑 <b>${st.dust}</b></span>` +
    `<span class="stat">金色保底 <b>${st.pity}/5</b></span>` +
    `<span class="stat">图鉴 <b>${ownedCount}/${terms.length}</b></span>`;
}

function render() {
  renderStats();
  document.querySelectorAll('#tabs .tab').forEach(b => b.classList.toggle('active', b.dataset.tab === tab));
  const view = document.getElementById('view');
  if (tab === 'draw') renderDraw(view);
  else if (tab === 'gallery') renderGallery(view);
  else if (tab === 'quiz') renderQuiz(view);
  else if (tab === 'rewrite') renderRewrite(view);
  else renderCustom(view);
}

/* ---------------- 抽卡 ---------------- */
function renderDraw(view) {
  const wish = st.wishId && byId[st.wishId] ? byId[st.wishId].term : '未设置';
  const dailyOk = isDailyAvailable();
  const domainOpts = ['<option value="">全部主题域</option>'].concat(domains.map(d => `<option value="${esc(d)}">${esc(d)}（${(lib.meta.domains || {})[d] || ''}）</option>`)).join('');
  view.innerHTML = `
    <section class="panel">
      <div class="row" style="justify-content:space-between">
        <div>
          <h2>卡包</h2>
          <div class="hint">每包 5 张 · 蓝 70% / 紫 25% / 金 5% · 每包至少 1 紫 · 连续 5 包未出金，下一包必金</div>
        </div>
        <div class="hint">今日心愿：<b>${esc(wish)}</b></div>
      </div>
      <div class="row" style="margin-top:10px">
        <button class="btn" data-act="draw" data-kind="1" ${dailyOk ? '' : 'disabled'}>${dailyOk ? '拆今日日课包（免费）' : '今日日课包已领'}</button>
        <select class="select" id="themeSel">${domainOpts}</select>
        <button class="btn ghost" data-act="draw" data-kind="2">主题包（1 墨引）</button>
        <button class="btn ghost" data-act="draw" data-kind="3">新词包（1 墨引，只出新增词）</button>
      </div>
      <div class="hint" style="margin-top:8px">重复卡自动转墨屑：蓝 5 / 紫 20 / 金 80。主题包严格限定所选主题域；新词包只出 1063 张新增词卡。</div>
    </section>
    <section class="panel">
      <div class="row" style="justify-content:space-between">
        <h2>本次拆包</h2>
        ${lastPack.length ? '<button class="btn small ghost" data-act="clearpack">收起</button>' : ''}
      </div>
      <div id="packArea">${lastPack.length ? packHTML(lastPack) : '<div class="pack-empty">还没有拆包。先领今日日课包，或消耗 1 墨引开主题包 / 新词包。</div>'}</div>
    </section>`;
}

function packHTML(pack) {
  return `<div class="pack-row">` + pack.map((c, i) =>
    `<div class="card ${c.rarity}" data-act="detail" data-id="${esc(c.id)}" style="animation-delay:${i * 70}ms">
      ${c.isNew ? '<span class="badge">新</span>' : `<span class="badge owned">墨屑+${c.dust}</span>`}
      <span class="tier">${TIER_NAME[c.rarity]}卡</span>
      <span class="term">${esc(c.term)}</span>
      <span class="dom">${esc(c.domain || '')}</span>
    </div>`).join('') + `</div>`;
}

function makePackItem(t) {
  const item = Object.assign({}, t, { isNew: false, dust: 0 });
  if (owned(t.id)) { item.dust = DUP_DUST[t.rarity]; st.dust += item.dust; }
  else { item.isNew = true; st.owned.push(t.id); }
  return item;
}

function drawPack(kind, domain) {
  let base = terms, strict = false;
  if (kind === 3) {
    const np = terms.filter(t => t.source_type === 'curated' || t.source_type === 'firefly');
    if (np.length >= 12) { base = np; strict = true; }
  } else if (kind === 2 && domain) {
    const dp = terms.filter(t => t.domain === domain);
    if (dp.length >= 12) { base = dp; strict = true; }
  }
  const pools = {
    blue: base.filter(t => t.rarity === 'blue'),
    purple: base.filter(t => t.rarity === 'purple'),
    gold: base.filter(t => t.rarity === 'gold')
  };
  if (!strict) ['blue', 'purple', 'gold'].forEach(r => { if (!pools[r].length) pools[r] = byRarity[r]; });
  const res = [];
  let forceGold = st.pity >= 5, gotGold = false, gotPP = false;
  const used = new Set();
  const pick = pool => {
    const avail = pool.filter(t => !used.has(t.term));
    return rnd(avail.length ? avail : pool);
  };
  for (let i = 0; i < 5; i++) {
    let r;
    if (forceGold && i === 4) r = 'gold';
    else { const v = Math.random(); r = v < 0.70 ? 'blue' : (v < 0.95 ? 'purple' : 'gold'); }
    let pool = pools[r];
    if (strict && !pool.length) {
      if (pools.purple.length) { r = 'purple'; pool = pools.purple; }
      else if (pools.blue.length) { r = 'blue'; pool = pools.blue; }
      else pool = byRarity[r];
    }
    if (r === 'gold' && !gotGold && st.wishId) {
      const w = byId[st.wishId];
      if (w && w.rarity === 'gold' && !owned(w.id) && !used.has(w.term) && Math.random() < 0.5) {
        used.add(w.term); gotGold = true; gotPP = true; res.push(makePackItem(w)); continue;
      }
    }
    const t = pick(pool);
    used.add(t.term);
    if (t.rarity === 'gold') gotGold = true;
    if (t.rarity !== 'blue') gotPP = true;
    res.push(makePackItem(t));
  }
  if (!gotPP) {
    const last = res.pop();
    if (last.isNew) st.owned = st.owned.filter(id => id !== last.id);
    else st.dust -= last.dust;
    used.delete(last.term);
    const pp = pools.purple.length ? pools.purple : byRarity.purple;
    const p = pick(pp);
    res.push(makePackItem(p));
  }
  if (gotGold) st.pity = 0; else if (st.pity < 5) st.pity++;
  saveState();
  return res;
}

function doDraw(kind) {
  if (kind === 1) {
    if (!isDailyAvailable()) { toast('今日日课包已领，明日再来。'); return; }
    st.lastDailyDate = today();
  } else {
    if (st.ink < 1) { toast('墨引不足，去「词义速配」或「材料改写」答题赚取。'); return; }
    st.ink--;
  }
  let domain = '';
  if (kind === 2) { const el = document.getElementById('themeSel'); domain = el ? el.value : ''; }
  packKind = kind;
  lastPack = drawPack(kind, domain);
  saveState();
  render();
}

/* ---------------- 图鉴 ---------------- */
function renderGallery(view) {
  const q = searchText.trim().toLowerCase();
  let list = terms;
  if (filterDomain) list = list.filter(t => t.domain === filterDomain);
  if (q) list = list.filter(t => (t.term || '').toLowerCase().includes(q) || (t.definition || '').toLowerCase().includes(q) || (t.material || '').toLowerCase().includes(q));
  const total = list.length;
  const shown = list.slice(0, galleryLimit);
  const domOpts = ['<option value="">全部主题域</option>'].concat(domains.map(d => `<option value="${esc(d)}" ${d === filterDomain ? 'selected' : ''}>${esc(d)}</option>`)).join('');
  view.innerHTML = `
    <section class="panel">
      <div class="row" style="justify-content:space-between">
        <h2>词卡图鉴 <span class="hint">（${terms.filter(t => owned(t.id)).length}/${terms.length}）</span></h2>
        <div class="hint">点击任意词卡查看释义、出处与合成</div>
      </div>
      <div class="row" style="margin-top:8px">
        <input type="text" id="searchInput" placeholder="搜索规范词 / 释义 / 材料" value="${esc(searchText)}" style="flex:1;min-width:180px">
        <select class="select" id="domainFilter">${domOpts}</select>
      </div>
      <div class="hint" style="margin-top:6px">当前筛选：${total} 张</div>
      <div class="gallery-grid">${shown.map(cardHTML).join('')}</div>
      ${shown.length < total ? '<div style="text-align:center;margin-top:12px"><button class="btn ghost small" data-act="more">加载更多（还有 ' + (total - shown.length) + ' 张）</button></div>' : ''}
    </section>`;
}

function cardHTML(t) {
  const has = owned(t.id);
  return `<div class="card ${t.rarity} ${has ? '' : 'locked'}" data-act="detail" data-id="${esc(t.id)}">
    ${has ? '' : '<span class="badge owned">未拥有</span>'}
    <span class="tier">${TIER_NAME[t.rarity]}卡</span>
    <span class="term">${has ? esc(t.term) : '？？？'}</span>
    <span class="dom">${esc(t.domain || '')}</span>
  </div>`;
}

/* ---------------- 词义速配 ---------------- */
function newQuiz() {
  let pool = terms.filter(t => t.definition && t.definition.length >= 8 && t.definition.length <= 90).concat(st.custom.filter(t => t.definition && t.definition.length >= 8));
  if (pool.length < 4) pool = terms.slice();
  const t = rnd(pool);
  const useMaterial = t.material && t.material.length >= 8 && Math.random() < 0.5;
  const question = useMaterial ? '材料：\n' + t.material : '释义：\n' + t.definition;
  const opts = [t];
  const same = pool.filter(x => x.domain === t.domain && x.term !== t.term);
  let guard = 0;
  while (opts.length < 4 && guard++ < 200) {
    const c = rnd(same.length >= 3 ? same : pool);
    if (!opts.some(x => x.term === c.term)) opts.push(c);
  }
  guard = 0;
  while (opts.length < 4 && guard++ < 200) { const c = rnd(pool); if (!opts.some(x => x.term === c.term)) opts.push(c); }
  for (let i = opts.length - 1; i > 0; i--) { const j = Math.floor(Math.random() * (i + 1)); [opts[i], opts[j]] = [opts[j], opts[i]]; }
  quiz = { term: t, question, options: opts, answer: opts.findIndex(x => x.term === t.term), selected: -1, feedback: '', ok: false };
}
function renderQuiz(view) {
  if (!quiz) newQuiz();
  const earnedToday = st.earnDate === today() ? st.earnToday : 0;
  view.innerHTML = `
    <section class="panel">
      <div class="row" style="justify-content:space-between">
        <h2>词义速配</h2>
        <span class="hint">今日答题奖励：${earnedToday}/5 墨引</span>
      </div>
      <div class="hint">看材料或释义，选出最贴切的规范词。答对 +1 墨引（每日上限 5）。</div>
      <div class="quiz-q">${esc(quiz.question)}</div>
      ${quiz.options.map((o, i) => {
        let cls = 'opt';
        if (quiz.selected >= 0) {
          if (i === quiz.answer) cls += ' right';
          else if (i === quiz.selected) cls += ' wrong';
          else cls += ' dim';
        }
        return `<button class="${cls}" data-act="quizAns" data-idx="${i}">${'ABCD'[i]}. ${esc(o.term)}</button>`;
      }).join('')}
      ${quiz.selected >= 0 ? `<div class="feedback ${quiz.ok ? 'ok' : 'bad'}">${esc(quiz.feedback)}</div>
        <div style="margin-top:10px"><button class="btn" data-act="quizNext">下一题</button></div>` : ''}
    </section>`;
}
function answerQuiz(idx) {
  if (!quiz || quiz.selected >= 0) return;
  quiz.selected = idx;
  if (idx === quiz.answer) {
    quiz.ok = true;
    quiz.feedback = rewardInk() ? '答对了！+1 墨引' : '答对了！今日学习奖励已达上限（5/5）';
  } else {
    quiz.ok = false;
    quiz.feedback = '答错了，正确答案是「' + quiz.term.term + '」。';
  }
  render();
}

/* ---------------- 材料改写 ---------------- */
function newRewrite() {
  const valid = expressions.filter(e => e.expressions && e.expressions.length >= 1 && e.material && e.material.length >= 8);
  const e = rnd(valid);
  const correct = e.expressions[0];
  const opts = [correct];
  const same = valid.filter(x => x.category === e.category);
  let guard = 0;
  while (opts.length < 4 && guard++ < 500) {
    const ex = rnd(same).expressions[0];
    if (ex !== correct && !opts.includes(ex) && ex.length <= 12) opts.push(ex);
  }
  guard = 0;
  while (opts.length < 4 && guard++ < 1000) {
    const ex = rnd(valid).expressions[0];
    if (!opts.includes(ex) && ex.length <= 12) opts.push(ex);
  }
  while (opts.length < 4) opts.push('规范表达' + (opts.length + 1));
  for (let i = opts.length - 1; i > 0; i--) { const j = Math.floor(Math.random() * (i + 1)); [opts[i], opts[j]] = [opts[j], opts[i]]; }
  rw = { expr: e, options: opts, answer: opts.indexOf(correct), selected: -1, feedback: '', ok: false };
}
function renderRewrite(view) {
  if (!rw) newRewrite();
  const earnedToday = st.earnDate === today() ? st.earnToday : 0;
  view.innerHTML = `
    <section class="panel">
      <div class="row" style="justify-content:space-between">
        <h2>材料改写</h2>
        <span class="hint">今日答题奖励：${earnedToday}/5 墨引</span>
      </div>
      <div class="hint">把口语化材料改写成申论规范表达。答对 +1 墨引（每日上限 5）。</div>
      <div class="rw-q">${esc(rw.expr.material)}</div>
      ${rw.options.map((o, i) => {
        let cls = 'opt';
        if (rw.selected >= 0) {
          if (i === rw.answer) cls += ' right';
          else if (i === rw.selected) cls += ' wrong';
          else cls += ' dim';
        }
        return `<button class="${cls}" data-act="rwAns" data-idx="${i}">${'ABCD'[i]}. ${esc(o)}</button>`;
      }).join('')}
      ${rw.selected >= 0 ? `<div class="feedback ${rw.ok ? 'ok' : 'bad'}">${esc(rw.feedback)}</div>
        <div style="margin-top:10px"><button class="btn" data-act="rwNext">下一题</button></div>` : ''}
    </section>`;
}
function answerRewrite(idx) {
  if (!rw || rw.selected >= 0) return;
  rw.selected = idx;
  if (idx === rw.answer) {
    rw.ok = true;
    rw.feedback = rewardInk() ? '答对了！+1 墨引' : '答对了！今日学习奖励已达上限（5/5）';
  } else {
    rw.ok = false;
    rw.feedback = '答错了，正确表达是「' + rw.options[rw.answer] + '」。';
  }
  render();
}

function rewardInk() {
  if (st.earnDate !== today()) { st.earnDate = today(); st.earnToday = 0; }
  if (st.earnToday >= 5) return false;
  st.earnToday++;
  st.ink++;
  saveState();
  return true;
}

/* ---------------- 我的词库 ---------------- */
function renderCustom(view) {
  const domOpts = domains.concat(['其他']).map(d => `<option value="${esc(d)}">${esc(d)}</option>`).join('');
  view.innerHTML = `
    <section class="panel">
      <h2>添加自定义词</h2>
      <div class="hint">自定义词独立于官方 1795 张卡池，不影响官方图鉴与保底；会进入「词义速配」题库。</div>
      <div class="form-grid" style="margin-top:8px">
        <input type="text" id="cTerm" placeholder="规范词（2–12字，必填）">
        <select class="select" id="cDomain">${domOpts}</select>
        <input class="full" type="text" id="cDef" placeholder="释义（必填）">
        <input class="full" type="text" id="cScene" placeholder="适用题型（默认：概括题、对策题、大作文）">
        <input class="full" type="text" id="cExample" placeholder="示例 / 材料（选填）">
      </div>
      <div style="margin-top:10px"><button class="btn" data-act="addCustom">加入我的词库</button></div>
    </section>
    <section class="panel">
      <h2>批量导入</h2>
      <div class="hint">每行一条：规范词 | 释义 | 适用题型 | 主题域 | 示例。支持竖线、全角竖线、制表符、逗号分隔；首行表头会自动跳过。</div>
      <textarea id="batchText" rows="5" placeholder="示例：&#10;产业协同 | 上下游企业分工合作、形成完整链条 | 概括题、大作文 | 经济发展 | 补链强链" style="margin-top:8px"></textarea>
      <div class="row" style="margin-top:8px">
        <button class="btn ghost" data-act="batchImport">导入粘贴内容</button>
        <button class="btn ghost" data-act="exportLib">导出我的词库 JSON</button>
        <button class="btn ghost" data-act="importLib">导入我的词库 JSON</button>
        <button class="btn ghost" data-act="exportSave">备份进度</button>
        <button class="btn ghost" data-act="importSave">恢复进度</button>
      </div>
    </section>
    <section class="panel">
      <h2>我的词库（${st.custom.length} 条）</h2>
      ${st.custom.length ? st.custom.map(t => `<div class="custom-item">
        <div><b>${esc(t.term)}</b> <span class="hint">· ${esc(t.domain || '综合')}</span><div class="hint">${esc(t.definition)}</div></div>
        <button class="btn small warn" data-act="delCustom" data-id="${esc(t.id)}">删除</button>
      </div>`).join('') : '<div class="pack-empty">还没有自定义词。可以手动添加，也可以批量粘贴或导入 JSON。</div>'}
    </section>`;
}

function addCustom(term, def, scene, domain, example) {
  term = (term || '').trim(); def = (def || '').trim();
  if (term.length < 2) return '规范词不能为空且至少2字';
  if (term.length > 12) return '规范词过长';
  if (def.length < 2) return '释义不能为空';
  if (terms.some(t => t.term === term) || st.custom.some(t => t.term === term)) return '词条已存在（官方库或我的词库）：' + term;
  const id = 'u_' + Date.now().toString(36) + Math.floor(Math.random() * 1e6).toString(36);
  st.custom.push({
    id, term, definition: def,
    scene: (scene || '').trim() || '概括题、对策题、大作文',
    domain: (domain || '').trim() || '综合',
    example: (example || '').trim(), material: (example || '').trim(),
    source: '我的词库', source_type: 'custom', rarity: 'blue', difficulty: 1, count: 0
  });
  saveState();
  return '';
}

function parseCsvLine(line) {
  const cells = []; let cur = '', inQ = false;
  for (let i = 0; i < line.length; i++) {
    const ch = line[i];
    if (inQ) {
      if (ch === '"') { if (line[i + 1] === '"') { cur += '"'; i++; } else inQ = false; }
      else cur += ch;
    } else if (ch === '"') inQ = true;
    else if (ch === ',') { cells.push(cur); cur = ''; }
    else cur += ch;
  }
  cells.push(cur);
  return cells;
}

function importBatch(text) {
  const lines = String(text || '').split(/\r?\n/).map(l => l.trim()).filter(Boolean);
  if (!lines.length) return '没有可导入的内容';
  let rows = lines.map(line => {
    let cells;
    if (line.includes('|')) cells = line.split('|');
    else if (line.includes('｜')) cells = line.split('｜');
    else if (line.includes('\t')) cells = line.split('\t');
    else cells = parseCsvLine(line);
    return cells.map(c => c.trim());
  });
  if (rows.length && /^(规范词|词条|term|名称)$/i.test(rows[0][0])) rows.shift();
  let ok = 0, fail = 0; const errs = [];
  rows.forEach((r, i) => {
    const err = addCustom(r[0], r[1], r[2], r[3], r[4]);
    if (!err) ok++; else { fail++; if (errs.length < 3) errs.push('第' + (i + 1) + '条：' + err); }
  });
  saveState();
  return `成功 ${ok} 条，失败 ${fail} 条` + (errs.length ? '（' + errs.join('；') + '）' : '');
}

function download(filename, content) {
  const blob = new Blob([content], { type: 'application/json;charset=utf-8' });
  const a = document.createElement('a');
  a.href = URL.createObjectURL(blob);
  a.download = filename;
  document.body.appendChild(a); a.click();
  setTimeout(() => { URL.revokeObjectURL(a.href); a.remove(); }, 400);
}

/* ---------------- 详情弹层 ---------------- */
function openDetail(id) {
  const t = byId[id] || st.custom.find(x => x.id === id);
  if (!t) return;
  modalId = id;
  const has = owned(t.id);
  const isCustom = t.source_type === 'custom';
  const canSynth = !has && !isCustom && st.dust >= SYNTH_COST[t.rarity];
  const isWish = st.wishId === t.id;
  document.getElementById('modalBody').innerHTML = `
    <span class="detail-tier">${TIER_NAME[t.rarity] || '蓝'}卡 · ${esc(t.domain || '综合')}</span>
    <h2 class="detail-term">${esc(t.term)}</h2>
    <div class="detail-field"><b>释义：</b>${esc(t.definition || '（无）')}</div>
    ${t.material ? `<div class="detail-field"><b>材料 / 示例：</b>${esc(t.material)}</div>` : ''}
    ${t.example && t.example !== t.material ? `<div class="detail-field"><b>示例：</b>${esc(t.example)}</div>` : ''}
    ${t.scene ? `<div class="detail-field"><b>适用题型：</b>${esc(t.scene)}</div>` : ''}
    ${t.source && !isCustom ? `<div class="detail-field"><b>来源：</b>${esc(t.source)}</div>` : ''}
    <div class="detail-field"><b>状态：</b>${has ? '已拥有' : '未拥有'}${t.rarity === 'gold' && !isCustom ? ` · 合成需 ${SYNTH_COST.gold} 墨屑` : ''}</div>
    <div class="row" style="margin-top:14px">
      ${!has && t.rarity === 'gold' && !isCustom ? `<button class="btn ${isWish ? 'ghost' : ''}" data-act="setwish" data-id="${esc(t.id)}">${isWish ? '已设为今日心愿' : '设为今日心愿'}</button>` : ''}
      ${canSynth ? `<button class="btn" data-act="synth" data-id="${esc(t.id)}">合成（${SYNTH_COST[t.rarity]} 墨屑）</button>` : ''}
      <button class="btn ghost" data-act="closeModal">关闭</button>
    </div>`;
  document.getElementById('modal').classList.remove('hidden');
}

function closeModal() { document.getElementById('modal').classList.add('hidden'); modalId = null; }

/* ---------------- 事件委托 ---------------- */
document.addEventListener('click', e => {
  const tabBtn = e.target.closest('#tabs .tab');
  if (tabBtn) { tab = tabBtn.dataset.tab; render(); return; }
  const el = e.target.closest('[data-act]');
  if (!el) return;
  const act = el.dataset.act;
  if (act === 'draw') { doDraw(parseInt(el.dataset.kind, 10)); }
  else if (act === 'clearpack') { lastPack = []; render(); }
  else if (act === 'detail') { openDetail(el.dataset.id); }
  else if (act === 'more') { galleryLimit += 60; render(); }
  else if (act === 'quizAns') { answerQuiz(parseInt(el.dataset.idx, 10)); }
  else if (act === 'quizNext') { quiz = null; render(); }
  else if (act === 'rwAns') { answerRewrite(parseInt(el.dataset.idx, 10)); }
  else if (act === 'rwNext') { rw = null; render(); }
  else if (act === 'addCustom') {
    const err = addCustom(document.getElementById('cTerm').value, document.getElementById('cDef').value,
      document.getElementById('cScene').value, document.getElementById('cDomain').value, document.getElementById('cExample').value);
    if (err) toast(err); else { toast('已加入「我的词库」'); render(); }
  }
  else if (act === 'batchImport') { toast(importBatch(document.getElementById('batchText').value)); render(); }
  else if (act === 'delCustom') {
    st.custom = st.custom.filter(t => t.id !== el.dataset.id); saveState(); render(); toast('已删除');
  }
  else if (act === 'exportLib') { download('我的词库-' + today() + '.json', JSON.stringify({ custom: st.custom }, null, 2)); toast('已导出我的词库'); }
  else if (act === 'importLib') { document.getElementById('fileLib').click(); }
  else if (act === 'exportSave') { download('申论规范词进度-' + today() + '.json', JSON.stringify(st, null, 2)); toast('已备份进度'); }
  else if (act === 'importSave') { document.getElementById('fileSave').click(); }
  else if (act === 'closeModal') { closeModal(); }
  else if (act === 'setwish') {
    st.wishId = el.dataset.id; saveState(); toast('已设为今日心愿');
    if (!document.getElementById('modal').classList.contains('hidden')) openDetail(el.dataset.id);
    if (tab === 'draw') render();
  }
  else if (act === 'synth') {
    const t = byId[el.dataset.id];
    if (!t) return;
    const cost = SYNTH_COST[t.rarity];
    if (st.dust < cost) { toast('墨屑不足'); return; }
    st.dust -= cost; st.owned.push(t.id); saveState(); closeModal(); render(); toast('合成成功：' + t.term);
  }
});

document.addEventListener('input', e => {
  if (e.target.id === 'searchInput') { searchText = e.target.value; galleryLimit = 60; render(); const inp = document.getElementById('searchInput'); if (inp) { inp.focus(); inp.setSelectionRange(inp.value.length, inp.value.length); } }
});
document.addEventListener('change', e => {
  if (e.target.id === 'domainFilter') { filterDomain = e.target.value; galleryLimit = 60; render(); }
});

document.getElementById('fileLib').addEventListener('change', e => {
  const f = e.target.files[0]; if (!f) return;
  const rd = new FileReader();
  rd.onload = () => {
    try {
      const data = JSON.parse(rd.result);
      const arr = Array.isArray(data) ? data : (Array.isArray(data.custom) ? data.custom : []);
      let ok = 0, fail = 0;
      arr.forEach(x => {
        if (!x || !x.term) { fail++; return; }
        const err = addCustom(x.term, x.definition || x.def || '', x.scene, x.domain, x.example || x.material || '');
        if (err) fail++; else ok++;
      });
      toast(`导入完成：成功 ${ok} 条，失败 ${fail} 条`); render();
    } catch (err) { toast('导入失败：JSON 格式不正确'); }
    e.target.value = '';
  };
  rd.readAsText(f, 'utf-8');
});

document.getElementById('fileSave').addEventListener('change', e => {
  const f = e.target.files[0]; if (!f) return;
  const rd = new FileReader();
  rd.onload = () => {
    try {
      const s = JSON.parse(rd.result);
      if (!s || typeof s !== 'object' || !Array.isArray(s.owned)) throw new Error('bad');
      st = Object.assign({ ink: 3, dust: 0, pity: 0, lastDailyDate: '', wishId: '', owned: [], earnDate: '', earnToday: 0, custom: [] }, s);
      saveState(); lastPack = []; quiz = null; rw = null; render(); toast('进度已恢复');
    } catch (err) { toast('恢复失败：备份文件格式不正确'); }
    e.target.value = '';
  };
  rd.readAsText(f, 'utf-8');
});

document.getElementById('modal').addEventListener('click', e => { if (e.target.id === 'modal') closeModal(); });

fetch('library.json', { cache: 'no-store' })
  .then(r => { if (!r.ok) throw new Error('HTTP ' + r.status); return r.json(); })
  .then(initWithLibrary)
  .catch(err => {
    document.getElementById('view').innerHTML = `<section class="panel"><h2>词库加载失败</h2><div class="hint">${esc(err && err.message)}。请确认通过应用服务访问（命令行可运行 python3 server.py 8787）。</div></section>`;
  });
