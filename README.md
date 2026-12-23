# Notion Math Paste

把从 Codex、ChatGPT 或其他应用中选取的内容，粘贴到 **Windows 版 Notion 当前光标处**。正文里的公式可以点开继续编辑，独立公式会成为公式块。无需 Notion API 密钥、页面 ID 或浏览器扩展。

[下载 Windows 便携版](https://github.com/liuplus0306/notion-math-paste/releases/latest/download/NotionMathPaste-Windows.zip) · [版本与校验值](https://github.com/liuplus0306/notion-math-paste/releases) · [源码编译](#从源码编译) · [MIT 许可证](LICENSE)

> 实验版。已在 Windows 11 x64、Notion 桌面端 7.44.0 上测试。项目独立开发，使用未公开的 Notion 剪贴板格式。Notion 更新后建议先试粘一小段。

## 第一次使用

1. 下载 `NotionMathPaste-Windows.zip`，右键选择“全部解压”。双击 **NotionMathPaste.exe**。右下角通知区域会出现图标，可能收在 ∧ 菜单里。程序没有主窗口。
2. 用鼠标选取一段回答，包含完整的文字和公式，按 **Ctrl+C**。
3. 在 Notion 桌面端打开已有页面，单击普通正文，让光标闪烁。请勿选中已有文字。按 **Ctrl+Alt+V** 后松开，等约 1–2 秒再继续输入。
4. 单击结果中的公式查看 LaTeX。若结果有误，确认刚才的操作后在 Notion 中按 **Ctrl+Z** 撤销。

正常运行时只需启动一次。关闭程序后重新运行即可再次使用。普通 Ctrl+V 的行为不变。程序不会自动设置开机启动。

### 试一试

解压后打开 `tests/samples.html`，单击样本框即可全选。也可以直接复制下框的内容，在 Notion 的空段中用快捷键粘贴。

```text
设有 \(n\) 个样本，观测值记为 $x_i$。

\[
\widehat{\mu}=\frac{1}{n}\sum_{i=1}^{n}x_i
\]

样本均值记作 \(\widehat{\mu}\)。
```

预期得到三处行内公式和一个独立的求和公式块。单句可粘在句中。多段内容会拆分段落，建议首次用空白段落测试。不要在评论框、标题、代码块或数据库里首次试用。

### 快捷键和退出

| 操作 | 方法 |
|---|---|
| 转换并粘贴 | Ctrl+Alt+V |
| 退出 | 右键通知区图标，选择“退出 Notion Math Paste” |
| 改键 | 先退出，修改同目录的 `hotkey.txt`，将 V 换成单个英文字母，如 M。重启后使用 Ctrl+Alt+M |
| 卸载 | 退出后移除解压目录 |

## 支持范围

- 行内公式 `\( … \)`、`$ … $`，独立公式 `\[ … \]`、`$$ … $$`。支持多行输入、矩阵换行和常见 LaTeX 命令，最终显示受 Notion 公式引擎限制。
- 识别 HTML 中保留的 TeX 注释和数学属性，尽量避免重复复制公式的渲染文本。
- 标题 1–3、段落、粗体、斜体、删除线、链接、引用、分隔线、行内代码、围栏代码、列表和简单表格。代码中的公式定界符按字面保留。
- 不支持图片上传。截断的公式、仅含渲染字形的复制、表内公式、合并单元格、复杂混排和自定义宏可能无法还原。网页端和其他操作系统未进行同等验证。

## 隐私与故障处理

- 工具本地解析，只在快捷键触发后读取剪贴板，不上传内容、不保存历史、不读取 Cookie。粘贴进 Notion 的内容按工作区自身设置同步。系统剪贴板历史、跨设备同步和其他剪贴板软件不由本程序控制。
- 程序检查前台窗口、文档域名和光标状态后，短暂替换剪贴板并发送一次 Ctrl+V，随后尝试恢复原格式。如果期间复制了其他内容，优先保留新内容。崩溃、失焦或剪贴板被占用可能影响恢复。
- “已发出”只表示粘贴按键已发送。先核对页面，再决定是否重试。若提示热键占用，请检查是否重复启动或更换字母。若无法确认焦点，请重新单击正文，不要选中文字。
- 内容过大或带有无法备份的格式时，程序会停止。请缩小选区，或改用保留公式源码的复制方式。单次输入不超过 80,000 个字符、256 个公式、100 段及 150 个顶层块。
- 发行包没有代码签名。可以对照发行页上的 SHA-256 校验文件，或从源码自行构建。请勿在公开问题里粘贴个人笔记、账号信息或私有页面链接。

## 从源码编译

使用带有 .NET Framework 4.x 编译器及桌面组件的 Windows。退出已有实例，在仓库根目录运行

```powershell
.\build.cmd
.\NotionMathPaste.exe
```

构建脚本会先编译运行测试，检查通过后生成主程序和诊断程序。无需 NuGet 安装。直接再运行 `Test.exe` 时请将当前路径设为仓库根目录。

| 文件 | 用途 |
|---|---|
| `src/Source.cs`、`src/MathParser.cs` | 从 HTML 或纯文本中恢复数学公式并保护代码区域 |
| `src/Markdown.cs`、`src/Wire.cs` | 解析排版、生成 Notion 文本选区与块数据 |
| `src/Paste.cs`、`src/Clip.cs`、`src/Transport.cs` | 注册快捷键、确认焦点、读取和恢复剪贴板 |
| `Inspect.cmd`、`src/Probe.cs` | 启动一次性检测，按 Ctrl+Alt+F9 只输出格式、标记和计数 |
| `tests/receiver.html`、`tests/RunReceiver.cmd` | 退出主程序，在 Chrome 打开本地接收页，运行测试命令后按页内说明检查传输 |

遇到版本兼容问题，请在测试页分别检查单句、独立公式和多段内容。报告时附上 Windows 与 Notion 版本、来源应用、脱敏的最短示例和预期结果。

## English

A Windows tray utility for pasting selected Markdown and LaTeX into Notion Desktop as editable equations, lists and simple tables. Extract the [portable ZIP](https://github.com/liuplus0306/notion-math-paste/releases/latest/download/NotionMathPaste-Windows.zip), run `NotionMathPaste.exe`, copy a selection with **Ctrl+C**, then place the caret in a normal Notion paragraph and press **Ctrl+Alt+V**. Wait one or two seconds before copying again. To quit, right-click the tray icon. The app processes clipboard data locally and uses an undocumented Notion format. Test a small selection after client updates. No account token or browser extension is needed.
