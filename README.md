# Meander Engine（ME）

**ME 0.1.0A1 · MGS 0.1.0**

Meander Engine 是面向 Android 手机的 2D 剧情游戏引擎开发项目。本版本聚焦原生编辑器、项目资源管理和 Meander Game Script（MGS）的基础编辑体验。0.1.0A1 将作为 GitHub 首个源码开发基线，供后续开发、审查与版本管理使用，不代表正式稳定版或完成的游戏运行时发布。

## 版本命名与维护规范（Versioning）

ME 与 MGS 独立管理版本号。ME 采用 `主版本.次版本.修订版本`（Major.Minor.Patch）及以下后缀：

| 后缀 | 阶段 | 定义 |
| --- | --- | --- |
| A | Alpha | 当前版本预定功能尚未齐全，仍处于开发阶段。 |
| B | Beta（β） | 当前版本预定功能基本齐全，但稳定性尚未充分验证。 |
| 无后缀 | Stable | 功能齐全，并通过稳定性测试及正式验收。 |
| LTS | Long-Term Support | 确立永久功能基线的长期支持版本，后续版本必须继承已确立的基线功能。 |

A、B 后可附加阶段迭代编号，例如 `0.1.0A1` 表示 0.1.0 的第一轮 Alpha 迭代。ME 不单独设置 RC 阶段。Alpha/Beta 描述功能完成度与验收阶段，不单凭后缀判断已有功能的稳定性。

### ME 的 LTS 定义

ME 的 LTS 冻结的是已确立的功能基线，而非整个源码或维护分支。LTS 允许新增兼容功能、同步通用功能、修复缺陷、优化性能及内部重构；不得移除已确立的基线功能，后续版本必须继承这些功能。同步前须进行兼容性检查与回归测试。功能继承不自动等同于所有内部 API 或 MGS 语法永久兼容；具体兼容规范另行制定。

### Git 仓库管理

- `main`：已通过验收的开发主线。
- `develop`：下一版本的开发与集成。
- `feature/*`：独立功能开发。
- `fix/*`：缺陷修复。
- `lts/*`：LTS 维护及兼容通用功能同步。
- `v*` Tag：记录已验收版本的源码快照，保留历史基线。

未验收的代码不得合入 main；不强制覆盖 Git 历史或擅自删除历史版本。分支及标签随实际开发进度建立，不提前创建无用途的分支。

## 技术架构

- 使用 C# / .NET for Android，直接调用 Android SDK 的 Activity、View、EditText、ListView 等原生 API；已由 MAUI 迁移至 Android 原生架构，不再依赖 MAUI，不采用 Java、Kotlin 或 WebView 作为主要 UI。
- 当前目标框架 `net11.0-android`，默认运行时 `android-arm64`，最低 Android API 24（Android 7.0）。已使用 .NET SDK 11.0.101、Android workload 37.2.31、JDK 21、Android SDK Platform 37.0 和 Build Tools 37.0.0 构建。
- UI 使用中文显示文本，类名、方法及代码标识符使用英文。
- 常规应用包名 `com.meander.me`；传入 `MeTestBuild=true` 时使用独立测试包名 `com.meander.me.test`，不会与原应用共用数据沙箱。

## 当前功能

- 场景、项目、检查器、控制台四个基础面板；项目面板读取实际目录，支持文件及文件夹的新建、浏览与打开。场景、检查器和控制台为基础占位面板。
- Script Editor 支持脚本加载、编辑、撤销/重做、选择、复制粘贴、保存、未保存状态提示及退出时的保存/放弃/取消流程。
- 行号根据 Android 原生文本 Layout 的实际行起点及基线绘制，并与同一文本控件的滚动位置关联。每个逻辑行编号一次，自动折行的续行不另编号。
- MGS 0.1.0 实时语法高亮使用原生 Spannable/ForegroundColorSpan，依据语法位置识别流程关键字、指令、变量、数值、剧情文本、节点及运算符。仅更新受影响逻辑行的着色，不修改文本内容、字体或行高。
- 回车完全交由 Android 原生控件处理；本版不提供自动缩进，手动空格及制表符保持原样。
- 新建脚本默认 `.mgs`，仍兼容已有 `.mgc`、`.txt`。采用 UTF-8，保留原有 BOM；拒绝无效 UTF-8，以避免损坏文件。

### MGS 0.1.0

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

以上五个命令是当前编辑器高亮范围。语法设计见 [MGS_DESIGN.md](docs/MGS_DESIGN.md)。高亮不代表语法验证、编译、解释或运行逻辑已经实现。

## 源码目录

```text
ME01A1/
├── ME01A1.csproj       Android 原生应用工程与构建配置
├── AndroidManifest.xml Android 应用清单
├── MainActivity.cs     原生应用入口
├── Controls/          Script Editor、MGS 词法识别与高亮
├── Views/             工作区、项目面板、脚本编辑页面及 UI 样式
└── Resources/         Android 原生图标及样式资源
ME.Core/               项目目录管理、脚本文档读写、逻辑行索引
ME.Core.Tests/         核心功能自动化回归控制台
ME.Editor.Tests/       MGS 词法及受影响行范围自动化回归控制台
tests/android/         Android 实际编辑器回归、IME 测试及主机脚本
docs/                  MGS 设计规范、技术债务、恢复包来源校验
global.json            .NET SDK 版本配置
.gitignore             构建输出、本地配置及敏感文件排除规则
```

## 构建与测试

安装上述 SDK、JDK 和 Android SDK 后，在仓库根目录执行：

```sh
dotnet workload install android
dotnet build ME01A1/ME01A1.csproj -c Release -f net11.0-android -p:MeTestBuild=true -p:AndroidSdkDirectory="<Android SDK>" -p:JavaSdkDirectory="<JDK>"
dotnet run --project ME.Core.Tests/ME.Core.Tests.csproj -c Release
dotnet run --project ME.Editor.Tests/ME.Editor.Tests.csproj -c Release
```

- Release 是构建配置，不等同于正式发布或正式发布签名。APK 安装需要签名；可通过 .NET Android 构建参数选择仓库之外的本地测试或发布密钥。签名密钥、密码和其他本地凭据不属于源码树；不要把这些文件或参数中的实际秘密加入版本控制。覆盖安装旧测试包需要保持相同包名和签名。
- 两个主机测试模块使用控制台程序进行断言，不依赖第三方测试框架；核心测试覆盖目录边界、文件读写、UTF-8/BOM、保存失败及逻辑行索引，编辑器测试覆盖 MGS 词法位置和增量高亮范围。
- Android 自动化测试说明见 [tests/android/README.md](tests/android/README.md)。临时 x86_64 Debug 测试副本使用 QA Activity 执行真实原生控件测试；包括色值/范围、输入编辑、组合输入、原生换行、撤销/重做、粘贴、长文本、滚动行号、保存重开和项目导航。测试入口仅在临时测试构建中引入，正常 ARM64 应用不包含 QA Activity 或测试 IME。
- `qa-ime-host.py` 辅助测试实际屏幕软键盘与文本/光标状态，硬件 Enter 事件和模拟器软键盘触屏测试分开记录。
- 在测试应用中使用新建的临时脚本，不修改真实项目文件。应用在自身私有 FilesDir 中创建 MEProjects/MyProject 及 Assets、Scripts、Images、Resources。

## 当前边界与已知技术债务

本版不包含 MGS 编译器/解释器、MGS 0.1.1 语法、实际场景渲染、MEpro、TTS 或游戏 APK 内置构建等后续功能。

- 语法高亮、行号和原生输入的验收结果以实际构建及测试报告为准；模拟器与主机测试不能代替所有 Android 真机、厂商输入法和屏幕密度的验证。
- 行索引目前在文本变化时全量重建；部分未保存草稿仅通过 Android 系统 Bundle 恢复，强制结束进程、大型草稿等场景不能保证恢复。请及时保存。
- 后续技术优化事项记录于 [TECHNICAL_DEBT.md](docs/TECHNICAL_DEBT.md)。本开发基线仅记录现状，不提前实现后续优化。

本工程完整源码和资源是当前 Android 原生实现；恢复包来源校验见 [ORIGINAL_SHA256.txt](docs/ORIGINAL_SHA256.txt)。
