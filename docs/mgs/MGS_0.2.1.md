# MGS 0.2.1

**适用引擎版本：Meander Engine 0.1.1A2（Alpha）**

MGS（Meander Game Script）是 ME 面向游戏开发设计的脚本语言，保留了大量 C# 的基础语法，并提供专门用于剧情、文本和游戏交互的简洁指令。MGS 是独立语言，不是完整的 C# 兼容实现。

## 本版本能力

- `int`、`string`、`var` 与类型检查、变量运算。
- `class` 共享数据模块，通过 `Player.money` 访问和修改成员；暂不支持对象实例、继承及访问修饰符。
- `Label` 剧情入口、`txt` 文本输出与变量插值。
- 标准 `if / else if / else` 与简写 `if (条件; 指令)`。
- `Choose` 等待用户选择；选项支持 Label 跳转、变量运算、标准及简写 if、end。
- `jump` 放在 Choose 末尾，重复等待该 Choose，不重新初始化数据。
- `end` 退出最近一层带 jump 的 Choose 循环，继续执行循环后的语句；在循环外结束当前脚本实例。
- `wait` 暂停调试流程，等待用户点击继续。

## 示例：商店

```mgs
class Player
{
    int money = 200
}

Label Main
{
    txt 欢迎进入商店
    Choose
    {
        "购买面包 100金币" -> if (Player.money >= 100)
        {
            Player.money -= 100
            txt 当前余额：{Player.money}
        }
        else
        {
            txt 余额不足
        }
        "退出商店" -> end
        jump
    }
    txt 欢迎下次光临
}
```

选择购买后执行对应逻辑，末尾 jump 重新显示选项，选择退出后跳过循环并继续输出。金额限制由脚本自行定义。

## 编译与运行

MGS 0.2.1 使用独立的 Lexer、Parser、语义分析和 Executor，通过宿主接口连接 Android 调试界面。编辑器支持语法高亮、语义补全及可选实时语法诊断。点击运行可执行当前编辑内容。

语言关键字区分大小写；补全搜索不区分大小写，确认后插入规范拼写。

目前尚未实现游戏 UI 组件绑定、跨文件模块加载、完整 C# API 调用及独立游戏打包。

[返回主页](../../README.md) · [MGS 0.2.0](MGS_0.2.0.md) · [MGS 0.1.0](MGS_0.1.0.md)
