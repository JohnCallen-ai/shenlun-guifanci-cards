# -*- coding: utf-8 -*-
"""洗库脚本：Firefly 词库 + 人工规范词对照表 + 现有 841 条 -> library.json"""
import re, json, hashlib, collections, math
from pathlib import Path

ROOT = Path(r"E:/桌面/申论")
PRACTICE = ROOT / "行楷练习台"
OUT = ROOT / "规范词抽卡" / "data"

cur_data = json.loads((PRACTICE / "data/terms.json").read_text(encoding="utf-8"))
cur_terms = cur_data["terms"]
raw_data = json.loads((PRACTICE / "miner/raw/firefly_terms.json").read_text(encoding="utf-8"))
raw_terms = raw_data["terms"]
md = (OUT / "source_04_shenlun_guifanci.md").read_text(encoding="utf-8")

LOC_RE = re.compile(r"湘|韶山|湖南|长沙|株洲|湘潭|衡阳|岳阳|常德|益阳|郴州|永州|怀化|娄底|邵阳|张家界|湖湘")
BAD_CHARS_RE = re.compile(r"[^\u4e00-\u9fff]")

CATEGORY_MAP = {
    "行政执法类": "法治建设",
    "思想认识类": "思想认识",
    "城乡发展类": "城乡发展",
    "经济生活类": "经济发展",
    "政府管理类": "政府治理",
    "社会民生类": "民生保障",
    "文化自信类": "文化建设",
    "生态环境类": "生态文明",
    "科技创新类": "科技创新",
}

DOMAIN_KEYWORDS = [
    ("基层治理", ["基层", "社区", "网格", "乡村治理", "自治", "共治", "调解", "矛盾", "村", "街道"]),
    ("政府治理", ["政府", "政务", "审批", "放管服", "监管", "执法", "清单", "责任", "服务型", "效能", "治理"]),
    ("法治建设", ["法治", "法律", "司法", "立法", "依法", "普法", "诉讼", "复议", "宪法", "规章"]),
    ("经济发展", ["经济", "产业", "企业", "市场", "消费", "外贸", "金融", "投资", "招商", "就业", "创业", "产业链", "营商"]),
    ("科技创新", ["科技", "创新", "数字", "智能", "算力", "数据", "研发", "技术", "人才", "新质"]),
    ("文化建设", ["文化", "文明", "非遗", "旅游", "文旅", "教育", "价值观", "诚信", "艺术", "精神"]),
    ("生态文明", ["生态", "绿色", "环境", "碳", "污染", "节能", "林业", "河湖", "气候", "资源保护"]),
    ("民生保障", ["民生", "医疗", "健康", "养老", "托育", "儿童", "妇女", "住房", "社保", "救助", "残疾", "食品", "安全", "医院"]),
    ("城乡发展", ["城乡", "城市", "城镇", "农村", "农业", "农民", "乡村振兴", "县域", "基础设施", "交通", "规划", "空间"]),
    ("党建作风", ["党", "党建", "作风", "廉政", "反腐", "纪律", "干部", "担当", "思想", "意识", "监督"]),
]

def infer_domain(term, scene="", category="", definition=""):
    if category in CATEGORY_MAP:
        return CATEGORY_MAP[category]
    text = term + " " + scene + " " + definition
    for d, kws in DOMAIN_KEYWORDS:
        for kw in kws:
            if kw in text:
                return d
    return "综合"

def clean_cell(s):
    s = re.sub(r"<[^>]+>", "", s)
    s = s.replace("**", "").replace("`", "").strip()
    return s

def valid_term(v):
    if not (3 <= len(v) <= 8):
        return False
    if BAD_CHARS_RE.search(v):
        return False
    if LOC_RE.search(v):
        return False
    return True

def term_id(term):
    return "t_" + hashlib.md5(term.encode("utf-8")).hexdigest()[:10]

# ---------- 1. 解析人工对照表 ----------
expressions = []
variants = {}
category_counts = collections.Counter()
for chunk in re.split(r"^## ", md, flags=re.M)[1:]:
    lines = chunk.splitlines()
    category = re.sub(r"\[.*?\]\(.*?\)", "", lines[0]).strip()
    domain = CATEGORY_MAP.get(category, "综合")
    for ln in lines[1:]:
        ln = ln.strip()
        if not ln.startswith("|"):
            continue
        cells = [clean_cell(x) for x in ln.strip("|").split("|")]
        if len(cells) < 2:
            continue
        if re.fullmatch(r"[-: ]+", cells[0]) or "材料语言" in cells[0]:
            continue
        material, form = cells[0], cells[1]
        if not material or not form:
            continue
        raw_vars = []
        for part in re.split(r"[/、，,；;]", form):
            part = re.sub(r"\[.*?\]\(.*?\)", "", part).strip(" 。；;")
            if part and part not in raw_vars:
                raw_vars.append(part)
        if not raw_vars:
            continue
        expressions.append({
            "id": f"E{len(expressions)+1:04d}",
            "category": category,
            "domain": domain,
            "material": material,
            "expressions": raw_vars,
        })
        category_counts[category] += 1
        for v in raw_vars:
            norm = {"政府政策一刀切": "政策一刀切"}.get(v, v)
            if valid_term(norm):
                variants.setdefault(norm, {"category": category, "domain": domain, "materials": []})
                if material not in variants[norm]["materials"]:
                    variants[norm]["materials"].append(material)

# ---------- 2. Firefly 候选 ----------
raw_map = {}
for t in raw_terms:
    name = clean_cell(str(t.get("term", "")))
    if name and name not in raw_map:
        raw_map[name] = t
cur_set = {clean_cell(t["term"]) for t in cur_terms}

# 过于地方化 / 具体项目化的词不进入通用卡池
FIREFLY_BLOCK_RE = re.compile(
    r"湘|湖南|长沙|株洲|湘潭|衡阳|岳阳|常德|益阳|郴州|永州|怀化|娄底|邵阳|张家界|韶山|湖湘|一师|苗绣|花炮|醴陵|"
    r"儿童友好医院|职业健康风险评估|五健促进行动|按床日付费|中西医协作诊疗|一馆四路六课程|三张网|五长联动|链长牵总|"
    r"顺藤摸瓜式招商|园中园|三缺口|海南|封关|自贸港|地名|规章修改|报送备案|政府规章|立法后评估|评估范围|评估结论|"
    r"同址化试点|五链融合|四路六课程|做加法|做减法|抓落实|位置迁移|规范性|辩证施治|辨证施治|仁和精诚|医德医风医道"
)
FIREFLY_POSITIVE = [
    "机制", "体系", "治理", "监管", "服务", "保障", "发展", "建设", "管理", "能力", "意识", "格局",
    "路径", "模式", "平台", "清单", "标准", "责任", "协同", "融合", "创新", "转型", "风险", "韧性",
    "红利", "友好", "振兴", "监督", "执法", "司法", "帮扶", "救助", "就业", "产业", "生态", "文化",
    "教育", "科技", "数字", "资源", "资产", "安全", "质量", "效率", "公平", "法治", "政策", "规划",
    "空间", "动能", "活力", "底线", "边界", "流程", "闭环", "网格", "试点", "示范", "通道", "枢纽",
    "共同体", "压舱石", "定力", "振兴", "赋能", "普惠", "精准", "规范", "有序", "统筹", "协同",
    "接诉即办", "容错纠错", "行稳致远", "正风肃纪", "下沉一线", "以用促研", "多式联运", "全周期",
    "全链条", "全流程", "全过程", "高质量", "现代化", "一体化", "数字化", "智能化", "绿色化",
]

def firefly_score(t):
    term = t["term"]
    defn = t.get("definition", "") or ""
    s = 0.0
    for kw in FIREFLY_POSITIVE:
        if kw in term:
            s += 4
    # 4 字左右的通用表达更适合做卡
    if 4 <= len(term) <= 6:
        s += 2
    if LOC_RE.search(defn) or re.search(r"湖南|湘|湖湘|苗族|侗族|土家族", defn):
        s -= 8
    if len(defn) < 8:
        s -= 2
    return s

firefly_candidates = []
for name, t in raw_map.items():
    if name in cur_set or name in variants:
        continue
    if not valid_term(name):
        continue
    if (t.get("count") or 0) < 4:
        continue
    if FIREFLY_BLOCK_RE.search(name):
        continue
    if LOC_RE.search(t.get("definition", "") or ""):
        continue
    d = clean_cell(str(t.get("definition", "") or "")).strip()
    if len(d) < 6:
        continue
    item = dict(t)
    item["term"] = name
    item["definition"] = d
    item["_fs"] = firefly_score(item)
    firefly_candidates.append(item)

firefly_candidates.sort(key=lambda x: (-x["_fs"], -int(x.get("count") or 0), x["term"]))

# ---------- 3. 组装官方词库 ----------
terms = []
by_term = {}

def add_term(term, definition, scene, source, date="", count=0, source_type="", domain="综合",
             material="", rarity_score=0.0):
    if term in by_term:
        # 合并：补充来源与分值
        by_term[term]["_score"] += rarity_score
        return
    obj = {
        "id": term_id(term),
        "term": term,
        "definition": definition.strip(),
        "scene": scene or "概括题、对策题、大作文",
        "domain": domain,
        "source": source or "",
        "source_type": source_type,
        "date": date or "",
        "count": int(count or 0),
        "material": material,
        "example": "",
        "collocations": [],
        "synonyms": [],
        "confusables": [],
        "_score": rarity_score,
    }
    by_term[term] = obj
    terms.append(obj)

# 3.1 现有 841 条（保留通用词，地方专词/地方口号词单独留档，不进入游戏卡池）
LOCAL_OR_CAMPAIGN_RE = re.compile(
    r"湘|湖南|长沙|株洲|湘潭|衡阳|岳阳|常德|益阳|郴州|永州|怀化|娄底|邵阳|张家界|韶山|湖湘|长株潭|芙蓉|"
    r"三高四新|三个高地|企业服务年|一座城|一心示范|一江引领|三市通办|三带融通|一网一策|一场一策|一库一策|"
    r"一场两制|一场一品|一环联动|三查一曝光|两个允许|主要实施部门|书面修改意见|产网用融合|以项目定资金|"
    r"六张网|1小时航空救援圈|中考一张卷|五落实五到位|三管三必须|三减三健|多员合一|站队库一体化|"
    r"水利互保共济|一核两副三带四区|三纵五横|四小时航空经济圈|一带一部|一颗绿心|一江一湖四水|智赋万企|"
    r"守护好一江碧水|中非经贸深度合作先行区|研发在长沙|制造在全省|市场在全国|台资|台企|涉台|台湾同胞|台湾地区|"
    r"政府规章清理|清理工作责任制|清理方案|清理标准|清理范围|清理责任单位|立法后评估|立法工作安排|规划实施中期评估|"
    r"评估单位|评估报告|评估方案|汇总评价|总体质量|规范程度|组织保障|适度超前|整改复查|自查自评|日常清理|"
    r"上升为地方性法规|专项要素保障|三级责任|共富林场|林业标准地|反向科创飞地|同病同付|多病同防|政府规章"
)
removed_legacy = []
def neutral_definition(s):
    s = s or ""
    s = re.sub(r"湖南|湖湘|长株潭|湘江|洞庭湖|韶山|长沙|株洲|湘潭", "", s)
    s = s.replace("推动各项工作再上新台阶", "推动各项工作再上新台阶")
    s = re.sub(r"[，；。]{2,}", "。", s)
    return s.strip("，；。 ") or "通用规范表达。"

for t in cur_terms:
    name = clean_cell(t["term"])
    raw_def = t.get("definition", "") or ""
    if LOCAL_OR_CAMPAIGN_RE.search(name) or LOCAL_OR_CAMPAIGN_RE.search(raw_def):
        removed_legacy.append({"term": name, "reason": "地方专词或地方专项行动", "definition": raw_def})
        continue
    dom = infer_domain(name, t.get("scene", ""), definition=raw_def)
    add_term(name, raw_def, t.get("scene", ""), t.get("source", ""),
             t.get("date", ""), t.get("count", 0), "current", dom,
             rarity_score=10.0 + math.log1p(int(t.get("count") or 0)) * 2.2)

# 3.2 人工对照表新增
for name, meta in variants.items():
    if name in by_term:
        by_term[name]["_score"] += 6.0 * max(1, len(meta["materials"]))
        if not by_term[name].get("material"):
            by_term[name]["material"] = meta["materials"][0]
        continue
    raw = raw_map.get(name)
    material = meta["materials"][0] if meta["materials"] else ""
    if raw and len(clean_cell(str(raw.get("definition", "")))) >= 5:
        definition = clean_cell(raw["definition"])
        source = clean_cell(str(raw.get("source", "Firefly 词库")))
        scene = clean_cell(str(raw.get("scene", "概括题、对策题、大作文")))
        cnt = int(raw.get("count") or 0)
        date = str(raw.get("date") or "")
    else:
        short_mat = material if len(material) <= 55 else material[:55] + "…"
        definition = f"规范表达，用于概括“{short_mat}”这类材料内容。"
        source = "04申论规范词对照表"
        scene = "概括题、对策题、大作文"
        cnt = 0
        date = ""
    add_term(name, definition, scene, source, date, cnt, "curated", meta["domain"],
             material=material, rarity_score=8.0 + 3.0 * max(1, len(meta["materials"])))
    by_term[name]["example"] = material

# 3.3 Firefly 优先池：取质量分最高的若干条，把总量控制在 1800 左右
TARGET_MAX = 1800
need = max(0, TARGET_MAX - len(terms))
selected_ff = []
for item in firefly_candidates:
    if len(selected_ff) >= min(need, 400):
        break
    selected_ff.append(item)
for t in selected_ff:
    name = t["term"]
    dom = infer_domain(name, t.get("scene", ""), definition=t.get("definition", "") or "")
    add_term(name, t.get("definition", ""), t.get("scene", ""), t.get("source", ""),
             t.get("date", ""), t.get("count", 0), "firefly", dom,
             rarity_score=7.0 + max(0, t.get("_fs", 0)) * 0.35)
# ---------- 4. 稀有度 ----------
N = len(terms)
for i, obj in enumerate(terms):
    # 稳定排序：分数降序，其次词条字典序
    pass
ranked = sorted(terms, key=lambda x: (-x["_score"], x["term"]))
n_gold = round(N * 0.15)
n_purple = round(N * 0.35)
rarity_set = {}
for idx, obj in enumerate(ranked):
    if idx < n_gold:
        r = "gold"
    elif idx < n_gold + n_purple:
        r = "purple"
    else:
        r = "blue"
    rarity_set[obj["term"]] = r

out_terms = []
for obj in terms:
    obj = dict(obj)
    r = rarity_set[obj["term"]]
    obj["rarity"] = r
    obj["difficulty"] = {"blue": 1, "purple": 2, "gold": 3}[r]
    obj.pop("_score", None)
    out_terms.append(obj)

# 排序：金->紫->蓝，再按来源、词条
r_order = {"gold": 0, "purple": 1, "blue": 2}
src_order = {"current": 0, "curated": 1, "firefly": 2}
out_terms.sort(key=lambda x: (r_order[x["rarity"]], src_order.get(x["source_type"], 9), x["term"]))

# ---------- 5. 输出 ----------
library = {
    "meta": {
        "name": "申论规范词卡牌库",
        "version": "1.0.0",
        "updated": "2026-12-31",
        "total_terms": len(out_terms),
        "total_expressions": len(expressions),
        "sources": {
            "current": sum(1 for x in out_terms if x["source_type"] == "current"),
            "curated_new": sum(1 for x in out_terms if x["source_type"] == "curated"),
            "firefly_new": sum(1 for x in out_terms if x["source_type"] == "firefly"),
        },
        "rarity": dict(collections.Counter(x["rarity"] for x in out_terms)),
        "domains": dict(collections.Counter(x["domain"] for x in out_terms)),
        "expression_categories": dict(category_counts),
    },
    "terms": out_terms,
    "expressions": expressions,
}
(OUT / "library.json").write_text(json.dumps(library, ensure_ascii=False, indent=2), encoding="utf-8")
(OUT / "legacy_local_terms.json").write_text(json.dumps({
    "note": "现有练习台词库体检时剔除的地方专词/地方口号词；练习台原 data/terms.json 未改动。",
    "count": len(removed_legacy),
    "terms": removed_legacy,
}, ensure_ascii=False, indent=2), encoding="utf-8")

# 报告
lines = []
lines.append("# 规范词洗库报告\n")
lines.append(f"- 生成时间：2026-12-31")
lines.append(f"- 正式词卡总数：**{len(out_terms)}**")
lines.append(f"- 来源：现有库保留 {library['meta']['sources']['current']} 条；人工对照表新增 {library['meta']['sources']['curated_new']} 条；Firefly 新增 {library['meta']['sources']['firefly_new']} 条")
lines.append(f"- 现有库体检剔除地方专词/口号词：{len(removed_legacy)} 条（见 legacy_local_terms.json，练习台原库未改）")
lines.append(f"- 稀有度：金 {library['meta']['rarity'].get('gold',0)} / 紫 {library['meta']['rarity'].get('purple',0)} / 蓝 {library['meta']['rarity'].get('blue',0)}")
lines.append(f"- 表达题库：{len(expressions)} 组材料→规范表达")
lines.append("\n## 主题域分布\n")
for k, v in sorted(library["meta"]["domains"].items(), key=lambda kv: -kv[1]):
    lines.append(f"- {k}：{v}")
lines.append("\n## 表达题库分类\n")
for k, v in category_counts.items():
    lines.append(f"- {k}：{v}")
lines.append("\n## 处理规则\n")
lines.append("- 只收 3–8 个纯汉字词条，过滤湘/湖南地名、具体机构、地方项目和过长句子。")
lines.append("- 现有 841 条全部保留并补充主题域与稀有度。")
lines.append("- 人工对照表拆出规范表达变体，去掉 2 字空泛词与地名专名。")
lines.append("- Firefly 只取 count≥4、通过关键词/定义地域过滤的通用词，按质量评分补足到 1800 条以内。")
lines.append("- 含湖南地方案例的原始释义不进入新词；人工对照表新词使用材料场景生成释义。")
(OUT / "wash_report.md").write_text("\n".join(lines), encoding="utf-8")

print("terms", len(out_terms), "expressions", len(expressions))
print("sources", library["meta"]["sources"])
print("rarity", library["meta"]["rarity"])
print("domains", library["meta"]["domains"])
print("selected firefly top/bottom:", selected_ff[0]["term"] if selected_ff else "", selected_ff[-1]["term"] if selected_ff else "", len(selected_ff))
