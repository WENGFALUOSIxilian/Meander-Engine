# ME 0.1.1A1 ARM64 独立测试 APK（历史打包记录）

此文记录提交 `75f70d2` 的初次打包状态；后续 A1 编辑器补全请参见 [A1_EDITOR.md](A1_EDITOR.md)。

用户在 A1 独立审核整改交付之后明确追加 0.1.1A1 APK 请求。本次为打包与版本标识补全，基线为独立审核整改提交 `459cc62e80c5a99127e363d344f85d2990a67e56`。不改变该已提交语法前端和测试，不进入 A2。

- 版本名 0.1.1A1，VersionCode 3，工作区标题同步；MGS 0.2.0 A1 独立前端程序集（0.2.0-alpha.1）随 APK 打包，通过 ProjectReference 引用、TrimmerRootAssembly 保留完整前端。未新增编辑器调用、执行按钮、运行时、类型系统或高亮更新。原编辑器仍是 MGS 0.1.0 的高亮规则。打包不等于可执行脚本。
- C# / .NET for Android 原生架构 net11.0-android，arm64-v8a，仅测试包 `MeTestBuild=true` / `com.meander.me.test`，minSdk 24。使用既有 ME 独立测试签名身份（alias me-debug），与历史正式版 `com.meander.me` 分开；可并存，数据不自动迁移。未经确认不制作或发布正式发行 APK。
- 除版本标识与程序集引用外，不改编辑器、项目读写、横纵向滚动、行号、禁折行/禁自动缩进、现有 UI 或 ME.Core。无专用测试 Activity / IME 组件进入交付 APK。
- 此补充分支保留原 A1 独立审核历史、Git 备份及原 0.1.0 发行版本。测试 APK 和源码供用户审核，不擅自上传 GitHub。
