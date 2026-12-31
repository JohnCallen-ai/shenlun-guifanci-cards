# 申论规范词 · 词卡图鉴

> 300 个核心规范词 · 300 道应用题 · R / SR / SSR 同级卡包 · 艾宾浩斯复习 · Windows / Android / fnOS 三端 · AGPL-3.0

独立版规范词抽卡学习工具 v5。正式版前端已从 v4.1 已认可卡包 UI 增量改造而来，三端统一内置同一份离线单文件应用 `build/release/index.html`。

## 界面截图

| 首页 · 3D 卡包 | 开包揭晓 · 中性墨水屏词卡 |
| --- | --- |
| ![首页](docs/screenshots/01-home.png) | ![开包揭晓](docs/screenshots/02-reveal.png) |

| 词卡图鉴 | 进度备份与恢复 |
| --- | --- |
| ![词卡图鉴](docs/screenshots/03-dex.png) | ![进度备份](docs/screenshots/04-backup.png) |

## 下载

- GitHub Releases（Windows exe / Android APK / fnOS FPK）：<https://github.com/JohnCallen-ai/shenlun-guifanci-cards/releases/latest>
- Release 下载文件名：`shenlun-cards-v2.0.0-windows.exe` / `shenlun-cards-v2.0.0-android.apk` / `shenlun-cards-v2.0.0-fnos.fpk`
- 仓库内 `dist/` 同步存放三端构建产物（中文文件名）。

## 当前版本要点

- **核心词池**：300 个核心规范词，按领域轮转分为 R / SR / SSR 各 100 张；每日记忆包只从这 300 个核心词里抽。
- **卡包同级**：蓝卡包只出 R 卡、紫卡包只出 SR 卡、金卡包只出 SSR 卡，绝不混装；卡包保留 100bcards 风格彩色贴图、撕封光弧与粒子特效；墨水屏词卡统一中性灰绿，不按稀有度配色。
- **记忆规则**：每日新学上限 5 张、每日复习上限 20 条、每日可补领卡包上限 3 包；10 级艾宾浩斯间隔（5 分钟 / 30 分钟 / 12 小时 / 1 天 / 2 天 / 4 天 / 7 天 / 15 天 / 30 天 / 60 天）。
- **学习与复习**：开包 → 逐张看用法卡并自评；到期复习先做关联应用题（单选 231 道 + 四组配对 69 道），提交后看解析和用法卡再自评；答错回到 1 级。
- **题库**：300 道应用题（A 改稿升格 80 / B 精准选词 80 / C 词族边界 70 / D 错用诊断 70），15 个独立子任务逐题核验，300/300 通过。
- **数据与备份**：进度存本机；已抽词卡按卡包持久化并可反复回看；新增“词卡图鉴”“我的词库”“进度备份”（复制备份、下载 JSON、选择备份文件恢复）。备份包含库存、每日领取、已抽词卡、待学习队列与复习记录。
- **与原口径的差异**：v5 独立版聚焦 300 核心词记忆闭环；旧版“词义速配 / 材料改写”大题库未并入本版，“我的词库”保留为独立的 300 词外自定义词记录，不进入每日记忆抽卡。

## 目录与交付形态

| 路径 / 产物 | 形态 | 说明 |
| --- | --- | --- |
| `build/release/index.html` | 发布源 | 正式版单文件离线前端（约 724 KB），三端共用 |
| `规范词抽卡.exe` | Windows 产物 | 单文件 exe（约 1.54 MB），内嵌 WebView2 控件、加载器与 HTML；依赖系统 WebView2 Runtime |
| `规范词抽卡.apk` | Android 产物 | WebView 外壳 + 内置离线 HTML；minSdk 23 / target 35；debug 签名（约 209 KB） |
| `规范词抽卡.fpk` | fnOS 产物 | `fnpack 1.3.4` 普通应用包 + Python3 静态服务 + 单文件 HTML；端口 8787；未签名本地调试包（约 244 KB） |
| `scripts/build_release.py` | 构建脚本 | 以 `UI预览/规范词抽卡UI预览_v5.html` 为底稿生成正式版，去掉演示条、补持久化与图鉴/备份 |
| `src/Program.cs` | Windows 源码 | C# .NET Framework 4.x WinForms + WebView2 外壳；旧原生自绘源码备份在 `src/Program_legacy_native.cs.bak` |
| `android/` | Android 源码 | `MainActivity.java` 为 WebView 外壳；旧原生自定义 View 源码备份在 `*.java.bak` |
| `fpk/com.shenlun.cards/` | fnOS FPK 源码 | `manifest`、`app/server.py`、`app/ui/index.html`、`cmd/main` 等 |
| `data/library.json` | 词库源数据 | 1685 词条 / 709 表达（version 1.2.0），供用法卡溯源与“卡外词”核验 |
| `data/usage_cards_300.json` | 用法卡 | 300 张核心词用法卡（规范句、搭配、错用反例、边界提示等） |
| `应用题300/申论规范词_应用题300道_v1.json` | 题库 | 300 道应用题；另含 `.md` 可读版、题目用法卡对照表、核验结论与核验报告 |
| `docs/每日记忆卡包与艾宾浩斯复习规则_v1.md` | 规则文档 | 10 级间隔、阶段推进、存档 schema 与测试向量 |
| `tools/webview2/` | 构建依赖 | Microsoft.Web.WebView2 1.0.2903.40 NuGet 包（已下载解压） |

## 各端说明

### Windows exe

- 单文件 exe 内嵌 WebView2 托管程序集（Core / WinForms）、`WebView2Loader.dll` 与 `index.html`；启动时把加载器与 HTML 解到 `%LOCALAPPDATA%\ShenlunCards\`，通过虚拟域名 `https://slcards.local/index.html` 加载，存档在 `%LOCALAPPDATA%\ShenlunCards\WebView2\`。
- 已在本机启动实测：窗口标题“申论规范词 · 词卡图鉴”，v5 首页、3D 卡包与仓库正常渲染；本机 WebView2 Runtime 版本 159.0.4402.78。
- 若目标电脑缺少 WebView2 Runtime，启动会提示安装；Windows 11 与较新 Windows 10 一般已自带。

### Android APK

- `MainActivity` 使用内置 WebView 加载 `file:///android_asset/index.html`，开启 DOM Storage 保存进度；提供 `SlNative` 桥：复制备份到剪贴板、保存备份 JSON 到应用外部文档目录（`Android/data/com.shenlun.cards/files/Documents/`）、文件选择器导入备份、返回键优先关闭弹层。
- 使用 debug 密钥 `android/debug.keystore` 签名，仅本地安装可用；已通过 `apksigner verify`（v1/v2/v3 均通过）与 `aapt2 dump badging`（`versionName=2.0.0`、`minSdk 23`、`targetSdk 35`）。
- **未做实机或模拟器运行验证**：本机无 Android 设备与模拟器，仅完成编译、DEX、资源链接、对齐、签名与前端一致性校验；如安装或运行异常，请反馈具体现象。

### fnOS FPK

- `fnpack 1.3.4` 打包（`fnpack build --nosign`），**未签名本地调试包**；`cmd/main` 使用系统 `python3`（或 `python`）启动 `server.py`，端口 8787。
- 前端为单文件 H5，进度存浏览器 `localStorage`；已通过本地 Python 服务冒烟测试（HTTP 200，页面标题、R/SR/SSR 文案、备份桥与内置文件哈希核对一致）。
- **未在真实 fnOS 设备上安装验证**（本机无 fnOS 环境）；若应用中心安装或启动失败，请提供 `${TRIM_PKGVAR}/info.log` 或安装弹窗文字。

## 构建方法

三端共用前端：

```powershell
C:\Python314\python.exe scripts\build_release.py
# 输出 build\release\index.html，再复制到 fpk\com.shenlun.cards\app\ui\index.html 与 android\assets\index.html
```

Windows exe（在纯英文临时目录编译，避免 csc `/resource` 中文路径引号问题）：

```powershell
# 把 index.html、Core.dll、WinForms.dll、WebView2Loader.dll、Program.cs 放到 C:\Temp\slcards_exe_build
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /platform:x64 /codepage:65001 /out:cards.exe `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Core.dll /r:WinForms.dll `
  /resource:index.html,app.index.html `
  /resource:Core.dll,WebView2.Microsoft.Web.WebView2.Core.dll `
  /resource:WinForms.dll,WebView2.Microsoft.Web.WebView2.WinForms.dll `
  /resource:WebView2Loader.dll,WebView2Loader.dll Program.cs
```

Android APK（`d8` 与 `aapt2` 对中文路径不友好，需复制到纯英文临时目录；JDK 25 编译的匿名类会带 `MethodParameters` 属性导致旧 `d8` 报错，需用 `scripts/strip_method_parameters.py` 剥离后再转 DEX）：

```powershell
javac --release 8 -encoding UTF-8 -cp android.jar -d build\obj src\com\shenlun\cards\MainActivity.java
python scripts\strip_method_parameters.py build\obj
java -cp tools\android\bt\android-14\lib\d8.jar com.android.tools.r8.D8 --min-api 23 --lib android.jar --output build\dex <class 文件>
aapt2 compile --dir res -o build\res.zip
aapt2 link -o build\base.apk -I android.jar --manifest AndroidManifest.xml -R build\res.zip --auto-add-overlay -A assets --java build\gen
# 把 build\dex\classes.dex 写入 base.apk 得 unsigned.apk
zipalign -f -p 4 build\unsigned.apk build\aligned.apk
java -jar tools\android\bt\android-14\lib\apksigner.jar sign --ks debug.keystore --ks-pass pass:android --key-pass pass:android --ks-key-alias androiddebugkey --out signed.apk build\aligned.apk
```

FPK：

```powershell
# 复制 fpk\com.shenlun.cards 到 C:\Temp\slcards_fpk_build\com.shenlun.cards
cd C:\Temp\slcards_fpk_build\com.shenlun.cards
E:\桌面\申论\规范词抽卡\tools\fpk\fnpack.exe build --nosign
# 产物 com.shenlun.cards.fpk 复制回项目根目录 规范词抽卡.fpk
```

## 核验与限制

- 300 道应用题：15 个独立核验子任务逐题核验，第一轮 0 阻断、41 条建议优化，返修后全部复核通过（300/300）。
- 前端：Chrome 无头页检查通过（语法、控制台 0 报错、无破图）；手机 390×844 无横向溢出；领包、开包、回看、图鉴、备份弹层已冒烟验证。
- 尚未回查申论真题原卷；词族边界题的区分度依赖材料关键词线索。
- APK 与 FPK 均未在真实设备/系统上运行验收；exe 已完成本机启动与页面渲染验证。

## 许可证

本项目采用 **GNU Affero General Public License v3.0 (AGPL-3.0)**，全文见 [`LICENSE`](LICENSE)。

你可以自由使用、修改和分发本程序；若修改后通过计算机网络向用户提供服务，须按 AGPL 第 13 条向这些用户提供对应源码。版权与免责声明以 `LICENSE` 为准。
