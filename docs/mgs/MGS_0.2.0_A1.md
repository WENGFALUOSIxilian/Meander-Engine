# MGS 0.2.0 / ME 0.1.1A1：词法与语法核心（开发阶段）

> 本文保留独立语言前端阶段的交付边界。Android 编辑器后续已接入共享 Lexer 的高亮与补全，见 [A1 编辑器补全](A1_EDITOR.md)；语义与执行仍未实现。

## 边界与架构

本阶段只交付从源文本到 AST 的前端，不交付绑定、类型检查、运行时或 Android 集成。A2 正式源码基线为 f4f757799f2262a31087c92598a5107beb0deee1，未使用历史发行标签的 A1 归档。原 Android UI、MGS 0.1.0 编辑器高亮、保存及 ME.Core 不修改。编辑器仍为 A2，避免把尚未确认的 MGS 0.2.0 高亮冒充已完成。

```text
SourceText（UTF-16 坐标/行映射）
  -> Lexer（Token + 词法诊断）
  -> Parser（AST + 语法诊断）
  -> SyntaxTree（统一入口、保留 Token、Diagnostics）
  |    阶段边界：A1
  v    后续阶段（未实现）
Semantic Analysis / Type Checking -> Bound Program -> Execution Engine -> .NET
```

- 独立类库 `ME.Mgs.Compiler`，目标 net11.0，纯 C#，无 Android 或第三方依赖；独立控制台测试 `ME.Mgs.Compiler.Tests`。
- Lexer 逐字符扫描，Unicode Rune 标识符、ASCII 整数字面量、最长匹配运算符、普通字符串、// 注释、换行；不使用正则替换或全局字符串分割。每个 Token 带源区间；原始词素可从 SourceText 取回。注释作为 trivia Token 保留，Parser 忽略；空格不产生 Token。
- Parser 递归下降声明/语句，优先级爬升解析表达式；构建不可变 record AST，不执行代码，不解析运行值，不接触 .NET 调用或反射。赋值右结合、其他二元运算左结合，前后置 ++/-- 分开建模。
- SyntaxTree.Parse 是公共入口，返回源、原始 Token、Root 及统一诊断；错误通过 MissingToken/ErrorExpression/ErrorStatement 节点和诊断表示，保留后续可解析结构，不抛普通语法异常。深层语法超过 128 层报错并恢复，禁止无限递归。
- 位置使用 0 基 UTF-16 offset + length，行和列为 1 基；CRLF 作为一行结束，支持 LF（单独 CR 暂按换行）。构造时预建行起点，二分查找行列。诊断含稳定编号、严重度、中文消息、路径、行列及 SourceSpan，供后续编辑器定位；产生错误不等于可执行。
- 未来语义分析会读取声明、语句和表达式树，实现符号表、私有实例变量、类型和赋值目标检查、Label 符号表、插值绑定。A1 不做语义分析：重复定义、未声明、类型不匹配、var 推断、32 位溢出、除零、前后置副作用、短路均未验证或执行。

## A1 可解析的目标语法

```text
unit       := (newline | variable | label)* EOF
label      := 'Label' identifier newline* block
block      := '{' (newline | statement)* '}'
statement  := variable | expression | if | txt | 'end' | block
variable   := ('int' | 'string' | 'var') identifier ('=' expression)?
if         := 'if' '(' expression ')' newline* block
              (newline* 'else' ('if' '(' expression ')' newline* block | newline* block))?
txt        := 'txt' rawTextAndIdentifierInterpolation
```

表达式含标识符、整数字面量、普通字符串、括号、一元 `+ - ! ++ --`、后置 `++ --`，二元和赋值优先级如下（由低至高）：

| 结合性 | 运算符 |
| --- | --- |
| 右 | = += -= *= /= %= |
| 左 | \|\| |
| 左 | && |
| 左 | == != |
| 左 | > < >= <= |
| 左 | + - |
| 左 | * / % |
| 前缀 | + - ! ++ -- |
| 后缀 | ++ -- |

类型名称只识别 int/string/var。旧 number/lowercase label/choose/jump 不是新语法；Choose/Button 保留为保留字并给出未实现诊断，不静默执行、不产生交互节点。未知字符及不支持语法有诊断。此阶段整数 token 保留原始十进制文本（含超过 Int32 上限的文本），不提前决定运行时溢出策略。

## 临时可替换规则（非最终规范）

1. **入口**：解析一个或多个 Label，未要求 Main，也不创建默认入口；宿主入口逻辑留到 A4。
2. **语句分隔**：依据任务示例，普通语句以 LF/CRLF、块结束或 EOF 终止，不开放分号；括号内表达式允许换行；块左括号可以独立换行。Else 可在右括号同行或下一行。
3. **txt**：按逻辑行进入专用词法状态，跳过命令后水平空白，剩余普通 Unicode 文本保留；仅形如 {标识符} 的插值，空白/复杂表达式暂报诊断；未配对大括号报诊断或作为代码块关闭边界。非插值的 } 结束 txt 并返回代码词法，允许同一行闭合块；字面大括号转义未定。txt 内 // 暂作为剧情文本，而代码模式下 // 是注释。无隐式字符串格式化或执行。
4. **字符串**：支持双引号普通字符串、C# 基础转义 `\\ \" \n \r \t \0` 和四位 `\uXXXX`，不支持多行、原始、逐字字符串。非法或未闭合给出诊断。整数字面量仅 ASCII 十进制；小数点不受支持。
5. **作用域/语义**：暂不应用语义判断，后续需要确认变量作用域与生命周期、整数溢出策略、Main、end 与绑定含义、Choose/Button 的组件名称以及 txt 注释/转义/复杂表达式。
6. **保护**：A1 有嵌套深度限制，返回错误而不执行；注释、字符串、文本相互隔离。Parser 不会调用 UI 或运行时。

## 验收

A1 以词法、语法、坐标诊断、错误恢复和 100/500/1000 行合法/错误解析测试为验收。运算结果、类型、条件实际执行和示例商店运行必须在各自后续阶段验收；本阶段只验证样例语法结构。未实现功能不能标记通过。

## 使用方式与诊断

```csharp
using ME.Mgs.Compiler;

var syntax = SyntaxTree.Parse("Label Main {\n txt 你好，{name}\n}", "story.mgs");
foreach (var d in syntax.Diagnostics)
    Console.WriteLine($"{d.FilePath}:{d.Line}:{d.Column} {(int)d.Code} {d.Message}");
// syntax.Root 是 AST；HasErrors 只反映词法/语法错误。未声明变量仍需后续语义分析。
```

| 编号 | A1 诊断 |
| --- | --- |
| 1001 | 非法或未支持字符 |
| 1002 | 未闭合普通字符串 |
| 1003 | 无效或未定义的字符串转义 |
| 1004 | 非法 txt 插值 |
| 2001 | 意外标记或表达式缺失 |
| 2002 | 缺少必要语法标记 |
| 2003 | 缺少语句边界 |
| 2004 | Choose/Button 暂未实现 |
| 2005 | 超过解析嵌套保护限制 |
| 2006 | 文件顶层出现暂不支持的结构 |

`SyntaxTree` 的 Token/AST 列表与诊断以只读结构返回。定位时使用 `Span.Start` 和 `Span.Length`，原始字符串 UTF-16 下标可直接与 Android Editable 对应；不按 UTF-8 字节或视觉显示宽度计算列。

## 技术债务与后续确认

- A1 是整文件前端，不与现有编辑器高亮或编辑监听器耦合。增量编译、诊断排序与大型文件的内存策略属于未来工作；不在每次键入时运行编译器。
- 当前解析器递归深度有保护，左结合长运算链及连续 else-if 以循环解析；未来 Binder 和执行器应采用有保护的/迭代式 AST 遍历，不应无界递归。
- A1 只识别普通十进制整数，不将其提前转换成浮点或限制为 Int32，整数边界、负数和溢出策略需 A2 语义阶段确认。
- 未来语义诊断应区分未声明、重复声明、未初始化、var 错误及操作数/目标不兼容；目前语法成功不能声称代码有效或可运行。
- Label 唯一性与实例状态、txt 插值绑定、end 的实际终止语义等保留给后续阶段。Choose/Button 不执行；未注册 .NET API、任意 C#、文件网络或反射执行均没有入口。
- Android 的未保存草稿恢复、长文本行索引全量重建等已有债务仍保留原记录。

### 独立审核整改补充

[BUG-001、RISK-001 与 RISK-002 的整改、验证及后续遍历约束](A1_REVIEW.md)。不改变原语法规则或开发阶段范围。
