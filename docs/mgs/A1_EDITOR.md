# ME 0.1.1A1：MGS 0.2.0 编辑器补全

## 范围与基线

基线为已审核整改 `459cc62e` 的独立测试 APK 后继提交 `75f70d2e1be8af56073aaa5d0e66092fa21e969b`。本次仅高亮与关键字提示，不进入 A2。版本名 0.1.1A1、MGS 0.2.0、VersionCode 3 保持不变。用户追加要求正式包名发行：Release 使用 com.meander.me 和 A2 长期发行签名；独立 QA 仍使用 com.meander.me.test，二者数据隔离。用户已验收真机横向滑动及编辑器功能。APK 是否公开以 GitHub Releases 为准。

## 实现

- TokenFacts 单一大小写敏感关键字表供原 Lexer 和候选提供器共享，Lexer 的词法行为未改；Parser、AST、错误恢复、Core、原生 Layout 行号、文件保存和 UI 主布局未修改。
- MgsLexing 根据 Lexer token 赋予高亮角色。Label 后的标识符单独着色，合法插值为变量色，非法 token 及保留字 Choose/Button 为默认色。旧关键字仅作为普通标识符。复用局部逻辑行范围和现有 paint-only span 保留机制，适用 LF、CRLF、CR。字符串、注释和 txt 直接继承 Lexer 的模式。
- MgsCompletionProvider 为宿主无关的词法候选提供器；唯一关键词表位于编译器，补全提供器只维护八个已确认项目的中文说明。候选按 ordinal 大小写严格前缀匹配，精确优先，再稳定 ordinal 顺序。无 Parser 调用或语义分析。
- MgsCompletionPopup 为原生非焦点 PopupWindow，候选行 48dp，高度限制为可用空间及最多五行。使用 Android Layout 光标与窗口可视区域定位，滚动时更新；触控和键盘确认由 MgsEditor 使用原生 Editable 单次 batch replace，校验当前文本和选区。无自动生成、自动缩进、强制 IME 提交。编辑时合并同一消息循环的刷新，焦点丢失、离开、触摸、选择变化时关闭。
- 旧 MGS 0.1.0 的编辑器词法测试在基线原样执行；本分支仅修改与用户明确迁移的语言规则直接矛盾的预期，保留原范围、Native/文件/滚动断言并扩充新语法和补全测试。详见交付测试日志。

## 技术债务

- 每次编辑的 LineIndex 全量重建及未保存草稿进程恢复问题仍存在，参见 [既有技术债务](../TECHNICAL_DEBT.md)。本次不处理。
- 词法复用会为受影响逻辑行创建 Token、诊断及 SourceText；长单行可能需要进一步测量，可在未来提供编译器无诊断或低分配扫描接口，但本版本不擅改 Lexer 行为。
- 候选仅词法前缀，不理解声明位置、类型、变量、Label 引用或 API；语义补全在以后独立实现。本次不调用 Parser。
- Android API24 x86_64 软件模拟器不能替代 ARM64 手机性能、厂商键盘、窗口动画、不同 DPI/系统版本的真实验收。
