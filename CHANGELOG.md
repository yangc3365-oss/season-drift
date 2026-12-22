# Changelog

All notable changes to this project will be documented in this file.  
Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and [Semantic Versioning](https://semver.org/).

## [1.3.0] - 2026-12-22

### Changed (Breaking / Rebrand)
- **项目正式更名为 `SeasonDrift`**（可执行文件 `SeasonDrift.exe`，启动脚本 `start-seasondrift.bat`）。
- **全面解除单一软件限制**：不再局限于特定客户端，跟随模式升级为 **「仅限当前窗口 (`active`)」** 与 **「全屏工作区 (`fullscreen`)」**，自动贴合你正在使用的任意 Windows 窗口（VS Code、Chrome、Antigravity、Word、Terminal 等）。

### Added
- **角落极简小雪人彩蛋（`snowmanEasterEggEnabled`）**：
  - 在雪面上双击，或将雪球轻轻落在雪面上，会在雪堆上立起一个 **22px 极简季节小装饰**（冬日小雪人 / 春日樱花小灯笼 / 秋日小南瓜）；
  - 鼠标轻扫会弹性摇晃，高速扫过或雪球砸中会散成粒子。
- **顶部小冰锥 + 雪球打靶彩蛋（`icicleTargetEnabled`）**：
  - 冬日主题积雪变厚时，窗口顶部偶尔长出 1–2 根极小半透明冰锥；
  - 甩出雪球精准砸中会清脆碎裂成冰晶四散落落，隔一段时间缓慢再生。
- **托盘图标随四季换装**：切换春夏秋冬主题时，系统托盘图标同步切换为 **冰蓝雪花 / 樱花粉花 / 暖黄星光 / 橙红枫叶**。
- **中英双语文档与路线图**：新增英文版 [`README_EN.md`](README_EN.md)、顶部中英切换链接及项目 **Roadmap（路线图）**。

---

## [1.2.0] - 2026-12-22

### Added
- **四季桌面粒子主题**：❄️ 冬日细雪 / 🌸 春日樱花 / ✨ 夏夜萤火虫 / 🍂 秋日枫叶 一键切换。
- **深色极简可视化设置面板（`SettingsWindow`）**：双击托盘图标打开，支持滑块实时预览与一键写入 `config.json`。
- **专注免打扰联动（`pauseOnFullscreenApp`）**：检测到全屏视频或游戏时自动休眠隐藏。

---

## [1.1.0] - 2026-12-22

### Added
- **随时间积雪加深**（最高半屏）与 **边框扫雪工具**（手动点击 / `Ctrl+Shift+C` / 自动清扫模式，扫完从 `0` 重新积累）。
- **雪球砸墙「融化雪印」**：高速撞击窗口边框碎裂后留下 3.6–5 秒下滑融化的半透明雪渍。
- **「滚雪球」交互升级**：沿雪面按住拖动加速滚大并刻出浅凹槽。
- **光标空气扰动（轻推雪花）** 与 **自然阵风系统（Gusts）**。

---

## [1.0.0] - 2026-12-22

### Added
- 初始版本：Windows 原生 WPF 透明雪景叠加层，三层景深飘雪、底部起伏雪平面、扫雪扬起、长按聚球与甩手抛掷、系统托盘与全局热键。
