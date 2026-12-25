<img src="icons/128.png" width="80" height="80" alt="Notion Math Paste 图标">

# Notion Math Paste

把从 Codex、ChatGPT 或其他应用中选取的内容，粘贴到 **Windows 版 Notion 当前光标处**。正文里的公式可以点开继续编辑，独立公式会成为公式块。无需 Notion API 密钥、页面 ID 或浏览器扩展。

[下载 Windows 便携版](https://github.com/liuplus0306/notion-math-paste/releases/latest/download/NotionMathPaste-Windows.zip) · [版本与校验值](https://github.com/liuplus0306/notion-math-paste/releases) · [源码编译](#从源码编译) · [MIT 许可证](LICENSE)

> [!WARNING]
> **Notion 更新后，请先在空白段落试粘。** 本工具是独立开发的实验版，依赖 Notion 未公开的剪贴板格式。如果 Notion 改变富文本或公式的编码方式，或调整粘贴规则，部分功能可能失效。已实测环境为 Windows 11 x64 和 Notion 桌面端 7.44.0。
>
> 用 **Ctrl+Alt+V** 粘贴[样本均值示例](#用样本均值测试)，确认 **3 个行内公式和 1 个独立公式块** 都能点开编辑。托盘提示“已发出”仅表示程序已发送粘贴按键。
>
> 若公式变成普通文字、内容缺失或排版错乱，请暂停在重要笔记中使用，先查看[排查步骤](#遇到问题时)和[最新版本](https://github.com/liuplus0306/notion-math-paste/releases)。如仍能复现，可在 [Issues](https://github.com/liuplus0306/notion-math-paste/issues) 提供版本号和脱敏示例。

> **复制用 Ctrl+C，在 Notion 正文里用 Ctrl+Alt+V 转换粘贴。** 普通的 Ctrl+V 仍按 Notion 自己的方式粘贴，不会触发本工具。两种粘贴方式选一种即可。

[使用示例](#用样本均值测试) · [工作原理](#工作原理) · [Notion 剪贴板协议的逆向分析](#notion-剪贴板协议的逆向分析) · [原生行内公式](#原生行内公式) · [原生公式块与跨段选区](#原生公式块与跨段选区)

## 第一次使用

1. **启动程序。** 下载 `NotionMathPaste-Windows.zip`，选择“全部解压”，双击 `NotionMathPaste.exe`。程序没有主窗口。任务栏右下角出现带蓝色 Σ 的剪贴板图标时，悬停可查看当前快捷键，默认显示 `Notion Math Paste Ctrl+Alt+V`。图标可能收在小箭头里，请勿重复启动。
2. **复制完整内容。** 在 ChatGPT、Codex 或其他来源选中正文和完整的公式，按 **Ctrl+C**。也可以使用回答的复制按钮。保留公式两端的标记，例如 `\(n\)` 或 `$x_i$`。
3. **放置光标。** 打开 Notion 页面，单击普通正文，让光标闪烁，不要选中文字。单句可插入段落中间。包含独立公式、多个段落或表格时，建议先按 Enter 新建一个空段。避开页面标题、代码块、评论框和数据库单元格。
4. **转换粘贴。** 按住 **Ctrl** 和 **Alt**，轻按一次 **V**，然后松开三个键。等待约 1–2 秒，期间不要切换窗口、再次复制或补按 Ctrl+V。工具会自行发送粘贴操作，并尝试恢复原剪贴板。
5. **检查结果。** 单击公式，确认能打开 Notion 的公式编辑器并看到 LaTeX 源码。若刚才误用了 Ctrl+V，先确认最后一次操作是那次粘贴，按 **Ctrl+Z** 撤销，再在空段用 **Ctrl+Alt+V** 重试。

## 用样本均值测试

只复制下面框内从“设有”到最后一个句号的内容。查看 README 源文件时，别把上下两行三个反引号一起复制进去。

```latex
设有 \(n\) 个样本，观测值记为 $x_i$。

\[
\widehat{\mu}=\frac{1}{n}\sum_{i=1}^{n}x_i
\]

样本均值记作 \(\widehat{\mu}\)。
```

在 Notion 空白正文按 **Ctrl+Alt+V** 后，预期得到 **3 个区块，共 3 个行内公式和 1 个独立公式**。

| 位置 | 预期效果 |
| --- | --- |
| 第一段 | `n` 和 `x_i` 是两个可编辑的行内公式，i 显示为下标 |
| 中间 | 样本均值等式单独成块，含分数和求和符号，求和下限为 i = 1，上限为 n |
| 最后一段 | `\widehat{\mu}` 是一个可编辑的行内公式 |

## 遇到问题时

| 现象 | 处理方法 |
| --- | --- |
| 粘贴后仍显示原文、美元符或反斜杠 | 先核对是否用了 **Ctrl+Alt+V**。若已使用，试着只复制上面的样本内容，避开代码围栏。工具会保留代码中的公式源码。 |
| 按键没有反应 | 悬停托盘图标，查看实际快捷键。确认光标位于普通正文、没有选区，按键后松开全部按键。若提示快捷键被占用，先检查是否已运行一个实例。 |
| 提示无法确认焦点、文档或域名 | 关闭弹窗，回到 Notion 普通正文，单击空段后重试。优先用 Notion 桌面端。 |
| 公式缺失、求和下标不对或出现多余的反斜杠 | 改用回答的复制按钮获取 Markdown 源文。检查公式两端是否完整，求和下标应写成 `\sum_{i=1}^{n}`，普通行末不要额外加反斜杠。矩阵中的 `\\` 分行符需要保留。 |
| 提示剪贴板格式不支持或内容过大 | 只选文字和公式，避开图片、文件，分段复制。若仍失败，使用源码构建目录里的 `Inspect.cmd` 查看识别计数。 |
| 提示已发出，但结果不符合预期 | 先检查实际插入的内容，避免连续粘贴。用上述样本在空段复测，再对比原文。若样本也失败，记录 Notion 版本、来源和托盘提示。 |

## 托盘、快捷键和自启动

- **固定图标**。展开任务栏右下角的小箭头，把带蓝色 Σ 的剪贴板图标拖到小箭头旁的显示区域。
- **退出**。右键单击托盘图标，选择“退出 Notion Math Paste”。
- **更换快捷键**。先退出程序，用记事本打开同目录的 [hotkey.txt](hotkey.txt)，只填一个英文字母。例如改成 `M`，保存并重新启动后即可使用 **Ctrl+Alt+M**。改回 `V` 后重启可恢复默认。组合键在程序运行期间全局注册。
- **创建桌面快捷方式**。右键单击 `NotionMathPaste.exe`，选择“显示更多选项” → “发送到” → “桌面快捷方式”。图标已嵌入主程序。如需手动设置，可在快捷方式属性里选择 [NotionMathPaste.ico](icons/NotionMathPaste.ico)。
- **随 Windows 登录启动（可选）**。程序默认不会设置自启动。按 **Win+R**，输入 `shell:startup`，按回车，把桌面快捷方式复制到打开的文件夹。删除该快捷方式即可取消自启动。
- **更新或卸载**。先退出程序。更新时保留自定义的 `hotkey.txt`，若更换解压目录，请更新桌面和登录启动快捷方式。卸载时删除对应快捷方式和解压目录即可。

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

## 工作原理

Notion Math Paste 是一个用 **C# 和 .NET Framework 4.x** 编写的 Windows 托盘程序。它把选中的文字和公式转换成 Notion 桌面端复制选区时使用的格式，再让编辑器执行一次粘贴。**剪贴板描述复制了什么，Notion 当前的光标决定插到哪里。**

```mermaid
flowchart TD
    A["在来源应用按 Ctrl+C"] --> B["在 Notion 正文按 Ctrl+Alt+V"]
    B --> C["检查前台窗口、文档和光标"]
    C --> D["读取纯文本与 HTML，提取 LaTeX"]
    D --> E["隔离公式，解析 Markdown 和块结构"]
    E --> F{"只有一个普通文本段落？"}
    F -->|是| G["构造单段富文本选区"]
    F -->|否| H["构造块树和跨段选区"]
    G --> I["将选区 JSON 封装为 Chromium 自定义数据"]
    H --> I
    I --> J["备份剪贴板，临时写入转换结果"]
    J --> K["复查焦点，发送一次 Ctrl+V"]
    K --> L["若剪贴板未被改写，尝试恢复原内容"]
```

- **触发和定位**。Windows Forms 的 `NotifyIcon` 提供托盘菜单，Win32 的 `RegisterHotKey` 注册快捷键。[Paste.cs](src/Paste.cs) 用 Windows UI Automation 检查焦点和文本选区。选区必须折叠成光标，以免替换已有文字。
- **恢复公式和排版**。[Source.cs](src/Source.cs) 从剪贴板 HTML 的 MathML 注释（如 `<annotation encoding="application/x-tex">`）或 `data-math`、`data-latex` 等属性取回 TeX，跳过重复的 KaTeX 显示文本。纯文本有完整定界符时也能直接解析。HTML 中的表格行列和列表层级可以补回纯文本丢失的结构。
- **保护 LaTeX**。[MathParser.cs](src/MathParser.cs) 跳过代码，先分离行内和行间公式。[Markdown.cs](src/Markdown.cs) 再解析其余文字，这样 `x_i` 的下划线不会触发斜体，矩阵里的 `\\` 也能保留。
- **插入和恢复**。[Transport.cs](src/Transport.cs) 临时写入纯文本、HTML 和自定义数据。[Paste.cs](src/Paste.cs) 通过 `SendInput` 发送一次粘贴按键。工具随后检查剪贴板所有者与序列号，若用户已复制新内容，就保留新内容。

### Notion 剪贴板协议的逆向分析

**怎样找出公式存在哪里？** 在 Notion 桌面端用同一段 `x_i` 做对照。先复制普通文字，再复制包含原生行内公式的同一句话，最后跨段选中一个独立公式及其前后的文字。比较 Windows 列出的剪贴板格式，拆开自定义数据后，再对比选区里的 JSON。单句中需要找的是富文本标记，跨段时还要看块的类型和选区边界。

下面整理的是本项目在 Notion 桌面端 7.44.0 上验证过的两种文本选区格式。这里的“跨段选区”指用鼠标从正文选到另一段正文，整块复制可能使用不同格式。

| 层次 | 本项目观察到的结构 | 作用 |
| --- | --- | --- |
| Windows 剪贴板 | `CF_UNICODETEXT`、`HTML Format`、`Chromium Web Custom MIME Data Format` | 前两项提供纯文本和 HTML，第三项承载自定义数据 |
| Chromium 容器 | MIME 类型与字符串值组成的键值对 | 将下面两种 Notion 选区中的一种连同对应的 JSON 交给编辑器 |
| Notion 单段选区 | `text/_notion-text-production` | 一个普通文本段落，可包含多个行内公式和文字样式 |
| Notion 跨段选区 | `text/_notion-multi-text-production` | 多段正文、独立公式块、标题、列表和表格等结构 |

在这个实现里，两个 `text/_notion-…` 名称是**容器内部的键**。直接把 JSON 字符串复制成纯文本会丢失这一层信息。

<details>
<summary>二进制布局与源码对照</summary>

[Wire.Pack()](src/Wire.cs) 按 Chromium Pickle 格式写入字节。[Clip.ReadString()](src/Clip.cs) 按相同规则读取字符串。

```text
[后续数据的字节数 u32][键值对数量 u32]
  [MIME 键的 String16][选区 JSON 的 String16]  × 键值对数量

String16 = [UTF-16 代码单元数 u32][UTF-16LE 数据][补零至 4 字节对齐]
```

整数采用小端序。开头的字节数不含自身的 4 字节。每个字符串的长度按 UTF-16 代码单元计，补齐字节不计入长度。[往返测试](tests/Tests.cs) 会重新读出 MIME 键和 JSON，并检查读取位置恰好到达缓冲区末尾。

</details>

### 原生行内公式

只复制[样本均值示例](#用样本均值测试)的第一句 `设有 \(n\) 个样本，观测值记为 $x_i$。` 时，[Wire.Runs()](src/Wire.cs) 把它拆成五个富文本片段。单段选区的 JSON 如下。

```json
{
  "blockType": "text",
  "editing": [
    ["设有 "],
    ["\u204d", [["e", "n"]]],
    [" 个样本，观测值记为 "],
    ["\u204d", [["e", "x_i"]]],
    ["。"]
  ],
  "selection": { "startIndex": 0, "endIndex": 17 },
  "action": "copy"
}
```

每个行内公式用一个占位字符 `⁍`（U+204D）和一个 `["e", "LaTeX 源码"]` 标记表示。公式本身去掉外层定界符，源码交给 Notion 渲染和编辑。计算选区时，[Block.Length](src/MathParser.cs) 把每个公式计作一个位置。因此这里 15 个普通文本位置加 2 个公式，得到 `endIndex = 17`。即使把 `x_i` 换成长公式，占用的位置仍然是一个。

### 原生公式块与跨段选区

复制整个样本时，顶层块的顺序为 `text → equation → text`。中间的公式由 [Wire.AddTree()](src/Wire.cs) 写成独立的 `equation` 块。下例只展示该块的类型和内容字段。

```json
{
  "type": "equation",
  "properties": {
    "title": [["\\widehat{\\mu}=\\frac{1}{n}\\sum_{i=1}^{n}x_i"]]
  }
}
```

JSON 中的 `\\` 解码后是 LaTeX 中的一个反斜杠。独立公式的源码直接放在 `properties.title` 中。对照样本的最后一句，行内的均值符号则写作 `["\u204d", [["e", "\\widehat{\\mu}"]]]`。两处都保留了可编辑的 LaTeX 源码。

跨段粘贴还要把这些块组织成一次连续的文本选择。

| 字段 | 本项目写入的内容 |
| --- | --- |
| `blockSelection.blocks` | 每个顶层块的记录和子树，包含公式、列表子项、表格行等 |
| `tree` | 块的排列顺序和父子关系，引用本次转换临时生成的 UUID |
| `multiTextSelection.start` 和 `multiTextSelection.end` | 源选区首尾的文字、块路径和文本偏移。若开头或结尾不是普通正文，程序在对应一侧补一个空文本块作为选区端点 |

这些路径和偏移都指向**本次复制的内容**。程序无需获得目标页面 ID、目标块 ID 或光标在页面中的绝对偏移。单句可以插入现有段落中间，多段内容可能拆开当前段落，建议先在空段试粘。

### 如何复核协议与编辑效果

1. **检查来源格式**。[从源码编译](#从源码编译)后，运行 [Inspect.cmd](Inspect.cmd)。在 120 秒内复制测试选区，按一次 **Ctrl+Alt+F9**。工具报告格式、字段标记和计数，不打印选区正文。对比另一份样本需重新启动检测。
2. **检查传输**。退出托盘程序，在 Chrome 打开本地 [receiver.html](tests/receiver.html)，运行 [RunReceiver.cmd](tests/RunReceiver.cmd)，按页内说明操作。接收页会显示收到的 MIME 类型、公式数量和块顺序。这一步只验证传输。
3. **检查原生编辑**。重新启动主程序，把[样本均值示例](#用样本均值测试)粘到 Notion 桌面端空段。点击 `x_i` 和独立的求和公式，核对两个原生编辑框中的 LaTeX。托盘的“已发出”只表示发送了粘贴按键。

**实测范围**。在 Windows 11 和 Notion 桌面端 7.44.0 上，两次从 Codex 鼠标选区粘贴共得到 28 个行内公式和 6 个独立公式块。逐一打开了 6 个独立公式块，并抽查了 3 个行内公式，源码均与输入一致（忽略排版空白）。上述 MIME 名称、字段和编码来自本地实验，属于未公开的客户端格式。Notion 更新后应重新验证。

## 从源码编译

使用带有 .NET Framework 4.x 编译器及桌面组件的 Windows。退出已有实例，在仓库根目录运行

```powershell
.\build.cmd
.\NotionMathPaste.exe
```

构建脚本会先编译运行测试，检查通过后生成主程序和诊断程序。无需 NuGet 安装。直接再运行 `Test.exe` 时请将当前路径设为仓库根目录。

[GitHub Actions](.github/workflows/windows.yml) 在 Windows 上运行 [package.ps1](package.ps1)，自动编译、测试和打包。推送 `v*` 版本标签时，工作流还会将便携包和 SHA-256 校验文件上传至 GitHub Releases。

| 文件 | 用途 |
|---|---|
| `src/Source.cs`、`src/MathParser.cs` | 从 HTML 或纯文本中恢复数学公式并保护代码区域 |
| `src/Markdown.cs`、`src/Wire.cs` | 解析排版、生成 Notion 文本选区与块数据 |
| `src/Paste.cs`、`src/Clip.cs`、`src/Transport.cs` | 注册快捷键、确认焦点、读取和恢复剪贴板 |
| `Inspect.cmd`、`src/Probe.cs` | 启动一次性检测，按 Ctrl+Alt+F9 只输出格式、标记和计数 |
| `tests/receiver.html`、`tests/RunReceiver.cmd` | 退出主程序，在 Chrome 打开本地接收页，运行测试命令后按页内说明检查传输 |

遇到版本兼容问题，请在测试页分别检查单句、独立公式和多段内容。报告时附上 Windows 与 Notion 版本、来源应用、脱敏的最短示例和预期结果。

## English

A Windows tray utility for pasting selected Markdown and LaTeX into Notion Desktop as editable equations, lists and simple tables. Extract the [portable ZIP](https://github.com/liuplus0306/notion-math-paste/releases/latest/download/NotionMathPaste-Windows.zip), run `NotionMathPaste.exe`, copy a selection with **Ctrl+C**, then place the caret in a normal Notion paragraph and press **Ctrl+Alt+V**. Regular Ctrl+V skips conversion. Wait one or two seconds before copying again. To quit, right-click the tray icon. The app processes clipboard data locally and uses an undocumented Notion format. Test a small selection after client updates. No account token or browser extension is needed.
