# Android 原生编辑器实际测试（仅测试构建）
此目录不会被正常 ME01A1.csproj 编译。生产 ARM64 APK 不包含测试 Activity、测试入口或试验脚本。

1. 复制当前源码到一个临时工作目录，将 MgsEditorQaActivity.cs 复制到该临时工作目录的 ME01A1/Controls/ 下。
2. 使用 .NET for Android / Debug / MeTestBuild=true；在 x86_64 模拟器上构建 RuntimeIdentifiers=android-x64、RuntimeIdentifier=android-x64。不要将这个仅测试包交付个人手机。本项目正常目标仍为 android-arm64。
3. 在已启动模拟器上安装这个临时测试 APK。
4. 主机执行 python3 qa-editor-host.py（依赖 adb 和 Pillow）。它启动测试 Activity，监视应用私有测试日志和截图请求，使用真实 adb screencap 捕获屏幕，不生成或模拟 UI。系统 ANR 弹窗出现时只点击 Wait；无法获得无遮挡画面时记录失败。
5. 默认输出 qa-activity-evidence，启动前可设置 ME_QA_EVIDENCE_DIR 指定另一输出目录。若主机监视脚本中断但实际测试 Activity 尚在运行，可执行 python3 qa-editor-host.py --resume，不重新启动/清除应用。
6. 测试编辑器使用真实 ScriptEditorActivity、MgsEditor、Android Editable/Spannable、原生 InputConnection、Clipboard、Activity 文件保存和真实项目路径。输入法协议测试直接提交实际 Android 中文 composing text，不等于测试每款第三方输入法。底层 Canvas/LineIndex 代码不做替换。

## 0.1.0A1 原生换行 IME 回归（已移除自动缩进）
- 测试临时副本另复制 MgsImeQaActivity.cs、MgsImeTestService.cs 到 ME01A1/Controls，并复制 res/xml/qa_ime.xml 到 ME01A1/Resources/xml。正常 ARM64 构建不要复制。
- `adb shell am start -n com.meander.me.test/me.editor.ImeQaActivity` 启动真实 ScriptEditorActivity。qa-ime-host.py 的 setup 仅设置测试文档/选区；tap 使用触屏坐标操作模拟器**实际显示的键盘**；state 读取原生 Editable、选区和组合标记；shot 使用 adb screencap 原始 PNG。
- 系统 LatinIME、第三方 Fcitx5 拼音与 QA 专用 IME 的测试要分别记录。QA IME 是可控协议测试键盘，不等同于厂商输入法；其可见按钮调用 Android InputConnection，用来验证带组合标记的回车和组合文字与换行合并提交仍完全由 Android 原生处理，不插入额外空格。
- 普通 `adb shell input keyevent 66` 仅属于硬件路径。真实软键盘回车必须从截图中确认键的位置，并实际 tap；不得把硬件模拟或直接调用协议误标为软键盘触屏通过。
