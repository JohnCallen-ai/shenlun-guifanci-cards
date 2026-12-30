# 申论规范词 · 词卡图鉴

> 1795 张规范词卡 + 709 组材料改写对照的抽卡学习工具 · Windows / Android / fnOS 三端实现 · AGPL-3.0

独立版规范词抽卡学习工具，词库来自三源洗库：现有 841 条、Firefly 原始库（count≥5 的 831 条）、`Jiushuself/exam-hub` 的 `04申论规范词.md` 人工对照表。最终主卡池 **1795 张规范词卡 + 709 组材料→规范表达对照**。

## 界面截图

| 抽卡开包 | 金卡详情 |
| --- | --- |
| ![抽卡开包](docs/screenshots/01-pack.png) | ![金卡详情](docs/screenshots/02-gold-detail.png) |

| 词卡图鉴 | 词义速配 | 材料改写 |
| --- | --- | --- |
| ![词卡图鉴](docs/screenshots/03-collection.png) | ![词义速配](docs/screenshots/04-quiz.png) | ![材料改写](docs/screenshots/05-rewrite.png) |

## 目录与交付形态

| 路径 / 产物 | 形态 | 说明 |
| --- | --- | --- |
| `src/Program.cs` | Windows 源码 | C# / .NET Framework 4.x WinForms 自绘原生窗口程序，词库内嵌 |
| `android/` | Android 源码 | 纯 Java 自定义 View，无 WebView；minSdk 23 / targetSdk 35 |
| `fpk/com.shenlun.cards/` | fnOS FPK 源码 | fnpack 打包的普通应用：Python3 静态服务 + H5 界面，端口 8787 |
| `dist/规范词抽卡.exe` | Windows 产物 | 单文件原生窗口程序，词库内嵌，双击即用 |
| `dist/规范词抽卡.apk` | Android 产物 | 纯 Java 自定义 View，无 WebView；minSdk 23 / targetSdk 35；debug 签名 |
| `dist/规范词抽卡.fpk` | fnOS 产物 | fnpack 打包的普通应用：Python3 静态服务 + H5 界面，桌面图标启动，端口 8787 |
| `data/library.json` | 词库源数据 | 1795 条 terms + 709 条 expressions |
| `data/legacy_local_terms.json` | 洗库剔除记录 | 109 条旧地方/口号类词条 |
| `data/wash_report.md` | 洗库报告 | 去重、分级、主题域分布统计 |

## 词库来源与洗库结果

- 现有库保留 732 条；从 841 条中剔除 109 条地方口号/低适配词（存于 `legacy_local_terms.json`）。
- Firefly 原始库：保留 count≥5 的 831 条，去重后新增 310 条（`source_type=firefly`）。
- `Jiushuself/exam-hub` 的 `04申论规范词.md`：709 组材料→规范表达对照，去重后新增 753 条规范词（`source_type=curated`），同时 709 组进入「材料改写」题库。
- 主卡池：1795 条，质量优先，落在 1500–1800 目标区间。
  - 稀有度：金 269 / 紫 628 / 蓝 898。
  - 主题域：经济发展 355、综合 279、政府治理 267、民生保障 182、城乡发展 150、文化建设 131、科技创新 121、法治建设 113、生态文明 72、基层治理 54、思想认识 39、党建作风 32。

## 规则

- **抽卡**：每包 5 张；蓝 70% / 紫 25% / 金 5%；每包至少 1 紫；连续 5 包未出金，下一包必金；同包内不重复词条。
- **卡包**：
  - 日课包：每天免费 1 次。
  - 主题包：消耗 1 墨引，严格限定所选主题域，不跨域补卡（该域无金卡时金卡降级为紫/蓝）。
  - 新词包：消耗 1 墨引，只出 `curated` / `firefly` 新增词（1063 张），不跨来源补卡。
- **初始资源**：3 墨引、0 墨屑。
- **重复卡**：自动转墨屑，蓝 5 / 紫 20 / 金 80。
- **图鉴合成**：未拥有卡可用墨屑合成：蓝 25 / 紫 120 / 金 400。
- **今日心愿**：每日可指定 1 张未拥有的金卡；抽到金卡时有 50% 概率命中该心愿。
- **词义速配 / 材料改写**：答对 +1 墨引，两类合计每日上限 5 墨引。
- **我的词库**：自定义词独立于官方 1795 张卡池，不影响官方图鉴与保底；会进入词义速配题库。
  - 手动添加：规范词 2–12 字、释义必填，官方库/我的词库内去重。
  - 批量导入：每行一条，`规范词 | 释义 | 适用题型 | 主题域 | 示例`；支持竖线、全角竖线、制表符、逗号（含引号字段），首行表头自动跳过。
  - 可导出/导入我的词库 JSON；可备份/恢复完整进度。

## 各端说明

### Windows exe

- 实际技术栈为 **C# .NET Framework 4.x WinForms**（自绘界面、原生窗口），不是原计划的 Rust egui：本机无 Rust 工具链，rust-lang 与 rsproxy 下载均网络失败。
- 已通过 35 项自动化功能测试（词库/日课包/主题包/新词包/保底/心愿/合成/重复墨屑/速配/改写每日奖励上限/自定义添加与去重/CSV 解析/存档读写等）与界面截图验收。
- 存档位置：`%APPDATA%\ShenlunCards\save.json`。交付前已清空测试存档，首次启动为全新进度（3 墨引、0 墨屑）。

### Android APK

- 纯原生 Java 自定义 View 实现全部页面与逻辑，`library.json` 放在 assets 内。
- 使用 debug 密钥签名（本地安装可用，非应用商店正式签名）。支持 Android 6.0+（API 23+）。
- 支持 SAF 文件选择器导入/导出我的词库 JSON 与进度备份，存档在 SharedPreferences。
- **未做实机/模拟器运行验证**：本机无 Android 设备与模拟器，仅完成编译、d8、aapt2 资源链接、zipalign、apksigner 校验。如安装或运行异常，请反馈具体现象后修正。

### fnOS FPK

- 由官方 `fnpack 1.3.4` 打包（`fnpack build --nosign`），**未签名本地调试包**，适合手动安装测试；若系统要求签名或开发者证书，需按 fnOS 开发者文档签名后再上架/安装。
- 包结构：`app.tgz`（`server.py` + `ui/` 静态前端与词库）、`cmd/main` 生命周期脚本、`manifest`、`config/privilege`、`config/resource`、`wizard/`、图标。
- 启动方式：桌面入口打开 `http://<NAS地址>:8787/`；`cmd/main` 用系统 `python3`（或 `python`）启动 `server.py`，PID 存于 `${TRIM_PKGVAR}/app.pid`，端口 8787 固定。若 fnOS 无 Python3，需先安装或告知改用其他运行方式。
- 前端为 H5（浏览器 localStorage 存进度），已通过 23 项 Node 自动化逻辑测试与本地 Python 服务冒烟测试；**未在真实 fnOS 设备上安装验证**（本机无 fnOS 环境），如应用中心安装或启动失败，请提供报错日志（`${TRIM_PKGVAR}/info.log` 或安装弹窗文字）。

## 开发与测试

- Windows 编译：
  ```
  csc.exe /nologo /target:winexe /platform:x64 /codepage:65001 /out:规范词抽卡.exe ^
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll ^
    /resource:data\library.json,library.json src\Program.cs
  ```
- Windows 自测：`tests/SelfTest.cs`（反射驱动，35 项 PASS，临时存档隔离）。
- H5 自测：`node tests/h5_selftest.js`（23 项 PASS，使用本地词库与模拟 DOM/localStorage）。
- Android 工程在 `android/`；构建工具缓存于 `tools/android/`；fnpack 在 `tools/fpk/fnpack.exe`。
- FPK 工程源目录在 `fpk/com.shenlun.cards/`；打包前复制到纯英文路径运行 `fnpack build --nosign`（aapt2/fnpack 对中文路径兼容性差）。

## 许可证

本项目采用 **GNU Affero General Public License v3.0 (AGPL-3.0)**，全文见 [`LICENSE`](LICENSE)。

你可以自由使用、修改和分发本程序；若修改后通过计算机网络向用户提供服务，须按 AGPL 第 13 条向这些用户提供对应源码。版权与免责声明以 `LICENSE` 为准。
