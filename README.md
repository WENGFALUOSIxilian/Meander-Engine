# Meander Engine（ME）

![Meander Engine — Mobile-first Game Engine](docs/assets/me-banner.svg)

**0.1.1A2 · MGS 0.2.1 · Alpha**

> 欢迎来到 ME，你的世界。

Meander Engine 是一款面向 Android 手机和平板的轻量游戏引擎（Mobile Game Engine），使用 C# 和 .NET for Android 开发。当前以 2D 剧情及交互逻辑开发为主，长期目标是在手机上完成脚本编写、场景编辑、游戏测试与 APK 构建，不必依赖电脑。

ME 引擎本体采用 MIT 开源协议，核心功能免费，支持离线开发。

## 下载与版本

- [**ME 0.1.1A2 发行说明与下载**](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.1A2)（Alpha 测试版，APK 以该页面实际附件为准）。
- [所有发行版本](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases)
- Android 7.0（API 24）及以上，ARM64。

| ME 版本 | MGS 版本 | 发行记录 |
| --- | --- | --- |
| **0.1.1A2** | [**MGS 0.2.1**](docs/mgs/MGS_0.2.1.md) | [最新版本](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.1A2) |
| 0.1.1A1 | [MGS 0.2.0](docs/mgs/MGS_0.2.0.md) | [历史版本](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.1A1) |
| 0.1.0A2 | [MGS 0.1.0](docs/mgs/MGS_0.1.0.md) | [历史版本](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.0A2) |

0.1.0A1 已弃用，仅保留历史源码。

**源码同步状态：** 当前 main 分支的应用工程仍为 0.1.1A1；0.1.1A2 完整源码尚待同步。GitHub 自动生成的 A2 Tag 源码归档暂不能作为 A2 APK 对应源码使用。

[0.1.1A1 对应源码 ZIP](https://github.com/WENGFALUOSIxilian/Meander-Engine/archive/1a22d141cf52e1360573216b25748c2bf12a270d.zip)

## 0.1.1A2 有哪些新功能？

### MGS 脚本运行

支持共享数据模块、变量运算、类型检查、交互选择、条件分支与循环控制。脚本可以直接运行，并在调试窗口和控制台查看输出及错误诊断。

### 脚本编辑器

- Android 原生编辑器，固定行号、纵横滚动、禁止自动折行。
- 语法高亮、智能缩进、智能空格、括号配对快捷操作。
- 关键字与已声明变量、模块成员的智能补全。
- 垂直代码块辅助线和软键盘快捷符号栏。
- 可选实时语法检查与错误定位。

### 工作区

- 可调节上下分隔比例，整合项目、检查器和控制台面板。
- 网格化项目资源浏览、文件创建及长按删除文件。
- 全局设置、统一弹窗样式及轻量过渡动画。
- 启用蓝白立方体品牌图标。

## MGS 0.2.1

MGS（Meander Game Script）是 ME 自研的游戏脚本语言，保留大量 C# 基础语法，包括类型、变量、条件表达式及运算符，并以专用指令简化游戏逻辑与交互开发。MGS 并非完整的 C# 兼容实现。

```mgs
class Player
{
    int money = 200
}

Label Main
{
    txt 欢迎进入商店
    Choose
    {
        "购买面包" -> if (Player.money >= 100)
        {
            Player.money -= 100
            txt 当前余额：{Player.money}
        }
        else
        {
            txt 余额不足
        }
        "退出商店" -> end
        jump
    }
    txt 欢迎下次光临
}
```

[阅读 MGS 0.2.1 语言介绍](docs/mgs/MGS_0.2.1.md)

## 开发状态

ME 当前仍处于 Alpha 阶段。下一阶段 0.1.2A 将重点推进游戏 UI 系统与 MGS 联动。完整游戏对象系统、音频、动画、物理、轻量 3D 及独立 APK 打包均属于后续发展方向，尚未在本版本实现。

## 文档导航

| 分类 | 入口 |
| --- | --- |
| MGS | [0.2.1 语言介绍](docs/mgs/MGS_0.2.1.md) · [0.2.0](docs/mgs/MGS_0.2.0.md) · [0.1.0](docs/mgs/MGS_0.1.0.md) |
| 编辑器 | [已有功能文档](docs/editor/FEATURES.md) · [0.1.1A1 高亮与补全](docs/mgs/A1_EDITOR.md) |
| 开发 | [源码结构与构建](docs/development/BUILD.md) · [版本规范](docs/development/VERSIONING.md) · [发行签名](docs/RELEASE_SIGNING.md) |
| 测试 | [Android 回归测试](tests/android/README.md) |
| 规划 | [开发路线](docs/roadmap/README.md) · [技术债务](docs/TECHNICAL_DEBT.md) |

部分历史开发文档对应 0.1.1A1，随 A2 源码同步后更新。

[全部文档与历史归档](docs/README.md) · [MIT License](LICENSE)
