# Meander Engine（ME）

![Meander Engine — Mobile-first Game Engine](docs/assets/me-banner.svg)

[版本发行](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases) · [MGS 语言规范](docs/MGS_DESIGN.md) · [技术债务](docs/TECHNICAL_DEBT.md) · [Android 测试](tests/android/README.md)

**ME 0.1.0A2 · MGS 0.1.0 · Alpha（开发中）**

历史版本：[0.1.0A1](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.0A1)（已弃用，仅保留源码归档，不提供 APK；不推荐使用）

Meander Engine 是一款面向 Android 手机的 2D 剧情游戏引擎，使用 C# 和 .NET for Android 开发。项目的目标是让开发者仅凭一部手机就能编写剧情、管理游戏资源、设计场景、运行游戏并构建 APK。

ME 使用自研脚本语言 Meander Game Script（MGS）。它主要用于描述剧情文本、变量、选项和节点之间的跳转。

0.1.0A1 是首个公开的源码开发基线。目前已完成原生编辑器的基础功能，编译器、游戏运行时和渲染系统仍在规划中。

## 0.1.0A2 开发计划

本次迭代调整 Script Editor 的长行显示：取消自动折行，支持横向滚动，固定左侧行号区域并保持纵向同步。保留多行输入、语法高亮和文件保存功能，MGS 版本仍为 0.1.0。

0.1.0A2 正在开发，待真机验收后发布。当前仓库程序源码仍对应 0.1.0A1。

## 已实现功能（0.1.0A1）

- **项目管理器**：浏览项目目录，新建文件与文件夹，打开脚本。工作区包含场景、项目、检查器和控制台四个面板，其中场景、检查器和控制台暂为占位界面。
- **Script Editor**：加载、编辑和保存脚本，支持文本选择、复制粘贴、撤销/重做及未保存修改提示。退出编辑器时可选择保存、放弃修改或取消。
- **行号与自动折行**：根据 Android 原生 `Layout` 的行起点和基线绘制行号，行号与文本同步滚动。每个逻辑行仅编号一次。
- **语法高亮**：使用 `Spannable` 和 `ForegroundColorSpan` 识别 MGS 关键字、变量、数值、剧情文本、节点及运算符。编辑时仅更新受影响的逻辑行的颜色。
- **文件编码**：新建脚本默认使用 `.mgs` 扩展名，也可打开已有的 `.mgc` 和 `.txt` 文件。采用 UTF-8，保留原有 BOM，拒绝编辑无效 UTF-8 文件。

本版使用 Android 原生换行，暂不提供自动缩进。

## MGS 0.1.0

```mgs
label P1
number 日期 = 2026
txt 今天是{日期}年
choose 继续->P2
jump end

label P2
txt Hello World
jump end
```

当前编辑器支持以上五种指令的语法高亮，尚不能编译或执行脚本。详见 [MGS 0.1.0 语言设计规范](docs/MGS_DESIGN.md)。

## 技术架构

ME 由 MAUI 迁移至 Android 原生架构，使用 C# 直接调用 Android SDK 的 `Activity`、`View`、`EditText`、`ListView` 等 API。UI 不依赖 MAUI 或 WebView，业务源码使用 C#。界面使用中文，代码标识符使用英文。

| 项目 | 配置 |
| --- | --- |
| 目标框架 | `net11.0-android` |
| 运行时架构 | `android-arm64` |
| 最低系统版本 | Android 7.0（API 24） |
| .NET SDK | 11.0.101 |
| Android workload | 37.2.31 |
| JDK | 21 |
| Android SDK Platform | 37.0 |
| Android SDK Build Tools | 37.0.0 |
| ApplicationId | `com.meander.me` |

## 源码目录

```text
ME01A1/
├── Controls/          Script Editor、MGS 词法识别与高亮
├── Views/             工作区、项目面板、脚本编辑页面及 UI 样式
├── Resources/         Android 图标及样式资源
├── MainActivity.cs    应用入口
├── AndroidManifest.xml
└── ME01A1.csproj
ME.Core/               项目目录管理、脚本读写、逻辑行索引
ME.Core.Tests/         核心功能测试
ME.Editor.Tests/       MGS 词法及增量高亮范围测试
tests/android/         Android 编辑器与 IME 回归测试
docs/                  语言规范、技术债务及来源校验
global.json            .NET SDK 版本配置
.gitignore             构建输出与本地文件排除规则
```

## 构建与测试

上表为 0.1.0A1 的构建环境。安装对应的 .NET SDK、JDK 和 Android SDK 后，从仓库根目录执行：

```sh
dotnet workload install android
dotnet build ME01A1/ME01A1.csproj -c Release -f net11.0-android -p:MeTestBuild=true -p:AndroidSdkDirectory="<Android SDK>" -p:JavaSdkDirectory="<JDK>"
dotnet run --project ME.Core.Tests/ME.Core.Tests.csproj -c Release
dotnet run --project ME.Editor.Tests/ME.Editor.Tests.csproj -c Release
```

`MeTestBuild=true` 使用独立包名 `com.meander.me.test`，与常规应用的数据隔离。应用在私有 `FilesDir` 下创建 `MEProjects/MyProject`，包括 Assets、Scripts、Images 和 Resources 目录。建议使用临时项目测试。

Release 构建不等于正式发布。安装 APK 需要签名，覆盖安装时包名和签名必须一致。签名密钥及密码应保存在仓库外。

主机测试采用独立的控制台程序，无需第三方测试框架。`ME.Core.Tests` 覆盖目录边界、文件读写、UTF-8/BOM、保存失败和行索引。`ME.Editor.Tests` 覆盖 MGS 词法位置及增量高亮范围。Android 原生编辑器、输入法、行号及文件操作的测试步骤见 [Android 回归测试](tests/android/README.md)，测试 Activity 和专用 IME 仅用于临时测试构建。模拟器测试不能覆盖所有真机、屏幕密度和输入法。

## 版本规范（Versioning）

ME 与 MGS 独立管理版本号。ME 使用 `Major.Minor.Patch` 格式，并通过后缀区分开发阶段。

| 后缀 | 阶段 | 含义 |
| --- | --- | --- |
| A | Alpha | 预定功能尚未齐全，仍在开发中。 |
| B | Beta（β） | 预定功能基本齐全，稳定性仍待验证。 |
| 无后缀 | Stable | 功能齐全，已通过稳定性测试及正式验收。 |
| LTS | Long-Term Support | 确立后续版本必须继承的长期功能基线。 |

A、B 后可以附加迭代编号。例如 `0.1.0A1` 表示 0.1.0 的第一次 Alpha 迭代。ME 不设置独立的 RC 阶段。Alpha 版本中的已实现功能也可以是稳定的。

### LTS

ME 的 LTS 版本确立一组必须保留的功能，后续版本在此基础上继续开发。LTS 维护分支也可同步经过兼容性检查和回归测试的通用功能，允许修复 Bug、优化性能和重构内部实现。已经确立的基线功能不得移除。

API 和 MGS 语法的兼容规则另行制定。将基线功能保留下来并不必然要求内部实现或语法保持不变。

### Git 分支与归档

| 命名 | 用途 |
| --- | --- |
| `main` | 已通过验收的开发主线 |
| `develop` | 下一版本的开发与集成 |
| `feature/*` | 独立功能开发 |
| `fix/*` | 缺陷修复 |
| `lts/*` | LTS 维护与兼容功能同步 |
| `v*`（Tag） | 已验收版本的源码快照 |

开发中的改动经测试和验收后合入 `main`。保留 Git 历史和版本快照，分支及 Tag 随版本进度建立。

## 后续开发

后续计划包括 MGS 编译器与新语法、游戏运行时、场景渲染、MEpro、TTS 接口及手机端 APK 构建。上述功能尚未在 0.1.0A1 中实现。

当前行索引在文本变更时全量重建，大型未保存草稿也无法保证在进程终止后恢复。这两项问题记录在 [技术债务](docs/TECHNICAL_DEBT.md)。

原始迁移包校验值保存在 [ORIGINAL_SHA256.txt](docs/ORIGINAL_SHA256.txt)。
