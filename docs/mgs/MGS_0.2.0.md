# MGS 0.2.0

**开发预览 · 对应 ME 0.1.1A1 · Alpha**

MGS 0.2.0 是 Meander Game Script 的第二代语法，面向 Android 手机上的 2D 剧情游戏开发。与 0.1.0 相比，本版引入接近 C# 的类型声明、运算符和条件分支，保留简洁的剧情文本指令，并建立独立的编译器前端。

## 脚本示例

```mgs
string name = "玩家"
int money = 100

Label Main
{
    txt 欢迎进入商店，{name}
    if (money >= 100)
    {
        txt 余额充足
    }
    else if (money > 0)
    {
        txt 当前余额：{money}
    }
    else
    {
        txt 余额不足
    }
    end
}
```

以上示例用于展示目前可解析的语法，并非已可执行的脚本。

## 语言功能

| 语法 | 用途 |
| --- | --- |
| `int`、`string`、`var` | 整数、字符串与类型推断声明语法 |
| `Label` | 定义剧情逻辑块 |
| `txt` | 剧情文本与变量插值 |
| `if`、`else if`、`else` | 条件分支 |
| `end` | 脚本结束语法 |
| `{ }` | 代码块及嵌套结构 |

支持中英文标识符、双引号字符串、基础转义、整数字面量、`//` 单行注释（代码模式）、变量插值及以下 22 个运算符：

- 算术：`+` `-` `*` `/` `%`
- 赋值：`=` `+=` `-=` `*=` `/=` `%=`
- 比较：`==` `!=` `>` `<` `>=` `<=`
- 逻辑：`!` `&&` `||`
- 自增与自减：`++` `--`

普通语句不使用分号；关键字大小写敏感，`Label` 必须大写首字母。旧版 `number`、`label`、`choose`、`jump` 不再作为新版关键字。 `Choose` 和 `Button` 仍为预留语法。

## 编译器与编辑器

独立 C# 类库 `ME.Mgs.Compiler` 提供 Lexer、Parser、AST、SyntaxTree 与诊断。Android 原生编辑器共用 Lexer 进行语法高亮，并提供八个单独关键字补全；组合式 `else if` 候选留待后续版本。

当前 A1 只验证词法和语法结构。类型推断、类型检查、变量绑定、运算求值、脚本执行及 .NET API 调用都尚未实现。MGS 并不是直接运行任意 C# 源代码。

[详细语法与架构](MGS_0.2.0_A1.md) · [编辑器补全说明](A1_EDITOR.md) · [ME 0.1.1A1 发行页面](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.1A1) · [MGS 0.1.0](MGS_0.1.0.md) · [返回项目首页](../../README.md)
