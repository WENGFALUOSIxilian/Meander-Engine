# 构建与测试（0.1.1A1）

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
| VersionName | `0.1.1A1` |
| VersionCode | `3` |

## 源码目录

```text
ME01A1/
├── Controls/          Script Editor、MGS 高亮与关键字补全
├── Views/             工作区、项目面板、脚本编辑页面及 UI 样式
├── Resources/         Android 图标及样式资源
├── MainActivity.cs    应用入口
├── AndroidManifest.xml
└── ME01A1.csproj
ME.Core/               项目目录管理、脚本读写、逻辑行索引
ME.Core.Tests/         核心功能测试
ME.Editor.Tests/       MGS 词法、高亮与补全测试
ME.Mgs.Compiler/       Lexer、Parser、AST、诊断
ME.Mgs.Compiler.Tests/ 编译器前端测试
tests/android/         Android 编辑器与 IME 回归测试
docs/                  语言规范、技术债务及来源校验
global.json            .NET SDK 版本配置
.gitignore             构建输出与本地文件排除规则
```

## 构建与测试

上表为 0.1.1A1 的构建配置。安装对应的 .NET SDK、JDK 和 Android SDK 后，从仓库根目录执行：

```sh
dotnet workload install android
dotnet build ME01A1/ME01A1.csproj -c Release -f net11.0-android -p:MeTestBuild=true -p:AndroidSdkDirectory="<Android SDK>" -p:JavaSdkDirectory="<JDK>"
dotnet run --project ME.Core.Tests/ME.Core.Tests.csproj -c Release
dotnet run --project ME.Editor.Tests/ME.Editor.Tests.csproj -c Release
dotnet run --project ME.Mgs.Compiler.Tests/ME.Mgs.Compiler.Tests.csproj -c Release
```

`MeTestBuild=true` 使用独立包名 `com.meander.me.test`，与常规应用的数据隔离。应用在私有 `FilesDir` 下创建 `MEProjects/MyProject`，包括 Assets、Scripts、Images 和 Resources 目录。建议使用临时项目测试。

上述构建命令用于独立测试包。公开发行必须使用 `com.meander.me` 和 ME 长期发行密钥。0.1.1A1 的正式 Release 构建会检查签名配置，禁止回退到默认 Debug 签名。签名密钥及密码须保存在仓库外，覆盖安装要求包名及签名身份兼容。正式构建和验证步骤见 [发行构建与签名](../RELEASE_SIGNING.md)。

主机测试采用独立的控制台程序，无需第三方测试框架。`ME.Core.Tests` 覆盖目录边界、文件读写、UTF-8/BOM、保存失败和行索引。`ME.Editor.Tests` 覆盖 MGS 词法位置、增量高亮和补全。Android 原生编辑器、输入法、行号及文件操作的测试步骤见 [Android 回归测试](../../tests/android/README.md)，测试 Activity 和专用 IME 仅用于临时测试构建。模拟器测试不能覆盖所有真机、屏幕密度和输入法。

## ME 0.1.1A1 独立编译器核心

Android 项目引用共享 Lexer，用于高亮和补全；暂不将 Parser 接入键入事件或执行流程。语言核心为 `ME.Mgs.Compiler/`（net11.0）及 `ME.Mgs.Compiler.Tests/`（独立控制台测试，无外部测试框架）。

```sh
dotnet build ME.Mgs.Compiler/ME.Mgs.Compiler.csproj -c Release
dotnet run --project ME.Mgs.Compiler.Tests/ME.Mgs.Compiler.Tests.csproj -c Release
```

新模块只产生 Token、AST 及诊断。未实现语义分析、类型检查和运行时执行；不要把解析成功当作已可运行。
