# Meander Engine（ME）

![Meander Engine — Mobile-first Game Engine](docs/assets/me-banner.svg)

**ME 0.1.0A2 · MGS 0.1.0 · Alpha**

Meander Engine 是一款面向 Android 手机的 2D 剧情游戏引擎，使用 C# 和 .NET for Android 开发。目标是让开发者仅凭一部手机即可完成游戏开发。

## 下载

[下载 0.1.0A2 APK](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/download/v0.1.0A2/Meander.Engine_0.1.0A2.apk) · [发行说明](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.0A2)

Android 7.0+ / ARM64。当前为预发行版。A1 已弃用，仅保留源码历史。

## 当前功能

项目管理、原生脚本编辑器、MGS 语法高亮、文件读写。A2 发行版取消自动折行，支持横向滚动及固定行号。编译器与游戏运行时尚未实现。

当前 `main` 分支已同步 0.1.0A2 正式发行源码，A1 源码可通过 Git 历史查看。

## MGS 0.1.0

```mgs
label P1
number 日期 = 2026
txt 今天是{日期}年
jump end
```

当前支持语法高亮，尚不能执行脚本。

## 文档

| 分类 | 入口 |
| --- | --- |
| 编辑器 | [功能说明](docs/editor/FEATURES.md) |
| MGS | [语言规范](docs/MGS_DESIGN.md) |
| 开发 | [构建与架构](docs/development/BUILD.md) · [版本规范](docs/development/VERSIONING.md) · [发行签名](docs/RELEASE_SIGNING.md) |
| 测试 | [Android 回归测试](tests/android/README.md) |
| 规划 | [开发路线](docs/roadmap/README.md) · [技术债务](docs/TECHNICAL_DEBT.md) |

[全部文档](docs/README.md) · [MIT License](LICENSE)

**让游戏开发不再依赖电脑。**
