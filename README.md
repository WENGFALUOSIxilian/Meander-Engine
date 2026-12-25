# Meander Engine（ME）

![Meander Engine — Mobile-first Game Engine](docs/assets/me-banner.svg)

**0.1.1A1 · MGS 0.2.0 · Alpha**

Meander Engine 是一款面向 Android 手机的 2D 剧情游戏引擎，使用 C# 和 .NET for Android 开发。目标是在手机上完成剧情编写、场景编辑、游戏测试与 APK 构建，不必依赖电脑。

## 下载与版本

- 最新预发行版：[ME 0.1.1A1 发行说明与下载](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.1A1)。APK 以该页面实际上传的附件为准。
- [0.1.1A1 对应源码 ZIP](https://github.com/WENGFALUOSIxilian/Meander-Engine/archive/1a22d141cf52e1360573216b25748c2bf12a270d.zip)
- [所有发行版本](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases)
- 当前源码：**ME 0.1.1A1**。
- MGS 版本对应关系：
  - [**MGS 0.2.0**](docs/mgs/MGS_0.2.0.md) — ME 0.1.1A1
  - [**MGS 0.1.0**](docs/mgs/MGS_0.1.0.md) — ME 0.1.0A2
- 历史版本：[0.1.0A2 发行说明与 APK](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.0A2)。0.1.0A1 已弃用，仅保留历史源码。

支持 Android 7.0（API 24）及以上、ARM64。当前处于 Alpha 阶段，尚不具备完整的游戏开发与运行能力。

## 当前功能

- 项目目录管理、文件创建、浏览及脚本读写。
- Android 原生 Script Editor：固定行号、纵横滚动、禁止自动折行。
- MGS 0.2.0：独立 Lexer、Parser、AST 和语法诊断。
- 与 Lexer 共用规则的语法高亮，以及 IntelliSense 风格关键字补全。

## MGS 0.2.0

MGS（Meander Game Script）是 ME 自研的游戏脚本语言。MGS 0.2.0 保留了大量 C# 的基础语法，包括变量声明、类型推断语法、条件分支、代码块及运算符，同时简化剧情编写与游戏交互的表达方式。开发者无需先掌握完整的 C# 即可学习 MGS，而已有的 MGS 编程基础也有助于后续学习 C#。MGS 是独立语言，并非完整的 C# 兼容实现。

```mgs
string name = "玩家"
int money = 100
Label Main
{
    txt 欢迎进入商店，{name}
    if (money >= 100)
    {
        txt 目前余额：{money}
    }
    else
    {
        txt 余额不足
    }
    end
}
```

支持 `int`、`string`、`var`、`Label`、`txt`、`if`、`else`、`end`，以及 `else if` 分支、22 个运算符和变量插值。以上为语法解析示例，并非已可运行的游戏脚本。

当前补全提供八个单独关键字；暂不提供组合 `else if` 候选、语义补全或自动缩进。类型检查、脚本执行、Choose、Button 和 UI 绑定尚未实现。

## 文档导航

| 分类 | 入口 |
| --- | --- |
| 编辑器 | [功能说明](docs/editor/FEATURES.md) · [0.1.1A1 高亮与补全](docs/mgs/A1_EDITOR.md) |
| MGS | [MGS 0.2.0 介绍](docs/mgs/MGS_0.2.0.md) · [MGS 0.1.0 介绍](docs/mgs/MGS_0.1.0.md) · [0.2.0 A1 语法与架构](docs/mgs/MGS_0.2.0_A1.md) · [解析器审核整改](docs/mgs/A1_REVIEW.md) |
| 开发 | [源码结构与构建](docs/development/BUILD.md) · [版本规范](docs/development/VERSIONING.md) · [发行签名](docs/RELEASE_SIGNING.md) |
| 测试 | [Android 回归测试](tests/android/README.md) |
| 规划 | [开发路线](docs/roadmap/README.md) · [技术债务](docs/TECHNICAL_DEBT.md) |

[全部文档与历史归档](docs/README.md) · [MIT License](LICENSE)
