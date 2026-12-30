package com.shenlun.cards;

import android.content.Context;
import android.content.SharedPreferences;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.LinearGradient;
import android.graphics.Paint;
import android.graphics.RectF;
import android.graphics.Shader;
import android.graphics.Typeface;
import android.os.Handler;
import android.os.Looper;
import android.view.MotionEvent;
import android.view.View;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.text.SimpleDateFormat;
import java.util.ArrayList;
import java.util.Collections;
import java.util.Date;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Random;

public class GameView extends View implements Runnable, android.content.DialogInterface.OnClickListener {
    static class Term {
        String id = "", term = "", definition = "", scene = "", domain = "", source = "", source_type = "", date = "";
        int count = 0;
        String material = "", example = "", rarity = "blue";
        int difficulty = 1;
    }
    static class Expr {
        String id = "", category = "", domain = "", material = "";
        List<String> expressions = new ArrayList<String>();
    }
    static class PackItem {
        Term term; boolean isNew; int dust;
    }
    static class Hot {
        float l, t, r, b; String action, arg;
        Hot(float l, float t, float r, float b, String a, String g) { this.l = l; this.t = t; this.r = r; this.b = b; action = a; arg = g; }
        boolean hit(float x, float y) { return x >= l && x <= r && y >= t && y <= b; }
    }

    final float W = 1080f;
    float H = 1620f, scale = 1f, offX = 0f;
    MainActivity act;
    Handler handler = new Handler(Looper.getMainLooper());
    Random rng = new Random();

    // colors
    final int PAPER = Color.rgb(244, 237, 222);
    final int PAPER_LINE = Color.argb(18, 120, 100, 80);
    final int INK = Color.rgb(17, 43, 38);
    final int INK2 = Color.rgb(23, 67, 58);
    final int TEAL = Color.rgb(42, 127, 108);
    final int GOLD = Color.rgb(190, 145, 62);
    final int PURPLE = Color.rgb(112, 86, 164);
    final int BLUE = Color.rgb(56, 119, 153);
    final int RED = Color.rgb(180, 58, 50);
    final int CREAM = Color.rgb(250, 243, 221);
    final int MUTED = Color.rgb(110, 93, 70);

    Typeface BOLD = Typeface.create("sans-serif", Typeface.BOLD);
    Typeface REG = Typeface.create("sans-serif", Typeface.NORMAL);

    // data
    List<Term> official = new ArrayList<Term>();
    Map<String, Term> byId = new HashMap<String, Term>();
    Map<String, Term> byTerm = new HashMap<String, Term>();
    Map<String, List<Term>> byRarity = new HashMap<String, List<Term>>();
    List<Expr> expressions = new ArrayList<Expr>();

    static class GameState {
        int ink = 3, dust = 0, pity = 0;
        String lastDailyDate = "", wishId = "", earnDate = "";
        int earnToday = 0;
        List<String> owned = new ArrayList<String>();
        List<Term> custom = new ArrayList<Term>();
    }
    GameState st = new GameState();

    // ui state
    int tab = 0;
    List<Hot> hots = new ArrayList<Hot>();
    List<Hot> detailHots = new ArrayList<Hot>();

    // draw
    List<PackItem> lastPack = new ArrayList<PackItem>();
    int revealCount = 0, packKind = 0;
    String statusMsg = "";
    boolean resultDragging = false, resultMoved = false;
    float resultDownX = 0, resultStartScroll = 0, resultScroll = 0, resultMaxScroll = 0;
    float resultTouchY0 = 0, resultTouchY1 = 0;
    boolean useGridView = false;

    // collection
    int colPage = 0;
    String colRarity = "all", search = "";

    // quiz
    Term quizTerm = null;
    String quizQ = "";
    List<Term> quizOpts = new ArrayList<Term>();
    int quizAns = -1, quizSel = -1;
    String quizFb = "";

    // rewrite
    Expr rwExpr = null;
    List<String> rwOpts = new ArrayList<String>();
    int rwAns = -1, rwSel = -1;
    String rwFb = "";

    // detail
    Term detailTerm = null;
    float detailTop = 120, detailBottom = 1500;

    // my words
    int myPage = 0;

    String[] pendingDomains = null;

    public void run() {
        if (revealCount < lastPack.size()) {
            revealCount++;
            invalidate();
            handler.postDelayed(this, 130);
        } else {
            statusMsg = "";
            invalidate();
        }
    }

    public void onClick(android.content.DialogInterface d, int which) {
        if (pendingDomains != null && which >= 0 && which < pendingDomains.length) {
            doDraw(2, "全部".equals(pendingDomains[which]) ? "" : pendingDomains[which]);
        }
    }

    public GameView(Context context) {
        super(context);
        act = (MainActivity) context;
        setFocusable(true);
        setBackgroundColor(PAPER);
    }

    public void start() {
        loadLibrary();
        loadState();
        newQuiz();
        newRewrite();
        invalidate();
    }

    public void shutdown() {
        handler.removeCallbacks(this);
    }

    // ---------- data loading ----------
    void loadLibrary() {
        try {
            InputStream in = act.getAssets().open("library.json");
            ByteArrayOutputStream bos = new ByteArrayOutputStream();
            byte[] buf = new byte[8192];
            int n;
            while ((n = in.read(buf)) > 0) bos.write(buf, 0, n);
            in.close();
            String json = new String(bos.toByteArray(), "UTF-8");
            JSONObject root = new JSONObject(json);
            JSONArray arr = root.getJSONArray("terms");
            for (int i = 0; i < arr.length(); i++) {
                JSONObject o = arr.getJSONObject(i);
                Term t = parseTerm(o);
                if (t.rarity.length() == 0) t.rarity = "blue";
                if (t.domain.length() == 0) t.domain = "综合";
                official.add(t);
                byId.put(t.id, t);
                if (!byTerm.containsKey(t.term)) byTerm.put(t.term, t);
            }
            JSONArray ex = root.getJSONArray("expressions");
            for (int i = 0; i < ex.length(); i++) {
                JSONObject o = ex.getJSONObject(i);
                Expr e = new Expr();
                e.id = o.optString("id", "");
                e.category = o.optString("category", "");
                e.domain = o.optString("domain", "");
                e.material = o.optString("material", "");
                JSONArray vs = o.optJSONArray("expressions");
                if (vs != null) for (int j = 0; j < vs.length(); j++) e.expressions.add(vs.optString(j, ""));
                if (e.expressions.size() > 0) expressions.add(e);
            }
        } catch (Throwable ex) {
            // 若词库读取失败，保持空列表避免崩溃；界面会显示 0 词
        }
        byRarity.put("blue", filterRarity("blue"));
        byRarity.put("purple", filterRarity("purple"));
        byRarity.put("gold", filterRarity("gold"));
    }

    Term parseTerm(JSONObject o) {
        Term t = new Term();
        t.id = o.optString("id", "");
        t.term = o.optString("term", "");
        t.definition = o.optString("definition", "");
        t.scene = o.optString("scene", "");
        t.domain = o.optString("domain", "");
        t.source = o.optString("source", "");
        t.source_type = o.optString("source_type", "");
        t.date = o.optString("date", "");
        t.count = o.optInt("count", 0);
        t.material = o.optString("material", "");
        t.example = o.optString("example", "");
        t.rarity = o.optString("rarity", "blue");
        t.difficulty = o.optInt("difficulty", 1);
        return t;
    }

    JSONObject termJson(Term t) {
        JSONObject o = new JSONObject();
        try {
            o.put("id", t.id); o.put("term", t.term); o.put("definition", t.definition);
            o.put("scene", t.scene); o.put("domain", t.domain); o.put("source", t.source);
            o.put("source_type", t.source_type); o.put("date", t.date); o.put("count", t.count);
            o.put("material", t.material); o.put("example", t.example); o.put("rarity", t.rarity);
            o.put("difficulty", t.difficulty);
        } catch (Throwable ignored) { }
        return o;
    }

    List<Term> filterRarity(String r) {
        List<Term> list = new ArrayList<Term>();
        for (Term t : official) if (r.equals(t.rarity)) list.add(t);
        return list;
    }

    SharedPreferences prefs() {
        return act.getSharedPreferences("shenlun_cards", Context.MODE_PRIVATE);
    }

    void loadState() {
        try {
            String json = prefs().getString("save", "");
            if (json != null && json.length() > 0) {
                JSONObject o = new JSONObject(json);
                GameState s = new GameState();
                s.ink = o.optInt("ink", 3);
                s.dust = o.optInt("dust", 0);
                s.pity = o.optInt("pity", 0);
                s.lastDailyDate = o.optString("lastDailyDate", "");
                s.wishId = o.optString("wishId", "");
                s.earnDate = o.optString("earnDate", "");
                s.earnToday = o.optInt("earnToday", 0);
                JSONArray ow = o.optJSONArray("owned");
                if (ow != null) for (int i = 0; i < ow.length(); i++) s.owned.add(ow.optString(i, ""));
                JSONArray cu = o.optJSONArray("custom");
                if (cu != null) for (int i = 0; i < cu.length(); i++) s.custom.add(parseTerm(cu.getJSONObject(i)));
                st = s;
            }
        } catch (Throwable ignored) {
            st = new GameState();
        }
        if (st.ink < 0) st.ink = 0;
        for (Term c : st.custom) {
            if (c.rarity == null || c.rarity.length() == 0) c.rarity = "blue";
            if (c.domain == null || c.domain.length() == 0) c.domain = "综合";
        }
    }

    String stateJson() {
        JSONObject o = new JSONObject();
        try {
            o.put("ink", st.ink); o.put("dust", st.dust); o.put("pity", st.pity);
            o.put("lastDailyDate", st.lastDailyDate); o.put("wishId", st.wishId);
            o.put("earnDate", st.earnDate); o.put("earnToday", st.earnToday);
            JSONArray ow = new JSONArray();
            for (String id : st.owned) ow.put(id);
            o.put("owned", ow);
            JSONArray cu = new JSONArray();
            for (Term t : st.custom) cu.put(termJson(t));
            o.put("custom", cu);
        } catch (Throwable ignored) { }
        return o.toString();
    }

    void saveState() {
        try { prefs().edit().putString("save", stateJson()).apply(); } catch (Throwable ignored) { }
    }

    String today() {
        return new SimpleDateFormat("yyyy-MM-dd", Locale.US).format(new Date());
    }

    boolean isOwned(String id) { return st.owned.contains(id); }
    boolean isDailyAvailable() { return !today().equals(st.lastDailyDate); }

    String md5Short(String s) {
        try {
            java.security.MessageDigest md = java.security.MessageDigest.getInstance("MD5");
            byte[] b = md.digest(s.getBytes("UTF-8"));
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 5; i++) sb.append(String.format("%02x", b[i] & 0xff));
            return sb.toString();
        } catch (Throwable ex) {
            return Long.toHexString(System.nanoTime());
        }
    }

    // ---------- game logic ----------
    Term pickRandom(List<Term> pool, HashSet<String> exclude) {
        if (pool == null || pool.isEmpty()) return null;
        List<Term> avail = new ArrayList<Term>();
        for (Term t : pool) if (!exclude.contains(t.term)) avail.add(t);
        if (avail.isEmpty()) avail = pool;
        return avail.get(rng.nextInt(avail.size()));
    }

    void addPackItem(List<PackItem> res, Term t, HashSet<String> used, boolean[] flags) {
        used.add(t.term);
        if ("gold".equals(t.rarity)) flags[0] = true;
        if ("purple".equals(t.rarity) || "gold".equals(t.rarity)) flags[1] = true;
        res.add(makePackItem(t));
    }

    PackItem makePackItem(Term t) {
        PackItem pi = new PackItem();
        pi.term = t;
        if (isOwned(t.id)) {
            pi.isNew = false;
            pi.dust = "gold".equals(t.rarity) ? 80 : ("purple".equals(t.rarity) ? 20 : 5);
            st.dust += pi.dust;
        } else {
            pi.isNew = true;
            pi.dust = 0;
            st.owned.add(t.id);
        }
        return pi;
    }

    List<PackItem> drawPack(int kind, String domain) {
        List<Term> basePool = official;
        boolean isTheme = false;
        if (kind == 3) {
            List<Term> newPool = new ArrayList<Term>();
            for (Term t : official) if ("curated".equals(t.source_type) || "firefly".equals(t.source_type)) newPool.add(t);
            if (newPool.size() >= 12) basePool = newPool;
        } else if (kind == 2 && domain != null && domain.length() > 0) {
            List<Term> domPool = new ArrayList<Term>();
            for (Term t : official) if (domain.equals(t.domain)) domPool.add(t);
            if (domPool.size() >= 12) { basePool = domPool; isTheme = true; }
        }
        boolean strict = isTheme || kind == 3;
        Map<String, List<Term>> pools = new HashMap<String, List<Term>>();
        List<Term> pb = new ArrayList<Term>(), pp = new ArrayList<Term>(), pg = new ArrayList<Term>();
        for (Term t : basePool) {
            if ("blue".equals(t.rarity)) pb.add(t);
            else if ("purple".equals(t.rarity)) pp.add(t);
            else pg.add(t);
        }
        pools.put("blue", pb); pools.put("purple", pp); pools.put("gold", pg);
        if (!strict) {
            if (pb.isEmpty()) pools.put("blue", byRarity.get("blue"));
            if (pp.isEmpty()) pools.put("purple", byRarity.get("purple"));
            if (pg.isEmpty()) pools.put("gold", byRarity.get("gold"));
        }

        List<PackItem> res = new ArrayList<PackItem>();
        boolean forceGold = st.pity >= 5;
        boolean[] flags = new boolean[] { false, false };
        HashSet<String> used = new HashSet<String>();
        for (int i = 0; i < 5; i++) {
            String r;
            if (forceGold && i == 4) r = "gold";
            else {
                double v = rng.nextDouble();
                if (v < 0.70) r = "blue"; else if (v < 0.95) r = "purple"; else r = "gold";
            }
            List<Term> pool = pools.get(r);
            if (strict && (pool == null || pool.isEmpty())) {
                List<Term> pur = pools.get("purple");
                List<Term> blu = pools.get("blue");
                if (pur != null && !pur.isEmpty()) { r = "purple"; pool = pur; }
                else if (blu != null && !blu.isEmpty()) { r = "blue"; pool = blu; }
                else pool = byRarity.get(r);
            }
            if ("gold".equals(r) && st.wishId != null && st.wishId.length() > 0 && !flags[0]) {
                Term wish = byId.get(st.wishId);
                if (wish != null && "gold".equals(wish.rarity) && !isOwned(wish.id) && !used.contains(wish.term) && rng.nextDouble() < 0.5) {
                    addPackItem(res, wish, used, flags);
                    continue;
                }
            }
            Term pick = pickRandom(pool, used);
            if (pick == null) continue;
            addPackItem(res, pick, used, flags);
        }
        if (!flags[1]) {
            if (!res.isEmpty()) {
                PackItem last = res.get(res.size() - 1);
                if (last.isNew) st.owned.remove(last.term.id); else st.dust -= last.dust;
                used.remove(last.term.term);
                List<Term> pur = pools.get("purple");
                if (pur == null || pur.isEmpty()) pur = byRarity.get("purple");
                Term np = pickRandom(pur, used);
                if (np != null) res.set(res.size() - 1, makePackItem(np));
            }
        }
        if (flags[0]) st.pity = 0; else if (st.pity < 5) st.pity++;
        saveState();
        return res;
    }

    void doDraw(int kind, String domain) {
        if (kind == 1) {
            if (!isDailyAvailable()) { statusMsg = "今日日课包已领，明日再来。"; invalidate(); return; }
            st.lastDailyDate = today();
        } else {
            if (st.ink < 1) { statusMsg = "墨引不足，去「词义速配」答题赚取。"; invalidate(); return; }
            st.ink--;
        }
        packKind = kind;
        handler.removeCallbacks(this);
        lastPack = drawPack(kind, domain);
        revealCount = 0;
        resultScroll = 0;
        statusMsg = kind == 1 ? "日课包已拆开，正在翻牌……" : "已消耗 1 墨引，正在翻牌……";
        handler.postDelayed(this, 130);
        saveState();
        invalidate();
    }

    boolean rewardInk() {
        if (!today().equals(st.earnDate)) { st.earnDate = today(); st.earnToday = 0; }
        if (st.earnToday >= 5) return false;
        st.earnToday++;
        st.ink++;
        saveState();
        return true;
    }

    void newQuiz() {
        List<Term> pool = new ArrayList<Term>();
        for (Term t : official) if (t.definition != null && t.definition.length() >= 8 && t.definition.length() <= 90) pool.add(t);
        pool.addAll(st.custom);
        if (pool.size() < 4) pool = official;
        if (pool.isEmpty()) return;
        quizTerm = pool.get(rng.nextInt(pool.size()));
        boolean useMaterial = quizTerm.material != null && quizTerm.material.length() >= 8 && rng.nextInt(2) == 0;
        quizQ = useMaterial ? "材料：\n" + quizTerm.material : "释义：\n" + quizTerm.definition;
        List<Term> opts = new ArrayList<Term>();
        opts.add(quizTerm);
        List<Term> sameDomain = new ArrayList<Term>();
        for (Term t : pool) if (quizTerm.domain.equals(t.domain) && !quizTerm.term.equals(t.term)) sameDomain.add(t);
        int guard = 0;
        while (opts.size() < 4 && guard < 500) {
            guard++;
            List<Term> src = sameDomain.size() >= 3 ? sameDomain : pool;
            if (src.isEmpty()) break;
            Term cand = src.get(rng.nextInt(src.size()));
            boolean dup = false;
            for (Term o : opts) if (o.term.equals(cand.term)) { dup = true; break; }
            if (!dup) opts.add(cand);
        }
        Collections.shuffle(opts, rng);
        quizOpts = opts;
        quizAns = -1;
        for (int i = 0; i < opts.size(); i++) if (opts.get(i).term.equals(quizTerm.term)) quizAns = i;
        quizSel = -1; quizFb = "";
        invalidate();
    }

    void answerQuiz(int idx) {
        if (quizSel >= 0) return;
        quizSel = idx;
        if (idx == quizAns) quizFb = rewardInk() ? "答对了！+1 墨引" : "答对了！今日学习奖励已达上限（5/5）";
        else quizFb = "答错了，正确答案是「" + quizTerm.term + "」。";
        saveState(); invalidate();
    }

    void newRewrite() {
        List<Expr> valid = new ArrayList<Expr>();
        for (Expr e : expressions) if (e.expressions.size() >= 1 && e.material.length() >= 8) valid.add(e);
        if (valid.isEmpty()) return;
        rwExpr = valid.get(rng.nextInt(valid.size()));
        rwOpts = new ArrayList<String>();
        String correct = rwExpr.expressions.get(0);
        rwOpts.add(correct);
        List<Expr> sameCat = new ArrayList<Expr>();
        for (Expr e : valid) if (e.category.equals(rwExpr.category)) sameCat.add(e);
        int guard = 0;
        while (rwOpts.size() < 4 && guard < 500 && !sameCat.isEmpty()) {
            guard++;
            Expr other = sameCat.get(rng.nextInt(sameCat.size()));
            String expr = other.expressions.get(0);
            if (!expr.equals(correct) && !rwOpts.contains(expr) && expr.length() <= 12) rwOpts.add(expr);
        }
        guard = 0;
        while (rwOpts.size() < 4 && guard < 1000) {
            guard++;
            Expr other = valid.get(rng.nextInt(valid.size()));
            String expr = other.expressions.get(0);
            if (!rwOpts.contains(expr) && expr.length() <= 12) rwOpts.add(expr);
        }
        while (rwOpts.size() < 4) rwOpts.add("规范表达" + (rwOpts.size() + 1));
        Collections.shuffle(rwOpts, rng);
        rwAns = rwOpts.indexOf(correct);
        rwSel = -1; rwFb = "";
        invalidate();
    }

    void answerRewrite(int idx) {
        if (rwSel >= 0) return;
        rwSel = idx;
        if (idx == rwAns) rwFb = rewardInk() ? "答对了！+1 墨引" : "答对了！今日学习奖励已到达上限（5/5）";
        else rwFb = "答错了，正确表达是「" + rwOpts.get(rwAns) + "」。";
        saveState(); invalidate();
    }

    // ---------- custom words ----------
    boolean termExists(String term) { return byTerm.containsKey(term); }

    String addCustomFromParts(String term, String def, String scene, String domain, String example) {
        term = term == null ? "" : term.trim();
        def = def == null ? "" : def.trim();
        if (term.length() < 2) return "规范词不能为空且至少2字";
        if (term.length() > 12) return "规范词过长";
        if (def.length() < 2) return "释义不能为空";
        if (termExists(term)) return "词条已存在（官方库）：" + term;
        for (Term c : st.custom) if (c.term.equals(term)) return "词条已存在（我的词库）：" + term;
        Term t = new Term();
        t.id = "u_" + md5Short(term + System.currentTimeMillis());
        t.term = term; t.definition = def;
        t.scene = (scene == null || scene.trim().length() == 0) ? "概括题、对策题、大题" : scene.trim();
        t.domain = (domain == null || domain.trim().length() == 0) ? "综合" : domain.trim();
        t.example = example == null ? "" : example.trim();
        t.material = t.example;
        t.source = "我的词库"; t.source_type = "custom"; t.rarity = "blue"; t.difficulty = 1;
        st.custom.add(t);
        saveState();
        return null;
    }

    boolean looksLikeHeader(String token) {
        String s = token == null ? "" : token.trim().replace("\"", "").toLowerCase(Locale.US);
        return s.equals("规范词") || s.equals("规范表达") || s.equals("词语") || s.equals("word") || s.equals("term") || s.contains("规范词");
    }

    List<String> parseCsvLine(String line) {
        List<String> parts = new ArrayList<String>();
        StringBuilder cur = new StringBuilder();
        boolean inQ = false;
        for (int i = 0; i < line.length(); i++) {
            char ch = line.charAt(i);
            if (inQ) {
                if (ch == '"') {
                    if (i + 1 < line.length() && line.charAt(i + 1) == '"') { cur.append('"'); i++; }
                    else inQ = false;
                } else cur.append(ch);
            } else if (ch == '"') inQ = true;
            else if (ch == ',') { parts.add(cur.toString().trim()); cur.setLength(0); }
            else cur.append(ch);
        }
        parts.add(cur.toString().trim());
        return parts;
    }

    List<String> splitImportLine(String raw) {
        boolean hasComma = raw.indexOf(',') >= 0;
        boolean hasOther = raw.indexOf('|') >= 0 || raw.indexOf('｜') >= 0 || raw.indexOf('\t') >= 0;
        if ((hasComma && !hasOther) || raw.trim().startsWith("\"")) return parseCsvLine(raw);
        String[] arr = raw.split("[|｜\t]", -1);
        List<String> list = new ArrayList<String>();
        Collections.addAll(list, arr);
        return list;
    }

    String importBatchCore(String text) {
        if (text == null || text.trim().length() == 0) return "没有可导入的内容";
        String[] lines = text.replace("\r", "").split("\n");
        int ok = 0, fail = 0;
        List<String> errs = new ArrayList<String>();
        boolean first = true;
        for (String raw : lines) {
            if (raw.trim().length() == 0) continue;
            List<String> c = splitImportLine(raw);
            if (first) {
                first = false;
                if (c.size() > 0 && looksLikeHeader(c.get(0))) continue;
            }
            if (c.size() < 2) { fail++; if (errs.size() < 3) errs.add(raw); continue; }
            String scene = c.size() > 2 ? c.get(2) : "";
            String domain = c.size() > 3 ? c.get(3) : "";
            String example = c.size() > 4 ? c.get(4) : "";
            String err = addCustomFromParts(c.get(0), c.get(1), scene, domain, example);
            if (err == null) ok++; else { fail++; if (errs.size() < 3) errs.add(err); }
        }
        saveState();
        return "导入完成：成功 " + ok + " 条，跳过/失败 " + fail + " 条" + (errs.isEmpty() ? "" : "\n" + joinLines(errs));
    }

    String joinLines(List<String> list) {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < list.size(); i++) { if (i > 0) sb.append('\n'); sb.append(list.get(i)); }
        return sb.toString();
    }

    String importJsonPack(String json) {
        try {
            List<Object> arr = new ArrayList<Object>();
            String tr = json.trim();
            if (tr.startsWith("[")) {
                JSONArray a = new JSONArray(tr);
                for (int i = 0; i < a.length(); i++) arr.add(a.get(i));
            } else {
                JSONObject o = new JSONObject(tr);
                JSONArray a = o.optJSONArray("terms");
                if (a != null) for (int i = 0; i < a.length(); i++) arr.add(a.get(i));
            }
            int ok = 0, fail = 0; List<String> errs = new ArrayList<String>();
            for (Object obj : arr) {
                if (!(obj instanceof JSONObject)) { fail++; continue; }
                JSONObject d = (JSONObject) obj;
                String ex = d.optString("example", "");
                if (ex.length() == 0) ex = d.optString("material", "");
                String err = addCustomFromParts(d.optString("term", ""), d.optString("definition", ""), d.optString("scene", ""), d.optString("domain", ""), ex);
                if (err == null) ok++; else { fail++; if (errs.size() < 3) errs.add(err); }
            }
            saveState();
            return "JSON 导入完成：成功 " + ok + " 条，跳过/失败 " + fail + " 条" + (errs.isEmpty() ? "" : "\n" + joinLines(errs));
        } catch (Throwable ex) {
            return "JSON 解析失败：" + ex.getMessage();
        }
    }

    String buildLibraryPackJson() {
        try {
            JSONObject pack = new JSONObject();
            pack.put("name", "我的规范词词库包"); pack.put("version", "1.0");
            JSONArray arr = new JSONArray();
            for (Term t : st.custom) arr.put(termJson(t));
            pack.put("terms", arr);
            return pack.toString();
        } catch (Throwable ex) { return "{}"; }
    }

    String importSaveJson(String json) {
        try {
            JSONObject o = new JSONObject(json);
            if (!o.has("owned") && !o.has("ink")) return "不是有效的完整存档";
            GameState s = new GameState();
            s.ink = o.optInt("ink", 3); s.dust = o.optInt("dust", 0); s.pity = o.optInt("pity", 0);
            s.lastDailyDate = o.optString("lastDailyDate", ""); s.wishId = o.optString("wishId", "");
            s.earnDate = o.optString("earnDate", ""); s.earnToday = o.optInt("earnToday", 0);
            JSONArray ow = o.optJSONArray("owned");
            if (ow != null) for (int i = 0; i < ow.length(); i++) s.owned.add(ow.optString(i, ""));
            JSONArray cu = o.optJSONArray("custom");
            if (cu != null) for (int i = 0; i < cu.length(); i++) s.custom.add(parseTerm(cu.getJSONObject(i)));
            st = s; saveState(); myPage = 0; colPage = 0;
            return "存档导入成功";
        } catch (Throwable ex) {
            return "存档导入失败：" + ex.getMessage();
        }
    }

    public String getSearch() { return search; }
    public void setSearch(String s) { search = s == null ? "" : s.trim(); colPage = 0; }

    // ---------- text / drawing helpers ----------
    void text(Canvas c, String s, float size, boolean bold, int color, float x, float baseline, Paint.Align align) {
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setTypeface(bold ? BOLD : REG);
        p.setTextSize(size);
        p.setColor(color);
        p.setTextAlign(align);
        c.drawText(s == null ? "" : s, x, baseline, p);
    }

    void textIn(Canvas c, String s, float size, boolean bold, int color, float l, float t, float r, float b, Paint.Align align) {
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setTypeface(bold ? BOLD : REG);
        p.setTextSize(size);
        p.setColor(color);
        p.setTextAlign(align);
        Paint.FontMetrics fm = p.getFontMetrics();
        float base = (t + b) / 2f - (fm.ascent + fm.descent) / 2f;
        float x = align == Paint.Align.CENTER ? (l + r) / 2f : (align == Paint.Align.RIGHT ? r : l);
        c.save();
        c.clipRect(l, t, r, b);
        c.drawText(s == null ? "" : s, x, base, p);
        c.restore();
    }

    List<String> wrapLines(String s, float maxW, float size, boolean bold, int maxLines) {
        List<String> lines = new ArrayList<String>();
        if (s == null) s = "";
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setTypeface(bold ? BOLD : REG);
        p.setTextSize(size);
        String[] paras = s.replace("\r", "").split("\n");
        for (String para : paras) {
            if (para.length() == 0) { if (lines.size() < maxLines) lines.add(""); continue; }
            StringBuilder line = new StringBuilder();
            for (int i = 0; i < para.length(); i++) {
                char ch = para.charAt(i);
                String test = line.toString() + ch;
                if (p.measureText(test) > maxW && line.length() > 0) {
                    if (lines.size() == maxLines - 1) {
                        // 最后一行：尽量多放并加省略号
                        String last = line.toString();
                        while (last.length() > 1 && p.measureText(last + "…") > maxW) last = last.substring(0, last.length() - 1);
                        lines.add(last + "…");
                        return lines;
                    }
                    lines.add(line.toString());
                    line.setLength(0);
                    if (lines.size() >= maxLines) return lines;
                }
                line.append(ch);
            }
            if (line.length() > 0) {
                if (lines.size() >= maxLines) {
                    if (lines.size() > 0) {
                        String last = lines.get(maxLines - 1);
                        while (last.length() > 1 && p.measureText(last + "…") > maxW) last = last.substring(0, last.length() - 1);
                        lines.set(maxLines - 1, last + "…");
                    }
                    return lines;
                }
                lines.add(line.toString());
            }
        }
        return lines;
    }

    void drawWrap(Canvas c, String s, float size, boolean bold, int color, float l, float top, float r, int maxLines) {
        List<String> lines = wrapLines(s, r - l, size, bold, maxLines);
        float lh = size * 1.45f;
        for (int i = 0; i < lines.size(); i++) text(c, lines.get(i), size, bold, color, l, top + size + i * lh, Paint.Align.LEFT);
    }

    void fillRound(Canvas c, float l, float t, float r, float b, float rad, int color) {
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setColor(color);
        p.setStyle(Paint.Style.FILL);
        c.drawRoundRect(new RectF(l, t, r, b), rad, rad, p);
    }

    void fillRoundShader(Canvas c, float l, float t, float r, float b, float rad, int c1, int c2) {
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setShader(new LinearGradient(l, t, r, b, c1, c2, Shader.TileMode.CLAMP));
        c.drawRoundRect(new RectF(l, t, r, b), rad, rad, p);
    }

    void strokeRound(Canvas c, float l, float t, float r, float b, float rad, int color, float w) {
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setColor(color);
        p.setStyle(Paint.Style.STROKE);
        p.setStrokeWidth(w);
        c.drawRoundRect(new RectF(l, t, r, b), rad, rad, p);
    }

    void drawShadow(Canvas c, float l, float t, float r, float b, float rad) {
        fillRound(c, l + 4, t + 8, r + 4, b + 8, rad, Color.argb(28, 40, 30, 15));
    }

    void hot(float l, float t, float r, float b, String action, String arg) {
        hots.add(new Hot(l, t, r, b, action, arg));
    }

    int rarityColor(String r) {
        if ("gold".equals(r)) return GOLD;
        if ("purple".equals(r)) return PURPLE;
        return BLUE;
    }

    String rarityName(String r) {
        if ("gold".equals(r)) return "金 · 核心";
        if ("purple".equals(r)) return "紫 · 进阶";
        return "蓝 · 基础";
    }

    // ---------- onDraw ----------
    @Override
    protected void onDraw(Canvas c) {
        int w = getWidth(), h = getHeight();
        if (w <= 0 || h <= 0) return;
        scale = Math.min(w / W, h / 1620f);
        if (scale <= 0) scale = 1f;
        H = h / scale;
        offX = (w / scale - W) / 2f;

        c.drawColor(PAPER);
        c.save();
        c.scale(scale, scale);
        c.translate(offX, 0);

        // paper lines
        Paint lp = new Paint();
        lp.setColor(PAPER_LINE);
        lp.setStrokeWidth(1f);
        for (float y = 0; y < H; y += 22) c.drawLine(0, y, W, y, lp);

        hots.clear();
        detailHots.clear();
        paintTop(c);
        if (tab == 0) paintDraw(c);
        else if (tab == 1) paintCollection(c);
        else if (tab == 2) paintQuiz(c);
        else if (tab == 3) paintRewrite(c);
        else paintMyWords(c);
        if (detailTerm != null) paintDetail(c);
        c.restore();
    }

    void paintTop(Canvas c) {
        Paint p = new Paint();
        p.setShader(new LinearGradient(0, 0, W, 190, INK, INK2, Shader.TileMode.CLAMP));
        c.drawRect(0, 0, W, 190, p);
        text(c, "申论规范词 · 词卡图鉴", 44, true, Color.rgb(250, 245, 232), 36, 82, Paint.Align.LEFT);
        text(c, "离线词库 " + official.size() + " 词 · " + expressions.size() + " 组材料改写", 23, false, Color.rgb(176, 211, 198), 38, 126, Paint.Align.LEFT);
        String stats = "墨引 " + st.ink + "   墨屑 " + st.dust + "   金色保底 " + st.pity + "/5   图鉴 " + st.owned.size() + "/" + official.size();
        text(c, stats, 25, true, Color.rgb(250, 243, 221), 38, 170, Paint.Align.LEFT);

        String[] tabs = { "抽卡", "图鉴", "词义速配", "材料改写", "我的词库" };
        float x = 24;
        float[] widths = { 184, 184, 208, 208, 208 };
        for (int i = 0; i < tabs.length; i++) {
            float l = x, t = 208, r = x + widths[i], b = 276;
            if (tab == i) {
                fillRound(c, l, t, r, b, 22, INK);
                textIn(c, tabs[i], 30, true, Color.rgb(255, 247, 222), l, t, r, b, Paint.Align.CENTER);
            } else {
                fillRound(c, l, t, r, b, 22, Color.rgb(218, 206, 183));
                textIn(c, tabs[i], 30, false, INK, l, t, r, b, Paint.Align.CENTER);
            }
            hot(l, t, r, b, "tab", String.valueOf(i));
            x += widths[i] + 10;
        }
    }

    // ---------- draw tab ----------
    void paintDraw(Canvas c) {
        text(c, "今日卡包", 38, true, INK, 30, 336, Paint.Align.LEFT);
        text(c, "每包 5 张，至少 1 紫；连续 5 包未出金，下一包必出金。", 22, false, MUTED, 200, 334, Paint.Align.LEFT);
        String wishText = "今日心愿：未设置";
        Term wt = (st.wishId != null && st.wishId.length() > 0) ? byId.get(st.wishId) : null;
        if (wt != null) wishText = "今日心愿：" + wt.term + (isOwned(wt.id) ? "（已拥有）" : "");
        text(c, wishText, 22, true, Color.rgb(124, 94, 46), 1050, 378, Paint.Align.RIGHT);

        float y = 402, h = 190;
        paintPack(c, 30, y, 1050, y + h, "日课包", "每日免费 · 5 张词卡",
                isDailyAvailable() ? "每天一次，至少 1 张紫卡。今日尚未领取，点击拆包。" : "今天已经领过啦，明天再来，也可以去答题赚墨引。",
                Color.rgb(49, 105, 139), Color.rgb(35, 83, 112), "draw:1", isDailyAvailable() ? "免费拆包" : "今日已领");
        paintPack(c, 30, y + h + 18, 1050, y + 2 * h + 18, "主题包", "选择主题域 · 5 张词卡",
                "只抽所选主题域的规范词，消耗 1 墨引。", Color.rgb(103, 78, 150), Color.rgb(78, 57, 120), "draw:2", "1 墨引 拆包");
        paintPack(c, 30, y + 2 * (h + 18), 1050, y + 3 * h + 36, "新词包", "人工对照表与新收录词",
                "从新增的 753 条规范表达和 310 条扩展词中抽卡，消耗 1 墨引。", Color.rgb(190, 145, 62), Color.rgb(150, 113, 42), "draw:3", "1 墨引 拆包");

        float resultTitleY = y + 3 * h + 36 + 40;
        if (lastPack.isEmpty()) {
            textIn(c, "还没有拆包。先领今日日课包吧。", 30, false, Color.rgb(120, 102, 77), 30, resultTitleY + 40, 1050, resultTitleY + 120, Paint.Align.LEFT);
            return;
        }
        String title = packKind == 1 ? "日课包 · 拆包结果" : (packKind == 2 ? "主题包 · 拆包结果" : "新词包 · 拆包结果");
        text(c, title, 34, true, INK, 30, resultTitleY, Paint.Align.LEFT);
        if (statusMsg.length() > 0) text(c, statusMsg, 24, true, TEAL, 380, resultTitleY - 2, Paint.Align.LEFT);
        if (revealCount < lastPack.size()) {
            float l = 850, t = resultTitleY - 34, r = 1050, b = resultTitleY + 4;
            fillRound(c, l, t, r, b, 16, Color.rgb(224, 211, 184));
            textIn(c, "全部翻开", 26, true, INK, l, t, r, b, Paint.Align.CENTER);
            hot(l, t, r, b, "revealall", "");
        }
        float gridStart = resultTitleY + 28;
        useGridView = H >= 2000f;
        if (useGridView) {
            float bottom = H - 50;
            float gap = 16, cw = 505, ch = (bottom - gridStart - 2 * gap) / 3f;
            for (int i = 0; i < lastPack.size(); i++) {
                float l = 30 + (i % 2) * (cw + gap);
                float t = gridStart + (i / 2) * (ch + gap);
                paintResultCard(c, l, t, l + cw, t + ch, lastPack.get(i), i < revealCount);
                if (i < revealCount && i < 5) hot(l, t, l + cw, t + ch, "detail", lastPack.get(i).term.id);
            }
        } else {
            float top = gridStart + 20;
            float bottom = H - 50;
            float ch = Math.min(540f, Math.max(360f, bottom - top - 20));
            float cw = 315, gap = 20;
            float totalW = lastPack.size() * (cw + gap) - gap;
            resultMaxScroll = Math.max(0, totalW - 1020);
            if (resultScroll > resultMaxScroll) resultScroll = resultMaxScroll;
            resultTouchY0 = top; resultTouchY1 = top + ch;
            c.save();
            c.clipRect(20, top - 8, 1060, top + ch + 16);
            for (int i = 0; i < lastPack.size(); i++) {
                float l = 30 + i * (cw + gap) - resultScroll;
                if (l + cw < 0 || l > W) continue;
                paintResultCard(c, l, top, l + cw, top + ch, lastPack.get(i), i < revealCount);
                if (i < revealCount) hot(Math.max(30, l), top, Math.min(1050, l + cw), top + ch, "detail", lastPack.get(i).term.id);
            }
            c.restore();
            text(c, "左右滑动查看全部 5 张", 22, false, MUTED, 1050, top + ch + 40, Paint.Align.RIGHT);
        }
    }

    void paintPack(Canvas c, float l, float t, float r, float b, String title, String sub, String desc, int c1, int c2, String action, String btn) {
        drawShadow(c, l, t, r, b, 30);
        fillRoundShader(c, l, t, r, b, 30, lighten(c1, 24), c2);
        Paint line = new Paint(); line.setColor(Color.argb(110, 255, 255, 255)); line.setStrokeWidth(2f);
        c.drawLine(l + 30, t + 66, r - 30, t + 66, line);
        text(c, title, 42, true, Color.WHITE, l + 32, t + 56, Paint.Align.LEFT);
        text(c, sub, 23, false, Color.rgb(232, 242, 236), l + 32, t + 98, Paint.Align.LEFT);
        text(c, desc, 21, false, Color.rgb(246, 246, 240), l + 32, t + 164, Paint.Align.LEFT);
        float bl = r - 240, bt = t + b - t - 84, br = r - 28, bb = bt + 56;
        fillRound(c, bl, bt, br, bb, 18, Color.rgb(246, 240, 226));
        textIn(c, btn, 25, true, INK, bl, bt, br, bb, Paint.Align.CENTER);
        hot(l, t, r, b, action, "");
    }

    int lighten(int color, int delta) {
        int r = Math.min(255, Color.red(color) + delta);
        int g = Math.min(255, Color.green(color) + delta);
        int b = Math.min(255, Color.blue(color) + delta);
        return Color.rgb(r, g, b);
    }

    void paintResultCard(Canvas c, float l, float t, float r, float b, PackItem pi, boolean revealed) {
        Term tm = pi.term;
        drawShadow(c, l, t, r, b, 22);
        if (!revealed) {
            fillRoundShader(c, l, t, r, b, 22, Color.rgb(30, 80, 69), Color.rgb(10, 34, 30));
            strokeRound(c, l + 2, t + 2, r - 2, b - 2, 20, Color.argb(90, 236, 200, 127), 2f);
            textIn(c, "墨", 54, true, Color.argb(150, 236, 200, 127), l, t, r, b, Paint.Align.CENTER);
            return;
        }
        fillRoundShader(c, l, t, r, b, 22, Color.rgb(30, 84, 72), Color.rgb(10, 32, 28));
        strokeRound(c, l + 2, t + 2, r - 2, b - 2, 20, Color.argb(150, 236, 200, 127), 2f);
        float pad = 20;
        float pillW = 118, pillH = 40;
        fillRound(c, l + pad, t + 20, l + pad + pillW, t + 20 + pillH, 14, rarityColor(tm.rarity));
        textIn(c, rarityName(tm.rarity), 20, true, Color.WHITE, l + pad, t + 20, l + pad + pillW, t + 20 + pillH, Paint.Align.CENTER);
        if (pi.isNew) {
            float cx = r - pad - 28, cy = t + 42;
            Paint cp = new Paint(Paint.ANTI_ALIAS_FLAG); cp.setColor(RED);
            c.drawCircle(cx, cy, 27, cp);
            textIn(c, "新", 25, true, Color.WHITE, cx - 27, cy - 27, cx + 27, cy + 27, Paint.Align.CENTER);
        }
        float termSize = tm.term.length() <= 4 ? 46 : (tm.term.length() <= 6 ? 38 : 31);
        float termTop = t + 76;
        int termLines = (b - t >= 400) ? 2 : 1;
        drawWrap(c, tm.term, termSize, true, Color.rgb(247, 242, 222), l + pad, termTop, r - pad, termLines);
        float divY = termTop + termSize * 1.45f * termLines + 8;
        Paint lp = new Paint(); lp.setColor(Color.argb(90, 140, 190, 170)); lp.setStrokeWidth(1.5f);
        c.drawLine(l + pad, divY, r - pad, divY, lp);
        float defSize = b - t >= 400 ? 26 : 22;
        float defTop = divY + 14;
        float footY = b - 48;
        int defLines = (int) ((footY - 8 - defTop) / (defSize * 1.45f));
        if (defLines < 1) defLines = 1;
        if (defLines > 6) defLines = 6;
        drawWrap(c, tm.definition, defSize, false, Color.rgb(200, 224, 211), l + pad, defTop, r - pad, defLines);
        text(c, tm.domain, 22, true, Color.rgb(236, 200, 127), l + pad, b - 42, Paint.Align.LEFT);
        text(c, "点击查看", 20, false, Color.rgb(150, 190, 172), r - pad, b - 42, Paint.Align.RIGHT);
        if (!pi.isNew) text(c, "重复 +" + pi.dust + " 墨屑", 18, false, Color.rgb(236, 200, 127), l + pad, b - 16, Paint.Align.LEFT);
    }

    // ---------- collection ----------
    List<Term> filteredTerms() {
        List<Term> list = new ArrayList<Term>();
        String q = search == null ? "" : search.trim().toLowerCase(Locale.US);
        for (Term t : official) {
            if (!"all".equals(colRarity) && !colRarity.equals(t.rarity)) continue;
            if (q.length() > 0) {
                String hay = (t.term + " " + t.definition + " " + t.domain).toLowerCase(Locale.US);
                if (!hay.contains(q)) continue;
            }
            list.add(t);
        }
        return list;
    }

    void paintCollection(Canvas c) {
        text(c, "词卡图鉴", 38, true, INK, 30, 336, Paint.Align.LEFT);
        // filter chips
        String[] vals = { "all", "blue", "purple", "gold" };
        String[] labels = { "全部", "蓝 · 基础", "紫 · 进阶", "金 · 核心" };
        float x = 200;
        for (int i = 0; i < vals.length; i++) {
            float w = i == 0 ? 100 : 150;
            float l = x, t = 302, r = x + w, b = 354;
            boolean active = vals[i].equals(colRarity);
            fillRound(c, l, t, r, b, 16, active ? INK : Color.rgb(232, 222, 201));
            textIn(c, labels[i], 23, active, active ? Color.rgb(255, 247, 222) : INK, l, t, r, b, Paint.Align.CENTER);
            hot(l, t, r, b, "colrar", vals[i]);
            x += w + 8;
        }
        float sL = 880, sT = 302, sR = 1050, sB = 354;
        fillRound(c, sL, sT, sR, sB, 16, search.length() > 0 ? TEAL : Color.rgb(232, 222, 201));
        String sLabel = search.length() > 0 ? "搜索：" + trimText(search, 7) : "搜索";
        textIn(c, sLabel, 23, true, search.length() > 0 ? Color.WHITE : INK, sL, sT, sR, sB, Paint.Align.CENTER);
        hot(sL, sT, sR, sB, "search", "");

        List<Term> list = filteredTerms();
        int rows = H >= 2000f ? 4 : 3;
        int pageSize = rows * 2;
        int pages = Math.max(1, (list.size() + pageSize - 1) / pageSize);
        if (colPage >= pages) colPage = pages - 1;
        if (colPage < 0) colPage = 0;
        float gridTop = 378, bottomBar = H - 110, gap = 16;
        float cw = 505, ch = (bottomBar - 20 - gridTop - (rows - 1) * gap) / rows;
        int start = colPage * pageSize;
        for (int idx = 0; idx < pageSize; idx++) {
            int i = start + idx;
            if (i >= list.size()) break;
            float l = 30 + (idx % 2) * (cw + gap);
            float t = gridTop + (idx / 2) * (ch + gap);
            Term tm = list.get(i);
            paintMiniCard(c, l, t, l + cw, t + ch, tm);
            hot(l, t, l + cw, t + ch, "detail", tm.id);
        }
        if (list.isEmpty()) textIn(c, "没有找到匹配的词卡", 30, false, MUTED, 30, gridTop + 60, 1050, gridTop + 140, Paint.Align.CENTER);
        float by = H - 92;
        float bl = 30, bt = by, br = 200, bb = by + 62;
        fillRound(c, bl, bt, br, bb, 18, colPage > 0 ? INK : Color.rgb(198, 188, 168));
        textIn(c, "上一页", 26, true, Color.WHITE, bl, bt, br, bb, Paint.Align.CENTER);
        if (colPage > 0) hot(bl, bt, br, bb, "colprev", "");
        float nl = 222, nt = by, nr = 392, nb = by + 62;
        fillRound(c, nl, nt, nr, nb, 18, colPage < pages - 1 ? INK : Color.rgb(198, 188, 168));
        textIn(c, "下一页", 26, true, Color.WHITE, nl, nt, nr, nb, Paint.Align.CENTER);
        if (colPage < pages - 1) hot(nl, nt, nr, nb, "colnext", "");
        text(c, "第 " + (colPage + 1) + "/" + pages + " 页 · 共 " + list.size() + " 条（已收集 " + st.owned.size() + " 条）", 23, false, MUTED, 420, by + 40, Paint.Align.LEFT);
    }

    String trimText(String s, int max) {
        if (s == null) return "";
        return s.length() <= max ? s : s.substring(0, max) + "…";
    }

    void paintMiniCard(Canvas c, float l, float t, float r, float b, Term tm) {
        boolean owned = isOwned(tm.id);
        int rc = rarityColor(tm.rarity);
        drawShadow(c, l, t, r, b, 22);
        if (owned) fillRoundShader(c, l, t, r, b, 22, Color.rgb(28, 76, 66), Color.rgb(13, 42, 37));
        else fillRoundShader(c, l, t, r, b, 22, Color.rgb(205, 198, 182), Color.rgb(174, 168, 154));
        strokeRound(c, l + 1, t + 1, r - 1, b - 1, 21, Color.argb(owned ? 220 : 130, Color.red(rc), Color.green(rc), Color.blue(rc)), 2f);
        float pad = 22;
        fillRound(c, l + pad, t + 18, l + pad + 74, t + 18 + 34, 12, rc);
        textIn(c, "gold".equals(tm.rarity) ? "金" : ("purple".equals(tm.rarity) ? "紫" : "蓝"), 22, true, Color.WHITE, l + pad, t + 18, l + pad + 74, t + 18 + 34, Paint.Align.CENTER);
        text(c, owned ? "已拥有" : "未拥有", 22, true, owned ? Color.rgb(166, 221, 193) : Color.rgb(105, 94, 78), r - pad, t + 45, Paint.Align.RIGHT);
        float termSize = tm.term.length() <= 5 ? 42 : 34;
        drawWrap(c, tm.term, termSize, true, owned ? Color.rgb(247, 242, 222) : Color.rgb(70, 62, 50), l + pad, t + 68, r - pad, (b - t >= 360) ? 2 : 1);
        text(c, tm.domain, 23, false, owned ? Color.rgb(227, 190, 116) : Color.rgb(105, 94, 78), l + pad, t + 168, Paint.Align.LEFT);
        float defSize = b - t > 400 ? 25 : 22;
        float defTop = t + 184;
        int maxDefLines = (int) ((b - 44 - defTop) / (defSize * 1.45f));
        if (maxDefLines < 1) maxDefLines = 1;
        if (maxDefLines > 4) maxDefLines = 4;
        drawWrap(c, tm.definition, defSize, false, owned ? Color.rgb(193, 218, 204) : Color.rgb(108, 99, 84), l + pad, defTop, r - pad, maxDefLines);
        text(c, owned ? "点击查看详情" : "点击合成", 21, false, owned ? Color.rgb(150, 190, 172) : Color.rgb(110, 99, 82), r - pad, b - 20, Paint.Align.RIGHT);
    }

    // ---------- quiz ----------
    void paintQuiz(Canvas c) {
        text(c, "词义速配", 38, true, INK, 30, 336, Paint.Align.LEFT);
        text(c, "看释义或材料场景，从 4 张词卡中选出最合适的规范词。今日答题奖励 " + todayEarnText(), 22, false, MUTED, 200, 334, Paint.Align.LEFT);
        if (quizTerm == null) return;
        float ql = 40, qt = 382, qr = 1040, qb = qt + 250;
        fillRound(c, ql, qt, qr, qb, 30, Color.rgb(249, 241, 228));
        strokeRound(c, ql, qt, qr, qb, 30, Color.rgb(207, 190, 158), 2f);
        drawWrap(c, quizQ, 30, false, INK, ql + 30, qt + 24, qr - 30, 5);

        float y0 = qb + 26;
        float bottomArea = 150;
        float avail = H - y0 - bottomArea - 20;
        float gap = 16;
        float oh = Math.min(300f, Math.max(130f, (avail - 3 * gap) / 4f));
        for (int i = 0; i < 4 && i < quizOpts.size(); i++) {
            float l = 40, t = y0 + i * (oh + gap), r = 1040, b = t + oh;
            Term tm = quizOpts.get(i);
            boolean selected = quizSel == i;
            boolean isAnswer = quizSel >= 0 && i == quizAns;
            int border = selected && !isAnswer ? Color.rgb(190, 70, 60) : (isAnswer ? Color.rgb(56, 140, 99) : rarityColor(tm.rarity));
            drawShadow(c, l, t, r, b, 24);
            fillRoundShader(c, l, t, r, b, 24, Color.rgb(29, 78, 67), Color.rgb(12, 39, 34));
            strokeRound(c, l, t, r, b, 24, border, selected || isAnswer ? 4f : 2f);
            text(c, "ABCD".substring(i, 1), 28, true, Color.rgb(235, 198, 124), l + 26, t + 48, Paint.Align.LEFT);
            text(c, tm.term, tm.term.length() <= 6 ? 38 : 32, true, Color.rgb(247, 242, 222), l + 80, t + oh / 2f + 12, Paint.Align.LEFT);
            text(c, "主题域 · " + tm.domain, 22, false, Color.rgb(174, 202, 187), r - 26, t + oh - 24, Paint.Align.RIGHT);
            hot(l, t, r, b, "quizans", String.valueOf(i));
        }
        float fy = H - 128;
        if (quizFb.length() > 0) textIn(c, quizFb, 28, true, quizSel == quizAns ? Color.rgb(36, 124, 87) : RED, 40, fy - 26, 740, fy + 24, Paint.Align.LEFT);
        float nl = 870, nt = fy - 34, nr = 1040, nb = fy + 32;
        fillRound(c, nl, nt, nr, nb, 20, INK);
        textIn(c, "下一题", 28, true, Color.WHITE, nl, nt, nr, nb, Paint.Align.CENTER);
        hot(nl, nt, nr, nb, "quiznext", "");
    }

    String todayEarnText() {
        int today = today().equals(st.earnDate) ? st.earnToday : 0;
        if (today >= 5) return "（今日已达上限 5/5）";
        return "（" + today + "/5）";
    }

    // ---------- rewrite ----------
    void paintRewrite(Canvas c) {
        text(c, "材料改写", 38, true, INK, 30, 336, Paint.Align.LEFT);
        text(c, "看材料原话，选出最贴切的规范表达。今日答题奖励 " + todayEarnText(), 22, false, MUTED, 200, 334, Paint.Align.LEFT);
        if (rwExpr == null) return;
        float ql = 40, qt = 382, qr = 1040, qb = qt + 260;
        fillRound(c, ql, qt, qr, qb, 30, Color.rgb(249, 241, 228));
        strokeRound(c, ql, qt, qr, qb, 30, Color.rgb(207, 190, 158), 2f);
        text(c, "材料语言 · " + rwExpr.category, 25, true, Color.rgb(60, 120, 100), ql + 30, qt + 44, Paint.Align.LEFT);
        drawWrap(c, rwExpr.material, 31, false, INK, ql + 30, qt + 64, qr - 30, 4);

        float y0 = qb + 26;
        float bottomArea = 160;
        float avail = H - y0 - bottomArea - 20;
        float gap = 16;
        float oh = Math.min(240f, Math.max(105f, (avail - 3 * gap) / 4f));
        for (int i = 0; i < 4 && i < rwOpts.size(); i++) {
            float l = 40, t = y0 + i * (oh + gap), r = 1040, b = t + oh;
            boolean selected = rwSel == i;
            boolean isAnswer = rwSel >= 0 && i == rwAns;
            int bc = selected && !isAnswer ? RED : (isAnswer ? Color.rgb(46, 134, 97) : Color.rgb(168, 148, 112));
            drawShadow(c, l, t, r, b, 24);
            fillRound(c, l, t, r, b, 24, Color.rgb(249, 244, 232));
            strokeRound(c, l, t, r, b, 24, bc, selected || isAnswer ? 4f : 2f);
            text(c, "ABCD".substring(i, 1), 28, true, Color.rgb(150, 125, 78), l + 26, t + oh / 2f + 10, Paint.Align.LEFT);
            text(c, rwOpts.get(i), rwOpts.get(i).length() <= 8 ? 34 : 29, true, INK, l + 80, t + oh / 2f + 12, Paint.Align.LEFT);
            hot(l, t, r, b, "rwans", String.valueOf(i));
        }
        float fy = H - 134;
        if (rwFb.length() > 0) textIn(c, rwFb, 28, true, rwSel == rwAns ? Color.rgb(36, 124, 87) : RED, 40, fy - 28, 740, fy + 24, Paint.Align.LEFT);
        float nl = 870, nt = fy - 36, nr = 1040, nb = fy + 30;
        fillRound(c, nl, nt, nr, nb, 20, INK);
        textIn(c, "下一题", 28, true, Color.WHITE, nl, nt, nr, nb, Paint.Align.CENTER);
        hot(nl, nt, nr, nb, "rwnext", "");
    }

    // ---------- my words ----------
    void paintMyWords(Canvas c) {
        text(c, "我的词库", 38, true, INK, 30, 336, Paint.Align.LEFT);
        drawWrap(c, "自定义词只在练习与词义速配中使用，不进入官方抽卡池，也不影响官方图鉴和保底。", 21, false, MUTED, 200, 306, 1050, 2);

        String[] labels = { "＋ 添加自定义词", "批量粘贴导入", "导入词库包（JSON / CSV）", "导出我的词库包", "导出完整存档", "导入完整存档" };
        String[] actions = { "addword", "batch", "importlib", "exportlib", "exportsave", "importsave" };
        float y = 378;
        for (int i = 0; i < labels.length; i++) {
            float l = 40, t = y + i * 86, r = 1040, b = t + 68;
            fillRound(c, l, t, r, b, 20, i < 3 ? INK2 : Color.rgb(208, 196, 173));
            textIn(c, labels[i], 28, true, i < 3 ? Color.WHITE : INK, l + 28, t, r - 28, b, Paint.Align.LEFT);
            text(c, "›", 34, true, i < 3 ? Color.rgb(166, 221, 193) : Color.rgb(90, 80, 64), r - 28, t + 45, Paint.Align.RIGHT);
            hot(l, t, r, b, actions[i], "");
        }
        float listTop = 378 + 6 * 86 + 20;
        text(c, "我的自定义词（" + st.custom.size() + " 条）", 29, true, INK, 40, listTop + 20, Paint.Align.LEFT);
        int perPage = H >= 2000f ? 5 : 4;
        int pages = Math.max(1, (st.custom.size() + perPage - 1) / perPage);
        if (myPage >= pages) myPage = pages - 1;
        if (myPage < 0) myPage = 0;
        float remain = H - (listTop + 40) - 110;
        perPage = Math.max(1, Math.min(perPage, (int) (remain / 96)));
        pages = Math.max(1, (st.custom.size() + perPage - 1) / perPage);
        if (myPage >= pages) myPage = pages - 1;
        float itemH = Math.min(96f, remain / perPage);
        int start = myPage * perPage;
        for (int i = 0; i < perPage; i++) {
            int idx = start + i;
            if (idx >= st.custom.size()) break;
            Term t = st.custom.get(idx);
            float l = 40, top = listTop + 40 + i * itemH, r = 1040, b = top + itemH - 10;
            fillRound(c, l, top, r, b, 16, Color.rgb(236, 228, 212));
            strokeRound(c, l, top, r, b, 16, Color.rgb(206, 192, 165), 1.5f);
            text(c, t.term, 28, true, INK, l + 22, top + 38, Paint.Align.LEFT);
            text(c, "· " + t.domain, 22, false, TEAL, l + 22 + measure(t.term, 28, true) + 16, top + 36, Paint.Align.LEFT);
            String def = t.definition == null ? "" : t.definition;
            if (def.length() > 28) def = def.substring(0, 28) + "…";
            text(c, def, 22, false, MUTED, l + 22, top + 68, Paint.Align.LEFT);
        }
        if (st.custom.isEmpty()) {
            textIn(c, "还没有自定义词。点上方按钮手动添加，或粘贴批量导入。", 24, false, MUTED, 40, listTop + 50, 1040, listTop + 120, Paint.Align.LEFT);
        }
        if (st.custom.size() > perPage) {
            float py = H - 84;
            float pl = 40, pt = py - 26, pr = 190, pb = py + 34;
            fillRound(c, pl, pt, pr, pb, 18, myPage > 0 ? INK : Color.rgb(198, 188, 168));
            textIn(c, "上一页", 24, true, Color.WHITE, pl, pt, pr, pb, Paint.Align.CENTER);
            if (myPage > 0) hot(pl, pt, pr, pb, "myprev", "");
            float nl = 880, nt = py - 26, nr = 1040, nb = py + 34;
            fillRound(c, nl, nt, nr, nb, 18, myPage < pages - 1 ? INK : Color.rgb(198, 188, 168));
            textIn(c, "下一页", 24, true, Color.WHITE, nl, nt, nr, nb, Paint.Align.CENTER);
            if (myPage < pages - 1) hot(nl, nt, nr, nb, "mynext", "");
            text(c, "第 " + (myPage + 1) + "/" + pages + " 页", 23, false, MUTED, 540, py + 12, Paint.Align.CENTER);
        }
    }

    float measure(String s, float size, boolean bold) {
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setTypeface(bold ? BOLD : REG);
        p.setTextSize(size);
        return p.measureText(s == null ? "" : s);
    }

    // ---------- detail overlay ----------
    void paintDetail(Canvas c) {
        if (detailTerm == null) return;
        Paint scrim = new Paint();
        scrim.setColor(Color.argb(155, 7, 20, 17));
        c.drawRect(0, 0, W, H, scrim);
        Term t = detailTerm;
        float boxW = 970, boxH = Math.min(1400f, H - 220f);
        float bl = (W - boxW) / 2f, bt = Math.max(110f, (H - boxH) / 2f - 20f), br = bl + boxW, bb = bt + boxH;
        detailTop = bt; detailBottom = bb;
        fillRound(c, bl + 6, bt + 10, br + 6, bb + 10, 36, Color.argb(70, 0, 0, 0));
        fillRoundShader(c, bl, bt, br, bb, 36, Color.rgb(30, 80, 69), Color.rgb(10, 34, 30));
        strokeRound(c, bl + 2, bt + 2, br - 2, bb - 2, 34, rarityColor(t.rarity), 3f);

        float pad = 44;
        float pillL = bl + pad, pillT = bt + 40, pillR = pillL + 190, pillB = pillT + 46;
        fillRound(c, pillL, pillT, pillR, pillB, 16, rarityColor(t.rarity));
        textIn(c, rarityName(t.rarity), 24, true, Color.WHITE, pillL, pillT, pillR, pillB, Paint.Align.CENTER);
        text(c, t.domain, 27, true, Color.rgb(236, 200, 127), br - pad, bt + 72, Paint.Align.RIGHT);
        boolean owned = isOwned(t.id);
        if (!owned) text(c, "未拥有", 24, true, Color.rgb(190, 178, 155), br - pad, bt + 112, Paint.Align.RIGHT);

        float ty = bt + 150;
        drawWrap(c, t.term, t.term.length() <= 4 ? 60 : (t.term.length() <= 6 ? 50 : 42), true, Color.rgb(250, 245, 225), bl + pad, ty, br - pad, 2);
        float lineY = bt + 285;
        Paint lp = new Paint(); lp.setColor(Color.rgb(76, 139, 119)); lp.setStrokeWidth(1.5f);
        c.drawLine(bl + pad, lineY, br - pad, lineY, lp);

        float y = lineY + 26;
        text(c, "释义", 26, true, Color.rgb(236, 200, 127), bl + pad, y + 24, Paint.Align.LEFT);
        y += 38;
        drawWrap(c, t.definition.length() == 0 ? "（暂无）" : t.definition, 31, false, Color.rgb(220, 235, 225), bl + pad, y, br - pad, 4);
        y += 31 * 1.45f * 4 + 26;

        String ex = (t.material != null && t.material.length() > 0) ? t.material : (t.example == null ? "" : t.example);
        text(c, ex.length() > 0 ? "材料场景 / 例句" : "适用场景", 26, true, Color.rgb(236, 200, 127), bl + pad, y + 24, Paint.Align.LEFT);
        y += 38;
        String body = ex.length() > 0 ? ex : ((t.scene == null || t.scene.length() == 0) ? "概括题、对策题、大作文" : t.scene);
        drawWrap(c, body, 28, false, Color.rgb(207, 226, 214), bl + pad, y, br - pad, 5);

        float footY = bb - 190;
        String src = (t.source == null || t.source.length() == 0) ? "来源：规范词词库" : "来源：" + t.source;
        text(c, src, 22, false, Color.rgb(145, 183, 164), bl + pad, footY, Paint.Align.LEFT);
        if (t.scene != null && t.scene.length() > 0) text(c, "场景：" + t.scene, 22, false, Color.rgb(145, 183, 164), bl + pad, footY + 32, Paint.Align.LEFT);

        float btnTop = bb - 112, btnH = 72;
        float closeL = bl + pad, closeR = closeL + 220;
        fillRound(c, closeL, btnTop, closeR, btnTop + btnH, 20, Color.rgb(53, 103, 86));
        textIn(c, "关闭", 28, true, Color.WHITE, closeL, btnTop, closeR, btnTop + btnH, Paint.Align.CENTER);
        detailHots.add(new Hot(closeL, btnTop, closeR, btnTop + btnH, "closedetail", ""));

        int cost = "gold".equals(t.rarity) ? 400 : ("purple".equals(t.rarity) ? 120 : 25);
        if (!owned) {
            boolean can = st.dust >= cost;
            boolean isGold = "gold".equals(t.rarity);
            float craftW = isGold ? 280 : 300;
            float craftL = br - pad - craftW, craftR = br - pad;
            fillRound(c, craftL, btnTop, craftR, btnTop + btnH, 20, can ? GOLD : Color.rgb(104, 92, 72));
            textIn(c, "合成（" + cost + " 墨屑）", isGold ? 23 : 26, true, Color.WHITE, craftL, btnTop, craftR, btnTop + btnH, Paint.Align.CENTER);
            if (can) detailHots.add(new Hot(craftL, btnTop, craftR, btnTop + btnH, "craft", t.id));
            if (isGold) {
                boolean isWish = t.id.equals(st.wishId);
                float wishW = 200;
                float wishR = craftL - 18, wishL = wishR - wishW;
                fillRound(c, wishL, btnTop, wishR, btnTop + btnH, 20, isWish ? Color.rgb(104, 92, 72) : PURPLE);
                textIn(c, isWish ? "已是心愿" : "设为心愿", 23, true, Color.WHITE, wishL, btnTop, wishR, btnTop + btnH, Paint.Align.CENTER);
                if (!isWish) detailHots.add(new Hot(wishL, btnTop, wishR, btnTop + btnH, "setwish", t.id));
            }
        } else {
            textIn(c, "已拥有该词卡", 27, true, Color.rgb(166, 221, 193), br - pad - 300, btnTop, br - pad, btnTop + btnH, Paint.Align.RIGHT);
        }
    }

    // ---------- touch ----------
    float vx(MotionEvent e) { return e.getX() / scale - offX; }
    float vy(MotionEvent e) { return e.getY() / scale; }

    @Override
    public boolean onTouchEvent(MotionEvent e) {
        float x = vx(e), y = vy(e);
        int action = e.getActionMasked();
        if (action == MotionEvent.ACTION_DOWN) {
            resultDownX = x;
            resultStartScroll = resultScroll;
            resultMoved = false;
            resultDragging = tab == 0 && detailTerm == null && !useGridView && !lastPack.isEmpty() && y >= resultTouchY0 && y <= resultTouchY1 + 20 && x >= 20 && x <= 1060;
            if (resultDragging) return true;
            // 其他情况在 ACTION_UP 处理点击
            return true;
        }
        if (action == MotionEvent.ACTION_MOVE) {
            if (resultDragging) {
                float dx = x - resultDownX;
                if (Math.abs(dx) > 14) resultMoved = true;
                resultScroll = Math.max(0, Math.min(resultMaxScroll, resultStartScroll - dx));
                invalidate();
                return true;
            }
            return true;
        }
        if (action == MotionEvent.ACTION_UP) {
            if (resultDragging) {
                resultDragging = false;
                if (!resultMoved) handleTap(x, y);
                return true;
            }
            handleTap(x, y);
            return true;
        }
        if (action == MotionEvent.ACTION_CANCEL) {
            resultDragging = false;
            return true;
        }
        return super.onTouchEvent(e);
    }

    void handleTap(float x, float y) {
        if (detailTerm != null) { detailTap(x, y); return; }
        for (int i = hots.size() - 1; i >= 0; i--) {
            Hot h = hots.get(i);
            if (h.hit(x, y)) { handleAction(h); return; }
        }
    }

    void detailTap(float x, float y) {
        for (int i = detailHots.size() - 1; i >= 0; i--) {
            Hot h = detailHots.get(i);
            if (h.hit(x, y)) {
                if ("closedetail".equals(h.action)) { closeDetail(); return; }
                if ("setwish".equals(h.action)) {
                    Term tw = byId.get(h.arg);
                    if (tw != null && "gold".equals(tw.rarity) && !isOwned(tw.id)) {
                        st.wishId = tw.id; saveState(); statusMsg = "今日心愿已设为「" + tw.term + "」";
                        invalidate();
                    }
                    return;
                }
                if ("craft".equals(h.action)) {
                    Term tw = byId.get(h.arg);
                    if (tw == null) return;
                    int cost = "gold".equals(tw.rarity) ? 400 : ("purple".equals(tw.rarity) ? 120 : 25);
                    if (st.dust >= cost && !isOwned(tw.id)) {
                        st.dust -= cost; st.owned.add(tw.id); saveState();
                        statusMsg = "已合成「" + tw.term + "」";
                        closeDetail(); return;
                    }
                }
                return;
            }
        }
        float boxW = 970;
        float boxH = Math.min(1400f, H - 220f);
        float bl = (W - boxW) / 2f, bt = Math.max(110f, (H - boxH) / 2f - 20f);
        if (!(x >= bl && x <= bl + boxW && y >= bt && y <= bt + boxH)) closeDetail();
    }

    void closeDetail() {
        detailTerm = null;
        invalidate();
    }

    void openDetail(String id) {
        Term t = byId.get(id);
        if (t == null) return;
        detailTerm = t;
        invalidate();
    }

    void handleAction(Hot h) {
        String a = h.action;
        if ("tab".equals(a)) {
            tab = Integer.parseInt(h.arg);
            if (tab == 2 && quizSel >= 0) newQuiz();
            if (tab == 3 && rwSel >= 0) newRewrite();
            invalidate();
        } else if ("draw:1".equals(a)) doDraw(1, "");
        else if ("draw:2".equals(a)) { if (lastPack.isEmpty() || packKind != 2) showThemePicker(); else showThemePicker(); }
        else if ("draw:3".equals(a)) doDraw(3, "");
        else if ("revealall".equals(a)) {
            handler.removeCallbacks(this); revealCount = lastPack.size(); statusMsg = ""; invalidate();
        } else if ("detail".equals(a)) openDetail(h.arg);
        else if ("colrar".equals(a)) { colRarity = h.arg; colPage = 0; invalidate(); }
        else if ("colprev".equals(a)) { if (colPage > 0) { colPage--; invalidate(); } }
        else if ("colnext".equals(a)) { colPage++; invalidate(); }
        else if ("search".equals(a)) act.showSearchDialog(this);
        else if ("quizans".equals(a)) answerQuiz(Integer.parseInt(h.arg));
        else if ("quiznext".equals(a)) newQuiz();
        else if ("rwans".equals(a)) answerRewrite(Integer.parseInt(h.arg));
        else if ("rwnext".equals(a)) newRewrite();
        else if ("myprev".equals(a)) { if (myPage > 0) { myPage--; invalidate(); } }
        else if ("mynext".equals(a)) { myPage++; invalidate(); }
        else if ("addword".equals(a)) act.showAddWordDialog(this);
        else if ("batch".equals(a)) act.showBatchDialog(this);
        else if ("importlib".equals(a)) act.pickLibraryFile();
        else if ("exportlib".equals(a)) act.exportLibraryFile(buildLibraryPackJson());
        else if ("exportsave".equals(a)) act.exportSaveFile(stateJson());
        else if ("importsave".equals(a)) act.pickSaveFile();
    }

    void showThemePicker() {
        final String[] domains = { "全部", "经济发展", "政府治理", "综合", "民生保障", "城乡发展", "文化建设", "科技创新", "法治建设", "生态文明", "基层治理", "思想认识", "党建作风" };
        pendingDomains = domains;
        new android.app.AlertDialog.Builder(act)
                .setTitle("选择主题域")
                .setItems(domains, this)
                .show();
    }

    public boolean handleBack() {
        if (detailTerm != null) { closeDetail(); return true; }
        return false;
    }
}
