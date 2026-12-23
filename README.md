# DeskDot · 桌面清单

Windows 桌面上的一颗待办球。鼠标移入展开，移开收起。球上的数字是所有标签页未完成的待办总数，全部完成时显示 ✓。

![DeskDot 待办、备忘和标签栏示例](preview.png)

[下载 Windows 版 DeskDot.exe](https://github.com/uaeiii/DeskDot/releases/latest/download/DeskDot.exe) · [版本记录](https://github.com/uaeiii/DeskDot/releases)

## 使用

- 初次启动只有「我的清单」。点标签栏右侧的 ＋ 新建清单，点击下方粗体标题改名。标签太多时，在标签栏滚动鼠标滚轮。
- 输入待办后按 Enter。直接点击已有文字修改，勾选方框标记完成。每页的备忘和未提交草稿独立保存。
- **点击 × 立即删除，无确认提示。** 标签旁的 × 删除整页及其待办和备忘，删除最后一页时生成一张空白清单。待办右侧的 × 只删除该条。
- 拖动球到任意位置，在离工作区边缘 48 个逻辑像素内松手即可吸附。拖动面板的四边或四角调整大小，尺寸自动保存。
- 单击球或按 **Ctrl + Alt + 空格** 唤出清单并聚焦输入框。右键球打开设置，点击快捷键框后按新组合键，或单独使用 F1 至 F11。按 Esc 取消录入。
- 悬浮球置顶和自动贴边默认开启，可在设置中分别关闭。关闭置顶后，点击或快捷键仍可临时唤到前台，面板收起后回到桌面层。设置栏可退出程序，托盘可重置位置。
- 移开指针约半秒后收起，打字期间会稍作延迟。按 Esc 可立即收起。

## 构建与测试

使用带 .NET Framework 4.8 的 64 位 Windows 10 或 11，在项目目录运行 PowerShell。

~~~powershell
.\build.ps1
.\DeskDot.exe
~~~

双击生成的 DeskDot.exe 也能启动。无需安装额外组件。不同缩放比例的多屏组合、第三方桌面和 Win+D 场景尚未充分验证。

运行下列命令使用临时数据检查标签页、草稿、存储、计数、吸附和窗口层级，并生成示例图。退出码 0 表示通过。

~~~powershell
(Start-Process .\DeskDot.exe -ArgumentList '--test' -Wait -PassThru).ExitCode
~~~

## 本地数据

数据以明文保存在 %LOCALAPPDATA%\DeskDot\lists.json，上次保存的副本为 lists.json.bak。备份或恢复前请退出应用。应用不上传清单，不自动添加开机启动项。
