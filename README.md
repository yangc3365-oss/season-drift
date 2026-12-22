<div align="center">

# ❄️ SeasonDrift

**轻量、克制、可交互的 Windows 四季桌面粒子叠加层**  
*A lightweight, restrained, interactive four-season particle overlay for any Windows window or fullscreen desktop.*

**简体中文** | [English](README_EN.md)

![Version](https://img.shields.io/badge/Version-v1.3.1-0ea5e9?style=flat-square)
[![CI](https://github.com/yangc3365-oss/season-drift/actions/workflows/ci.yml/badge.svg)](https://github.com/yangc3365-oss/season-drift/actions/workflows/ci.yml)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?style=flat-square&logo=windows)
![Runtime](https://img.shields.io/badge/.NET%20Framework-4.x%20Built--in-512BD4?style=flat-square)
![Size](https://img.shields.io/badge/Binary-~70%20KB-success?style=flat-square)
![License](https://img.shields.io/badge/License-MIT-blue?style=flat-square)

[快速开始](#-快速开始) • [四季皮肤](#-四季氛围皮肤) • [交互与彩蛋](#-交互特效与趣味彩蛋) • [设置与快捷键](#-可视化设置与快捷键) • [路线图](#-roadmap-路线图) • [详细教程](docs/TUTORIAL.md)

</div>

---

## ✨ 项目亮点

- **零依赖超轻量**：纯 C# + Windows 内置 WPF 硬件加速渲染，编译后仅 **~70 KB**，无需安装 Electron、Python 或任何运行库。
- **任意窗口通用（v1.3.0 全面升级）**：支持 **「仅限当前窗口」**（自动贴合你正在使用的任意软件：VS Code、Chrome、Antigravity、Word、Terminal 等）与 **「全屏工作区」** 两种跟随模式；支持高 DPI 缩放与全屏视频/游戏自动休眠免打扰。
- **无感鼠标穿透**：平时 100% 点击穿透，正常打字、点击、滚轮、划词零干扰，永不抢占输入焦点。
- **四季氛围皮肤 + 四季托盘换装**：❄️ **冬日细雪** / 🌸 **春日樱花** / ✨ **夏夜萤火虫** / 🍂 **秋日枫叶** 一键切换，右下角系统托盘图标同步变换。
- **细腻物理与趣味彩蛋**：自然阵风、光标轻推粒子、随时间积雪加深（最高半屏）、边框自动/手动扫雪铲、沿雪面滚雪球、砸墙融化雪印、**角落极简小雪人**、**顶部小冰锥雪球打靶**。
- **深色极简可视化设置面板**：双击托盘图标即可打开滑块面板，**实时预览**粒子数、风力、雪面偏移等参数并一键保存。

> 💡 **提示**：推荐录一段 5 秒演示 GIF 放到 `docs/preview.gif`，再在此处插入 `![Demo](docs/preview.gif)` 展示实时效果。

---

## 🌸 四季氛围皮肤

| 主题 | 配置值 | 托盘图标 | 视觉与交互特点 |
| :--- | :--- | :--- | :--- |
| ❄️ **冬日细雪** | `"winter"` | 冰蓝雪花 | 三层细雪 + 底部积雪 + 滚雪球/融化雪印 + 边框铲雪 + 极简小雪人 + 顶部小冰锥打靶 |
| 🌸 **春日樱花** | `"spring"` | 樱花粉花 | 多色调淡粉旋转花瓣 + 底部花瓣堆 + 扫起花瓣 + 花瓣团抛掷 + 迷你樱花小灯笼 |
| ✨ **夏夜萤火虫** | `"summer"` | 暖黄星光 | 深色界面绝配：暖黄微光萤火虫呼吸闪烁自由游动，鼠标靠近轻盈散开 |
| 🍂 **秋日枫叶** | `"autumn"` | 橙红枫叶 | 暖橙/琥珀/绯红小落叶旋转飘落 + 底部落叶堆 + 落叶团抛掷 + 迷你小南瓜 |

---

## 🚀 快速开始

### 方式一：直接下载 Release（推荐）

1. 前往本仓库右侧 [**Releases**](https://github.com/yangc3365-oss/season-drift/releases) 页面，下载最新 `SeasonDrift-v*.zip` 并解压。
2. 双击 `start-seasondrift.bat`（或直接运行 `SeasonDrift.exe`）。
3. 右下角系统托盘出现季节图标即表示启动成功；**双击托盘图标**打开可视化设置面板。

### 方式二：克隆仓库本地编译（无需安装 Visual Studio）

Windows 10/11 已自带 `.NET Framework 4.x` 编译器，1 秒即可完成编译：

```powershell
git clone https://github.com/yangc3365-oss/season-drift.git
cd season-drift
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\start-seasondrift.bat
```

---

## 🎮 交互特效与趣味彩蛋

| 动作 | 操作方式 | 效果表现 |
| :--- | :--- | :--- |
| **光标轻推粒子** | 鼠标在界面任意区域正常移动 | 雪花/花瓣/落叶被气流轻推绕道；夏夜萤火虫轻盈散开（100% 穿透） |
| **扫雪扬起** | 鼠标从底部雪面/花瓣堆附近划过 | 沿移动方向轻柔扬起少量细粒子并留下轻微压痕 |
| **聚球 / 滚雪球** | 在底部雪面**按住左键**（可沿雪面拖动） | 原地慢慢聚球；沿雪面拖动**加速滚大**并刻出浅凹槽 |
| **扔雪球 & 融化雪印** | 聚球后**甩动鼠标并松开左键** | 沿抛物线飞出，高速砸中窗口边框碎裂并留下 3–5 秒下滑融化的雪渍 |
| **边框扫雪工具** | 点击右侧边框铲雪图标 / `Ctrl+Shift+C` | 积雪加深后右侧浮现铲雪图标，支持手动或自动横扫清零并从 `0` 重新积累 |
| **⛄ 极简小雪人彩蛋** | **双击雪面** 或 **轻抛雪球落回雪面** | 在雪堆上立起 22px 迷你小雪人（春日小灯笼 / 秋日小南瓜），轻扫会摇晃，快扫会散开 |
| **🧊 顶部冰锥打靶** | 冬日积雪加深后甩雪球瞄准顶部冰锥 | 窗口顶部偶尔长出 1–2 根半透明小冰锥，砸中后清脆碎成冰晶落落 |

---

## 🎛️ 可视化设置与快捷键

- **设置面板**：双击右下角托盘图标（或右键 →「设置面板...」），支持实时拖动调节主题、跟随模式、粒子数量、速度、风力、底部雪面偏移、积雪速率、扫雪强度、扫雪模式及各项彩蛋与免打扰开关。

| 快捷键 | 功能 |
| :--- | :--- |
| `Ctrl + Shift + S` | 暂停 / 继续粒子 |
| `Ctrl + Shift + I` | 关闭 / 开启鼠标交互 |
| `Ctrl + Shift + C` | 立即触发扫雪清零 |

> 📖 详细调优教程、开机自启与常见排错请参阅 [**完整使用教程 (docs/TUTORIAL.md)**](docs/TUTORIAL.md)，版本历史请参阅 [**CHANGELOG.md**](CHANGELOG.md)。

---

## 🗺️ Roadmap 路线图

- [x] **v1.0.0** — 轻量 WPF 透明雪景叠加层、基础扫雪/聚球/扔雪球物理
- [x] **v1.1.0** — 动态积雪（最高半屏）、边框自动/手动扫雪铲、融化雪印、滚雪球、光标扰动与阵风
- [x] **v1.2.0** — 四季氛围皮肤、深色极简可视化设置面板、全屏视频/游戏自动休眠
- [x] **v1.3.0** — 更名 **SeasonDrift**、解除单窗口限制（支持仅限当前窗口 & 全屏）、极简小雪人、顶部冰锥打靶、四季托盘换装、中英双语文档
- [ ] **v1.4.0** — 设置面板一键「开机自启」开关、笔记本电池/省电模式自动降帧
- [ ] **v1.5.0** — 多显示器独立支持、真实本地天气 & 昼夜自动联动（细雨涟漪/冬雪/夏夜）

---

## 🛠️ 从源码构建、测试与打包

```powershell
# 运行完整自动化测试（单元测试 + 编译 + 真实 UI 启动冒烟自检）
powershell -ExecutionPolicy Bypass -File .\run-tests.ps1

# 仅编译 SeasonDrift.exe（也支持用 Visual Studio / Rider 打开 SeasonDrift.csproj）
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 编译并生成 dist/SeasonDrift-v1.3.1-win-x64.zip
powershell -ExecutionPolicy Bypass -File .\package-release.ps1 -Version 1.3.1
```

---

## 📄 License

本项目基于 [MIT License](LICENSE) 开源，欢迎 Star、Fork 与 PR！
