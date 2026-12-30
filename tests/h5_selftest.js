const fs = require('fs');
const vm = require('vm');
const path = require('path');

const base = path.resolve(__dirname, '..');
const appJs = fs.readFileSync(path.join(base, 'fpk/com.shenlun.cards/app/ui/app.js'), 'utf8');
const libJson = JSON.parse(fs.readFileSync(path.join(base, 'data/library.json'), 'utf8'));

const store = {};
function mkEl() {
  return {
    innerHTML: '', textContent: '', value: '', dataset: {}, files: [], style: {},
    classList: { add(){}, remove(){}, contains(){ return false; }, toggle(){} },
    addEventListener(){}, click(){}, focus(){}, setSelectionRange(){},
    appendChild(){}, remove(){}
  };
}
const els = {};
const document = {
  getElementById(id) { if (!els[id]) els[id] = mkEl(); return els[id]; },
  querySelectorAll() { return []; },
  addEventListener() {},
  createElement() { return mkEl(); },
  body: { appendChild(){} }
};
const localStorage = {
  getItem(k) { return Object.prototype.hasOwnProperty.call(store, k) ? store[k] : null; },
  setItem(k, v) { store[k] = String(v); }
};
const sandbox = {
  console, setTimeout, clearTimeout,
  document, localStorage,
  fetch: () => Promise.resolve({ ok: true, json: () => Promise.resolve(libJson) }),
  Blob: function(){}, URL: { createObjectURL(){ return ''; }, revokeObjectURL(){} },
  FileReader: function(){ this.readAsText = function(){}; }
};
sandbox.globalThis = sandbox;
const ctx = vm.createContext(sandbox);
vm.runInContext(appJs, ctx, { filename: 'app.js' });

setTimeout(() => {
  const test = `
    (function(){
      const out = [];
      function ok(name, cond, extra){ out.push((cond ? 'PASS ' : 'FAIL ') + name + (extra ? ' :: ' + extra : '')); }
      ok('library 1795 terms', terms.length === 1795, terms.length);
      ok('library 709 expressions', expressions.length === 709, expressions.length);
      ok('12 domains', domains.length === 12, domains.join(','));
      // 1) normal pack
      const p1 = drawPack(1, '');
      ok('pack has 5 cards', p1.length === 5);
      ok('pack at least one purple/gold', p1.some(c => c.rarity !== 'blue'));
      ok('pack new owned counted', st.owned.length === new Set(st.owned).size && st.owned.length >= 5);
      // 2) pity gold
      st.pity = 5; st.ink = 99; st.dust = 0; st.wishId = '';
      const p2 = drawPack(1, '');
      ok('pity forces gold', p2.some(c => c.rarity === 'gold'));
      ok('pity resets after gold', st.pity === 0);
      // 3) theme strict
      st.pity = 0;
      const p3 = drawPack(2, '思想认识');
      ok('theme pack stays in domain', p3.every(c => c.domain === '思想认识'), p3.map(c => c.domain).join(','));
      // 4) new pack strict
      const p4 = drawPack(3, '');
      ok('new pack only curated/firefly', p4.every(c => c.source_type === 'curated' || c.source_type === 'firefly'), p4.map(c => c.source_type).join(','));
      // 5) custom add validation & dedup & batch
      ok('custom rejects short term', addCustom('短', '释义', '', '', '') !== '');
      ok('custom rejects dup official', addCustom(terms[0].term, '释义', '', '', '') !== '');
      ok('custom add ok', addCustom('测试规范词A', '这是测试释义内容', '概括题', '综合', '示例') === '');
      ok('custom dup self rejected', addCustom('测试规范词A', '这是测试释义内容', '', '', '') !== '');
      const msg = importBatch('规范词|释义|适用题型|主题域|示例\\n批量词甲|批量释义甲|概括题|经济发展|例甲\\n批量词乙|批量释义乙');
      ok('batch import 2 ok', msg.indexOf('成功 2 条') === 0, msg);
      // 6) reward cap 5
      st.ink = 0; st.earnDate = ''; st.earnToday = 0;
      let got = 0;
      for (let i = 0; i < 7; i++) if (rewardInk()) got++;
      ok('reward cap 5', got === 5 && st.ink === 5, got + '/' + st.ink);
      // 7) quiz & rewrite instantiate
      newQuiz();
      ok('quiz 4 options', quiz && quiz.options.length === 4 && quiz.answer >= 0);
      const before = st.ink; st.earnDate = today(); st.earnToday = 0;
      answerQuiz(quiz.answer);
      ok('quiz correct rewards ink', st.ink === before + 1, quiz.feedback);
      newRewrite();
      ok('rewrite 4 options', rw && rw.options.length === 4 && rw.answer >= 0);
      const before2 = st.ink;
      answerRewrite(rw.answer);
      ok('rewrite correct rewards ink', st.ink === before2 + 1, rw.feedback);
      // 8) detail modal render for owned/unowned
      openDetail(terms[0].id);
      ok('detail modal renders term', document.getElementById('modalBody').innerHTML.indexOf(terms[0].term) >= 0);
      // 9) save roundtrip
      const raw = localStorage.getItem(SAVE_KEY);
      ok('state saved to localStorage', raw && JSON.parse(raw).custom.length === 3);
      ok('state custom count 3', st.custom.length === 3, st.custom.length);
      return out.join('\\n');
    })()
  `;
  const res = vm.runInContext(test, ctx);
  console.log(res);
  const fails = res.split('\n').filter(x => x.startsWith('FAIL'));
  console.log('SUMMARY pass=' + res.split('\n').filter(x => x.startsWith('PASS')).length + ' fail=' + fails.length);
  process.exit(fails.length ? 1 : 0);
}, 200);
