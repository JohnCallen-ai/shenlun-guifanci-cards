# 申论规范词 · 词卡图鉴 v2.0.0（v5）

## 本次更新

- **300 个核心规范词 + 300 道应用题**：按领域轮转分为 R / SR / SSR 各 100 张；应用题 A 改稿升格 80、B 精准选词 80、C 词族边界 70、D 错用诊断 70，300 题独立核验通过。
- **R / SR / SSR 同级卡包**：蓝卡包只出 R 卡、紫卡包只出 SR 卡、金卡包只出 SSR 卡，不混装；保留 100bcards 风格卡包贴图、撕封光弧与粒子特效。
- **中性墨水屏词卡**：词卡统一灰绿墨水屏与奶白外壳，不再按稀有度配色。
- **每日记忆与艾宾浩斯复习**：每日新学上限 5 张、复习上限 20 条、补领上限 3 包；10 级复习间隔；到期复习先做关联应用题，再看解析与用法卡自评，答错回到 1 级。
- **新增图鉴 / 我的词库 / 进度备份**：词卡图鉴显示 300 词学习状态；我的词库支持自定义词独立保存；备份支持复制、下载 JSON、选择文件恢复；已抽词卡刷新后保留。
- **三端同源**：Windows 单文件 exe（内嵌 WebView2）、Android APK（WebView 外壳，debug 签名）、fnOS FPK（单文件 H5 + Python3 静态服务，端口 8787），三端内置同一份离线前端。

## 下载文件

| 文件 | 大小 | 说明 |
| --- | --- | --- |
| `shenlun-cards-v2.0.0-windows.exe` | 约 1.5 MB | Windows 单文件 exe，需系统安装 Microsoft Edge WebView2 Runtime（Win10/11 一般已自带） |
| `shenlun-cards-v2.0.0-android.apk` | 约 204 KB | Android 6.0+，debug 签名，仅本地安装测试 |
| `shenlun-cards-v2.0.0-fnos.fpk` | 约 238 KB | fnOS 本地调试包，未签名 |

## SHA256

```text
6C11357794AC7E328A2FCAE2F16BD27CBB5EE241F5438432B6612DC81C9EC0D0  shenlun-cards-v2.0.0-windows.exe
8E3306919BA90E6002A9B53FDD403AD69BBF8F6F754968E10C63CBCB214414B3  shenlun-cards-v2.0.0-android.apk
78D4F03B6147A0A93FC028E57505D8BA3E0AF53DF718AC944C71781896EC47E2  shenlun-cards-v2.0.0-fnos.fpk
```

## 验收说明

- Windows exe：已在本机启动验证，v5 首页、3D 卡包与仓库正常渲染。
- Android APK：已通过 `apksigner verify`（v1/v2/v3）与 `aapt2 dump badging`（versionName 2.0.0 / minSdk 23 / targetSdk 35）；本机无 Android 设备与模拟器，**未做实机运行验收**。
- fnOS FPK：已在本地用 Python 服务冒烟测试（HTTP 200，内置前端哈希一致）；**未在真实 fnOS 设备安装验收**。
- 本项目采用 AGPL-3.0 许可证；源码与构建脚本见仓库。
