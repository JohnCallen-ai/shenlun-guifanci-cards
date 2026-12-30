using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace ShenlunCards
{
    public class Term
    {
        public string id;
        public string term;
        public string definition;
        public string scene;
        public string domain;
        public string source;
        public string source_type;
        public string date;
        public int count;
        public string material;
        public string example;
        public string rarity;
        public int difficulty;
    }

    public class Expr
    {
        public string id;
        public string category;
        public string domain;
        public string material;
        public List<string> expressions;
    }

    public class GameState
    {
        public int ink = 3;
        public int dust = 0;
        public int pity = 0;
        public string lastDailyDate = "";
        public string wishId = "";
        public List<string> owned = new List<string>();
        public string earnDate = "";
        public int earnToday = 0;
        public List<Term> custom = new List<Term>();
    }

    public class PackItem
    {
        public Term term;
        public bool isNew;
        public int dust;
    }

    public class Hot
    {
        public Rectangle rect;
        public string action;
        public string arg;
        public Hot(Rectangle r, string a, string arg0) { rect = r; action = a; arg = arg0; }
    }

    public class MainForm : Form
    {
        JavaScriptSerializer ser = new JavaScriptSerializer();
        List<Term> official = new List<Term>();
        Dictionary<string, Term> officialById = new Dictionary<string, Term>();
        Dictionary<string, Term> officialByTerm = new Dictionary<string, Term>();
        List<Expr> expressions = new List<Expr>();
        Dictionary<string, List<Term>> byRarity = new Dictionary<string, List<Term>>();
        string[] domains = new string[] { "全部", "经济发展", "政府治理", "综合", "民生保障", "城乡发展", "文化建设", "科技创新", "法治建设", "生态文明", "基层治理", "思想认识", "党建作风" };
        GameState state = new GameState();
        string savePath;
        Random rng = new Random();
        int currentTab = 0;
        List<Hot> hots = new List<Hot>();
        Hot hoverHot = null;
        Dictionary<string, Font> fonts = new Dictionary<string, Font>();

        // controls
        ComboBox cmbTheme;
        TextBox txtSearch;
        TextBox txtTerm, txtDef, txtScene, txtDomain, txtExample;
        TextBox txtBatch;
        ListBox lstCustom;

        // draw state
        List<PackItem> lastPack = new List<PackItem>();
        int revealedCount = 0;
        int packKind = 0; // 0 none, 1 daily, 2 theme, 3 new
        System.Windows.Forms.Timer revealTimer = new System.Windows.Forms.Timer();
        string statusMsg = "";
        string selectedDomain = "全部";

        // collection state
        int colPage = 0;
        string colRarity = "all";

        // quiz state
        Term quizTerm;
        string quizQuestion = "";
        List<Term> quizOptions = new List<Term>();
        int quizAnswer = -1;
        int quizSelected = -1;
        string quizFeedback = "";

        // rewrite state
        Expr rwExpr;
        List<string> rwOptions = new List<string>();
        int rwAnswer = -1;
        int rwSelected = -1;
        string rwFeedback = "";

        // detail overlay
        Term detailTerm = null;
        bool detailOwned = false;

        // colors
        Color paper = Color.FromArgb(244, 237, 222);
        Color paperDark = Color.FromArgb(232, 222, 201);
        Color ink = Color.FromArgb(17, 43, 38);
        Color ink2 = Color.FromArgb(23, 67, 58);
        Color teal = Color.FromArgb(42, 127, 108);
        Color gold = Color.FromArgb(190, 145, 62);
        Color purple = Color.FromArgb(112, 86, 164);
        Color blue = Color.FromArgb(56, 119, 153);
        Color red = Color.FromArgb(180, 58, 50);

        public MainForm()
        {
            ser.MaxJsonLength = int.MaxValue;
            ser.RecursionLimit = 100;
            Text = "申论规范词 · 词卡图鉴";
            ClientSize = new Size(1200, 790);
            MinimumSize = new Size(1120, 740);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = paper;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            savePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShenlunCards", "save.json");
            LoadLibrary();
            LoadState();
            BuildControls();
            ToggleTabControls();
            revealTimer.Interval = 130;
            revealTimer.Tick += new EventHandler(RevealTimer_Tick);
            NewQuiz();
            NewRewrite();
            MouseDown += new MouseEventHandler(Form_MouseClick);
            MouseMove += new MouseEventHandler(Form_MouseMove);
            KeyPreview = true;
            KeyDown += new KeyEventHandler(Form_KeyDown);
        }

        void LoadLibrary()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("library.json"))
            {
                if (s == null) throw new Exception("内嵌词库缺失");
                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                {
                    string json = sr.ReadToEnd();
                    Dictionary<string, object> root = (Dictionary<string, object>)ser.DeserializeObject(json);
                    object[] arr = (object[])root["terms"];
                    foreach (object o in arr)
                    {
                        Dictionary<string, object> d = (Dictionary<string, object>)o;
                        Term t = new Term();
                        t.id = GetStr(d, "id"); t.term = GetStr(d, "term"); t.definition = GetStr(d, "definition");
                        t.scene = GetStr(d, "scene"); t.domain = GetStr(d, "domain"); t.source = GetStr(d, "source");
                        t.source_type = GetStr(d, "source_type"); t.date = GetStr(d, "date"); t.count = GetInt(d, "count");
                        t.material = GetStr(d, "material"); t.example = GetStr(d, "example"); t.rarity = GetStr(d, "rarity");
                        t.difficulty = GetInt(d, "difficulty");
                        if (string.IsNullOrEmpty(t.rarity)) t.rarity = "blue";
                        if (string.IsNullOrEmpty(t.domain)) t.domain = "综合";
                        official.Add(t);
                        officialById[t.id] = t;
                        if (!officialByTerm.ContainsKey(t.term)) officialByTerm[t.term] = t;
                    }
                    object[] exArr = (object[])root["expressions"];
                    foreach (object o in exArr)
                    {
                        Dictionary<string, object> d = (Dictionary<string, object>)o;
                        Expr ex = new Expr();
                        ex.id = GetStr(d, "id"); ex.category = GetStr(d, "category"); ex.domain = GetStr(d, "domain"); ex.material = GetStr(d, "material");
                        ex.expressions = new List<string>();
                        object[] vs = (object[])d["expressions"];
                        foreach (object v in vs) ex.expressions.Add(Convert.ToString(v));
                        if (ex.expressions.Count > 0) expressions.Add(ex);
                    }
                }
            }
            byRarity["blue"] = official.Where(t => t.rarity == "blue").ToList();
            byRarity["purple"] = official.Where(t => t.rarity == "purple").ToList();
            byRarity["gold"] = official.Where(t => t.rarity == "gold").ToList();
        }

        string GetStr(Dictionary<string, object> d, string k)
        {
            object v;
            if (d.TryGetValue(k, out v) && v != null) return Convert.ToString(v);
            return "";
        }
        int GetInt(Dictionary<string, object> d, string k)
        {
            object v;
            if (d.TryGetValue(k, out v) && v != null)
            {
                int n; if (int.TryParse(Convert.ToString(v), out n)) return n;
            }
            return 0;
        }

        void LoadState()
        {
            try
            {
                if (File.Exists(savePath))
                {
                    string json = File.ReadAllText(savePath, Encoding.UTF8);
                    GameState loaded = ser.Deserialize<GameState>(json);
                    if (loaded != null)
                    {
                        state = loaded;
                        if (state.owned == null) state.owned = new List<string>();
                        if (state.custom == null) state.custom = new List<Term>();
                    }
                }
            }
            catch { state = new GameState(); }
            if (state.ink < 0) state.ink = 0;
        }

        void SaveState()
        {
            try
            {
                string dir = Path.GetDirectoryName(savePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(savePath, ser.Serialize(state), new UTF8Encoding(false));
            }
            catch { }
        }

        bool IsOwned(string id) { return state.owned.Contains(id); }
        int OwnedCount() { return state.owned.Count; }

        string RarityName(string r)
        {
            if (r == "gold") return "金 · 核心";
            if (r == "purple") return "紫 · 进阶";
            return "蓝 · 基础";
        }
        Color RarityColor(string r)
        {
            if (r == "gold") return gold;
            if (r == "purple") return purple;
            return blue;
        }

        Font GetFont(float size, FontStyle style)
        {
            string key = size.ToString(CultureInfo.InvariantCulture) + "_" + ((int)style);
            Font f;
            if (!fonts.TryGetValue(key, out f))
            {
                f = new Font("Microsoft YaHei UI", size, style);
                fonts[key] = f;
            }
            return f;
        }

        void BuildControls()
        {
            cmbTheme = new ComboBox();
            cmbTheme.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (string d in domains) cmbTheme.Items.Add(d);
            cmbTheme.SelectedItem = "全部";
            cmbTheme.Font = new Font("Microsoft YaHei UI", 10f);
            cmbTheme.Location = new Point(490, 409);
            cmbTheme.Size = new Size(200, 30);
            cmbTheme.SelectedIndexChanged += delegate { selectedDomain = Convert.ToString(cmbTheme.SelectedItem); Invalidate(); };
            Controls.Add(cmbTheme);

            txtSearch = new TextBox();
            txtSearch.Font = new Font("Microsoft YaHei UI", 10f);
            txtSearch.Location = new Point(880, 137);
            txtSearch.Size = new Size(250, 30);
            txtSearch.TextChanged += delegate { colPage = 0; Invalidate(); };
            Controls.Add(txtSearch);

            txtTerm = MakeTextBox(58, 188, 190);
            txtDef = MakeTextBox(266, 188, 440);
            txtScene = MakeTextBox(724, 188, 200);
            txtDomain = MakeTextBox(942, 188, 188);
            txtDomain.Text = "综合";
            txtExample = MakeTextBox(58, 242, 1040);
            Button btnAdd = MakeButton("添加自定义词", 58, 286, 170, 34);
            btnAdd.Click += delegate { AddCustomTerm(); };
            txtBatch = new TextBox();
            txtBatch.Multiline = true;
            txtBatch.ScrollBars = ScrollBars.Vertical;
            txtBatch.Font = new Font("Microsoft YaHei UI", 10f);
            txtBatch.Location = new Point(58, 365);
            txtBatch.Size = new Size(760, 140);
            txtBatch.Text = "";
            Controls.Add(txtBatch);
            Button btnBatch = MakeButton("导入粘贴内容", 840, 365, 190, 34);
            btnBatch.Click += delegate { ImportBatchText(txtBatch.Text); };
            Button btnFile = MakeButton("导入 CSV / JSON 词库包", 840, 412, 190, 34);
            btnFile.Click += delegate { ImportCustomFile(); };
            Button btnExport = MakeButton("导出我的词库包", 840, 459, 190, 34);
            btnExport.Click += delegate { ExportCustomPack(); };
            Button btnSaveOut = MakeButton("导出完整存档", 840, 506, 190, 34);
            btnSaveOut.Click += delegate { ExportSave(); };
            Button btnSaveIn = MakeButton("导入完整存档", 840, 553, 190, 34);
            btnSaveIn.Click += delegate { ImportSave(); };
            lstCustom = new ListBox();
            lstCustom.Font = new Font("Microsoft YaHei UI", 10f);
            lstCustom.Location = new Point(58, 540);
            lstCustom.Size = new Size(760, 180);
            Controls.Add(lstCustom);
        }

        TextBox MakeTextBox(int x, int y, int w)
        {
            TextBox tb = new TextBox();
            tb.Font = new Font("Microsoft YaHei UI", 10f);
            tb.Location = new Point(x, y);
            tb.Size = new Size(w, 30);
            Controls.Add(tb);
            return tb;
        }

        Button MakeButton(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.Font = new Font("Microsoft YaHei UI", 10f);
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = ink2;
            b.ForeColor = Color.White;
            b.FlatAppearance.BorderSize = 0;
            Controls.Add(b);
            return b;
        }

        void ToggleTabControls()
        {
            bool draw = currentTab == 0;
            bool col = currentTab == 1;
            bool mine = currentTab == 4;
            cmbTheme.Visible = draw;
            txtSearch.Visible = col;
            txtTerm.Visible = txtDef.Visible = txtScene.Visible = txtDomain.Visible = txtExample.Visible = mine;
            txtBatch.Visible = mine;
            lstCustom.Visible = mine;
            foreach (Control c in Controls)
            {
                if (c is Button) c.Visible = mine;
            }
            if (mine) RefreshCustomList();
        }

        void RefreshCustomList()
        {
            lstCustom.Items.Clear();
            foreach (Term t in state.custom)
                lstCustom.Items.Add(t.term + " ｜ " + ((t.definition ?? "").Length > 30 ? t.definition.Substring(0, 30) + "…" : (t.definition ?? "")));
        }

        // ---------------- 数据操作 ----------------
        string Today() { return DateTime.Today.ToString("yyyy-MM-dd"); }

        string Md5Short(string s)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] b = md5.ComputeHash(Encoding.UTF8.GetBytes(s));
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < 5; i++) sb.Append(b[i].ToString("x2"));
                return sb.ToString();
            }
        }

        Term PickRandom(List<Term> pool, HashSet<string> exclude)
        {
            List<Term> avail = pool.Where(t => !exclude.Contains(t.term)).ToList();
            if (avail.Count == 0) avail = pool;
            return avail[rng.Next(avail.Count)];
        }

        List<PackItem> DrawPack(int kind, string domain)
        {
            List<Term> basePool = official;
            bool isTheme = false;
            if (kind == 3)
            {
                List<Term> newPool = official.Where(t => t.source_type == "curated" || t.source_type == "firefly").ToList();
                if (newPool.Count >= 12) basePool = newPool;
            }
            else if (kind == 2 && !string.IsNullOrEmpty(domain))
            {
                List<Term> domPool = official.Where(t => t.domain == domain).ToList();
                if (domPool.Count >= 12) { basePool = domPool; isTheme = true; }
            }
            bool strictPool = isTheme || kind == 3;
            Dictionary<string, List<Term>> pools = new Dictionary<string, List<Term>>();
            pools["blue"] = basePool.Where(t => t.rarity == "blue").ToList();
            pools["purple"] = basePool.Where(t => t.rarity == "purple").ToList();
            pools["gold"] = basePool.Where(t => t.rarity == "gold").ToList();
            if (!strictPool)
                foreach (string rr in new string[] { "blue", "purple", "gold" })
                    if (pools[rr].Count == 0) pools[rr] = byRarity[rr];

            List<PackItem> res = new List<PackItem>();
            bool forceGold = state.pity >= 5;
            bool gotGold = false;
            bool gotPurplePlus = false;
            HashSet<string> used = new HashSet<string>();

            for (int i = 0; i < 5; i++)
            {
                string r;
                if (forceGold && i == 4) r = "gold";
                else
                {
                    double v = rng.NextDouble();
                    if (v < 0.70) r = "blue"; else if (v < 0.95) r = "purple"; else r = "gold";
                }
                List<Term> pool = pools[r];
                if (strictPool && pool.Count == 0)
                {
                    // 主题包/新词包严格保持在所选范围：该范围没有金卡时，金卡降级为紫卡（没有紫卡则蓝卡），不跨范围补卡。
                    if (pools["purple"].Count > 0) { r = "purple"; pool = pools["purple"]; }
                    else if (pools["blue"].Count > 0) { r = "blue"; pool = pools["blue"]; }
                    else pool = byRarity[r];
                }
                if (r == "gold" && !string.IsNullOrEmpty(state.wishId) && !gotGold)
                {
                    Term wish;
                    if (officialById.TryGetValue(state.wishId, out wish) && wish.rarity == "gold" && !IsOwned(wish.id) && !used.Contains(wish.term) && rng.NextDouble() < 0.5)
                    {
                        AddPackItem(res, wish, used, ref gotGold, ref gotPurplePlus);
                        continue;
                    }
                }
                Term pick = PickRandom(pool, used);
                AddPackItem(res, pick, used, ref gotGold, ref gotPurplePlus);
            }
            if (!gotPurplePlus)
            {
                PackItem last = res[res.Count - 1];
                if (last.isNew) { state.owned.Remove(last.term.id); }
                else { state.dust -= last.dust; }
                used.Remove(last.term.term);
                List<Term> pp = pools["purple"].Count > 0 ? pools["purple"] : byRarity["purple"];
                Term p = PickRandom(pp, used);
                PackItem pi = MakePackItem(p);
                res[res.Count - 1] = pi;
                gotPurplePlus = true;
            }
            if (gotGold) state.pity = 0; else if (state.pity < 5) state.pity++;
            SaveState();
            return res;
        }

        void AddPackItem(List<PackItem> res, Term t, HashSet<string> used, ref bool gotGold, ref bool gotPurplePlus)
        {
            used.Add(t.term);
            if (t.rarity == "gold") gotGold = true;
            if (t.rarity == "purple" || t.rarity == "gold") gotPurplePlus = true;
            PackItem pi = MakePackItem(t);
            res.Add(pi);
        }

        PackItem MakePackItem(Term t)
        {
            PackItem pi = new PackItem();
            pi.term = t;
            if (IsOwned(t.id)) { pi.isNew = false; pi.dust = t.rarity == "gold" ? 80 : (t.rarity == "purple" ? 20 : 5); state.dust += pi.dust; }
            else { pi.isNew = true; pi.dust = 0; state.owned.Add(t.id); }
            return pi;
        }

        bool IsDailyAvailable() { return state.lastDailyDate != Today(); }

        void DoDraw(int kind, string domain)
        {
            if (kind == 1)
            {
                if (!IsDailyAvailable()) { statusMsg = "今日日课包已领，明日再来。"; return; }
                state.lastDailyDate = Today();
            }
            else
            {
                if (state.ink < 1) { statusMsg = "墨引不足，去「词义速配」或「材料改写」答题赚取。"; Invalidate(); return; }
                state.ink--;
            }
            packKind = kind;
            revealTimer.Stop();
            lastPack = DrawPack(kind, domain);
            revealedCount = 0;
            statusMsg = kind == 1 ? "日课包已拆开，正在翻牌……" : "已消耗 1 墨引，正在翻牌……";
            revealTimer.Start();
            SaveState();
            Invalidate();
        }

        void RevealTimer_Tick(object sender, EventArgs e)
        {
            if (revealedCount < lastPack.Count)
            {
                revealedCount++;
                Invalidate();
            }
            else { revealTimer.Stop(); statusMsg = ""; Invalidate(); }
        }

        void RevealAll()
        {
            revealTimer.Stop();
            revealedCount = lastPack.Count;
            statusMsg = "";
            Invalidate();
        }

        bool RewardInk()
        {
            if (state.earnDate != Today()) { state.earnDate = Today(); state.earnToday = 0; }
            if (state.earnToday >= 5) return false;
            state.earnToday++;
            state.ink++;
            SaveState();
            return true;
        }

        // ---------------- 词义速配 ----------------
        void NewQuiz()
        {
            List<Term> pool = official.Where(t => t.definition != null && t.definition.Length >= 8 && t.definition.Length <= 90).ToList();
            if (state.custom.Count > 0) pool.AddRange(state.custom);
            if (pool.Count < 4) pool = official;
            quizTerm = pool[rng.Next(pool.Count)];
            bool useMaterial = !string.IsNullOrEmpty(quizTerm.material) && quizTerm.material.Length >= 8 && rng.Next(2) == 0;
            quizQuestion = useMaterial ? "材料：\n" + quizTerm.material : "释义：\n" + quizTerm.definition;
            List<Term> opts = new List<Term>(); opts.Add(quizTerm);
            List<Term> sameDomain = pool.Where(t => t.domain == quizTerm.domain && t.term != quizTerm.term).ToList();
            while (opts.Count < 4)
            {
                List<Term> source = sameDomain.Count >= 3 ? sameDomain : pool;
                Term cand = source[rng.Next(source.Count)];
                if (!opts.Any(x => x.term == cand.term)) opts.Add(cand);
            }
            // shuffle
            for (int i = opts.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); Term tmp = opts[i]; opts[i] = opts[j]; opts[j] = tmp; }
            quizOptions = opts;
            quizAnswer = opts.FindIndex(x => x.term == quizTerm.term);
            quizSelected = -1; quizFeedback = "";
            Invalidate();
        }

        void AnswerQuiz(int idx)
        {
            if (quizSelected >= 0) return;
            quizSelected = idx;
            if (idx == quizAnswer)
            {
                bool rewarded = RewardInk();
                quizFeedback = rewarded ? "答对了！+1 墨引" : "答对了！今日学习奖励已达上限（5/5）";
            }
            else
            {
                quizFeedback = "答错了，正确答案是「" + quizTerm.term + "」。";
            }
            SaveState();
            Invalidate();
        }

        // ---------------- 材料改写 ----------------
        void NewRewrite()
        {
            List<Expr> valid = expressions.Where(e => e.expressions.Count >= 1 && e.material.Length >= 8).ToList();
            rwExpr = valid[rng.Next(valid.Count)];
            rwOptions = new List<string>();
            string correct = rwExpr.expressions[0];
            rwOptions.Add(correct);
            List<Expr> sameCat = valid.Where(e => e.category == rwExpr.category).ToList();
            int guard = 0;
            while (rwOptions.Count < 4 && guard < 500)
            {
                guard++;
                Expr other = sameCat[rng.Next(sameCat.Count)];
                string expr = other.expressions[0];
                if (expr != correct && !rwOptions.Contains(expr) && expr.Length <= 12) rwOptions.Add(expr);
            }
            int guard2 = 0;
            while (rwOptions.Count < 4 && guard2 < 1000)
            {
                guard2++;
                Expr other = valid[rng.Next(valid.Count)];
                string expr = other.expressions[0];
                if (!rwOptions.Contains(expr) && expr.Length <= 12) rwOptions.Add(expr);
            }
            while (rwOptions.Count < 4) rwOptions.Add("规范表达" + (rwOptions.Count + 1));
            for (int i = rwOptions.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); string tmp = rwOptions[i]; rwOptions[i] = rwOptions[j]; rwOptions[j] = tmp; }
            rwAnswer = rwOptions.IndexOf(correct);
            rwSelected = -1; rwFeedback = "";
            Invalidate();
        }

        void AnswerRewrite(int idx)
        {
            if (rwSelected >= 0) return;
            rwSelected = idx;
            if (idx == rwAnswer)
            {
                bool rewarded = RewardInk();
                rwFeedback = rewarded ? "答对了！+1 墨引" : "答对了！今日学习奖励已到达上限（5/5）";
            }
            else rwFeedback = "答错了，正确表达是「" + rwOptions[rwAnswer] + "」。";
            SaveState();
            Invalidate();
        }

        // ---------------- 自定义词库 ----------------
        bool TermExists(string term)
        {
            return officialByTerm.ContainsKey(term) || state.custom.Any(t => t.term == term);
        }

        bool AddCustomFromParts(string term, string def, string scene, string domain, string example, out string err)
        {
            term = (term ?? "").Trim(); def = (def ?? "").Trim();
            if (term.Length < 2) { err = "规范词不能为空且至少2字"; return false; }
            if (term.Length > 12) { err = "规范词过长"; return false; }
            if (def.Length < 2) { err = "释义不能为空"; return false; }
            if (TermExists(term)) { err = "词条已存在（官方库或我的词库）：" + term; return false; }
            Term t = new Term();
            t.id = "u_" + Md5Short(term + DateTime.Now.Ticks.ToString());
            t.term = term; t.definition = def;
            t.scene = string.IsNullOrWhiteSpace(scene) ? "概括题、对策题、大作文" : scene.Trim();
            t.domain = string.IsNullOrWhiteSpace(domain) ? "综合" : domain.Trim();
            t.example = (example ?? "").Trim();
            t.material = t.example;
            t.source = "我的词库"; t.source_type = "custom"; t.rarity = "blue"; t.difficulty = 1; t.count = 0;
            state.custom.Add(t);
            err = "";
            return true;
        }

        void AddCustomTerm()
        {
            string err;
            if (!AddCustomFromParts(txtTerm.Text, txtDef.Text, txtScene.Text, txtDomain.Text, txtExample.Text, out err))
            { MessageBox.Show(this, err, "添加失败", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            SaveState(); RefreshCustomList(); txtTerm.Text = ""; txtDef.Text = ""; txtExample.Text = "";
            MessageBox.Show(this, "已加入「我的词库」。自定义词只用于练习和自定义查看，不进入官方抽卡池。", "添加成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        bool LooksLikeHeader(string token)
        {
            string s = (token ?? "").Trim().Trim('"').ToLowerInvariant();
            return s == "规范词" || s == "规范表达" || s == "词语" || s == "word" || s == "term" || s.Contains("规范词");
        }

        List<string> ParseCsvLine(string line)
        {
            List<string> parts = new List<string>();
            StringBuilder cur = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else cur.Append(ch);
                }
                else if (ch == '"') inQuotes = true;
                else if (ch == ',') { parts.Add(cur.ToString().Trim()); cur.Length = 0; }
                else cur.Append(ch);
            }
            parts.Add(cur.ToString().Trim());
            return parts;
        }

        List<string> SplitImportLine(string raw)
        {
            if ((raw.IndexOf(',') >= 0 && raw.IndexOf('|') < 0 && raw.IndexOf('｜') < 0 && raw.IndexOf('\t') < 0) || raw.TrimStart().StartsWith("\""))
                return ParseCsvLine(raw);
            string[] arr = raw.Split(new char[] { '|', '｜', '\t' }, StringSplitOptions.None);
            return new List<string>(arr);
        }

        void ImportBatchCore(string text, out int ok, out int fail, out List<string> errs)
        {
            ok = 0; fail = 0; errs = new List<string>();
            string[] lines = text.Replace("\r", "").Split('\n');
            bool firstNonEmpty = true;
            foreach (string raw in lines)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                List<string> c = SplitImportLine(raw);
                if (firstNonEmpty)
                {
                    firstNonEmpty = false;
                    if (c.Count > 0 && LooksLikeHeader(c[0])) continue;
                }
                string err;
                if (c.Count < 2) { fail++; if (errs.Count < 5) errs.Add(raw); continue; }
                string scene = c.Count > 2 ? c[2] : "";
                string domain = c.Count > 3 ? c[3] : "";
                string example = c.Count > 4 ? c[4] : "";
                if (AddCustomFromParts(c[0], c[1], scene, domain, example, out err)) ok++;
                else { fail++; if (errs.Count < 5) errs.Add(err); }
            }
            SaveState(); RefreshCustomList();
        }

        void ImportBatchText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) { MessageBox.Show(this, "请先粘贴内容，每行：规范词|释义|适用场景|主题域|例句", "提示"); return; }
            int ok, fail; List<string> errs;
            ImportBatchCore(text, out ok, out fail, out errs);
            MessageBox.Show(this, string.Format("导入完成：成功 {0} 条，跳过/失败 {1} 条。{2}", ok, fail, errs.Count > 0 ? "\n" + string.Join("\n", errs.ToArray()) : ""), "批量导入");
        }

        void ImportCustomFile()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "词库文件 (*.json;*.csv;*.txt)|*.json;*.csv;*.txt|所有文件 (*.*)|*.*";
                dlg.Title = "选择词库包或 CSV/JSON 文件";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string ext = Path.GetExtension(dlg.FileName).ToLower();
                    if (ext == ".json")
                    {
                        string json = File.ReadAllText(dlg.FileName, Encoding.UTF8);
                        object obj = ser.DeserializeObject(json);
                        List<object> arr = new List<object>();
                        if (obj is object[]) arr.AddRange((object[])obj);
                        else if (obj is Dictionary<string, object>)
                        {
                            Dictionary<string, object> dic = (Dictionary<string, object>)obj;
                            if (dic.ContainsKey("terms") && dic["terms"] is object[]) arr.AddRange((object[])dic["terms"]);
                        }
                        int ok = 0, fail = 0; List<string> errs = new List<string>();
                        foreach (object o in arr)
                        {
                            Dictionary<string, object> d = o as Dictionary<string, object>;
                            if (d == null) { fail++; continue; }
                            string err;
                            if (AddCustomFromParts(GetStr(d, "term"), GetStr(d, "definition"), GetStr(d, "scene"), GetStr(d, "domain"), GetStr(d, "example") == "" ? GetStr(d, "material") : GetStr(d, "example"), out err)) ok++;
                            else { fail++; if (errs.Count < 5) errs.Add(err); }
                        }
                        SaveState(); RefreshCustomList();
                        MessageBox.Show(this, string.Format("JSON 导入完成：成功 {0} 条，跳过/失败 {1} 条。{2}", ok, fail, errs.Count > 0 ? "\n" + string.Join("\n", errs.ToArray()) : ""), "导入完成");
                    }
                    else
                    {
                        int ok, fail; List<string> errs;
                        ImportBatchCore(File.ReadAllText(dlg.FileName, Encoding.UTF8), out ok, out fail, out errs);
                        MessageBox.Show(this, string.Format("词库文件导入完成：成功 {0} 条，跳过/失败 {1} 条。{2}", ok, fail, errs.Count > 0 ? "\n" + string.Join("\n", errs.ToArray()) : ""), "导入完成");
                    }
                }
                catch (Exception ex) { MessageBox.Show(this, "导入失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        void ExportCustomPack()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "词库包 (*.json)|*.json"; dlg.FileName = "我的规范词词库包.json";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Dictionary<string, object> pack = new Dictionary<string, object>();
                    pack["name"] = "我的规范词词库包"; pack["version"] = "1.0"; pack["terms"] = state.custom;
                    File.WriteAllText(dlg.FileName, ser.Serialize(pack), new UTF8Encoding(false));
                    MessageBox.Show(this, "已导出 " + state.custom.Count + " 条自定义词。", "导出成功");
                }
                catch (Exception ex) { MessageBox.Show(this, "导出失败：" + ex.Message); }
            }
        }

        void ExportSave()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "存档 (*.json)|*.json"; dlg.FileName = "规范词抽卡存档-" + Today() + ".json";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { SaveState(); File.Copy(savePath, dlg.FileName, true); MessageBox.Show(this, "完整存档已导出。", "导出成功"); }
                catch (Exception ex) { MessageBox.Show(this, "导出失败：" + ex.Message); }
            }
        }

        void ImportSave()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "存档 (*.json)|*.json";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (MessageBox.Show(this, "导入完整存档会覆盖当前墨引、收集进度和自定义词，确定吗？", "确认导入", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try
                {
                    GameState loaded = ser.Deserialize<GameState>(File.ReadAllText(dlg.FileName, Encoding.UTF8));
                    if (loaded == null) throw new Exception("存档为空");
                    if (loaded.owned == null) loaded.owned = new List<string>();
                    if (loaded.custom == null) loaded.custom = new List<Term>();
                    state = loaded; SaveState(); RefreshCustomList(); Invalidate();
                    MessageBox.Show(this, "存档导入成功。", "完成");
                }
                catch (Exception ex) { MessageBox.Show(this, "导入失败：" + ex.Message); }
            }
        }

        // ---------------- 绘制 ----------------
        GraphicsPath RoundRect(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void FillRound(Graphics g, RectangleF r, float rad, Brush b)
        {
            using (GraphicsPath p = RoundRect(r, rad)) { g.FillPath(b, p); }
        }
        void DrawRound(Graphics g, RectangleF r, float rad, Pen pen)
        {
            using (GraphicsPath p = RoundRect(r, rad)) { g.DrawPath(pen, p); }
        }

        void DrawText(Graphics g, string text, float size, FontStyle style, Color color, RectangleF rect, StringAlignment align, StringAlignment line)
        {
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = align; sf.LineAlignment = line;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                using (SolidBrush b = new SolidBrush(color))
                    g.DrawString(text ?? "", GetFont(size, style), b, rect, sf);
            }
        }

        void DrawWrap(Graphics g, string text, float size, FontStyle style, Color color, RectangleF rect)
        {
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near; sf.LineAlignment = StringAlignment.Near;
                sf.Trimming = StringTrimming.EllipsisWord;
                using (SolidBrush b = new SolidBrush(color))
                    g.DrawString(text ?? "", GetFont(size, style), b, rect, sf);
            }
        }

        void PaintBackground(Graphics g)
        {
            using (LinearGradientBrush b = new LinearGradientBrush(ClientRectangle, Color.FromArgb(246, 240, 226), Color.FromArgb(235, 226, 207), 90f))
                g.FillRectangle(b, ClientRectangle);
            // subtle paper fibers
            using (Pen p = new Pen(Color.FromArgb(18, 120, 100, 80)))
            {
                for (int y = 0; y < ClientSize.Height; y += 18)
                    g.DrawLine(p, 0, y, ClientSize.Width, y);
            }
        }

        void PaintTop(Graphics g)
        {
            Rectangle top = new Rectangle(0, 0, ClientSize.Width, 64);
            using (LinearGradientBrush b = new LinearGradientBrush(top, ink, ink2, 0f))
                g.FillRectangle(b, top);
            DrawText(g, "申论规范词 · 词卡图鉴", 18f, FontStyle.Bold, Color.FromArgb(250, 245, 232), new RectangleF(24, 10, 430, 30), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "离线词库 1795 词 · 709 组材料改写", 9.5f, FontStyle.Regular, Color.FromArgb(176, 211, 198), new RectangleF(26, 36, 500, 20), StringAlignment.Near, StringAlignment.Center);

            string stats = string.Format("墨引 {0}    墨屑 {1}    金色保底 {2}/5    图鉴 {3}/{4}", state.ink, state.dust, state.pity, OwnedCount(), official.Count);
            DrawText(g, stats, 10.5f, FontStyle.Bold, Color.FromArgb(250, 243, 221), new RectangleF(ClientSize.Width - 650, 18, 626, 28), StringAlignment.Far, StringAlignment.Center);

            // tabs
            string[] tabs = new string[] { "抽卡", "图鉴", "词义速配", "材料改写", "我的词库" };
            int[] widths = new int[] { 88, 88, 120, 120, 120 };
            int x = 24;
            for (int i = 0; i < tabs.Length; i++)
            {
                Rectangle r = new Rectangle(x, 74, widths[i], 38);
                bool active = currentTab == i;
                if (active)
                {
                    FillRound(g, r, 12, new SolidBrush(ink));
                    DrawText(g, tabs[i], 11f, FontStyle.Bold, Color.FromArgb(255, 247, 222), r, StringAlignment.Center, StringAlignment.Center);
                }
                else
                {
                    FillRound(g, r, 12, new SolidBrush(Color.FromArgb(218, 206, 183)));
                    DrawText(g, tabs[i], 11f, FontStyle.Regular, ink, r, StringAlignment.Center, StringAlignment.Center);
                }
                hots.Add(new Hot(r, "tab", i.ToString()));
                x += widths[i] + 12;
            }
            using (Pen p = new Pen(Color.FromArgb(200, 184, 155), 1f)) g.DrawLine(p, 24, 121, ClientSize.Width - 24, 121);
        }

        void PaintPackCard(Graphics g, Rectangle r, string title, string sub, string desc, Color c, string action, string btnText)
        {
            RectangleF rf = new RectangleF(r.X, r.Y + 5, r.Width, r.Height);
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(32, 60, 40, 20))) FillRound(g, new RectangleF(rf.X + 3, rf.Y + 6, rf.Width, rf.Height), 18, shadow);
            using (LinearGradientBrush b = new LinearGradientBrush(rf, Color.FromArgb(Math.Min(255, c.R + 30), Math.Min(255, c.G + 30), Math.Min(255, c.B + 25)), c, 125f))
                FillRound(g, rf, 18, b);
            // top tear notch line
            using (Pen p = new Pen(Color.FromArgb(120, 255, 255, 255), 1.5f))
                g.DrawLine(p, rf.X + 22, rf.Y + 42, rf.Right - 22, rf.Y + 42);
            DrawText(g, title, 17f, FontStyle.Bold, Color.White, new RectangleF(rf.X + 20, rf.Y + 14, rf.Width - 40, 26), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, sub, 9.5f, FontStyle.Regular, Color.FromArgb(235, 245, 240), new RectangleF(rf.X + 20, rf.Y + 50, rf.Width - 40, 20), StringAlignment.Near, StringAlignment.Center);
            DrawWrap(g, desc, 9.5f, FontStyle.Regular, Color.FromArgb(248, 248, 244), new RectangleF(rf.X + 20, rf.Y + 78, rf.Width - 40, 58));
            Rectangle br = new Rectangle(r.X + 20, r.Y + r.Height - 60, r.Width - 40, 40);
            FillRound(g, br, 12, new SolidBrush(Color.FromArgb(235, 250, 244, 230)));
            DrawText(g, btnText, 10.5f, FontStyle.Bold, ink, br, StringAlignment.Center, StringAlignment.Center);
            hots.Add(new Hot(r, action, ""));
        }

        void PaintDrawTab(Graphics g)
        {
            DrawText(g, "今日卡包", 16f, FontStyle.Bold, ink, new RectangleF(30, 134, 240, 28), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "每包 5 张，至少 1 紫；连续 5 包未出金，下一包必出金。重复卡自动转为墨屑。", 9.8f, FontStyle.Regular, Color.FromArgb(110, 93, 70), new RectangleF(150, 136, 700, 24), StringAlignment.Near, StringAlignment.Center);
            string wishText = "今日心愿：未设置";
            Term wishTerm;
            if (!string.IsNullOrEmpty(state.wishId) && officialById.TryGetValue(state.wishId, out wishTerm))
                wishText = "今日心愿：" + wishTerm.term + (IsOwned(wishTerm.id) ? "（已拥有）" : "");
            DrawText(g, wishText, 9.5f, FontStyle.Bold, Color.FromArgb(124, 94, 46), new RectangleF(ClientSize.Width - 370, 134, 340, 26), StringAlignment.Far, StringAlignment.Center);
            int y = 176, h = 215, w = 340;
            PaintPackCard(g, new Rectangle(30, y, w, h), "日课包", "每日免费 · 5 张词卡", IsDailyAvailable() ? "每天一次，至少 1 张紫卡。\n今日尚未领取，点击卡包开拆。" : "今天已经领过啦，明天再来。\n也可以去答「词义速配」赚墨引。", Color.FromArgb(49, 105, 139), "draw:1", IsDailyAvailable() ? "免费拆包" : "今日已领");
            PaintPackCard(g, new Rectangle(430, y, w, h), "主题包", "选择主题域 · 5 张词卡", "只抽所选主题域的规范词。\n消耗 1 墨引。", Color.FromArgb(103, 78, 150), "draw:2", "1 墨引 拆包");
            PaintPackCard(g, new Rectangle(830, y, w, h), "新词包", "人工对照表与新收录词", "从本次新增的 753 条规范表达和 310 条扩展词中抽卡。\n消耗 1 墨引。", gold, "draw:3", "1 墨引 拆包");

            // theme combo label
            DrawText(g, "主题域：", 10f, FontStyle.Bold, ink, new RectangleF(430, 407, 62, 28), StringAlignment.Near, StringAlignment.Center);

            // results area
            if (lastPack.Count > 0)
            {
                DrawText(g, packKind == 1 ? "日课包 · 拆包结果" : (packKind == 2 ? "主题包 · 拆包结果" : "新词包 · 拆包结果"), 12.5f, FontStyle.Bold, ink, new RectangleF(30, 450, 400, 26), StringAlignment.Near, StringAlignment.Center);
                if (statusMsg.Length > 0) DrawText(g, statusMsg, 10f, FontStyle.Bold, teal, new RectangleF(400, 451, 500, 26), StringAlignment.Near, StringAlignment.Center);
                if (revealedCount < lastPack.Count)
                {
                    Rectangle allR = new Rectangle(ClientSize.Width - 168, 449, 136, 28);
                    FillRound(g, allR, 10, new SolidBrush(Color.FromArgb(224, 211, 184)));
                    DrawText(g, "全部翻开", 9.5f, FontStyle.Bold, ink, allR, StringAlignment.Center, StringAlignment.Center);
                    hots.Add(new Hot(allR, "revealall", ""));
                }
                int cw = 208, ch = 292, gap = 21;
                for (int i = 0; i < lastPack.Count; i++)
                {
                    Rectangle cr = new Rectangle(30 + i * (cw + gap) - (revealedCount < lastPack.Count ? 0 : 4), 486, cw, ch);
                    DrawTermCard(g, cr, lastPack[i].term, lastPack[i].isNew, i < revealedCount, lastPack[i].dust, true);
                    if (i < revealedCount) hots.Add(new Hot(cr, "detail", lastPack[i].term.id));
                }
            }
            else
            {
                DrawText(g, "还没有拆包。先领今日日课包吧。", 11f, FontStyle.Regular, Color.FromArgb(120, 102, 77), new RectangleF(30, 520, 600, 28), StringAlignment.Near, StringAlignment.Center);
            }
        }

        void DrawTermCard(Graphics g, Rectangle r, Term t, bool isNew, bool revealed, int dust, bool showDetailHint)
        {
            RectangleF rf = new RectangleF(r.X, r.Y, r.Width, r.Height);
            if (!revealed)
            {
                using (LinearGradientBrush b = new LinearGradientBrush(rf, Color.FromArgb(31, 78, 68), Color.FromArgb(12, 37, 33), 125f))
                    FillRound(g, rf, 15, b);
                using (Pen p = new Pen(Color.FromArgb(88, 151, 130), 1.5f)) DrawRound(g, rf, 15, p);
                DrawText(g, "申论", 12f, FontStyle.Bold, Color.FromArgb(181, 213, 198), rf, StringAlignment.Center, StringAlignment.Center);
                DrawText(g, "规范词卡", 8f, FontStyle.Regular, Color.FromArgb(123, 171, 151), new RectangleF(r.X, r.Y + r.Height / 2 + 10, r.Width, 20), StringAlignment.Center, StringAlignment.Center);
                return;
            }
            Color rc = RarityColor(t.rarity);
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(26, 30, 30, 20)))
                FillRound(g, new RectangleF(rf.X + 3, rf.Y + 5, rf.Width, rf.Height), 15, shadow);
            using (LinearGradientBrush b = new LinearGradientBrush(rf, Color.FromArgb(28, 76, 66), Color.FromArgb(10, 34, 30), 130f))
                FillRound(g, rf, 15, b);
            using (Pen p = new Pen(Color.FromArgb(t.rarity == "gold" ? 255 : 180, rc), t.rarity == "gold" ? 2.5f : 1.5f)) DrawRound(g, new RectangleF(rf.X + 1, rf.Y + 1, rf.Width - 2, rf.Height - 2), 15, p);

            // top bar
            Rectangle pill = new Rectangle(r.X + 14, r.Y + 13, 86, 22);
            FillRound(g, pill, 9, new SolidBrush(rc));
            DrawText(g, RarityName(t.rarity), 8f, FontStyle.Bold, Color.White, pill, StringAlignment.Center, StringAlignment.Center);
            if (isNew)
            {
                Rectangle stamp = new Rectangle(r.X + r.Width - 48, r.Y + 10, 34, 34);
                using (Pen p = new Pen(Color.FromArgb(215, 83, 64), 2f)) { g.DrawEllipse(p, stamp); }
                DrawText(g, "新", 13f, FontStyle.Bold, Color.FromArgb(235, 103, 78), stamp, StringAlignment.Center, StringAlignment.Center);
            }
            else if (dust > 0)
            {
                DrawText(g, "重复 +" + dust + " 墨屑", 7.8f, FontStyle.Regular, Color.FromArgb(224, 190, 126), new RectangleF(r.X + r.Width - 96, r.Y + 16, 82, 18), StringAlignment.Far, StringAlignment.Center);
            }

            // term
            float fs = t.term.Length <= 4 ? 21f : (t.term.Length <= 6 ? 17f : 14f);
            DrawWrap(g, t.term, fs, FontStyle.Bold, Color.FromArgb(248, 243, 222), new RectangleF(r.X + 15, r.Y + 64, r.Width - 30, 68));
            using (Pen p = new Pen(Color.FromArgb(75, 141, 121), 1f)) g.DrawLine(p, r.X + 15, r.Y + 140, r.X + r.Width - 15, r.Y + 140);
            // definition
            string def = t.definition ?? "";
            if (def.Length > 110) def = def.Substring(0, 108) + "…";
            DrawWrap(g, def, 8.6f, FontStyle.Regular, Color.FromArgb(207, 226, 214), new RectangleF(r.X + 15, r.Y + 150, r.Width - 30, 92));
            // footer
            DrawText(g, t.domain, 8.4f, FontStyle.Bold, Color.FromArgb(236, 200, 127), new RectangleF(r.X + 15, r.Bottom - 40, 90, 20), StringAlignment.Near, StringAlignment.Center);
            string scene = t.scene ?? "";
            if (scene.Length > 12) scene = scene.Substring(0, 12) + "…";
            DrawText(g, scene, 7.8f, FontStyle.Regular, Color.FromArgb(160, 193, 178), new RectangleF(r.X + 94, r.Bottom - 40, r.Width - 108, 20), StringAlignment.Far, StringAlignment.Center);
            if (showDetailHint)
            {
                DrawText(g, "点击查看", 7.5f, FontStyle.Regular, Color.FromArgb(125, 169, 150), new RectangleF(r.X, r.Bottom - 21, r.Width - 12, 16), StringAlignment.Far, StringAlignment.Center);
            }
        }

        List<Term> FilteredCollection()
        {
            IEnumerable<Term> q = official;
            if (colRarity != "all") q = q.Where(t => t.rarity == colRarity);
            string search = txtSearch.Text.Trim();
            if (search.Length > 0) q = q.Where(t => t.term.Contains(search) || t.definition.Contains(search) || t.domain.Contains(search));
            return q.OrderByDescending(t => IsOwned(t.id)).ThenBy(t => t.rarity == "gold" ? 0 : (t.rarity == "purple" ? 1 : 2)).ThenBy(t => t.term).ToList();
        }

        void PaintCollectionTab(Graphics g)
        {
            DrawText(g, "词卡图鉴", 16f, FontStyle.Bold, ink, new RectangleF(30, 134, 180, 28), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "搜索：", 10f, FontStyle.Bold, ink, new RectangleF(824, 136, 54, 28), StringAlignment.Near, StringAlignment.Center);
            // rarity filters
            string[] names = new string[] { "全部", "蓝·基础", "紫·进阶", "金·核心" };
            string[] vals = new string[] { "all", "blue", "purple", "gold" };
            int x = 150;
            for (int i = 0; i < 4; i++)
            {
                Rectangle r = new Rectangle(x, 131, 92, 32);
                bool active = colRarity == vals[i];
                FillRound(g, r, 10, new SolidBrush(active ? ink : Color.FromArgb(224, 211, 184)));
                DrawText(g, names[i], 9.5f, active ? FontStyle.Bold : FontStyle.Regular, active ? Color.FromArgb(255, 247, 222) : ink, r, StringAlignment.Center, StringAlignment.Center);
                hots.Add(new Hot(r, "colrar", vals[i]));
                x += 100;
            }
            List<Term> list = FilteredCollection();
            int perPage = 12, pages = Math.Max(1, (list.Count + perPage - 1) / perPage);
            if (colPage >= pages) colPage = pages - 1;
            if (colPage < 0) colPage = 0;
            int start = colPage * perPage;
            int bw = 264, bh = 152, gapx = 18, gapy = 15;
            for (int i = 0; i < perPage && start + i < list.Count; i++)
            {
                Term t = list[start + i];
                int col = i % 4, row = i / 4;
                Rectangle r = new Rectangle(30 + col * (bw + gapx), 186 + row * (bh + gapy), bw, bh);
                DrawMiniCard(g, r, t);
                hots.Add(new Hot(r, "detail", t.id));
            }
            // pagination
            int by = 692;
            Rectangle prev = new Rectangle(30, by, 92, 34);
            Rectangle next = new Rectangle(132, by, 92, 34);
            FillRound(g, prev, 10, new SolidBrush(colPage > 0 ? ink : Color.FromArgb(200, 188, 166)));
            FillRound(g, next, 10, new SolidBrush(colPage < pages - 1 ? ink : Color.FromArgb(200, 188, 166)));
            DrawText(g, "上一页", 9.5f, FontStyle.Bold, Color.White, prev, StringAlignment.Center, StringAlignment.Center);
            DrawText(g, "下一页", 9.5f, FontStyle.Bold, Color.White, next, StringAlignment.Center, StringAlignment.Center);
            hots.Add(new Hot(prev, "colprev", ""));
            hots.Add(new Hot(next, "colnext", ""));
            DrawText(g, string.Format("第 {0}/{1} 页 · 共 {2} 条（已收集 {3} 条）", colPage + 1, pages, list.Count, OwnedCount()), 9.8f, FontStyle.Regular, Color.FromArgb(110, 93, 70), new RectangleF(240, by, 700, 34), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "点击未拥有的词卡，可用墨屑合成；已拥有可查看详情。", 9.5f, FontStyle.Regular, Color.FromArgb(120, 102, 77), new RectangleF(30, 735, 700, 22), StringAlignment.Near, StringAlignment.Center);
        }

        void DrawMiniCard(Graphics g, Rectangle r, Term t)
        {
            bool owned = IsOwned(t.id);
            Color rc = RarityColor(t.rarity);
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(20, 40, 30, 15)))
                FillRound(g, new RectangleF(r.X + 2, r.Y + 4, r.Width, r.Height), 13, sh);
            Color c1 = owned ? Color.FromArgb(28, 76, 66) : Color.FromArgb(195, 188, 172);
            Color c2 = owned ? Color.FromArgb(13, 42, 37) : Color.FromArgb(166, 160, 146);
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(r.X, r.Y, r.Width, r.Height), c1, c2, 125f))
                FillRound(g, new RectangleF(r.X, r.Y, r.Width, r.Height), 13, b);
            using (Pen p = new Pen(Color.FromArgb(owned ? 210 : 120, rc), 1.5f)) DrawRound(g, new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 13, p);
            Rectangle pill = new Rectangle(r.X + 12, r.Y + 11, 62, 19);
            FillRound(g, pill, 8, new SolidBrush(rc));
            DrawText(g, t.rarity == "gold" ? "金" : (t.rarity == "purple" ? "紫" : "蓝"), 8f, FontStyle.Bold, Color.White, pill, StringAlignment.Center, StringAlignment.Center);
            DrawText(g, owned ? "已拥有" : "未拥有", 7.8f, FontStyle.Bold, owned ? Color.FromArgb(166, 221, 193) : Color.FromArgb(110, 99, 82), new RectangleF(r.X + r.Width - 64, r.Y + 11, 52, 19), StringAlignment.Far, StringAlignment.Center);
            DrawWrap(g, t.term, t.term.Length <= 5 ? 14.5f : 11.5f, FontStyle.Bold, owned ? Color.FromArgb(247, 242, 222) : Color.FromArgb(75, 67, 54), new RectangleF(r.X + 12, r.Y + 38, r.Width - 24, 48));
            DrawText(g, t.domain, 8.4f, FontStyle.Regular, owned ? Color.FromArgb(227, 190, 116) : Color.FromArgb(110, 99, 82), new RectangleF(r.X + 12, r.Y + 92, 100, 18), StringAlignment.Near, StringAlignment.Center);
            string def = t.definition ?? "";
            if (def.Length > 34) def = def.Substring(0, 32) + "…";
            DrawWrap(g, def, 7.8f, FontStyle.Regular, owned ? Color.FromArgb(193, 218, 204) : Color.FromArgb(122, 112, 96), new RectangleF(r.X + 12, r.Y + 113, r.Width - 24, 32));
        }

        void PaintQuizTab(Graphics g)
        {
            PaintMiniGameHeader(g, "词义速配", "看释义或材料场景，从 4 张词卡中选出最合适的规范词。今日答题奖励 " + TodayEarnText());
            if (quizTerm == null) return;
            Rectangle qbox = new Rectangle(60, 190, 1080, 120);
            FillRound(g, qbox, 16, new SolidBrush(Color.FromArgb(232, 249, 241, 228)));
            using (Pen p = new Pen(Color.FromArgb(207, 190, 158), 1.5f)) DrawRound(g, qbox, 16, p);
            DrawWrap(g, quizQuestion, 12f, FontStyle.Regular, ink, new RectangleF(84, 206, 1032, 88));

            int[] xs = new int[] { 60, 620 };
            int[] ys = new int[] { 340, 505 };
            for (int i = 0; i < 4 && i < quizOptions.Count; i++)
            {
                Rectangle r = new Rectangle(xs[i % 2], ys[i / 2], 520, 140);
                Term t = quizOptions[i];
                bool selected = quizSelected == i;
                bool isAnswer = i == quizAnswer && quizSelected >= 0;
                Color border = selected && !isAnswer ? Color.FromArgb(190, 70, 60) : (isAnswer ? Color.FromArgb(56, 140, 99) : RarityColor(t.rarity));
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(18, 40, 30, 15))) FillRound(g, new RectangleF(r.X + 2, r.Y + 4, r.Width, r.Height), 14, sh);
                using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(29, 78, 67), Color.FromArgb(12, 39, 34), 125f)) FillRound(g, r, 14, b);
                using (Pen p = new Pen(border, selected || isAnswer ? 2.8f : 1.5f)) DrawRound(g, r, 14, p);
                DrawText(g, "ABCD".Substring(i, 1), 11f, FontStyle.Bold, Color.FromArgb(235, 198, 124), new RectangleF(r.X + 18, r.Y + 14, 30, 22), StringAlignment.Near, StringAlignment.Center);
                DrawText(g, t.term, t.term.Length <= 6 ? 17f : 14f, FontStyle.Bold, Color.FromArgb(247, 242, 222), new RectangleF(r.X + 18, r.Y + 42, r.Width - 36, 40), StringAlignment.Near, StringAlignment.Center);
                DrawText(g, "主题域 · " + (string.IsNullOrEmpty(t.domain) ? "综合" : t.domain), 9f, FontStyle.Regular, Color.FromArgb(174, 202, 187), new RectangleF(r.X + 18, r.Y + 94, r.Width - 36, 24), StringAlignment.Near, StringAlignment.Center);
                hots.Add(new Hot(r, "quizans", i.ToString()));
            }
            if (quizFeedback.Length > 0)
            {
                DrawText(g, quizFeedback, 11.5f, FontStyle.Bold, quizSelected == quizAnswer ? Color.FromArgb(36, 124, 87) : red, new RectangleF(60, 684, 700, 30), StringAlignment.Near, StringAlignment.Center);
            }
            Rectangle next = new Rectangle(1020, 678, 120, 38);
            FillRound(g, next, 12, new SolidBrush(ink));
            DrawText(g, "下一题", 10.5f, FontStyle.Bold, Color.White, next, StringAlignment.Center, StringAlignment.Center);
            hots.Add(new Hot(next, "quiznext", ""));
        }

        string TodayEarnText()
        {
            int today = state.earnDate == Today() ? state.earnToday : 0;
            if (today >= 5) return "（今日已达上限 5/5）";
            return string.Format("（{0}/5）", today);
        }

        void PaintMiniGameHeader(Graphics g, string title, string desc)
        {
            DrawText(g, title, 16f, FontStyle.Bold, ink, new RectangleF(30, 134, 220, 28), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, desc, 9.8f, FontStyle.Regular, Color.FromArgb(110, 93, 70), new RectangleF(150, 136, 1020, 24), StringAlignment.Near, StringAlignment.Center);
        }

        void PaintRewriteTab(Graphics g)
        {
            PaintMiniGameHeader(g, "材料改写", "看材料原话，选出最贴切的规范表达。今日答题奖励 " + TodayEarnText());
            if (rwExpr == null) return;
            Rectangle qbox = new Rectangle(60, 190, 1080, 128);
            FillRound(g, qbox, 16, new SolidBrush(Color.FromArgb(232, 249, 241, 228)));
            using (Pen p = new Pen(Color.FromArgb(207, 190, 158), 1.5f)) DrawRound(g, qbox, 16, p);
            DrawText(g, "材料语言  ·  " + rwExpr.category, 9.5f, FontStyle.Bold, Color.FromArgb(60, 120, 100), new RectangleF(84, 200, 600, 22), StringAlignment.Near, StringAlignment.Center);
            DrawWrap(g, rwExpr.material, 13f, FontStyle.Regular, ink, new RectangleF(84, 228, 1032, 80));
            for (int i = 0; i < 4 && i < rwOptions.Count; i++)
            {
                Rectangle r = new Rectangle(60 + (i % 2) * 560, 350 + (i / 2) * 128, 520, 108);
                bool selected = rwSelected == i;
                bool isAnswer = rwSelected >= 0 && i == rwAnswer;
                Color bc = selected && !isAnswer ? red : (isAnswer ? Color.FromArgb(46, 134, 97) : Color.FromArgb(168, 148, 112));
                FillRound(g, r, 14, new SolidBrush(Color.FromArgb(249, 244, 232)));
                using (Pen p = new Pen(bc, selected || isAnswer ? 2.5f : 1.5f)) DrawRound(g, r, 14, p);
                DrawText(g, "ABCD".Substring(i, 1), 10.5f, FontStyle.Bold, Color.FromArgb(150, 125, 78), new RectangleF(r.X + 18, r.Y + 14, 28, 22), StringAlignment.Near, StringAlignment.Center);
                DrawWrap(g, rwOptions[i], rwOptions[i].Length <= 8 ? 14f : 12f, FontStyle.Bold, ink, new RectangleF(r.X + 48, r.Y + 14, r.Width - 66, 78));
                hots.Add(new Hot(r, "rwans", i.ToString()));
            }
            if (rwFeedback.Length > 0) DrawText(g, rwFeedback, 11.5f, FontStyle.Bold, rwSelected == rwAnswer ? Color.FromArgb(36, 124, 87) : red, new RectangleF(60, 626, 700, 30), StringAlignment.Near, StringAlignment.Center);
            Rectangle next = new Rectangle(1020, 620, 120, 38);
            FillRound(g, next, 12, new SolidBrush(ink));
            DrawText(g, "下一题", 10.5f, FontStyle.Bold, Color.White, next, StringAlignment.Center, StringAlignment.Center);
            hots.Add(new Hot(next, "rwnext", ""));
        }

        void PaintMyWordsTab(Graphics g)
        {
            DrawText(g, "我的词库", 16f, FontStyle.Bold, ink, new RectangleF(30, 134, 180, 28), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "自定义词只在自定义练习/词义速配中使用，不进入官方抽卡池，也不影响官方图鉴与保底。", 9.8f, FontStyle.Regular, Color.FromArgb(110, 93, 70), new RectangleF(150, 136, 980, 24), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "规范词", 9.5f, FontStyle.Bold, ink, new RectangleF(58, 166, 100, 20), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "释义", 9.5f, FontStyle.Bold, ink, new RectangleF(266, 166, 100, 20), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "适用场景", 9.5f, FontStyle.Bold, ink, new RectangleF(724, 166, 100, 20), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "主题域", 9.5f, FontStyle.Bold, ink, new RectangleF(942, 166, 100, 20), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "例句/材料（选填）", 9.5f, FontStyle.Bold, ink, new RectangleF(58, 220, 200, 20), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "批量粘贴：每行 规范词|释义|适用场景|主题域|例句", 9.5f, FontStyle.Bold, ink, new RectangleF(58, 340, 500, 22), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "我的自定义词列表", 9.5f, FontStyle.Bold, ink, new RectangleF(58, 512, 240, 22), StringAlignment.Near, StringAlignment.Center);
            DrawText(g, "支持导入 .json 词库包或 .csv/.txt（竖线、制表符或逗号分隔）。", 9f, FontStyle.Regular, Color.FromArgb(110, 93, 70), new RectangleF(58, 730, 700, 20), StringAlignment.Near, StringAlignment.Center);
        }

        void PaintDetail(Graphics g)
        {
            if (detailTerm == null) return;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(145, 7, 20, 17))) g.FillRectangle(b, ClientRectangle);
            Term t = detailTerm;
            Rectangle box = new Rectangle(300, 88, 600, 610);
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) FillRound(g, new RectangleF(box.X + 6, box.Y + 10, box.Width, box.Height), 22, sh);
            using (LinearGradientBrush b = new LinearGradientBrush(box, Color.FromArgb(30, 80, 69), Color.FromArgb(10, 34, 30), 125f)) FillRound(g, box, 22, b);
            using (Pen p = new Pen(RarityColor(t.rarity), 2.5f)) DrawRound(g, box, 22, p);
            Rectangle pill = new Rectangle(box.X + 32, box.Y + 28, 112, 28);
            FillRound(g, pill, 10, new SolidBrush(RarityColor(t.rarity)));
            DrawText(g, RarityName(t.rarity), 9f, FontStyle.Bold, Color.White, pill, StringAlignment.Center, StringAlignment.Center);
            DrawText(g, t.domain, 10f, FontStyle.Bold, Color.FromArgb(236, 200, 127), new RectangleF(box.Right - 190, box.Y + 28, 158, 28), StringAlignment.Far, StringAlignment.Center);
            bool owned = IsOwned(t.id);
            if (!owned) DrawText(g, "未拥有", 9f, FontStyle.Bold, Color.FromArgb(190, 178, 155), new RectangleF(box.Right - 190, box.Y + 60, 158, 22), StringAlignment.Far, StringAlignment.Center);
            DrawText(g, t.term, t.term.Length <= 4 ? 28f : (t.term.Length <= 6 ? 23f : 19f), FontStyle.Bold, Color.FromArgb(250, 245, 225), new RectangleF(box.X + 32, box.Y + 76, box.Width - 64, 58), StringAlignment.Near, StringAlignment.Center);
            using (Pen p = new Pen(Color.FromArgb(76, 139, 119), 1f)) g.DrawLine(p, box.X + 32, box.Y + 148, box.Right - 32, box.Y + 148);
            DrawText(g, "释义", 9.5f, FontStyle.Bold, Color.FromArgb(236, 200, 127), new RectangleF(box.X + 32, box.Y + 160, 80, 22), StringAlignment.Near, StringAlignment.Center);
            DrawWrap(g, string.IsNullOrEmpty(t.definition) ? "（暂无）" : t.definition, 10.8f, FontStyle.Regular, Color.FromArgb(220, 235, 225), new RectangleF(box.X + 32, box.Y + 186, box.Width - 64, 90));
            string ex = !string.IsNullOrEmpty(t.material) ? t.material : (t.example ?? "");
            DrawText(g, ex.Length > 0 ? "材料场景 / 例句" : "适用场景", 9.5f, FontStyle.Bold, Color.FromArgb(236, 200, 127), new RectangleF(box.X + 32, box.Y + 292, 180, 22), StringAlignment.Near, StringAlignment.Center);
            DrawWrap(g, ex.Length > 0 ? ex : (string.IsNullOrEmpty(t.scene) ? "概括题、对策题、大作文" : t.scene), 10.2f, FontStyle.Regular, Color.FromArgb(207, 226, 214), new RectangleF(box.X + 32, box.Y + 318, box.Width - 64, 96));
            string src = string.IsNullOrEmpty(t.source) ? "来源：规范词词库" : "来源：" + t.source;
            DrawText(g, src, 8.5f, FontStyle.Regular, Color.FromArgb(145, 183, 164), new RectangleF(box.X + 32, box.Y + 424, box.Width - 64, 20), StringAlignment.Near, StringAlignment.Center);
            if (!string.IsNullOrEmpty(t.scene)) DrawText(g, "场景：" + t.scene, 8.5f, FontStyle.Regular, Color.FromArgb(145, 183, 164), new RectangleF(box.X + 32, box.Y + 446, box.Width - 64, 20), StringAlignment.Near, StringAlignment.Center);

            int craftCost = t.rarity == "gold" ? 400 : (t.rarity == "purple" ? 120 : 25);
            Rectangle close = new Rectangle(box.X + 32, box.Bottom - 78, 150, 42);
            FillRound(g, close, 12, new SolidBrush(Color.FromArgb(53, 103, 86)));
            DrawText(g, "关闭", 10.5f, FontStyle.Bold, Color.White, close, StringAlignment.Center, StringAlignment.Center);
            hots.Add(new Hot(close, "closedetail", ""));
            if (!owned)
            {
                bool can = state.dust >= craftCost;
                bool isGold = t.rarity == "gold";
                Rectangle craft = new Rectangle(isGold ? box.Right - 182 : box.Right - 242, box.Bottom - 78, isGold ? 150 : 210, 42);
                FillRound(g, craft, 12, new SolidBrush(can ? gold : Color.FromArgb(104, 92, 72)));
                DrawText(g, "合成（" + craftCost + " 墨屑）", isGold ? 9.2f : 10.5f, FontStyle.Bold, Color.White, craft, StringAlignment.Center, StringAlignment.Center);
                if (can) hots.Add(new Hot(craft, "craft", t.id));
                if (isGold)
                {
                    bool isWish = state.wishId == t.id;
                    Rectangle wish = new Rectangle(box.Right - 344, box.Bottom - 78, 150, 42);
                    FillRound(g, wish, 12, new SolidBrush(isWish ? Color.FromArgb(104, 92, 72) : Color.FromArgb(112, 86, 164)));
                    DrawText(g, isWish ? "已是今日心愿" : "设为今日心愿", 9.2f, FontStyle.Bold, Color.White, wish, StringAlignment.Center, StringAlignment.Center);
                    if (!isWish) hots.Add(new Hot(wish, "setwish", t.id));
                }
            }
            else
            {
                DrawText(g, "已拥有该词卡", 10.5f, FontStyle.Bold, Color.FromArgb(166, 221, 193), new RectangleF(box.Right - 242, box.Bottom - 78, 210, 42), StringAlignment.Center, StringAlignment.Center);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            hots.Clear();
            // clear background in full form
            e.Graphics.Clear(paper);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            PaintBackground(e.Graphics);
            PaintTop(e.Graphics);
            if (currentTab == 0) PaintDrawTab(e.Graphics);
            else if (currentTab == 1) PaintCollectionTab(e.Graphics);
            else if (currentTab == 2) PaintQuizTab(e.Graphics);
            else if (currentTab == 3) PaintRewriteTab(e.Graphics);
            else if (currentTab == 4) PaintMyWordsTab(e.Graphics);
            // Re-add top tab hots after content? hots from PaintTop already there; detail overlay adds on top.
            if (detailTerm != null) PaintDetail(e.Graphics);
        }

        void Form_MouseMove(object sender, MouseEventArgs e)
        {
            Hot found = null;
            for (int i = hots.Count - 1; i >= 0; i--)
            {
                if (hots[i].rect.Contains(e.Location)) { found = hots[i]; break; }
            }
            Cursor = found != null ? Cursors.Hand : Cursors.Default;
            if (found != hoverHot) { hoverHot = found; }
        }

        void Form_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (detailTerm != null) { detailClick(e.Location); return; }
            for (int i = hots.Count - 1; i >= 0; i--)
            {
                Hot h = hots[i];
                if (!h.rect.Contains(e.Location)) continue;
                HandleAction(h);
                return;
            }
        }

        void HandleAction(Hot h)
        {
            if (h.action == "tab")
            {
                int tab = int.Parse(h.arg);
                if (currentTab == 2 && tab != 2) { }
                currentTab = tab;
                if (tab == 2) { if (quizSelected >= 0) NewQuiz(); }
                if (tab == 3) { if (rwSelected >= 0) NewRewrite(); }
                ToggleTabControls();
                Invalidate();
            }
            else if (h.action == "draw:1") DoDraw(1, "");
            else if (h.action == "draw:2") DoDraw(2, selectedDomain == "全部" ? "" : selectedDomain);
            else if (h.action == "draw:3") DoDraw(3, "");
            else if (h.action == "revealall") RevealAll();
            else if (h.action == "colrar") { colRarity = h.arg; colPage = 0; Invalidate(); }
            else if (h.action == "colprev") { if (colPage > 0) colPage--; Invalidate(); }
            else if (h.action == "colnext") { colPage++; Invalidate(); }
            else if (h.action == "detail") { OpenDetail(h.arg); }
            else if (h.action == "quizans") AnswerQuiz(int.Parse(h.arg));
            else if (h.action == "quiznext") NewQuiz();
            else if (h.action == "rwans") AnswerRewrite(int.Parse(h.arg));
            else if (h.action == "rwnext") NewRewrite();
        }

        void OpenDetail(string id)
        {
            Term t;
            if (!officialById.TryGetValue(id, out t)) return;
            detailTerm = t; detailOwned = IsOwned(id);
            cmbTheme.Visible = false; txtSearch.Visible = false;
            Invalidate();
        }

        void CloseDetail()
        {
            detailTerm = null;
            ToggleTabControls();
            Invalidate();
        }

        void detailClick(Point p)
        {
            for (int i = hots.Count - 1; i >= 0; i--)
            {
                Hot h = hots[i];
                if (!h.rect.Contains(p)) continue;
                if (h.action == "closedetail") { CloseDetail(); return; }
                if (h.action == "setwish")
                {
                    Term tw;
                    if (officialById.TryGetValue(h.arg, out tw) && tw.rarity == "gold" && !IsOwned(tw.id))
                    {
                        state.wishId = tw.id; SaveState();
                        statusMsg = "今日心愿已设为「" + tw.term + "」";
                        Invalidate();
                    }
                    return;
                }
                if (h.action == "craft")
                {
                    Term t; if (!officialById.TryGetValue(h.arg, out t)) return;
                    int cost = t.rarity == "gold" ? 400 : (t.rarity == "purple" ? 120 : 25);
                    if (state.dust >= cost && !IsOwned(t.id))
                    {
                        state.dust -= cost; state.owned.Add(t.id); SaveState();
                        statusMsg = "已合成「" + t.term + "」";
                        CloseDetail(); return;
                    }
                }
            }
            // click outside box closes
            if (!new Rectangle(300, 88, 600, 610).Contains(p)) { CloseDetail(); }
        }

        void Form_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && detailTerm != null) { CloseDetail(); }
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
