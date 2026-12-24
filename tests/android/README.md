# Android 编辑器回归测试

本目录包含 Android 原生编辑器及输入法测试。正常 `ME01A1.csproj` 不编译此目录，ARM64 应用不包含测试 Activity 或专用 IME。

## 编辑器测试

1. 将源码复制到临时工作目录，再将 `MgsEditorQaActivity.cs` 复制到临时副本的 `ME01A1/Controls/`。
2. 使用 .NET for Android 的 Debug 配置构建专用测试包，设置 `MeTestBuild=true`。在 x86_64 模拟器上使用 `RuntimeIdentifiers=android-x64` 和 `RuntimeIdentifier=android-x64`。该测试包用于模拟器，正常应用仍以 ARM64 为目标。
3. 在已启动的模拟器中安装测试 APK。
4. 进入本目录，在主机执行 `python3 qa-editor-host.py`（依赖 adb 和 Pillow）。

脚本会启动测试 Activity，读取应用私有测试日志，并通过 `adb screencap` 保存实际屏幕图像。出现系统 ANR 对话框时选择 Wait，无法取得无遮挡截图时记录失败。

测试结果默认输出至 `qa-activity-evidence`，也可通过环境变量 `ME_QA_EVIDENCE_DIR` 指定目录。若主机脚本中断而测试 Activity 仍在运行，可使用 `python3 qa-editor-host.py --resume` 继续收集结果，无需重新启动或清除应用。

测试使用实际的 `ScriptEditorActivity`、`MgsEditor`、Android Editable/Spannable、InputConnection、剪贴板、项目路径及文件保存流程。底层 Canvas 和 LineIndex 使用应用自身的实现。

## 原生换行与 IME 回归

0.1.0A1 起使用 Android 原生换行，A2 保留该行为，未实现自动缩进。

在上述临时副本内，将 `MgsImeQaActivity.cs` 和 `MgsImeTestService.cs` 复制到 `ME01A1/Controls/`，将 `res/xml/qa_ime.xml` 复制到 `ME01A1/Resources/xml/`，重新构建并安装测试包。常规 ARM64 构建不需要这些文件。

启动测试入口：

```sh
adb shell am start -n com.meander.me.test/me.editor.ImeQaActivity
```

`qa-ime-host.py` 提供以下测试操作：

| 操作 | 用途 |
| --- | --- |
| `setup` | 设置测试文档与选区 |
| `tap` | 按触屏坐标点击实际显示的键盘 |
| `state` | 读取原生 Editable、选区及组合标记 |
| `shot` | 使用 adb screencap 保存原始 PNG |

系统 LatinIME、Fcitx5 拼音及 QA 专用 IME 的测试结果分别记录。专用 IME 通过可见按钮调用 Android InputConnection，用于验证组合状态下的回车，以及组合文字和换行一起提交时的原生行为。

`adb shell input keyevent 66` 覆盖的是硬件按键路径。软键盘回车测试应先从实际截图确认按键位置，再进行触屏点击。InputConnection 协议测试也单独记录，不能代表所有厂商输入法的真实体验。

## A2 横向滚动回归
- 在真实原生控件提交 100、500、1000 字符，断言无软折行、光标可见；长短行混排、手动换行、选区复制粘贴、删除、保存重开与 100/500/1000 行原生基线检查。
- IME QA 状态增加实际 ScrollX/ScrollY、Layout.LineCount、光标位置和文本视口宽度，配合模拟器触屏滑动与原始截图核对固定行号。
- 启动 ImeQaActivity、选择 LatinIME 并检查键盘与编辑器坐标后，执行 `python3 qa-horizontal-host.py`，使用实际触摸手势验证横向/纵向滚动、截图固定 gutter 像素对照、滚动后触控定位、软键盘回车与编辑。默认坐标对应 600×1020、240 DPI 测试模拟器，不适用于所有设备。
