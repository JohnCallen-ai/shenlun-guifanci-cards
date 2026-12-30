using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace ShenlunCards
{
    public static class SelfTest
    {
        static int pass = 0, fail = 0;
        static void Check(bool cond, string name, string info = "")
        {
            if (cond) { pass++; Console.WriteLine("PASS  " + name); }
            else { fail++; Console.WriteLine("FAIL  " + name + (info.Length > 0 ? " :: " + info : "")); }
        }
        static T GetField<T>(object o, string name)
        {
            FieldInfo fi = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return (T)fi.GetValue(o);
        }
        static void SetField(object o, string name, object val)
        {
            FieldInfo fi = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            fi.SetValue(o, val);
        }
        static object Call(object o, string name, params object[] args)
        {
            MethodInfo mi = o.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (mi == null) throw new Exception("no method " + name);
            return mi.Invoke(o, args);
        }
        static Hot FindHot(MainForm f, string action, string arg = null)
        {
            List<Hot> hots = GetField<List<Hot>>(f, "hots");
            foreach (Hot h in hots)
                if (h.action == action && (arg == null || h.arg == arg)) return h;
            return null;
        }
        static void ClickHot(MainForm f, string action, string arg = null)
        {
            f.Refresh(); Application.DoEvents();
            Hot h = FindHot(f, action, arg);
            if (h == null) throw new Exception("hot not found: " + action + "/" + arg);
            Point p = new Point(h.rect.X + h.rect.Width / 2, h.rect.Y + h.rect.Height / 2);
            Call(f, "Form_MouseClick", f, new MouseEventArgs(MouseButtons.Left, 1, p.X, p.Y, 0));
            Application.DoEvents();
        }

        [STAThread]
        public static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            MainForm f = new MainForm();
            string tmpSave = Path.Combine(Path.GetTempPath(), "slcards_selftest_save.json");
            SetField(f, "savePath", tmpSave);
            if (File.Exists(tmpSave)) File.Delete(tmpSave);
            SetField(f, "state", new GameState());
            f.Show();
            Application.DoEvents();
            f.Refresh();
            Application.DoEvents();

            List<Term> official = GetField<List<Term>>(f, "official");
            List<Expr> expressions = GetField<List<Expr>>(f, "expressions");
            GameState st = GetField<GameState>(f, "state");
            Check(official.Count == 1795, "词库加载 1795 条", "actual=" + official.Count);
            Check(expressions.Count == 709, "材料表达题库 709 组", "actual=" + expressions.Count);
            Check(official.Select(t => t.term).Distinct().Count() == official.Count, "规范词无重复词条");
            Check(official.All(t => !string.IsNullOrEmpty(t.definition) && !string.IsNullOrEmpty(t.rarity)), "词条字段完整");
            Check(GetField<TextBox>(f, "txtSearch").Visible == false, "初始隐藏搜索框");
            Check(GetField<ComboBox>(f, "cmbTheme").Visible == true, "初始显示主题下拉");

            // 日课包
            f.Refresh(); Application.DoEvents();
            ClickHot(f, "draw:1");
            Call(f, "RevealAll");
            List<PackItem> lastPack = GetField<List<PackItem>>(f, "lastPack");
            Check(lastPack.Count == 5, "日课包 5 张", "actual=" + lastPack.Count);
            Check(lastPack.Select(x => x.term.term).Distinct().Count() == 5, "一包内不重复");
            Check(lastPack.Any(x => x.term.rarity == "purple" || x.term.rarity == "gold"), "每包至少 1 紫/金");
            Check(st.ink == 3 && st.owned.Count == 5 && st.lastDailyDate == DateTime.Today.ToString("yyyy-MM-dd"), "日课包免费且记录日期", "ink=" + st.ink + " owned=" + st.owned.Count);
            Check(File.Exists(tmpSave), "抽卡后自动写入存档");
            // 同一天第二次日课包应失败
            int ownedBefore = st.owned.Count;
            ClickHot(f, "draw:1"); Call(f, "RevealAll");
            Check(st.owned.Count == ownedBefore, "同日不可重复领取日课包");

            // 主题包严格按主题域
            st.ink = 100;
            bool themeOk = true; string themeErr = "";
            for (int i = 0; i < 40; i++)
            {
                Call(f, "DoDraw", 2, "思想认识");
                Call(f, "RevealAll");
                lastPack = GetField<List<PackItem>>(f, "lastPack");
                foreach (PackItem pi in lastPack)
                    if (pi.term.domain != "思想认识") { themeOk = false; themeErr = pi.term.term + "/" + pi.term.domain; break; }
                st.pity = 0; // 避免无金主题触发保底跨域例外
                if (!themeOk) break;
            }
            Check(themeOk, "主题包只出所选主题域词卡", themeErr);

            // 新词包只出来新增来源
            bool newOk = true; string newErr = "";
            for (int i = 0; i < 20; i++)
            {
                Call(f, "DoDraw", 3, "");
                Call(f, "RevealAll");
                lastPack = GetField<List<PackItem>>(f, "lastPack");
                foreach (PackItem pi in lastPack)
                    if (pi.term.source_type != "curated" && pi.term.source_type != "firefly") { newOk = false; newErr = pi.term.term + "/" + pi.term.source_type; break; }
                st.pity = 0;
                if (!newOk) break;
            }
            Check(newOk, "新词包只出人工对照/扩展新增词", newErr);

            // 保底机制
            st.pity = 5; st.ink = 100;
            Call(f, "DoDraw", 2, "");
            Call(f, "RevealAll");
            lastPack = GetField<List<PackItem>>(f, "lastPack");
            Check(lastPack.Any(x => x.term.rarity == "gold"), "连续 5 包未出金后下一包必金");
            Check(st.pity == 0, "出金后保底计数清零", "pity=" + st.pity);

            // 重复卡转墨屑
            Term ownedTerm = lastPack[0].term;
            // 找一张已拥有的词强制抽到（通过直接调用 MakePackItem）
            st.dust = 0;
            PackItem dup = (PackItem)Call(f, "MakePackItem", ownedTerm);
            int expDust = ownedTerm.rarity == "gold" ? 80 : (ownedTerm.rarity == "purple" ? 20 : 5);
            Check(!dup.isNew && dup.dust == expDust && st.dust == expDust, "重复卡转墨屑", "dust=" + dup.dust + " exp=" + expDust);

            // 图鉴、弹层与隐藏搜索框
            Call(f, "HandleAction", new Hot(new Rectangle(0, 0, 1, 1), "tab", "1"));
            f.Refresh(); Application.DoEvents();
            Check(GetField<TextBox>(f, "txtSearch").Visible == true, "图鉴页显示搜索框");
            // 找未拥有的非金卡测试合成
            Term unowned = official.FirstOrDefault(t => !st.owned.Contains(t.id) && t.rarity == "blue");
            st.dust = 1000;
            Call(f, "OpenDetail", unowned.id);
            f.Refresh(); Application.DoEvents();
            Check(GetField<TextBox>(f, "txtSearch").Visible == false, "详情弹层隐藏原生搜索框");
            ClickHot(f, "craft", unowned.id);
            Check(st.owned.Contains(unowned.id) && st.dust == 975, "图鉴合成蓝卡消耗 25 墨屑", "dust=" + st.dust);

            // 金卡心愿：详情页点击设为心愿
            Term gold = official.FirstOrDefault(t => !st.owned.Contains(t.id) && t.rarity == "gold");
            Call(f, "OpenDetail", gold.id);
            ClickHot(f, "setwish", gold.id);
            Check(st.wishId == gold.id, "详情页可设置未拥有金卡为心愿", "wish=" + st.wishId);
            Call(f, "CloseDetail");
            Check(GetField<TextBox>(f, "txtSearch").Visible == true, "关闭详情后恢复原生控件");
            // 心愿金 50% 命中：通过多次直接 DrawPack 统计（放大概率验证）
            int wishHits = 0;
            for (int i = 0; i < 150; i++)
            {
                st.ink = 100;
                List<PackItem> pk = (List<PackItem>)Call(f, "DrawPack", 0, "");
                if (pk.Any(x => x.term.id == gold.id)) wishHits++;
            }
            // 实际只有出金时才有可能心愿，但多次抽卡后若心愿未获得应能命中一次以上；因出金率 5%，150 包约 7.5 金，命中率合理
            Check(wishHits > 0, "心愿金卡可被抽到", "wishHits=" + wishHits);

            // 词义速配答题奖励与上限
            Call(f, "HandleAction", new Hot(new Rectangle(0, 0, 1, 1), "tab", "2"));
            st.earnDate = DateTime.Today.ToString("yyyy-MM-dd"); st.earnToday = 0; st.ink = 0;
            for (int i = 0; i < 7; i++)
            {
                Call(f, "NewQuiz");
                int ans = GetField<int>(f, "quizAnswer");
                Call(f, "AnswerQuiz", ans);
            }
            Check(st.ink == 5 && st.earnToday == 5, "词义速配答对 +1 墨引且每日上限 5", "ink=" + st.ink + " earnToday=" + st.earnToday);
            // 答错不加
            Call(f, "NewQuiz");
            int wrong = (GetField<int>(f, "quizAnswer") + 1) % 4;
            int inkBeforeWrong = st.ink;
            Call(f, "AnswerQuiz", wrong);
            Check(st.ink == inkBeforeWrong, "词义速配答错不奖励");

            // 材料改写答题
            Call(f, "HandleAction", new Hot(new Rectangle(0, 0, 1, 1), "tab", "3"));
            st.earnDate = DateTime.Today.ToString("yyyy-MM-dd"); st.earnToday = 0; st.ink = 0;
            for (int i = 0; i < 7; i++)
            {
                Call(f, "NewRewrite");
                int ans = GetField<int>(f, "rwAnswer");
                Call(f, "AnswerRewrite", ans);
            }
            Check(st.ink == 5 && st.earnToday == 5, "材料改写答对 +1 墨引且每日上限 5", "ink=" + st.ink);

            // 自定义词库与持久化
            string err;
            object[] a1 = new object[] { "测试规范词", "用于测试自定义词库的释义", "对策题", "政府治理", "这是例句", null };
            bool ok1 = (bool)Call(f, "AddCustomFromParts", a1);
            err = Convert.ToString(a1[5]);
            Check(ok1 && st.custom.Count == 1, "可添加自定义词", err);
            object[] a2 = new object[] { "测试规范词", "重复", "", "", "", null };
            bool dupOk = (bool)Call(f, "AddCustomFromParts", a2);
            Check(!dupOk, "自定义词拒绝重复");
            object[] a3 = new object[] { official[0].term, "与官库重复", "", "", "", null };
            bool dupOfficial = (bool)Call(f, "AddCustomFromParts", a3);
            Check(!dupOfficial, "自定义词拒绝与官方库重复");
            string serialized = new JavaScriptSerializer().Serialize(st);
            GameState round = new JavaScriptSerializer().Deserialize<GameState>(serialized);
            Check(round.custom != null && round.custom.Count == 1 && round.custom[0].term == "测试规范词", "存档序列化保留自定义词");
            Check(round.owned != null && round.owned.Contains(unowned.id), "存档序列化保留收集进度");
            Check(round.wishId == gold.id, "存档序列化保留心愿");
            // 重开加载测试
            MainForm f2 = new MainForm();
            SetField(f2, "savePath", tmpSave);
            if (File.Exists(tmpSave)) File.Delete(tmpSave);
            File.WriteAllText(tmpSave, serialized, new UTF8Encoding(false));
            Call(f2, "LoadState");
            GameState st2 = GetField<GameState>(f2, "state");
            Check(st2.custom != null && st2.custom.Count == 1 && st2.owned.Contains(unowned.id), "重启加载存档恢复进度与自定义词");
            f2.Dispose();

            // 主题下拉联动
            ComboBox cmb = GetField<ComboBox>(f, "cmbTheme");
            Call(f, "HandleAction", new Hot(new Rectangle(0, 0, 1, 1), "tab", "0"));
            f.Refresh(); Application.DoEvents();
            cmb.SelectedItem = "文化建设";
            Application.DoEvents();
            string sel = GetField<string>(f, "selectedDomain");
            Check(sel == "文化建设", "主题下拉更新所选主题域", "sel=" + sel);
            // 批量导入解析：CSV 表头、带引号逗号、全角竖线
            int okCsv, failCsv; List<string> errsCsv;
            object[] impArgs = new object[] { "规范词,释义,适用场景,主题域,例句\n\"测试CSV词\",\"带,逗号的释义\",\"对策题\",\"综合\",\"例句1\"\n旧格式词｜释义用全角竖线｜概括题｜政府治理｜例句2", null, null, null };
            Call(f, "ImportBatchCore", impArgs);
            okCsv = Convert.ToInt32(impArgs[1]); failCsv = Convert.ToInt32(impArgs[2]); errsCsv = (List<string>)impArgs[3];
            Check(okCsv == 2 && failCsv == 0 && st.custom.Any(t2 => t2.term == "测试CSV词" && t2.definition == "带,逗号的释义"), "批量导入跳过表头并解析带引号 CSV/全角竖线", "ok=" + okCsv + " fail=" + failCsv + " errs=" + string.Join(";", errsCsv.ToArray()));

            // 清屏截图供人工核验（可选）
            f.Refresh(); Application.DoEvents();
            try { using (var bmp = new Bitmap(f.ClientSize.Width, f.ClientSize.Height)) { f.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height)); bmp.Save(Path.Combine(Path.GetTempPath(), "slcards_selftest_final.png"), System.Drawing.Imaging.ImageFormat.Png); } } catch { }

            f.Close();
            f.Dispose();
            try { if (File.Exists(tmpSave)) File.Delete(tmpSave); } catch { }
            Console.WriteLine("SUMMARY pass=" + pass + " fail=" + fail);
            return fail == 0 ? 0 : 1;
        }
    }
}
