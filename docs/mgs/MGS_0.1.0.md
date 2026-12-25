# MGS 0.1.0

**历史版本 · 对应 ME 0.1.0A1 / 0.1.0A2**

Meander Game Script（MGS）是 Meander Engine 为移动端剧情游戏设计的脚本语言。0.1.0 是第一代基础语法，以简短的逐行指令描述剧情节点、文本、数值变量和剧情跳转。

## 脚本示例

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

## 基础指令

| 指令 | 用途 |
| --- | --- |
| `label` | 定义剧情节点 |
| `number` | 声明数值变量 |
| `txt` | 描述剧情文本 |
| `choose` | 描述选项及其目标节点 |
| `jump` | 描述节点跳转；`jump end` 表示结束 |

数值声明使用等号，变量名称支持中文和英文，以 `{变量名}` 引用变量。普通剧情文本无需引号，指令以换行分隔，无需分号。

## 实现状态

ME 0.1.0A2 已提供编辑器词法高亮、脚本读写和横向滚动。MGS 0.1.0 不含大括号作用域、嵌套结构、编译器或运行时；上述示例是语言设计，不可执行。

0.1.0 作为历史语法保留；新版 MGS 0.2.0 使用不同的声明与控制结构，不保证旧脚本直接兼容。

[完整语言设计规范](../MGS_DESIGN.md) · [ME 0.1.0A2 发行页面](https://github.com/WENGFALUOSIxilian/Meander-Engine/releases/tag/v0.1.0A2) · [MGS 0.2.0](MGS_0.2.0.md) · [返回项目首页](../../README.md)
