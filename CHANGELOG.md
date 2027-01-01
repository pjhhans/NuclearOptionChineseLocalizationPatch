# 更新日志

本文件记录本插件的版本改动，供维护与排查时回看。格式参考 [Keep a Changelog]。

> **数据与代码分离**：绝大多数改动只涉及 `data/` 词表 —— 这类改动在游戏里按 `F11` 热重载即生效，
> **不必重编译、不必重启游戏**。只有标注 **【代码】** 的改动才需要重新编译 DLL 并重启游戏。
> 术语变更与词表补录集中在各版本的「数据」小节。

版本号含义：**大版本** = 结构级变化（目录分层、加载机制）；**小版本** = 功能与缺陷修复；
**补丁** = 词表补录与文案。标签与 GitHub Release 一一对应。

---

## [3.0.1] — 2027-01-01

本轮新增 **NOInfantry 0.9.37 与 BattleSpace 0.14.1 全量翻译**：以 NOInfantry 0.9.37 源码与 run-171 运行快照为准，补齐兵种/装备数据、17 个任务文本（NOInfantry 3 个、ACI 7 个、BattleSpace 训练 7 个）、Core 界面与消息、BattleSpace 命令/部署/运输/机库/乘客终端、HUD/野战/热成像/FPV/数据链、载具座舱/火控与其余玩家消息；并新增 BattleSpace 自绘 IMGUI 文本翻译与中文字体回退。NOInfantry 译文集中到 `data/mods/noinfantry/` 独立目录，和 Boscali Summer 一样按实际加载自动启用；同时移除 F11/配置里的手动勾选，并修复 BattleSpace 单字母按键 E/N 被误译为“东/北”（罗盘刻度仍保留中文，见下）。词表 28444 → **34424**（基础 12261 + BS 16215 + NOInfantry/BattleSpace 5948；含本轮 30 条漏译/身份补条与 2 条通用平台名迁回基础表）。

补译 2026-12-31 运行快照中新出现的 Project Nucleus 地图浮层、J-20S Weilong 1.3.2 与 FB-22 / RAH-72 / C-31F ERS 的 HUD 文案；并依据 Boscali Summer 0.3.0.1 公开源码完成**三轮全量源码补译**：首轮覆盖 MfdStrings、出击页、座舱菜单/启动/设置、WMC/OPS、战区规则、机载显示等；第二轮补齐 9 份 `.chatter` 无线电通话脚本（184 句）与战斗播报、事件日志逐字动画、11 段完整机体百科及 Hollin / Kaizen 等新地图任务文本；第三轮重做座舱环形菜单：把随文本池漂移的 `LabelN` 槽位词条迁到共享回落域，并补全返回行、确认态、动态计数、编队/胶囊与运行期屏蔽原因。同时修正 BS:HUD 误译、补齐 `BS_` 界面根的作用域识别与旧通用作用域兜底。另新增百科长描述自适应滚动条、出击挂载名称居中换行/自适应字号，以及 BS 长播报在折行前的源文本预翻译；并补译 2027-01-01 运行快照中新出现的 8 个 Ace Combat 系 Boss 小 mod 单位名与描述，按既有口径登记 Eroge 新武器代号；随后补译同轮运行中新发现的 MH-60L 1.0.1 与 Project Nucleus 1.0.4 漏译。词表 24946 → **28444**（默认词表 11776 → 12229，BS 大修词条 13170 → 16215；BS 第三轮因删除 379 条重复槽位键、收拢为 271 条共享词条并增补动态状态/模板，总额净减 27 条，但覆盖不再受槽位漂移影响；两轮小 mod 净增 306 条：run-169 +177，run-170 +129）。

### 新增【代码】

- **BattleSpace IMGUI 文本与中文字体**：NOInfantry 的可选扩展 BattleSpace 用 `GUI.Label` 自绘 HUD、命令菜单、控制条、载具读数与通知，既不经过 TMP，也没有 GameObject 作用域。新增 `ImGuiPatches`，在 Unity 六个 `GUI.Label` 重载最终汇入的 `Label(Rect, GUIContent, GUIStyle)` 终点打前缀：把文本送入现有本地化流水线（固定作用域 `NOI:IMGUI`），替换本次调用的 `GUIContent` 引用并保留图像与 tooltip；翻译关闭时保持原文，异常不抛回游戏。BattleSpace 原有字体为 Segoe UI / Consolas / Courier New，均无中文；补丁在翻译命中时把 `GUIStyle.font` 换为按需创建的系统中文动态字体（优先 Microsoft YaHei UI），并通过反射包一层 `VcsInterface.Face(int)`，让 mod 自己的 `CalcSize` 从首帧起就按中文字体计算宽度。未安装 BattleSpace 时按已加载程序集静默跳过，不产生缺类型警告；覆盖 DLL 后需重启游戏。
- **独立 mod 词表按实际加载自动启用（移除 F11 手动开关）**：`LargeMods` 注册表新增 NOInfantry，`ModSettings` 移除 `[LargeMods]` 配置项，F11 的「适配 mod」页改为只读检测结果（[✓]/[  ]）；启动与场景加载时按实际加载的插件自动检测，检测状态变化时自动重载词表。`data/mods/noinfantry/` 与 `data/mods/boscali/` 均由检测结果决定整目录载入或跳过，旧配置里残留的开关会被忽略。覆盖 DLL 后需重启游戏。
- **BattleSpace 单字母按键误译修复**：IMGUI 补丁默认不再翻译单字符标签（`E`/`N`/`G` 等键帽），控制条中的 `E 锁定/清除`、`N 热成像` 不再显示成“东/北”。`[NOI:IMGUI]` 下 `E/N/S/W` 四条译文保留给罗盘刻度：仅当标签为顶部（屏幕高度 15% 内）、`MiddleCenter` 且粗体样式的 `N/E/S/W` 单字母时才放行；按键帽所在底部控制条等仍跳过。

- **百科描述自适应滚动条**：原版百科的 `UnitDescription` 在 `BottomPanel` 中随文本无限增高，长背景信息会被屏幕底缘裁掉。新增 `EncyclopediaDescriptionPatches`，在 `EncyclopediaBrowser.SpawnUnit` 后把描述文本包入带 `RectMask2D` 的视口，按「底部面板固定上缘到画布底缘」动态计算可用高度并驱动 `LayoutElement`：短描述保持原高度，超出后显示右侧滚动条并支持指针悬停滚轮。配置开关 `UI.EncyclopediaAutoScroll`（默认 `true`）；覆盖 DLL 后需重启游戏。
- **出击挂载名称自适应字号**：`WeaponSelector` 的 `hardpointName`（挂点标题）与 `dropdownText`（当前武器名）在中文长名下会换行并顶出约 40px 高的格子。新增 `LoadoutLabelFitPatches`，在 `WeaponSelector.Initialize` 后让两处文本启用**自动换行、水平居中与 TMP Auto Size**（保留原字号为上限、最小 8px、极端长度用省略号兜底）：优先在格内换行，剩余空间再自动缩字号，避免长名被压成过小单行。配置开关 `UI.FitLoadoutLabels`（默认 `true`）；覆盖 DLL 后需重启游戏。
- **F11 单独开关**：在「操作」页新增「可选界面修复」区，把挂架下拉（宽度/滚动条/滚轮）、武器信息卡（表格/描述滚动）、Physical3D 威胁告警、百科描述滚动、挂载名称居中换行/自适应字号共 5 项做成独立 Toggle；切换后立即写回 `[UI]` 配置，关闭某项不影响其余修整或翻译词表。多数修整作用于之后新建/重开的界面，开关旁已标注生效时机。BS 的作用域兼容修复不单列，检测到 Boscali Summer 实际加载时自动启用。

### 修复与翻译逻辑【代码】

- **`untranslated.json` 排除名单降噪**：`TextLocalizer` 在把长度 ≥80、仍未被翻译的长文本交给 `MissLog.RecordLong` 之前，先检查 `ExclusionRules.IsExcluded` 与 `IsKeptTerm`。此前 8 条 `untranslated` 中已有 7 条登记在 exclusions（lorem ipsum、长用户名测试串、长标题、Bee Movie 测试段落等），却仍被写入清单；第 8 条 `IndexNotFoundException - ... at loadMessage ...` 测试报错本轮补入 exclusions。修复后这些刻意保持英文/测试占位的长文本不再污染 `untranslated.json`。
- **信息卡：图标型模块卡 → 纯信息卡切换错位修复**：从“有图标与描述、但无数值参数”的模块卡（`iconOnlyModule` 原生布局、不驻留钉死状态）切到纯信息（机体简介，无图无数值）时，旧逻辑没有状态可供模式切换检测，直接在 `DisplayInfo` 当帧读取了模块卡遗留的描述矩形并钉死；而且 `ResetAll` 此前只还原 Transform，未还原被 `FitDescription` / `InstallDescScroll` 改写过的 TMP 换行、对齐、溢出与 `ContentSizeFitter` 模式。现在：① 用 `ConditionalWeakTable` 记下“上一张是图标型模块卡”，下一张卡片在取快照前强制 `Canvas.ForceUpdateCanvases()`；② 图标卡分支在重置后也立刻刷新布局；③ `CaptureDescNative` / `RestoreDescNative` 在重置时恢复描述 TMP 与 fitter 的原生设置。重点是 `图标卡 → 纯信息` 这一路径，同时覆盖 `图标卡 → 武器卡` 的首帧布局。覆盖 DLL 后需重启游戏；开启「输出信息卡表格布局日志」时可在日志看到刷新与新的钉死几何。
- **无前缀通配模板的尾字符索引**：NOInfantry/BattleSpace 的键位提示、仪表读数与载具状态大量写成以动态值开头的 `~{*}` 模板，本次新增后无前缀模板会达到百条量级。`LocalizationTable` 原先对首段为空的模板逐条全表试；现在按固定尾段最后一个字符分桶，查询时把命中桶与无尾段表按原注册顺序归并，判定优先级与旧实现完全一致，同时跳过不可能匹配的模板。`check_data` 的无前缀模板上限相应由 64 放宽到 160。
- **显式作用域词条优先于文本排除名单（仅 NOI:IMGUI / Label）**：排除名单里的 `line`、`Delta` 原本用于屏蔽占位/测试文本，但 NOInfantry 的 Hangar 类别 `LINE`、编队 `LINE` 与呼号 `DELTA` 是合法界面标签。`TextLocalizer` 现在只对 `NOI:IMGUI` 与 `Label` 两个作用域、且确实登记了整条作用域译文时，允许它覆盖全局文本排除；作用域排除与「保持英文」术语仍优先，其它界面和名单语义不变。
- **模板占位符规则收紧**：插件加载通配模板时不会展开 `{#}`，因此同一模板混用 `{*}` 与 `{#}` 永远不会命中。`check_data` 新增混用检查；同时把基础表中一条历史遗留、从未命中的混合模板 `~BOARD {#}S OLD · {*}` 替换为纯通配 `~BOARD {*}S OLD · {*}`。
- **BS 0.3.0.1 作用域识别**：源码确认新版出击选择页的根节点为 `BS_Hangar`，并直接挂在原版 `AircraftSelectionMenu` 下；机库扩展与战斗覆盖层另使用 `BS_*` 根。`LargeMods.BoscaliSummer.RootNamePrefixes` 增补 `BS_`，避免这些界面落回 `[Label]` / `[Title]` 等本体作用域。覆盖 DLL 后需重启游戏；该修复跟随 Boscali Summer 汉化主开关。
- **BS 新作用域兼容旧译文**：`LocalizationTable.LookupScoped` 在 `BS:` 作用域缺项时回落到同名旧通用作用域（如 `BS:Label` → `Label`、`BS:Text` → `Text`），使 0.3.0.1 前登记的 `[Label]` / `[Text]` 译文在根前缀补齐后仍可命中；`BS:HUD`、`BS:EvtLog` 仍严格隔离，不参与回落。同样跟随 Boscali Summer 汉化主开关，不单设开关。
- **BS 长播报源文本预翻译**：BS 的 `HudBus.Notice` 会把长句先交给 `NoticeTicker` 按英文词边界折成两行；原流程在标签池里才查表，动态长句被拦腰截断后两半都查不到（`OUR SUPPLY CONVOY CUT BETWEEN ...` 两段英文）。新增按类型名反射安装的 Harmony 前缀，在进入 HUD 队列前用 `BS:HUD` 作用域翻译 text/detail；仅在 BS 生效时安装（见下条），关闭时前缀自身也保持空操作，反射安装失败会记录日志并在后续场景加载重试。覆盖 DLL 后需重启游戏。
- **BS 事件日志逐字动画**：`BS:EvtLog` 的标签池逐帧接收 span 的字符前缀（`LINEBRE` / `WAS DE` / `MSV R9 STR` …）。原唯一候选前缀仅在长度 ≥4 且含空格时生效，绝大多数前缀仍是英文。现在依次从 `BS:EvtLog` → `BS:HUD` → 通用短标签找候选，按已显示比例截取译文，并对歧义前缀先显示候选共有译文；同时补全类别词、动词与型号别名。若当前串在通用表已有精确译文（如 `KILL` → `击杀`），仍优先精确表，不会被 `KILLED` 的“已击”抢走。
- **通配捕获规则补全**：`CaptureRules` 的 BRA / 钟点 / 跑道识别改为不区分大小写（默认 HUD 会把整行转成大写）；`TextLocalizer.TranslateCapture` 支持把 `BRA ..., TYPE` 拆成 BRA 字段与尾随型号后分别回译，供 `Bandit, <bra>, <type>` 等台词使用。
- **BS 环形菜单共享标签回落**：BS 的 `MenuTextPool` 按需创建 `Label1…LabelN` 并循环复用，旧表把 379 条译文按槽位写死在 `[BS:LabelN]` 上——同一句文案随池复用漂到新槽位就会重新变成英文。`LargeMod` 新增 `SharedLabelScope`（BS 为 `BS:RadialLabel`），`LocalizationTable.LookupScoped` 在 `BS:Label<纯数字>` 精确缺项时回落到共享域；精确槽位词条仍优先。只识别 `ScopePrefix + "Label" + 纯数字`，不碰 `BS:Label 1` 等其它节点。覆盖 DLL 后需重启游戏；该修复跟随 Boscali Summer 汉化主开关。
- **BS 未加载时不启用其翻译与逻辑**：`BoscaliHudSourcePatch.TryInstall` 仅在 BS 实际加载（`LargeMod.Active`）时反射安装 `HudBus.Notice` 前缀；未加载时不查询外部类型、不装钩子，消除反复出现的 `Could not find type named BoscaliSummer.Core.State.HudBus` 警告。检测到 BS 实际加载后，场景加载或词表重载时自动补装钩子。通用的节点归属、控制台 HUD、自绘 HUD、字号记录与 `SetCharArray` 路径在无生效大修 mod 时直接短路；词表侧 `BS:EvtLog → BS:HUD`、旧通用作用域兜底、环形菜单共享域与事件日志逐字前缀回落同样只在 `Active` 时执行。未检测到任何适配 mod 时，启动日志不再输出检测行。覆盖 DLL 后需重启游戏。

### 性能优化【代码】

- **全量性能审计（2027-01-01）**：用只读审计 + 离线微基准扫描了 TMP/IMGUI 补丁、文本匹配核心、逐帧宿主/UI 修整/诊断。基准为 .NET Framework 4.7.2、基准语料 32,037 个唯一文本、三轮中位数，**不含 Unity/探针/字体预热**，不是实机 ms/帧：
  - 全量冷路径（32,037 个键）：**526 → 134 ms/批**，GC0 **147 → 4.3 次/批**；
  - 纯数字/符号读数（7,000 个唯一值）：**36 → 0.12 ms**；
  - 动态带字母读数（12,000 个唯一值）：**257 → 144 ms**，GC0 **23.6 → 1.0 次/批**；
  - `IsExcluded` 32,037 次：**25 → 5.2 ms**；`IsKeptTerm`：**27 → 6.9 ms**；`TryGetTemplate`：**348 → 63 ms**。
  - 逐项改动与跳过项见 `docs/RISKS.md` 的「2027-01-01 冷路径优化」；文档中 2026-10 的实机 `0.18/0.29 ms/帧`、`7.54/9.64 µs/次` 早于本轮，不能当作当前值。
- **实机探针复测（2027-01-01，纯原版）**：`probe-20270101-195121.csv` 共 333 个 1 秒窗口 / 334.6 s，该次仅载入基础词表 **12,167 条**（无 NOInfantry/BattleSpace/BS）。剔除启动 0–8 s 与任务切换 182–198 s 后：
  - **轻度自由飞行**（174.7 s，平均 122.7 fps）：`Total` 每帧 P50 0.0219 / P90 0.0297 / P99 0.0459 ms；加回 Total 之外的作用域推断后均值 **0.0257 ms/帧**、P99 0.0541 ms，占实际时间 **0.31%**；进入流水线的调用 P50 312 次/秒，单次 P50 7.46 µs。
  - **全面战场**（135.8 s，平均 82.2 fps、P50 87.6）：`Total` 每帧 P50 0.0178 / P90 0.0327 / P99 0.0622 ms；加回作用域推断后均值 **0.0272 ms/帧**、P99 0.0709 ms，占实际时间 **0.21%**；调用 P50 285.9 次/秒，单次 P50 4.61 µs。
  - 两段最大单窗均值都约 0.0718 ms/帧；全进程 GC0 分别为 14.4 / 9.7 次/分钟（含游戏本体与其它插件）。全面战场平均帧率明显更低，但本地化每帧成本几乎不变（+0.0015 ms），不是掉帧来源。
  - **口径**：`Total` 为 `Localize` 最外层墙钟，作用域推断（`gameObject.name` 编组）在其外，上表已加回并注明；`TryLocalize` 的少量包装未单独计时。纯数字/符号快路径在进入 `Localize` 前返回，探针不统计这些调用，故新 `calls/s`（约 300）不能与 2026-10 旧版的 1720–2560 次/秒直接横比。本次为纯原版，mod 的 IMGUI / 独立目录路径仅由离线微基准覆盖，未包含在该 CSV 中。
- **纯读数字符提前返回**：`LocalizeInner` 在缓存/排除名单/模板之前、`PatchHelpers.TryLocalize` 在作用域推断（`gameObject.name` 编组）之前，对「无 ASCII 字母、无汉字且仅含数字/空格/常见数值符号」的文本直接返回。白名单由 `TextLocalizer.IsFastPassCharsOnly` 与 `check_data.py` 的 `FAST_LETTERLESS_CHARS` 双处约束；带 `/`、括号、`·` 或小数距标记（`12 . 7`）的文本继续走原路径，保证 `~0{#}   /   07`、`==) · ` 等规则与 ②c 规范化语义不变。已含汉字且无 ASCII 字母的单行文本（通常是我们上一次写回的译文）也在补丁入口直接放过，避免下游 `ParseInputText` 等再走一次全流水线。
- **模板索引化与分配削减**：
  - 601 条 `{#}` 参数模板按首段首字符分桶，首段为空（以 `{#}` 开头）单独成桶，并按注册序号与首字符桶归并，保持「首个命中」顺序；`ParamTemplate.Match` 改为第一遍无分配验证、整串命中后才提取数字。
  - `{*}` 通配模板头索引由「对每条文本切 4/3/2/1 字符 `Substring` 查字典」改为按首字符键表 + `StartsWith` 校验，桶序仍按长度降序；`EndsWithBeVerb` 的数组提升为静态字段。
  - `TextCanonicalizer.Canonicalize` 仅在含 `<`、`\r`、`\v` 时执行对应标签正则/换行替换；`TextLocalizer` 中几处无必要的 `TokenPatterns.Tag.Replace` 改为有 `<` 才执行。
- **排除名单判定索引化**：`ExclusionRules` 载入时按首字符给 `texts`/`terms` 分桶；前缀读数规则只在文本含空格且长度超过最短候选时遍历同首字符桶；`IsKeptTerm` 的标签正则仅在含 `<` 时运行，形态 3 只在文本含空格/冒号/等号时继续。名单语义与边界用例不变（自检覆盖 `A 123`、`A Piledriver…` 整句、`TrackIR` 各形态、`VT-7 Vagrant +1.9` 等）。
- **按 mod 能力跳过不必要的祖先扫描**：`LargeMods` 新增 `AnyActiveRootNode` / `AnyActiveConsoleNode` / `AnyActiveHudWordNode` / `AnyActiveEventLogScope` / `AnyActiveSharedLabelScope` / `AnyActiveLegacyScopeFallback`；`ModOf`、`ConsoleScopeOf`、`HudWordScopeOf` 与词表回落助手只在确有生效 mod 声明对应节点/作用域时才工作。`LegacyScopeFallback` 只对 BS 开启，因此只装 NOInfantry 时不再遍历 24 层父链，也不再为不存在的旧通用作用域分配 `"IMGUI"` 子串。
- **IMGUI 细化**：`TryLocalizeImGui` 先挡掉无字母标签（仅保留可能命中模板的带标点文本），再以纯字符扫描判断单字符，不再每次 `Trim()` 分配；`LabelPrefix` 注入 `Rect position`，仅对顶部粗体居中的罗盘 `N/E/S/W` 放行单字符译文，恢复罗盘中文同时不误伤底部控制条键帽。
- **诊断与逐帧成本收口**：挂架下拉及弹出列表的诊断量测/字符串拼接改由 `Log.Verbose` 门控；`MissLog` 的 12 条最近漏译环改存 `(片段, 作用域)`、不再在 `Recording=false` 时拼完整 key（行为不变）；`FrameWatch` 24 条预算用尽后 `Begin/End` 直接返回；`PerfProbe.FrameTick` 的参数仅在其开启时求值；`HudLineTranslator` 对无字母输入早退；百科描述 `preferredHeight` 仅在文本/宽度/首次布局变化时重算并按 0.01px 死区写 handle 高度；信息卡描述变更检测改用 `m_text` 直读；滚轮 Canvas 按 `RectTransform` 缓存。
- **罗盘单字母回归修复**：恢复 `[NOI:IMGUI]E/N/S/W → 东/北/南/西` 四条译文（NOInfantry 词表先 5,946 → **5,950**；随后漏译处理把两条通用平台名迁回基础表，最终 **5,948**，词表总计 34,424），但通过上述样式+位置判定仅用于罗盘刻度。此前实机已确认控制条键帽保持 `E`/`N`；罗盘修复按 `DatalinkBearing.cs` 的 `MiddleCenter` + `Bold` + 顶部 `Rect` 条件与 `GUI.Label` 参数名核对，改造后的罗盘画面未再单独截屏。

### 数据

- **漏译处理（2027-01-01 晚快照）**：按最新运行（NOInfantry 位于 `BepInEx/disable` 未加载；J-20S Weilong 1.3.26 等 mod 已加载）的 `missing.json`（54 条）与 `untranslated.json`（8 条）逐条处理：
  - **补译**：J-20S Weilong 模块描述（从 `J20S.Weilong.dll` 核对原文，补完整句与前两句共 3 条；第三句 “Select Empty...” 此前已有）：`Keeps flight controls responsive under high G and limits blackout to 85%. The module stays aboard on ejection. Select Empty for a second crew member.` → “在高过载下保持飞控响应，并将黑视限制在 85%。该模块在弹射时会留在飞机上。选择“空置”可增加第二名机组乘员。”
  - **作用域补齐**：`[Label]General Resource Guardian → 通用资源守护者`、`[Label]Red-Tail Ace → 红尾王牌`（原先只在 `[Item Label]`）；`[BootTitle]F-99_SHRIKE → F-99 伯劳`。
  - **正式标识/缩写保留原文**：新增 `[BootTitle]KRMKA_OS 0.35rc1`、`[BootTitle]AXDYN`、`[ButtonLabel]TACVIEW`，以及 J-20S 航电标签 12 条（`DAS`、`MFD-C`、`ICAWS`×2、`JP8`、`TSD AESA`、`MFD-L`、`MFD-R`、`MSTM`、`IEWS`、`+R`、`MWS`）；Eroge Weapon Pack 0.3.6.1 的纯型号 `ASM-3`、`AGM-88G AARGM-ER`、`Kh-59MK2` 按裸键 / `[Item Label]` / `[UnitName]` 三处登记原文保留（描述此前已有译文）。
  - **归属修正**：把误放在 `data/mods/noinfantry/scopes.json` 的通用平台名 `[Label]Windows`、`[Label]Proton` 迁回基础表。生效后基础词条 12,229 → **12,261**、NOInfantry 5,950 → **5,948**、BS 16,215 不变，总词表 34,394 → **34,424**（本轮新增 30 条；另 2 条为迁移，不增总数）。仅基础表时合并 62 条重复键后实载 12,199 条；仅 NOInfantry 时 18,147 条。
  - **排除名单**：`exclusions.json` 新增 15 条测试占位/模板原始 token/调试报错（`{new_line}`、`{player_name}.ID`、`{faction}`、`{platform_name}`、`asd`、`LABEL HERE`、`A long username…` 三个变体、完整 `IndexNotFoundException` 报错等）。对局中出现的真实玩家名/呼号遵守隐私约定，既不进词表也不进排除名单。
  - **预期与实测**：用新表模拟最新 54 条 missing，在 NOInfantry 禁用时只剩 4 个玩家/呼号类条目与 17 个 NOInfantry 任务标题（`BattleSpace ...` / `Operation_...` / `Population`，均在 NOI 独立目录，启用 NOI 即命中）；8 条 untranslated 全部被排除名单覆盖。部署后一次全新启动（主菜单，NOI 仍禁用）实测 `missing.json` 仅剩 2 条玩家名/呼号记录，`untranslated.json` 为空。调试期间的原始快照只保存在本机，不随仓库或发布包分发。

- **NOInfantry 0.9.37 / BattleSpace 0.14.1 全量翻译（独立目录，最终 5948 条）**：词表 28444 → **34424**（基础 12261 + Boscali Summer 16215 + NOInfantry/BattleSpace 5948；最终数字含下方「漏译处理」轮的 30 条新增与 2 条通用平台名迁回基础表）。NOInfantry 与 BattleSpace 译文全部放在 `data/mods/noinfantry/`，检测到 NOInfantry 实际加载时自动载入、未加载则整目录不读。按本地 NOInfantry 0.9.37 / BattleSpace 0.14.1 源码与 run-171 运行快照补齐：
  - **兵种/装备**：`Catalog` 42 个 TeamSpec 的名称、描述与 `+ Chutes` 货物变体，Wheel/Field/Support 等所有单兵与班组，工事、野战炮、弹药、无人机、RHIB、VR-96、M32A1 等名称/描述；完整覆盖快照 45 条 `UnitDescription` 与 41 条 standalone 描述。
  - **任务**：17 个任务的标题、描述、目标与结果消息——NOInfantry 3 个（Extraction、Operation Broomstick、Population）、ACI 7 个（含长段 AC8 Land Battleship 流程简报）、BattleSpace 训练 7 个（Field School、Gun Line、Inbound、Motor Pool、Overwatch、Relay、Skyguard）；补入 5 个新机场/跑道名与 59 个目标名。
  - **Core 界面与消息**：BattleSpaceOffer 全流程、NativeInfantryPage/Desk/Flight/Roster/Controls、CargoScreen、CommandDock/Workspace、SquadCommandUI/Sidebar/MapUI、AirbornePlannerUI、NativeTransportView、工程/工事/无人机/迫击炮/榴弹炮/运输车面板；通知层回执、阶段提示、校验拒绝原因、BattleSpace 激活状态与工程/补给/建筑状态。
  - **BattleSpace 命令与运输**：CommandGuide/Orders/Display/Commands/Plan、Controls、ControlStrip、Interface、InsertionMenu、SupplyMenu、Platoon/PlatoonCommands、Deployment*、Hangar、PassengerTerminal/Selection、TransportView、Journey/Dismount/GlideOrders/MedicalEvac；Hangar 的 TMP 作用域为 `Label`，乘客终端按实际对象名 `Crew intercom` / `Destination` / `Function strip` / `Crew status` / `Carrier` 等分域。
  - **HUD、载具与火控**：HUD、FieldDisplay/Status、KitHud、Tactical/TacticalHud/TacticalSquad、ThermalHud、Fpv*、Datalink*、Scout*、TransportTelemetry、Formation、Orders、MapHooks、CombatFeedback/DeathTransition；Vehicle*、Motorcycle*、FirePanel/FirePlot/FireSupport、Cannon*/Howitzer*/Direct*/Indirect、MortarOperator、ScopeGlass/Reticle/Launcher*/Recoilless* 等。座舱 TMP 使用 `Legend` / `Key legend` / `Condition` / `Model` / `Channel` / `Optic` / `Bearing` 等实际节点名，IMGUI 使用 `NOI:IMGUI`。
  - **其余消息**：Vcs、Link、VcsAirMission、Ferry、AirExit/AirJump/AirHooks、GroundPassenger、Transport*、Medical*、SupplyDispatch/Flight、VcsCabin、Kit 等玩家可见回执、阶段与拒绝原因。
  - **合并与校验**：合并后 NOInfantry 独立目录共 **5950 条**（由 8 个分组产出与合并期手工补条/冲突裁决组成；含 4 条仅用于罗盘刻度的单字母 `E/N/S/W` 译文；另 1 条基础 BOARD 模板修复留在基础表）；随后 `[Label]Windows` / `[Label]Proton` 两条通用平台名迁回基础表，最终 5,948 条；冲突 0、空译文 0。`tools/check_data.py` 通过；`golden_new` 回放新增 5171 个普通键与 81 个非通配模板，译文 0 不符。run-171 快照中 67 条 untranslated 的 8 条剩余均为噪声或故意保留的身份串；809 条 missing 的剩余项为已覆盖完整 UnitDescription 的切片、身份保留（缩写/价格/装备代号）与测试/玩家噪声。另按随后的 run-173 实机快照（BattleSpace 运行中）补入 23 条：队名去前缀变体、角色名、小队呼号 BRAVO/CHARLIE/DELTA、`01  20 mm AMR` 数字槽位模板及 `VR-96`/`SVC` 身份保留；run-173 剩余 missing 33 条中除这些已补项外均为占位/玩家名/活动日志噪声，其中 5 条是 Blueprinter 2.2.2 的加载状态（非 NOInfantry 文本，未纳入）。
  - **术语统一**：Davy Crockett → 戴维·克罗克特、Green Light SADM → 绿灯 SADM、HEAT → 破甲弹、construction supplies → 建筑补给；`NOI:IMGUI` 同形词按界面语境统一（如 `ALPHA/BRAVO/CHARLIE/DELTA` 统一为阿尔法/布拉沃/查理/德尔塔，`LINE` 队形为横队、Hangar 类别为步兵，`INBOUND` 运输状态为前往中、座舱空情保留来袭）；所有新增模板使用纯 `{*}` 或纯 `{#}`。
- **适配列表（NOInfantry）**：README 新增 `NOInfantry` 0.9.37 与 `NOInfantry: BattleSpace` 0.14.1 两个内容 mod（按实际 DLL 分列），适配列表 63 → **65 个**；统计同步为 **34424**（基础 12261 / BS 16215 / NOInfantry 5948）。NOInfantry 与 BattleSpace 译文已登记为独立目录 `data/mods/noinfantry/`，按实际加载自动启用，不再混入基础表，也不再有手动开关。
- **BS 源码全量补译（首批）**：以 BS 0.3.0.1（commit `d5db6e6`）源码为准，经与现有 BS/主表逐条比对后新增 **2,381 条** BS 词条（BS 词表 13,171 → **15,552**；现由 general 9,173 / scopes 5,690 / templates 522 / fragments 167 构成）。
  - **MfdStrings**：95/95 条 ≥40 字符长句全部覆盖；补齐新闻播报、通讯/标记工具、操作面板、目标/图表、电台、天气、设置、机组/联队、百科与机载显示中可独立成句的标签、提示与说明；击杀/搜救/被俘/击沉 4 条新闻改为 0.3.0.1 的 `{*}` 模板并退休旧 em dash 模板。
  - **出击页（Hangar）**：补齐按钮、排序项、空态提示、状态说明与工具提示（收藏、配置、调校限制、挂点阻挡、资金/军衔不足等），以及拼接句式模板与前后缀片段。
  - **运行期漏译**：366 条本机运行期漏译命中数由 88 提升至 **97**；4 段未译的 F-35C / F-16XL / F-15EX-MTD / FB-22 完整机体百科已入表（复用 `units.json` 既有完整译文），剩余 179 条 BS 项基本为部件代号、按键名、字幕打字机前缀与占位测试文本。
  - **其他源码 UI**：补齐 30 条跨行拼接的 BepInEx 设置说明与整句帮助、MenuCatalog 座舱菜单（含循环值/状态模板）、WMC/OPS 面板与提示、战区规则/学说、战争焦点树缺失标题与说明、启动自检文案以及 Rh68/Cb43/Skylark/Hx42/Nightjar/Sv78 机载显示等。
  - **模板清理**：新增通配模板经归并后无前缀 `{*}` 模板保持当时上限 **60** 条（第二轮因 CAP 播报改为 **64**，见下）；数字计数改用 `{#}` 参数模板，4 条过时新闻模板退休；片段经人工筛选（排除 `== OF `、`<< OTHER`、`== BLOCKED`、`==, ERR ` 等高风险短片段）。
  - **剩余范围**：本轮已覆盖 MfdStrings 长句与核心里程碑界面；`MfdStrings`/Hangar 中未命中的剩余字面量多为拼接碎片、单位、内部节点名与代号。BS 其他源码文件（如 MenuPrimitives、更多机载 HUD/座舱显示、Command/War 部分目录及资产驱动地图名）将在后续批次继续补齐；完整分析产物在工作区 `_records/bs_work/`。
- **BS 源码全量补译（第二轮：通讯播报与新增内容）**：以 0.3.0.1 源码 `assets/radio.bsa` 的 9 份 `.chatter` 与战区/指挥/事件相关代码为准，新增 **690 条** BS 词条（BS 词表 15,552 → **16,242**；现由 general 9,184 / scopes 6,247 / templates 644 / fragments 167 构成）。
  - **无线电通话脚本**：完整翻译 `allied` / `asks` / `awacs` / `command` / `enemy` / `ground` / `tower` / `wing` / `wing.ops` 共 184 句（177 条 `[*]` 与 7 条 exchange），为带令牌台词生成大小写两套模板；捕获值统一交给 `CaptureTranslator`（BRA / 钟点 / 跑道、型号 / 地名 / 标题等）。`BS:Row0/1/2` 三行各 193 条、内容同步，修复同一句在 Row0 有译而 Row1/2 漏译的问题。
  - **战斗播报与战况**：补齐 `OUR FRONT COMMAND LOST!`、`ENEMY FRONT COMMAND DOWN!`、`CAS ON STA`、`FIRES`、`NO KILLS`、`OUR SUPPLY CONVOY CUT ...`、`AWAY/RELEASE ...`、`IRM-S1 DEFEATED`、`CURRENCY DEVALUATION.` 等；新增 `KORSAR 1, 1X CAP ...` 等呼号开头的 CAP 起飞/就位无前缀模板（无前缀通配上限 60 → 64）、`WE LOST {who}'S COMMAND ...` 模板及 K. 多恩姓名映射。
  - **事件日志**：补齐 `BS:EvtLog` 的类别词（`KILL` / `INTCP` / `DEMO` / `CRASH` / `CAPT` / `NET` / `COMM` / `INFO`）、动词与名称（`shot down`、`was destroyed`、`sank`、`collapsed`、`VT-7 VAGRANT`、`MSV R9 STRATOLANCE LAUNCHER`、`TYPE-12 MBT` 等）并采用适配字格的短译文；配合代码侧逐字前缀回退。
  - **百科描述**：11 段新机体完整描述入表（`[BS:Text]` 精确键，复用已有主表分段译文并补齐后半），包括“阿德勒”、ADF-01 FALKEN、Raven、ADFX-02 Morgan、Shinden II、B-1B Lancer、巨型十发运输/炮艇机、Nosferatu、Super Mirage 4000、Rafale M 与 FA-36 衍生型。
  - **新地图/任务文本**：补齐 9 个 MissionTitle、27 条 MissionDescription 与 11 条 Text (TMP) 标题（Hollin、Kaizen、Hvitsund、Tassara、Ashkara、Marisol Islands、WARBOX、FUZZBALL、Prologue、The Tassara Job 等），沿用既有地图译名。
  - **挂载/分类标签**：补齐 `BS:Caption` 主弹舱与 J35 挂点、`BS:Name` / `BS:Title` 的 DASSAULT MIRAGE、J-35 Lansha 等，及 Request 状态、VFR 分类、4 CAS → Radar Station、vs J-35 等。
  - **剩余范围**：9 份无线电脚本与 MfdStrings 长句现已全部覆盖；仍待下一批的是其它**代码拼装**的战区/围城/联队临时播报、部分载具数值与资产驱动内容。
- **BS 环形菜单去槽位化与补译（第三轮）**：删除原 `[BS:Label1]…[BS:Label61]` 的 379 条槽位词条（139 条唯一原文），迁移/修正为 `[BS:RadialLabel]` 共享域 **271 条**；词表 28165 → **28138**（BS 16242 → **16215**；构成 general 9,235 / scopes 6,139 / templates 674 / fragments 167）。
  - **返回与确认**：补全 8 个分类的 `TO …` / `BACK TO …`，`CONFIRM JETTISON STORES`、`CONFIRM EJECT`、`CONFIRM STOP ENGINE`、`CLICK OR PRESS AGAIN NOW` 及按住/已待发/双击提示；`HOLDING …` / `ARMED …` / 键盘与手柄页脚虽当前 `FooterH=0` 不绘制，也已备好。
  - **动态计数与状态**：`N INB`、`N SEL`、`N MOD`、`N ON PYLONS`、`N IN RANGE`、`N EXT PYLONS`、`N REGIMENTS`、`TO: WINGMAN · N TGT`；载机舱槽位状态（`FWD READY` 等 4×11 组合与 `AWAY n.nK`）、`FUEL n.nT SLOTS n/8`、`WINCH:` 状态、电池 `BAT/HYB/CHG nn%`、`DIRCM OFF/COOL/LASE`、站名徽标 `BOMB ×N` 等（源码 `×` 与数字之间无空格），以及载机舱/无人机/相机等 20 余条动态屏蔽原因。
  - **编队与术语**：22 种编队名的菜单截断与胶囊（含 `STAGGERED TRA…`、`STA TRAI`）全部中文化；修正 `SPIKE` 尖峰 → 雷达锁定、`STA` 站 → 武器站、`HOVER O…` → 悬停关、`PAYLOAD · STORES & BAYS` → 挂载 · 外挂与弹舱，并统一 `PLAY`→播放、`MOVE`→收放中、`CANCEL`→抵消、`SOLO`→单炮、`BAIL`→弹射、`TRAIL`→纵队、`WALL`→墙形队、`CARD`→卡片队；补电台徽标/状态与 `AT: MARK MK1` / `AT: HUD TGT` 等。
  - **保留**：`LO`（排除名单）、`AESA`（缩写口径）、`T1…T16`（模板槽 ID）、`Q#`/`×#`（货舱紧凑计数）仍按原样；`BS:LabelN` 也被单位控制径向菜单使用，共享回落同样生效，本轮未改其原有未覆盖范围。
- **Project Nucleus 1.0.3 地图浮层补译**：按公开源码 `Components/DirectorMapOverlay.cs`、`Pure/Logistics/LogisticsMapText.cs`、`Pure/Diagnostics/DirectorExplain.cs` 补入编组 / 拒绝 / 等待状态、任务角色、优先级与 OPEN / ASSIGNED、基地防空 / 抢修 / 守备 / 陆运补给、EN ROUTE / DROPPING 等交付状态，以及 `AD` / 压力 / 设施名与多行标签模板；同时覆盖尚未出现的 CAPTURE、PATROL、HVT-INTERCEPT 等任务标签。
- **J-20S Weilong 1.3.2 补充**：新增的“内侧 / 外侧吊舱 • 内置 / 舱门”挂点、`Low visibility • Unmarked` 涂装标签，以及不带度符号的新版俯仰 / 坡度动态读数（`P +1   B 0` → `俯仰 +1  坡度 0`）。
- **FB-22 Strike Raptor / RAH-72 Knockout / C-31F ERS 补译**：补入 FB-22 HUD 的发动机 / 供电、挂载页与弹舱门状态、告警、燃油流量与推力单位、TVC / SIT / SYS 等标签；RAH-72 启动自检的旋翼轴 / ELINT 行与口号；Harpy Landing ERS 的捕获半径、引导、自动着陆与速度提示。`FB-22 Strike Raptor`、`AGM-122 Sidearm`、`Erusea Desert Prototype Camo` 增加无作用域完整名称，供出售标签、击杀播报与文本控件复用。`MWS` / `RWR` / `SMD` / `EXCM` 等缩略语按既有 HUD 口径保留英文。
- **BS:HUD 误译修正（源码核对）**：`CM` 厘米 → `CM`（对抗措施站占位标签，字格放不下中文）；`FLR` 照明 → `干扰弹`；`CHF` 箔条 → `干扰弹`；`PITBULL -` 不死鸟 → `主动弹开机 -`（ARH 主动雷达弹开机呼号）；`SAM` 萨姆 → `SAM`、`SAM ENV x` 萨姆包线 → `SAM 包线 x`；`TTI` 命中 → `TTI`（命中时间，保留缩写）；`SKYWELL` 天井 → `SKYWELL`；同时把残留的 `SKYWY`、`TTC`、`[BS:FlightLabel_0]TTI`、`[BS:Text]TTI` 统一为对应英文缩写，并新增运行期真实呼号模板 `~PITBULL. {*} ACTIVE` → `主动弹开机。{0} 已激活`。证据见 `src/Features/Cockpit/Domain/HudFlightModels.cs`、`Presentation/Scope/Pages/ShotPage.cs`、`Domain/WaypointCue.cs`。
- **小 mod 补译（run-169：新 Boss 与 Eroge 武器代号）**：以 2027-01-01 01:03 运行快照（BS 未安装的小 mod 模式）为准，补入 8 个 Ace Combat 系 Boss 插件（ACBOSS 目录 7 个 DLL）的 **17 条完整 `UnitDescription`**（同时登记同文裸键）与 **36 个完整/常用 `UnitName`**（另覆盖 `[Unit]` / `[Boss]` / `[BOSS]` / `[IV Black]` 等角色标签及拆分片段），并对 20 个 Eroge 新武器代号按既有“纯代号保留原文”决定登记同文条目（含 `GBU-53/B SDB II` 的斜杠拆分片段，以及 `PGM 500` / `PGM 2000` / `SGM 2000` 预防性显示名）。覆盖插件：ACI Arsenal Bird 1.1.8、ACI Alicorn 1.1.8、AC7 International Space Elevator (ISEV) 1.1.8、AC8 Land Battleship (Balios Boss & Tarpan Unit) 1.0.2、Aerial Fleet IV (Black) Phased Boss Cruisers 1.1.8、Excalibur IV (Black) Superweapon Boss 1.1.8、MOD_SOLG Strategic Orbital Linear Gun 1.1.8、Stonehenge Turret Network (MS04) Boss 1.1.8。词表 28138 → **28315**（默认词表 11923 → **12100**，BS 16215 不变；共增 177 条，均为数据改动，`F11` 热重载即可）。
  - **新 Boss 名称**：`Stonehenge` → 巨石阵、`Excalibur` → 王者之剑、`Alicorn` → 天角兽、`Arsenal Bird` → 军械鸟、`International Space Elevator (ISEV)` → 国际太空电梯（ISEV）、`Tarpan / Balios Land Battleship` → 塔潘 / 巴利奥斯陆上战列舰、`SOLG` → SOLG、`Aerial Fleet Subsystem` → 空中舰队子系统、`SOLG Subsystem` → SOLG 子系统；`IV Black` 系统一为 `[IV·黑]`，角色标签为 `[单位]` / `[首领]`（`Black` / `Boss` / `BOSS` / `Unit` 只登记 `[UnitName]`，不建裸键）。
  - **范围与说明**：完整名与角色后缀基于 ACI / AC7 / AC8 Boss DLL 字符串核对；快照中的 54 条描述片段是整段未命中时切片产生的记录，完整描述键入表后整段直接命中、不再切片，故不另登记片段键。新 Boss mod 的任务简报/战斗播报等触发式文本、Eroge 新武器在历史批次之外的界面，留待后续运行快照核对。
- **小 mod 补译（run-170：MH-60L 1.0.1 / Project Nucleus 1.0.4 / 机库短代号）**：以 2027-01-01 15:13 运行快照（BS 未安装的小 mod 模式）为准，新增 **129 条**；词表 28315 → **28444**（默认词表 12100 → **12229**，BS 16215 不变；纯数据改动，`F11` 热重载即可）。
  - **MH-60L 1.0.1**：`MH-60L Black Hawk` → `MH-60L 黑鹰`（`AircraftName` / `Text (TMP)` / `sellLabel` / `KillFeed` / `UnitName`，以及 `[BootTitle]MH_60L_BLACK_HAWK`）；涂装 `Night Stalkers black` → `夜行者黑色`、`Army green` → `陆军绿`。`[HardpointSetName]` / `[Item Label]` / `[Label]` 补入 `Cabin Front`→`前舱`、`Cabin Rear`→`后舱`、`Left / Right Door Gun`→`左 / 右舱门机枪`、`Fast Ropes`→`索降绳`、`Door Team` / `Left` / `Right`→`舱门小组` / `左 / 右舱门小组`、`7.62mm M134 Minigun`→`7.62mm M134 转管机枪`（锁定版 `7.62mm M134 转管机枪，锁定`）、`Jammer Turrets`→`干扰转塔`；`CIRCM` 按专有缩写保留原文。补入 **6 条完整描述**（`[Description]` / `[UnitDescription]` / 裸键）与 **33 条 `[ActionReportText]`**（机降、索降、悬停、舱门机枪等提示），并加 `~Too high for the ropes: below {#} m` 动态模板；`Door Team, 1 man` / `2 men` / `3 men` 作为完整条目（`舱门小组，1 人` 等），避免运行时按逗号切片后误记漏译。
  - **机库短代号**：按既有“选择格保留短代号”口径补 `[Label]` / `[Text (TMP)]` 同文条目：`MH-60L`、`F-16XL`、`JAS`、`Mirage`、`J-16`、`Su-47`、`J-20S`、`J-20A`、`FB-22`、`XFA-27`、`ADF-11F`、`J-35`、`J-36`（`J-35` / `J-36` 原有 `[Label]`，本次补 `[Text (TMP)]`）。
  - **Project Nucleus 1.0.4 / 基础游戏**：按 `Pure/Logistics/LogisticsMapText.cs` 与 `LogisticsNeedKind.AdOutpost` 补入防空前哨动态标签模板：`~AdOutpost {#} OPEN` → `防空前哨 {#} 待接`、`~AdOutpost {#} ASSIGNED` → `防空前哨 {#} 已分配`，以及 `EN ROUTE` / `DROPPING` 与其 `{#}/{#}` 变体。基础游戏 `[EWValueText]` 的 `NO JAMMER` 原先只登记在 BS 专用词表中；本轮补默认裸键 `无干扰机`，BS 未加载时也能命中。
  - **噪声收敛**：`FactionFunds` 加入排除作用域，`$-222.3m` 之类的动态负资金数值不再记入漏译；其余测试/占位/玩家名/HUD 代号维持原处理。
- **适配列表**：README 加入 Project Nucleus 1.0.3、J-20S Weilong 版本更新至 1.3.2，并按实际 DLL 补入 ACOBOSS 的 7 个 DLL（共 55 → 62 个 mod）；统计同步为 28315 / 12100 / 16215。
- **适配列表（run-170）**：README 新增 MH-60L 1.0.1，并将 ACOBOSS 按实际 7 个 DLL 归并（最终共 **63 个**内容 mod）；J-20S Weilong 更新至 **1.3.13**，Project Nucleus 更新至 **1.0.4**；统计同步为 28444 / 12229 / 16215。

### 说明

- NOInfantry 0.9.37 / BattleSpace 0.14.1 源码取自本地 `NOInfantry-0.9.37-Source`（游戏 0.35.4 实测环境，DLL 自报版本 `NO Infantry 0.9.37` / `NOInfantry: BattleSpace 0.14.1`）；仅作 `_records/` 下的取证材料。NOInfantry 与 BattleSpace 共用 `data/mods/noinfantry/` 独立目录（检测到 NOInfantry 实际加载即自动启用），不再作为基础表；BattleSpace 自绘 HUD 的 IMGUI 文本使用独立 `NOI:IMGUI` 作用域，与 TMP 的 `Legend` / `Key legend` / `Condition` 等节点作用域分开。本轮含代码改动（IMGUI 支持与单字符键帽守卫、中文字体回退、独立 mod 自动检测、F11 手动开关移除、排除名单例外、无头模板索引），需覆盖 DLL 后重启游戏。
- Project Nucleus 源码：<https://github.com/croezus/nucleus>（MIT）；BS 源码：<https://github.com/GrabowMar/Boscali-Summer>（MIT，tag `v0.3.0.1`，commit `d5db6e6`）。源码仅留作 `_records/` 下的取证材料，不入仓库。
- BS 0.3.0.1 `src/Core/Ui/MfdStrings.cs` 的 95 条长句、`assets/radio.bsa` 的 9 份无线电通话脚本（184 句）与交互环形菜单（`MenuCatalog` / `MenuPainter` / `MenuPrimitives` 的可见路径）均已覆盖；本次运行快照中 5 条环形菜单漏译（`BAIL`、`HOLD OR CLICK TWICE`、`CONFIRM JETTISON STORES`、`CLICK OR PRESS AGAIN NOW`、`TO FLIGHT`）全部命中。交互菜单剩余的 `LO`/`AESA`/`T1…T16`/`Q#`/`×#` 为有意保留的缩写或紧凑状态码；BS 其余代码拼装的战区/围城/联队临时播报、更多机载座舱显示、Command/War 部分目录与资产驱动地图名等仍按批次继续补齐。
- run-169 小 mod 轮次仅改词表，无代码改动，按 `F11` 热重载即可。该轮日志中的非汉化 mod 警告（Blueprinter / Aryx 的资源匹配与机体缺失、HarmonyX 对可选目标 `NuclearReplay` / `NO_OPT` / `AeroPart` 字段的探测等）只作分析，不在修复范围；BS 未安装时的 `HudBus` 可选钩子探测已在后续「BS 未加载时不启用其翻译与逻辑」一条中收敛。

## [2.5.9] — 2026-12-30

补译 2026-12-30 的 mod 更新（新机体 / 武器 / 涂装 / HUD 与新 mod J-20S Weilong），新增运行期日志开关并修复 J-20S WSO 模块图标错位；词表 23978 → **24946**（默认词表 11776，BS 大修词条 13170）。

### 修复【代码】

- **J-20S WSO 模块图标错位**：信息卡布局稳定器把“有图标、无六格参数表”的模块卡误判为“无武器”，将描述拉成全宽并装入滚动视口，把 WSO 模块图标挤到描述下方。现改为只有图像区隐藏才进入无武器布局，图标型模块卡保留原生布局并重置旧几何；覆盖 DLL 后需重启游戏。
- **运行期日志总开关与分级开关**：新增 `Diagnostics.RuntimeLogging`（默认关，可 F11 诊断页切换并持久化）；启动阶段（插件 Awake、异步字体预热/覆盖）日志始终保留，启动完成后的 Info/Warn/Error、`Debug` 与 `[信息卡·表格]` 明细仅在总开关打开时输出；F11 打开 `VerboseLogging` / `InfoCardLayoutLog` 会自动开启总开关。覆盖 DLL 后需重启游戏。

### 数据

- **mod 更新补译（+581 条）**：新增 F-16XL Strike Viper、Saab JAS 39E Gripen、Dassault Mirage 4000、J-16 Strike Flanker、Su-47 Berkut、FB-22 Strike Raptor 等机体的百科描述、挂点、涂装、预备机提示；同步 F-15EX/MTD、F-35C、CFA-44、X-02S、Aerial Fleet、ASF-X、XFA-27、XFA-33B、Su-57、Su-33M、Rafale M、C-31F 等更新词条；新增 KLJ-7A / WS-15 / F-16XL / J-16 等 HUD 字段与动态 EGT 模板。
- **补充漏译（+31 条）**：Mirage 4000 副油箱 / DEFA 554 机炮、GSh-6-23M、空中舰队旗舰描述、10 项新涂装与加油 / 挂载附件名。
- **桌面快照补译 + 键位重绑 / 漏译收尾（+309 条）**：多型副油箱 / 托盘投放说明、EA-36 电子战吊舱、ADFX-02 / FS-41 武器说明、大批涂装名、J-35 / J-36 名称与挂点、俯仰 / 坡度读数、22 条键位重绑提示、InputGridLabel、J-35 稳定性辅助等；并回填 65 条同文异域复用。
- **J-20S Weilong 1.2.6 补译（+47 条）**：机体名称、百科与 WSO 模块说明、挂点、涂装、AI WSO、HUD 供电 / 受油 / 状态标签，以及 Helion 航母、高海拔直升机与 F-99 弹舱油箱提示；修正 `Tandem-seat` 为“串列双座”，并去掉 `Mighty Dragon` 等括号内昵称片段多余的前导逗号。
- **词表** 23978 → **24946**（默认词表 11776，BS 大修词条 13170）。
- **适配列表**：README 收录全部已适配的 54 个 mod（名称 + 版本两列，按首字母排序；不列目录或 DLL 路径）；新增 J-20S Weilong 1.2.6；同步 Eroge Weapon Pack 0.3.6.1、Eroge J-20A Weilong 0.1.3（插件显示 J-20B）、Eroge Naval Collection 0.2.0（插件自报 0.1.76）；Harpy Landing ERS 属 C-31F Heavy Transport 附带组件，不单独列为 mod。

### 说明

- 本轮包含代码改动，请覆盖 DLL 后**重启游戏**；仅数据更新可按 `F11` 热重载。
- 大修 mod 的汉化默认关闭；启动完成后默认只保留启动日志，运行期日志默认不输出（F11 → 诊断页开启）。
- 仅单人游戏使用

## [2.5.8] — 2026-12-26

适配 Boscali Summer 0.3.0.1 重写后的出击页面：BS 已加载时跳过本插件对**原版出击页**的 UI 修复，
避免与 BS 的新布局冲突；补译 BS 新出击页、新机体/装备与调校等首批词条，
词表 21410 → **23978**（净增 2568；其中 BS 大修词条 13171；关闭 BS 汉化时实载 10807）。

### 修复【代码】

- **BS 加载时原版出击页 UI 修复冲突**：BS 0.3.0.1 以 `BS_Hangar` 重写出击页，仍复用原版
  `AircraftSelectionMenu` 组件；本插件针对原版信息卡（`WeaponInfoCardPatches` /
  `WeaponInfoCardStabilizer`）、挂架下拉（`PylonDropdownPatches`）与弹出列表
  （`PylonDropdownPopupPatches`）的布局补丁会在 BS 克隆页上继续改布局。
  新增 `BoscaliUiCompat`：以 `LargeMods.BoscaliSummer.Installed` 为判据，**BS 加载后跳过这些
  原版 UI 修复**，布局交由 BS 自管，只保留文本翻译；未装 BS 时原版修复照常生效。
  覆盖 DLL 后需重启游戏。

### 数据

- **BS 0.3.0.1 补译（+2452 条，七批）**：新出击页/设置/载具配置界面（`BS:Title`、`BS:Label`、
  `BS:Text`、`Title`、`Label`、`Caption`、`Name`、`Text` 等），新机体/装备名称
  （`CH-56 Condor`、`RH-68 Sparrowhawk`、`FS-76 Black Kite`、`HX-42 Lingfeng`、
  `VX-77 Stargazer`、`CB-43 Petrel` 等）、挂点、调校部件与涂装名；旧 BS 词表中语境一致的
  译文按 scope 自动复用。第二批（+218 条）补入用户实机运行后仍可见的战地服务台、阵营面板、
  空中/地面编组、天气/网络/太空行动说明、动态对比（`Delta` 模板）与机体事实栏。新增词条
  全部归 `data/mods/boscali/`，关闭 BS 汉化时整目录不载入。第三批（+790 条）复用旧 BS
  战地手记/事件简报中已有且语境一致的译文，并补译阵营事件简报、空中编队/工厂动态模板、
  战地手记 UI、新武器名称与引导页残留。第四批（+285 条）补齐新机体百科全文与分段
  （Shuriken 倾转旋翼、CH-56 天空吊车、哥伦比亚隐身战机、VX-77 炮艇机、Manta-BWB 轰炸机、
  核动力重型机等）、新机体挂点/Caption 中英文残留、涂装/事实栏/对比项。第五批（+120 条）
  修复百科正文实际经 `Text`/`BS:Text` 作用域渲染而此前译键只落在 `Description` 的“已译未
  载入”问题，补齐 RH-68/SV-78 等新机体百科全文、战地手记长文与`报告代号`、说明字段。
  第六批（+305 条）补齐新武器/吊舱提示条（Description / UnitDescription / Text 三域）：
  Glaive 巡飞弹、XQ-58V Remora、MQ-14 Saker、Sloplent、CIWS 炮塔、DRFM 诱饵、副油箱、
  70 mm 箭霰弹炮荚、石墨云撒布器、温压弹、多孔径瞄准吊舱、冲压涡轮、Fenrir 滑翔翼、
  钻地弹等全文；并补战地指挥条、DEFCON/搜救播报、挂架分类与工厂动态读数。第七批（+47 条）
  补齐新增 KF-21 猎鹰（涂装/挂点/百科/M61A2 火神炮）、MC-260 奇美拉新设计说明与
  军械/涂装名称中的可读代号；同时把 KF-21、MC-260 与相关通用涂装/挂点/军械词条从
  `data/mods/boscali/` 迁入默认词表，未安装 BS 时也能正常载入。
- **杂项词条（+116 条）**：ADF-11F 渡鸦/武器无人机、OA-27 骑士、Aryx RAH-72 击倒者及
  设计沿革、KF-21 各涂装、HUD 燃油/干扰弹模板；Eroge Weapon Pack 多型钻地弹共用的
  `Bunker buster. Delayed fuze for hardened shelters and underground hangars.`（钻地弹/
  加固机堡与地下机库延时引信）、内置 R-77-1 说明与 `Source` 署名。
- **说明**：启动/自检屏等非文案项仍按快照后续补；纯代号、
  内部 ID 与按键绑定按约定保留原文。
- **适配列表同步**：README 已适配 mod 表按实际 DLL/安装包归类——KF-21 Boramae、AGM84H、
  PL-10/15/16E/17E、Shahed136、YJ-18、YJ20ASBM、Eroge Weapon Pack Additional Missiles
  等子插件统一归入 `Eroge Weapon Pack`（实际 DLL `ErogeWeaponPack_v0.3.3.1.dll`）一行；
  同步更新 F-4E Phantom II（1.5.0）与 JF-17 Thunder（0.35 Compat 1.21.6）当前版本。

## [2.5.7] — 2026-12-21

补译新 mod 更新带来的新机体与武器文本，并让机库下方选择列表只显示原厂短代号
（顶部大标题仍为完整中文名）；词表 21145 → **21410**（新增 265 条）。
本轮无代码逻辑改动，只改词表与 README；`F11` 热重载词表即可。

### 数据

- **新机体 / 新 mod 更新补译（+204 条）**：`UL-2 空袭者`、`Ka-50III 黑鲨`、`F-4 鬼怪`、
  `MiG-29 支点`、`MiG-29SMT`、`P220 报春花`、`FS-85C 公牛鲨`、`Su-30VXN 甘狄拔` 的
  机体说明、挂点与涂装名、HUD 及任务相关文本；补全 `Description` / `UnitDescription` 整段
  与新挂载标签。
- **新武器与分类补译（+61 条）**：新增 AGR-18/24 空空型、`硫磺石`、`黛利拉`、`怪蛇-5`、
  `德比`、`米卡-EM` 等名称；补入 39 条描述短句及 7 条整段说明（红外、主动/半主动雷达、
  反辐射、滑翔炸弹、空射核巡航导弹等）；`ARH AAM`、`SARH AAM`、`Weapon Category` 等新标签。
  纯代号及开发中挂载 ID（`AAM-3`、`GBU-53`、`GBU-54B LJDAM`、`Kh-58UShK`、`LD-10` 等）保留原文。
- **机库列表只显示短代号**：选择格 `Text (TMP)` / `Label` 中 `Ka50III` 保持 `Ka50III`、
  `Rafale M` 保持 `Rafale M`；`F-15EX/MTD` 不做改动，所有机型保留完整改型编号。
  顶部 `AircraftName` 保持完整中文译文（`CI-22 蟋蟀`、`FS-41 日蚀`、`达索阵风 M` 等），
  `UnitName` 等其他完整名称显示不受影响。
- README 统计同步：词表 21410、默认实载 10640、作用域词条 4013、裸键 6062。

### 说明

- 本轮仅词表与文档改动；发布包中的 DLL 版本号递增至 2.5.7，玩法行为与上一版一致。
- 开发中的新武器只翻译可读名称与描述；纯代号、挂载内部 ID 及测试噪声不造译文。

## [2.5.6] — 2026-12-20

支持 Eroge Weapon Pack 0.3.0 的分类/搜索挂架菜单：分类弹窗复用原版加宽与滚轮，修复子菜单数量行宽度；
统一弹窗条目字号；武器信息卡数值区按当前武器实测收窄到约 1/3。补入 Eroge 分类、JF-17 雷电、
Inverno 新地图与 Palace Arrest 任务等词条，词表 20671 → **21145**（新增 474 条）。

### 修复【代码】

- **Eroge 分类弹窗宽度修复失效**：Eroge 武器包在 `TMP_Dropdown.Show` 前缀用动态新建的
  `CategoryPopup : TMP_Dropdown` 替代原版武器下拉；它不经过 `WeaponSelector.PopulateOptions`，
  不在 `_tracked` 登记表里，旧的 Show 后处理会直接早退。现在按类型/对象名及“父节点 = 已登记原版
  下拉 template 的父节点”识别分类弹窗，复用同一套加宽、画布钳制与滚轮驱动；克隆模板的滚动条
  方向也规范化为 BottomToTop。仅影响挂架武器下拉，不误伤其它 `TMP_Dropdown`。
- **分类列表含中文与纯拉丁条目字号不一**：原版 `Item Label` 开着 TMP 自动字号，纯拉丁条目保持
  最大 18.8，含中文条目被逐条缩到更小，同一行的拉丁前缀明显小于纯拉丁行。现在在 Show 后关闭
  逐条自动字号，所有条目标签固定为模板最大字号；宽度仍按 `fontSizeMax` 度量，长中文条目不截断。
  原版下拉与 Eroge 分类列表共用该规则。
- **信息卡数值列表被历史武器撑到近一半宽**：`WeaponInfoCardTable` 的列距 `colC` 按实例单调冻结，
  一旦某把左列超长武器把它顶到 224，切回普通武器后参数区仍占去描述空间近一半。现在 `colC` 改为
  按当前武器实测（116~224 限幅），普通武器回到 120~131，数值区收窄到约 1/3 文案宽度；只有当前
  武器确实需要时才临时变宽，不会残留到下一把武器。

### 数据

- **Eroge 分类菜单（+36 条）**：根级 `Type to search`、`Guns & Cannons`、`IR AAM`、`Radar AAM`、
  `AGM`、`SEAD`、`Rockets`、`Bombs`、`Pods & Equipment`、`Other` 等中文标签及次级分类；补
  `Type a name`、数量子菜单的描述。`IRM-S2`、`PL-10`、`AIM-9X`、`LS-6 250`、`SPICE 250` 等
  无专名的纯代号保持原文；新增通用尾缀片段 `<< >`，使 `AIM-9X >`、`IRM-S2 >`、`AGR-37 Jester >`
  等可展开标签自动跟随基础词条翻译。
- **JF-17 与 Eroge 0.3.0 补译（+163 条）**：`JF-17 雷电`、`JF-17 标准型`、`翼根挂架`、`1000L 副油箱`、
  `KG600 电子战吊舱` 等；新增武器说明（AIM-120 系列、R-27/PL/KAB/Kh 系列、Spike、GB6A/B 等）与
  主动/半主动雷达、红外、反辐射、激光制导、滑翔炸弹逐句描述和整段说明。
- **Inverno 新地图与任务词表（+197 条）**：Inverno Highlands、Supremacy、Permafrost、Cold Front
  任务名；33 个空军基地/跑道名；FS-41 日蚀、MC-260 奇美拉、半影级航母、P-1112 艾盖翁介绍；主菜单/
  编辑器可见的舰船、武器、场景与内建地图条目。
- **Palace Arrest / Baftan Dam 任务（+80 条）**：任务 16 标题“16. 王宫抓捕”、Crown Vantage
  （皇冠景台）、两个任务说明全文、HQ 无线电与着陆教程逐句、5 个任务目标及目标信息。
- **杂项**：`Arleigh Burke Flight IIA` → `阿利·伯克级 IIA 批次驱逐舰`（Flight 为舰艇建造批次）；
  删除裸键 `M → 弹重`（会按大小写不敏感误伤 `R[590m]` 高度读数），保留 `[rcs_value]M` 作用域键；
  README 统计同步：词表 21145、默认实载 10375、作用域词条 4011（未归类作用域 656）、裸键 5799。

### 说明

- 本轮包含代码改动，须重启游戏加载新 DLL；仅数据覆盖也可 `F11` 热重载。
- 本轮仍只处理可读展示文本；`bomb_500_internal`、`AAM4x8`、`shelter1_21`、`Airbase2` 等内部
  prefab / 对象 ID 未造译文；`AllocationReadout` 的负数金额按纯数值放过。

## [2.5.5] — 2026-12-19

补全 Su-57 Felon 与 Ace Combat 系列等新加入 mod 的机体/武器说明、涂装与中队名、挂点及 HUD 标签，
并以动态模板覆盖飞行读数；词表 19460 → **20671**（新增 1211 条）。

### 数据

- **Su-57 Felon 与新 HUD 词表（+365 条）**：Su-57 机体名/简介/挂点/涂装/启动文本；新一轮 Aryx
  Naval/Weaponry、MC-260 相关单位与货物/启动文本；B-1B、F-35C、C-75 等 HUD 与启动标签；
  `AFTERBURNER`→加力、`MIL`→军用推力；`Hdr_Flight` 读数按既有口径译作「马赫 … 雷达高度」。
- **Ace Combat 系列新 mod（+846 条）**：补 CFA-44/CFA-44E Nosferatu、X-02S Strike Wyvern、
  ADF-01 FALKEN、ADFX-02 Morgan、ADA-01B ADLER、ASF-X Shinden II、XFA-33B Fenrir、EA-36、
  C-31F Heavy Transport、P-1112/1113/1114 Aerial Fleet 等的描述整段/片段、挂点与武器标签、
  涂装/中队名及 HUD 静态文本。480 条唯一原文由 6 组翻译展开为 699 条词条，复用既有中文 124 条，
  补整段 6 条，并补 `AESA RADAR + RWR` 等标签。
- **动态 HUD 模板**：新增/调整 `AuxData`、`S3Txt`、`HdrFlight`、`RTitle`、`CtrFuelEng`、`FuelNum`
  等参数模板，覆盖速度/马赫/航向/高度/迎角/过载/EGT/RPM/总重等逐帧变化读数，避免每次飞行
  都新增上千条漏译。
- **混合 HUD 句修复**：`Taxi to Runway 32 509m` → 「滑行至 32 号跑道 509m」；
  `Vectoring Mode set to ShortTakeoff` → 「矢量推进模式 设为 短距起飞」；
  补齐 `Special (NASA ACTIVE)` → 「特别涂装 (NASA 现役)」等涂装/中队名。
- README 统计同步：词表 20671、默认实载 9901、作用域词条 3976、未归类作用域 656。

### 说明

- 本轮仅有 `data/` 与 README 改动，无代码改动；覆盖词表后可用 `F11` 热重载或重启生效。

## [2.5.4] — 2026-12-19

补全 0.35 模组更新后的新舰船/导弹词条与装备选择界面作用域，修复信息卡从无武器简介切到有武器卡片后
描述偏右的问题；词表 18880 → **19460**。

### 修复【代码】

- **无武器简介 → 有武器卡片切换后描述偏右。** `FitDescription` 同时修改描述的 `anchoredPosition.x`
  与宽度，但旧的 `deltaLocal` 只按 `(目标左缘 - 当前左缘)/scale` 计算，没有考虑中心 pivot（0.5）
  在宽度变化时对左缘的影响：宽度从 `730→592` 会自己右移约 `(730-592)/2×scale ≈ 102px`，
  实机日志因此出现“目标左缘 1239、下一次实测 1342”。现在改用当前实际 `rect.width` 与
  `anchoredPosition.x` 为基准，并将 `pivot.x × (newWidth - actualWidth)` 并入位置修正，
  左缘一次落到目标；武器之间切换因宽度变化小通常不明显，从全宽简介切入窄卡片时最明显。

### 数据

- **新/更新 mod 词条 453 条**：补 Eroge Naval Collection 0.1.76 的 84 艘舰船描述（整段 + 分段）、
  68 个舰船/武器 `UnitName`、44 个 `WeaponStation*_name`；PL-10/15/16E/17E、YJ-19/YJ-20A、
  Shahed-136、AGM-84H、P-270、P-500 等 29 条武器说明；Pylon 挂点标签、火警提示与相关条目。
- **装备选择界面作用域补齐 127 条**：出击/装备卡读取的是 `[Description]` 与 `[Item Label]`，
  而此前多数译文只填在百科的 `[UnitDescription]`。本次把 100 条 `Description` 按同文译文镜像补齐，
  另补 4 条新 `Description` 片段（ECM 吊舱 3 条、短距着陆助推器 1 条）、12 条整段 `Description`、
  9 条 `Item Label`（P-270、P-500、Stratus RS、PJ-10、XM-90 等）及 2 条 Label/Text 补译。
- 本轮 `untranslated` 中 7 条只剩 Lorem/错误堆栈等测试噪声；`Description` 作用域缺译已清零。

## [2.5.3] — 2026-12-19

热修复：修正 2.5.2 威胁告警锚点修复造成的向右漂移/顶到左上战报区，并补 Q-4D Hammerhead 等 29 条漏译。
词表 18851 → **18880**。

### 修复【代码】

- **威胁告警锚点改为一次性水平校正。** 2.5.2 在 `LateUpdate` 里每帧按 `textBounds` 计算越界量：
  HUD 会随头部/机动小幅左右移动，每次临时左偏都被补成永久右移；镜头切换等离屏瞬态下告警若到
  `x≈-1500, y≈-380`，还会算出 `dx=1519px` 的修正，把整列拖到屏幕中间并逐次右移。同时纵向
  校正会把多行栈推到左上角战报下面。
  现在只在告警栈**首次稳定可见**时（至少一半高度在屏幕内、横向未远离屏幕）以 `margin + 24px`
  为目标做**一次**水平平移并记录基线；之后不再逐帧追逐 HUD 的屏幕漂移。仅当游戏重新
  `PlaceThreatList` 把 `threatStackRoot.localPosition` 归位、或分辨率变化时才重新评估；垂直位置
  保持原版锚点，离屏瞬态直接忽略。

### 数据

- **Q-4D 锤头 8 条**：`Description` 整段与 3 个拆分片段；`Inner Weapon Bay` → 内侧武器舱、
  `Outer Weapon Bay` → 外侧武器舱；`AircraftName` / `sellLabel` → Q-4D 锤头。
- **涂装名 14 条**：`Maritime Splinter`、`Cerulean Special`、`Red-Tail Ace`、`Black-White Tail`、
  `Test Aggressor`、`Shadow Tiger`、`Cobalt Tiger`、`Crimson Wave`、`Gold-Tip Low-Vis`、
  `Arctic White Tiger`、`PLAN Blue Shark`、`Tropical Ace`、`Have Glass V` 等（同时覆盖
  `Item Label` / `Label` 作用域）。
- **其他 7 条**：`^Hexhound SAM/GMG`、`^Small Munitions Pallet` 的 Label；`MRAP`、`REV`、
  `SPAAG`、`NOT LASED` 的 TargetInfo/TargetCode/HintText。

## [2.5.2] — 2026-12-19

修复武器信息卡在「无武器机体简介 ↔ 有武器参数区」切换时的错位，并补录 F-15EX/MTD 等 132 条漏译；
词表 18719 → **18851**。

### 修复【代码】

- **武器信息卡描述错位（无武器全宽简介覆盖有武器参数区）。** 旧判定用当前帧的 `rect.width`
  猜「有没有武器」：`DisplayInfo` 切回武器时先 `SetActive(true)`，LayoutGroup 到下一帧才把宽度
  从 0 排回来，于是这一帧被误判为无武器，继续套用「描述居中全宽」的旧几何；而参数区已显示，
  长描述便横跨参数列。现改为按 `weaponImageArea` / `weaponInfoArea` 的 `activeInHierarchy`
  判定模式，几何宽度只作为布局就绪判据。
- **悬停切武器时补上 `DisplayInfo` 当帧重钉。** `DisplayInfo` 由悬停事件在
  `AircraftSelectionMenu.Update` 之外调用，且常发生在本帧 Update 之后，只靠逐帧回放会多留
  一帧旧模式几何。现在在 `WeaponInfoCardPatches` 的 `DisplayInfo` Postfix 中（表格化之后）
  直接 `Stabilize`；模式切换时 `ResetAll` 后先 `Canvas.ForceUpdateCanvases()` 再立即重钉，
  渲染前几何已跟上新模式。

### 数据

- **F-15EX/MTD 18 条**：机体百科整段与拆分片段；挂点 `CFT Belly Fwd/Aft`、`CFT Belly Mid`、
  `CFT Side`、`Wing Pylon Inner/Heavy/Outer`；涂装 `Osea`、`Sorcerer Team`、`Shadow Tiger`、
  `Pixy`、`Galm`。
- **武器/机体描述 114 条**：补 B-1B、C-75 墨卡托、Rafale M、F-35C、Su-33M 在武器卡片中使用的
  `Description` 全段与拆分片段（此前只补了百科 `UnitDescription`）；补 F-35C/Su-33M/C-75 的挂点
  与副油箱、C-75 货物与火箭挂架、1.1MW 高能激光与 AESA 雷达描述、27mm 机炮等标签。
- 机器可读说明：`Description` 词条是武器信息卡实际读取的作用域；`UnitDescription` 只覆盖百科。

## [2.5.1] — 2026-12-19

适配新更新并安装的 **Rockwell B-1B Lancer 1.1.1**，补录 63 条译文；词表 18656 → **18719**。

### 数据

- **新机型 B-1B Lancer**：`B-1B Lancer` → **B-1B 枪骑兵**，补全机体百科描述及长段拆分片段。
- **B-1B 座舱与挂载文本**：空对地激活、起落架 放下、电传飞控 开、前/中/复合/后弹舱、
  弹舱关闭、纯空对地、所有系统正常、副驾驶 VSD 总线同步、航电初始化、等待油门输入、
  无线电高度、过载、马赫、迎角、排气温度、喷口、燃油流量、加力、后掠等短状态及同步提示。
- 系统缩写/型号/数值读数保持英文（`RWR`、`MWS`、`ICAWS`、`IFF`、`EOTS`、`AESA`、`M88-1`、
  `GSH-6-23M`、`ZHUK-AE`、`OSF-IT` 等），玩家名与占位文本不收录。
- README 同步为 23 个已适配第三方 mod、Boscali Summer 0.3.0.0 首批 1313 条及当前词表统计。

## [2.5.0] — 2026-12-19

0.35 之后的缺陷修复轮，并开始适配更新到 **Boscali Summer 0.3.0** 的大修与多架新机体。
词表 17329 → **18656**（Boscali Summer 10770 条；关闭时 7886 条）。

### 修复【代码】

- **Physical3D 威胁告警列表屏幕越界（可选修复）。** 原版 `PhysicalThreatDisplayOverlay.PlaceThreatList()`
  把旧 HUD 的 `CombatHUD.ThreatListRect.rect.min` 当作 3D 告警栈锚点，只算一次且没有屏幕安全区；
  该旧 RectTransform 藏在 `HUDCanvas` 下，`HUDCanvas.localScale` 的序列化值为 0，导致
  `TransformPoint(rect.min)` 的矩形偏移被归零、告警塌到左下角原点并溢出屏幕。新增配置
  `[UI] FixPhysicalThreatAnchor`（默认 `true`，与其他界面修整开关同类；重启生效）：
  在 `LateUpdate` 后读取当前活跃告警文字的实际 `textBounds`，越过屏幕安全边距时沿相机
  右/上方向将 `threatStackRoot` 推回屏内。只改运行期 Transform，不改预制体；关闭后空转。
  用户已在 0.35 实机确认生效。
- **数值 SetText HUD 文本中英文闪烁。** 上版在数值 `SetText` 的 Postfix 里用 `text` getter
  读回 TMP 格式化结果，但 TMP 的 getter 会把 `m_IsTextBackingStringDirty` 清成 false，
  随后的 `text` setter 若发现译文与上次 `m_text` 相同就整段跳过，`m_inputSource` 留在英文
  backarray，下一帧又显示英文。现在读完 getter 后立刻恢复 dirty=true，确保 setter 接管并切回
  `TextString`；`NOZZLE 23°`、距离/告警等逐帧刷新不再闪烁。
- **`SetText(StringBuilder)` 清空时残留 m_text，导致旧预制体占位文字被自愈复活。**
  0.35 的 `PhysicalAircraftActions.OnEnable → SyncFromReport()` 用空 `StringBuilder` 清空
  预制体自带的示例文本，TMP 的这个重载只清 `m_TextBackingArray`、不清 `m_text`；空白文本巡检
  后又把残留中文当作“有中文却没画出来”，经 `RepairStuck` 的 `SetText 重灌` 把
  `Refueling from HLT Fuel Truck...` / `Rearming from HLT Munitions Truck...` 两行永久
  复活在屏幕上方。现在 `SetText(StringBuilder)` 的 Prefix/Postfix 通过 `__state` 同步
  `m_text`，空串也清为空，这条自愈不再误触。
- **作用域探针开关不持久化。** F11 里切换以前只改内存的 `ScopeProbe.Enabled`，不写回
  `[Diagnostics] ScopeProbe`；下次启动（或在窗口里重载词表）又被配置重置为开。现在切换即调用
  `ModSettings.PersistScopeProbe()` 写回配置，重载/重启都保持用户选择。

### 数据

- **0.35 小型更新补词 14 条**：新增输入方式选项（`HOTAS Input Method` → HOTAS 输入方式、
  `Raw Input` → 原始输入、`Restart Required` → 需要重启、重启生效提示），以及 HLT 教程句、
  残骸消失时间 `9–14 minutes` 等此前实机记录的真实漏译。
- **Boscali Summer 0.3.0 首批 1313 条。** 包括 `BS:Text` 178、`BS:Brief` 80、
  `BS:Title`/`BS:Name`/`BS:Sub` 等新指挥 MFD 标签、`BS:Label` 与日志标签、单位/编制名称；
  以及新机体/武器/弹药 `VS-4 云雀`、`MiG-31B 猎狐犬`、`SV-78 剪水鹱`、`F-35C 闪电II`、
  `Su-33M 侧卫-D`、`AM-40 天网`、`FAE-500 暴风`、`GBU-88 构造体`、`OBS-12 帷幕`、
  `Q-UGV-4 芬里尔`、`RK-6 拉西察`、`TW-7 沃洛特` 等的名称、完整百科与座舱自检/状态文本。
  本轮仍以玩家可见文本为主，剩余约 342 条多为 `BS:EvtLog` 逐字动画残片、内部 ID、
  按键名、纯型号与纯读数，下一轮继续筛选。

### 验证

- 词表合并口径 **18656 条**，`tools/check_data.py` 通过；合并时修正一处大小写重复键冲突：
  `[BS:Label]TRACK` 与 `[BS:Label]Track` 统一为「跟踪」。
- 发布前隐私审计清理了 3 条把运行期玩家昵称写进键/值的 `BS:Body` / `BS:EvtLog` / `BS:Msg`
  词条（玩家名不翻译、不收录）；发布包重新生成并审计。
- 0.35 小型更新后重新构建并实机加载：Harmony 8 个补丁类安装成功、0 失败；`Boscali Summer 0.3.0`
  已检测并开启，插件加载数正常；新词表与设置已同步运行目录。
- 本版仍为单人向非官方汉化；修改配置项后需重启游戏，热重载词表不重读配置。

## [2.4.0] — 2026-12-18

适配游戏 **0.35: Cold Front**（Unity 6 与新的物理 3D HUD），同时补上 Boscali Summer 的
电台消息与各轮实机漏译。词表 17106 → **17329**（Boscali Summer 9845 条；关闭时 7484 条）。

### 修复【代码】

- **Unity 6 构建通过。** 用 0.35 的 `Assembly-CSharp.dll` 等新程序集重编译，0 错误；旧式
  `enableWordWrapping` 属性目前仅有 8 条过时警告，仍可正常工作。插件在 0.35 实机正常加载，
  Harmony 7 个补丁类 0 失败。
- **0.35 TMP 新重载。** 新版本引入了 `TMP_Text.SetText(string)` 单参数重载，以及
  `SetText(string, float…)` 数值格式化重载。后者不经过 `text` setter、也不经过旧的
  `SetText(string, bool)`，直接写 `m_TextBackingArray`，因此整条翻译链被绕过且不进入漏译记录。
  现在补上 1 参字符串重载的 Prefix，并在所有数值重载最终汇入的 **8 个 float 公共实现**
  上挂 Postfix：先让 TMP 完成格式化，再读回最终文本按该控件的 scope 翻译并写回。
  这修复了 0.35 `PhysicalHUD` 的 `NOZZLE 23°` → **喷口 23°**、
  `Dustbowl Highway Strip 150m` → **沙暴公路简易跑道 150m** 等动态读数，也能处理
  带动态地名前缀的数值模板。
- **通配捕获段的句末标点。** `TextLocalizer` 捕获段两端的 `. ! ? , ;` 也按边界噪声剥离，
  译文回填时保留原标点；避免 `{*}` 把句号一起吃进地名查表导致整段仍为英文。

### 数据

- **Boscali Summer 电台/播报 21 条新模板**（模板 62 → 83）：`FRIENDLY/ENEMY BUILDUP/OFFENSIVE
  TARGETING {目标}.` 改为通配目标名（长石国际机场等任意地名可译）；补 `TOWER, FIELD IS OPEN.
  REPORT READY FOR TAXI.`、`SKYWATCH, MISSILE LAUNCH, YOUR {#} O'CLOCK`、`DEFEND, MISSILE`、
  `NAVY SHIP CAPTAIN / {舰名}`、`MAYDAY… ABANDONING SHIP.`、`COMMAND. ENEMY VESSEL SUNK,
  {舰名}.`、`SUPPLY CONVOY CUT BETWEEN {A} AND {B}.` 等。
- **0.35 更新界面。** 主菜单 `RECENTLY ADDED` 与全部英文更新条目、`Welcome to Nuclear Option
  Early Access 0.35!`、`InputManagerUpdateInfo/Header` 的引擎、输入系统与 mod 兼容提示、
  `Open Game Directory` / `Open Settings Menu` 等。新增通用模板 `Loading {*}.NAV file`
  处理启动时的动态地图文件名。
- **0.35 新增设置与 HUD。** Tacview 设置、各类 polling interval、录制高级遥测、自动开始录制、
  HMD 方位角/停靠角度、HUD/单位图标缩放；新 `BootText` 的独立短标签与状态句、
  `WPN SYSTEM`/`JAMMING SUITE`/`LSR DESIGNATOR`、发动机火警、失速/减总距/涡环警告、
  新挂点与弹舱标签（`左翼挂架`、`前/后炮塔`、`左/右弹舱`、`垂直弹舱`）、
  `UNEVEN BLOWN LIFT` → **吹气增升不均**、`REDUCE COLLECTIVE` → **减小总距**等。
- **0.35 新机体、地图与百科。** 按第三方汉化词表核对译名后补入 `Q-4D Hammerhead` → **Q-4D 锤头**、
  `C-75 Mercator` → **C-75 墨卡托** 及两者百科简介（含分段与全文）；`HLT CEV` →
  **HLT 战斗工程车**；大型飞机机库/小型与中型地下机库；`Inverno Highlands` →
  **因韦尔诺高地**，新任务名 `Cold Front` → **冷锋**、`Permafrost` → **永冻**、
  `Supremacy` → **制空权**、`Palace Arrest` → **皇宫逮捕**、`Deluge` → **洪灾**。

### 验证

- `tools/check_data.py`、`tools/check_untranslated.py` 通过；`missing.json` 38 条逐条复核后，
  唯一真实缺口 `HLT CEV` 已补，其余为玩家名、占位符、型号缩写、开发占位文本；
  `untranslated.json` 8 条全为测试/占位长文。
- 0.35 实机启动后 `词表已载入` 正常（本机未安装更新后的 Boscali Summer 本体，因此只载入
  原版/小 mod 词表；大修词表按未安装处理，开关开启且 mod 回归后可继续使用）。

## [2.3.0] — 2026-12-15

继续补齐 Boscali Summer 的实机漏译，同时修掉大修界面与自绘 HUD 的若干识别/翻译链路问题。
词表 15337 → **17106**（Boscali Summer 9824 条，关闭时实载 7282 条）。

### 修复【代码】

- **大修 mod 界面识别补全。** 大修界面有两套根节点：`Boscali*` 与 `NOAvionics*`；
  只认前者会让联队配置、航路、机库、飞行员、战区等整屏保持英文。现在根前缀可配多个，
  父链搜索深度 24 层；归属缓存的负结果在父节点变化/下一帧重新判定，避免动画期间尚未
  挂到 mod 根下的控件被永久判成「非 mod 文本」。
- **自绘 HUD 的逐字动画翻译。** 新增 `HudLineTranslator`，只在 `BS:HUD` 作用域内
  按固定前缀规则翻译 `VISOR SELF-TEST`、`WEAPON SAFETY LOCK`、`STABILITY ASSIST`、
  `NET SOLO`、`STORES … STN`、`FUEL`、`NAV` 等逐帧变化的动画行。修了两个路径问题：
  节点名直接是 `HUD` 时 `hudScope` 为 null 导致规则永远不执行；以及目标名已先被词表
  翻成中文、整行已含中文时不会再走 HUD 规则，导致 `OUR OFFENSIVE: 雷达站` 只翻一半。
- **控制台与环形菜单。** `BS:AvConsole WMC` 补 `WEAPONS` / `COMMS` / `WPN` / `COMM`；
  `SetCharArray` 从只认 HUD 标签池放宽到 mod 界面，并加入一次性重试队列，修复悬停菜单项
  要等约 1 秒兜底扫描才变中文的问题。用 `FlushPendingRelocalize` 队列替代每帧全内存
  `ScanScene`，同时启动时按帧预热 2000+ 个汉字到字体图集，降低首次出现的卡顿。
- **翻译热路径优化。** 翻译结果缓存提前到名单/术语/模板/作用域查询之前，并按 `(scope, text)`
  分桶，避免「缓存命中仍重跑一遍模板归一化」；纯数字/符号读数不入池。去掉每次
  `set_text` 一个 `Stopwatch` 对象的诊断分配，作用域归属判定对象改为原地复用。
  离线语料：热态 3.84 → 约 0.1 µs/次，分配 3123 → 0 B/次（首次遇到新文本有一次性填充成本）。
- **漏译记录与开关。** 已被 `HudLineTranslator` 成功翻译的 HUD 行不再写入 `missing.json`；
  开启「累积漏译」或清空漏译记录时同时清翻译缓存，避免缓存里的未译结果阻止重新记录。
  `IGS LOW` 的译文改为 `IGS低进近`，消除 HUD 格子宽度告警。

### 数据

- **任务模式描述 130 条**（`MissionDescription`，来自 `BoscaliSummer.dll`）：
  KING OF THE HILL / SLIPPERY SLOPE / NAVAL WAR / FUZZBALL / HEAVYWEIGHT / WARBOX 等。
- **战略指挥 / 战争内阁 / FOB 面板。** 资产与行动卡片、分支模块（地面站、
  跟踪阵列、发射综合设施、观察哨、特战激光照射、小队隐蔽、空中小组、打击小组…）、
  政治/经济/战争投入等说明文案；大批 `BS:LabelXX` / `BS:Row*` / `BS:Msg` 新编号变体。
- **预警机与塔台播报。** `BRA … KILOMETRES … METRES …` 参数化抬头，`NEW GROUP / PICTURE /
HOSTILE GROUP` 的大小写与状态变体，`SAM LAUNCH / DEFEND / MISSILE DEFEATED`，
  合同提示、`COMMAND COPIES`、友机损失、`TOWER, FIELD UNDER ATTACK…` 等。
  `FRIENDLY BUILDUP` 等短语的大小写、Row0/Row1/Row2 作用域变体一并补齐。
- **界面与设置文案。** 通讯/视角/防御页签的 `OPTICS`、`VISOR SCOPE`、`TERRAIN GRID`、
  `EMCON & LIGHTS`、`TURRET MANUAL`、`AIM THE TURRET YOURSELF`、`landing light`
  等标签及新编号变体；`InputGridLabel(Clone)` 按键名、`Content Text` 改键提示、
  `BuyText` 金额/资金；`[BS:Prompt]NO` 改为「否」，`ANSWER` 为「应答」。
- **字词修订**：`TWR` → 塔台（`T/W` 推力比保留）；`HOLD` 按作用域区分「按住 / 据守」。

### 工具

- `check_data.py` 检查通过（17106 条、14 个文件、布局一致）。
- 发布包脚本 `make_release_zip.py` 检查通过：无运行期记录/本机路径，版本号三处一致。

## [2.2.0] — 2026-12-13

把「大修 mod」从通用代码里彻底分离出去，并修掉一个一直存在的隐性缺陷：
**关掉 Boscali Summer 的汉化，其实关不掉**。词表 14851 → **15337**。

### 修复【代码】

- **「关掉 BS 汉化」根本没关掉。** 此前 BS 的词条有两种形态：带 `BS:` 前缀的
  进了 `scopes/bs.json`（可被开关跳过），而 2026-10 那次「反编译穷举」一次性
  加进来的 **7533 条裸键没有前缀**，直接躺在 `translation.json` 里。
  **裸键没有作用域可分**，于是按作用域分文件对它完全无效 —— 开关关了，
  这批词条仍然参与全局匹配、界面上该翻的还照翻。
  现在词表按 **mod 目录**分开（`data/mods/boscali/`），整目录按开关载入或跳过，
  才真正做到「关掉 = 词条不在表里」。

- **「累积漏译」在 F11 里勾选不写回配置。** 只改内存、配置不动，而启动时又
  按配置读取 —— 于是只要配置文件里是 `true`，在窗口里关掉只是本次会话不记，
  重启立刻恢复，而界面上写着「默认关」，用户自然以为自己已经关掉了。
  现在勾选即持久化，并在运行期状态与配置不一致时直接显示提示。
  （实际踩过：报「默认关闭但打开游戏却是开启的」。）

- **删除捐款面板「修复」补丁**（原配置项 `UI.FixContributePanel`）。
  该问题的成因经复核属**汉化补丁自身引入**（面板把「选中车队」与「贡献类型」
  分两个字段维护，选中路径只写前者，而刷新逻辑被 `contributionType == 2` 守着），
  不是游戏原版缺陷 —— 以「修复游戏 bug」的身份常驻是不对的。

### 变更【代码】

- **大修 mod 注册表。** BS 的隔离逻辑（前缀 `BS:`、判据 `StartsWith("Boscali")`、
  自绘 HUD 的节点名 `Word`、数据链根 `BoscaliEventLog`、控制台前缀 `AvConsole `、
  `BS:EvtLog → BS:HUD` 父域回落）原本以字面量散落在 `PatchHelpers` 与
  `LocalizationTable` 两个通用类里，与原版逻辑没有边界。现在收拢为
  `Core/LargeMods.cs` 的**一张注册表**：新增一个大修 mod 只需加一条。
  父链搜索深度同时由 12 层提到 24 层。

- **大修 mod 汉化改为默认关闭**（配置节 `[LargeMods]`，F11 单独一页）。
  开关是 `Installed && Enabled`：运行期反射查 BepInEx 插件 GUID 判定「装没装」，
  用户开关决定「翻不翻」。默认关是因为这类 mod 的汉化完成度还低 ——
  **字体错位**（自绘 HUD 的等宽格子按拉丁字宽算死，中文一字 1 em 塞不进去）
  与**语义误译**（同一英文在中英语境下含义不同，批量翻译难以逐条核准）。
  F11 窗口改为 **操作 / 大修 mod / 诊断** 三页签，切换后自动重载词表。
  启动日志会明确提示「检测到 X，但它的汉化默认关闭」与开启方式。

- **词表按 mod 分目录（结构性变化）。** 原版词表留在 `data/` 根与 `scopes/`，
  大修 mod 各自独占 `data/mods/<mod>/`，按开关整目录载入或整体跳过。
  实测双向切换：关闭 **7168** 条 / 开启 **15337** 条。
  迁移前后条目**完全守恒**（零丢失、零改动）。

### 新增【代码】

- **作用域探针**（配置 `[Diagnostics] ScopeProbe`，默认关）。记录「本该属于某个
  大修 mod、却没拿到它的作用域前缀」的文本，附带完整父链与判定结论。
  只记父链里出现 mod 字样或超深度命中的可疑项 —— 首轮实机证明照单全收会把
  预算烧在本体主菜单上。

### 数据

- **Eroge / BS 新机型与武器 89 条**：`J-36 玉龙` / `J-35 蓝鲨` / `J-20B 威龙` /
  `XF-72 夜鹰` / `KR-37 狼獾` / `KY-44 雷暴` / `956E 型驱逐舰` / `052D·054B·055 型` /
  `Yamato Aegis 大和神盾` 等单位名与描述。单位名原文取自各 mod 的 `*_Definition` 对象
  （`Project 956E` 此前被切片成 `Project`，已按完整原文补键）。
- **BS 战略指挥 / 战争内阁新界面 297 条**：国库、内阁、任务板、气象、电台、技能树、
  编队名册等。
- **机库挂载点与涂装名 38 条**（`J35 main bay L`、`Dorsal KRD-9 Bay`、
  `Port intake nacelle`、`TGP` 等）。12 条纯编号按口径保持英文。
- **小 mod 漏译 58 条**：`Type 12 SSM` → 12 型反舰导弹、`Type 022E` → 022E 型导弹艇、
  `Sky Sentry AAA` → 天哨高炮、PL-10 描述整段，以及 J-36 座舱 HUD 与机库挂架标签
  （`WINGTIP` 翼尖 / `MID WING` 翼中 / `FWD BAY` 前弹舱 / `FLAP` 襟翼 / `HYD` 液压 等）。
- 词表 14851 → **15337**（其中 8169 条属 BS，默认不载入；关闭时实载 7168 条）。

### 工具

- `_table_layout.py` 支持 `mods/` 布局：`read_all` 递归读入、`partition` 按归属写回，
  读写已验证**完全幂等**。（此前 `read_all` 不认识 `mods/`，会把 8169 条静默漏掉。）
- `check_data.py` 新增**注册表一致性检查**：Python 的 `MOD_SCOPE_PREFIXES` 与
  C# 的 `LargeMods` 必须一一对应，漏改直接报错。
- `make_release_zip.py` 的模块布局同步更新（`mods/` 递归打包）。

### 适配【代码无需改动】

- **游戏更新至 0.34.6**（Steam 公告 2026-10-31，本机 11-09 更新安装）。
  三条改动：任务选择里的地图标签修复、客户端导弹计数修复、专用服务器设置
  任务名的方式调整（长任务名不再那么容易被截断）。逐项核对：
  - 与词表**零交集**——任务选择地图标签 / 导弹计数 / 任务名截断都不触及任何
    已收词串（`Mission Name` 等 4 条任务名相关词条全是静态标签，不受影响）；
  - 实机启动日志核对：`Harmony 补丁：8 个类安装成功，0 个失败`，
    自检 `Harmony 生效 = True（期望 4242，实得 4242）`——
    `TMP_Text` 的 `text` setter / `SetText` 两个重载 / `ParseInputText` /
    `TextMeshProUGUI.OnEnable` 全部仍命中；
  - 字体回退补挂正常（LiberationSans ×2、Brass Mono），逐帧宿主就绪。

---

## [2.1.0] — 2026-10-31

数据链压字、系统卡片半中半英、missing.json 积压三件事一次收口。
两处代码修复全部以 BoscaliSummer 反编译源码取证（不是猜），词表 14481 → **14851**。

### 修复【代码】

- **HUD 词宽按字体真实步进度量，放不下等比缩小。** 此前按 0.65 em/汉字估算放格，
  实际 mod 的 `ScopeText.Measure` 把 fontSize 放大至 `size × 0.65 / advance`
  （advance ≈ 0.47），**一个汉字占 2.1 格**——「冲击者防空导弹车」8 字 17 格
  超过原文 15 格，溢出正好压住下一行「击落了」的「击」。现在从
  `font.characterTable` 取 'M' 的步进、与 mod 同口径计算，放不下时 fontSize
  等比缩小（下限 0.75，再窄保持英文）；字号 setter 前缀记录「本意字号」，
  放得下的帧恢复——否则缩小的字号会沿标签池泄漏给下一个词。
- **小数标签交错命中。** mod 把 `12.7` 画成 `<space=-0.02154em>.<space=-0.12208em>`
  富文本标签（不是空格），整串命中词表后被 CanReplace 的「连续子串」检查丢弃。
  现在命中而不可替换时整条换译文（KeepEdgeSpaces），不再要求命中键是原文连续子串。
- **小数字距折叠 + 唯一前缀回落。** `ScopeText.Mark` 在 set_text 之前把 `12.7`
  写成 `12 . 7`（dotLead/dotTrail），词表键 `12.7MM …` 永远 miss——按正则折叠后命中；
  `EventParser.Fit` 按词截断（`MEDIUM AIRCRAFT +`）发生在插件之前——对 `BS:EvtLog`
  做「唯一前缀回落」，以截断串开头的词条恰好一个才采用，歧义放行。
- **untranslated.json 从未写入。** `RecordLong` 只有声明没有调用点，长描述的逐字
  原文永远采集不到。挂上 `Localize` 外层（`_depth == 1`），并加 `!HasChinese` 守卫
  ——游戏会把译文再 set 一次，幂等短路原样返回会被误记为漏译。

### 数据

- **missing.json 大扫荡 266 条。** 实机采集 511 条，其余约一半为读数
  （`X ±Z` / `TERRAIN` / `7S OUT`）、打字与逐字动画中间态、人名/呼号/徽章码，
  有意不翻。入库的三块：
  - **host 设置 tooltip 93 条**：拼装规则是 `help + " Next / increase. " + 读数`
    再被 128 字符硬切（`SettingsMfdPanel.Refresh` 实证），切片形态与短句成对入库；
  - **涂装编辑器 125 条**：外框/徽记/底色/分割/外饰值名、循环按钮提示、垂尾涂装、
    纹章 blazon 组合句与对比度警告 36 变体；
  - **网络战事件 13 条**：`NODE PURGED` / `NETWORK BREACH` 按五种节点各一条、
    `PURGE COMPLETE` 两态，全部过数据链宽度守卫。
- **系统卡片冒号片段 27 条。** body 是 info+尾巴整条 set，冒号是切片分隔符——
  冒号前的整串键永远轮不到；片段键由已验收整串译文按「：」劈开派生，零手翻。
- **数据链与指挥面板**：单位名按宽度汉化（AFV6 防空车 / 冲击者防空导弹车…，
  超宽的 9 条保持英文）；POOL 通配模板（千位分隔数字 `{#}` 吃不下）；
  `<< VEH` 等短后缀放行；译文内界面名换用汉化名。
- **单位名与描述补录**：`F-16M King Viper → F-16M 毒蛇王`、Skywell 服务车、
  AT-145 / IRM-S1 阵地 / 涌浪级巡逻艇 / UH-90 朱鹭等。
- 词表 14481 → **14851** 条（普通 14330 / 整段模板 301 / 拼接片段 220）。

### 工具

- `tools/check_data.py` 新增 `check_evtlog_width`：`BS:EvtLog` 译文视觉宽度
  （汉字/全角 1 em、拉丁 0.65 em）不得高于原文，超宽过不了自检——
  数据链行宽按拉丁排死，译文宽了会被裁掉行尾。
- `tools/_merge_missing_20261031.py`：批量词条合并复用 `_table_layout` 序列化，
  保持分表逐字节布局。

---

## [2.0.1] — 2026-10-30

**为什么是大版本。** 词表从 4677 条扩到 **14481 条**（三倍），并且新增了「第三方 mod 作用域隔离」
这一层定址机制 —— 数据规模与查找方式同时变了，不是补几条文案能概括的。
补丁位（`.1`）给的是**性能探针落盘**这一项诊断能力，它让「每帧到底吃多少毫秒」第一次可以被外部复算。

### 新增【代码】

- **性能探针落盘（`ProbeDump`）**。`F11` 勾选「性能探针」即开始把每个 1 秒窗口写成
  `<插件目录>/probe-<时间>.csv`（27 列：赋值次数、全流程耗时、五段分解、GC、分配），
  取消勾选或退出游戏即收尾。配套 `tools/analyze_probe.py` 出分位数、频次分布与成本归因。
  面板只保留最近一秒，而判断「每帧吃多少毫秒」需要整段的分布 —— 这是落盘的全部理由。
  落盘失败（目录只读、磁盘满、文件被占用）一律静默降级为「面板可用、文件不写」，
  只在日志里警告一次，绝不让 `IOException` 从热路径冒出去。

- **`tools/analyze_probe.py`**。零依赖，输出 ms/帧 的均值/P50/P90/P99、赋值频次分布、
  五段成本归因、逐 5 秒曲线。口径统一为 `ms/帧 = 该窗口总毫秒 ÷ 该窗口帧数`，
  这是唯一能与帧时长直接相减的量。

### 变更【结构】

- **第三方 mod（Boscali Summer）全量 UI 文案**：反编译穷举 **+7537 条**，
  并以 `BS:` 前缀**隔离作用域**，避免与本体同名词条互相串味（`CLEAR` / `SAFE` / `GEAR`
  这类词在两边含义完全不同）。
- **组件级作用域分域**：mod 自绘 HUD 归 `BS:HUD`，数据链事件日志按父链判定归 `BS:EvtLog`。
  子域查不到时回落父域，identity 词条（原文→原文）必须落在主作用域 ——
  这条教训是「为了让 mod 战报里的单位名保持英文，结果把原版战报一起改成英文了」。
- **模板引擎支持任意文本段占位符 `{*}`**，并加通配守卫：精确整串词条优先、
  长文本（>180 字符）不适用通配 —— 否则 `~{*} destroyed {*}` 会把整条单位描述吞进去。

### 修复【代码】

- **中文整条不显示**（真因：TMP 纵向溢出 + Ellipsis 把字符数清 0）。mod 按英文行高预留高度，
  中文回退字体行高更大，整行字符一个都不生成；原有自愈只认「整条 0 字符」，对此完全失明。
  改为在赋值前按实际译文重算度量并放开 Overflow。
- **`GetPreferredValues` 按实际译文度量**。调用方量的是「英文版的尺寸」，控件里装的却是中文
  ⇒ mod 通讯行按英文行高排，译文相互叠压。
- **字体回退链按内容核对**（环形菜单中文整条不显示的另一个真因），并在巡检前补挂。
- **mod 自绘 HUD 走 `SetCharArray`**，此前整块 HUD 从未进入流水线。
- **富文本标签正则收窄到真标签形状**（`</?[A-Za-z#][^>]*>`）。旧式 `<[^>]*>` 会把
  `<< 台词 >>` 当成标签剥空，且会引发 TranslateTaggedRun → TranslateRun → Localize 的递归环。
- **片段级通配与片段拼接**：战报行被分隔符切碎后（`拆除 | 名字 | 炸毁了`）单段查不中也能拼回来。
- **作用域查表命中后保留原文两端空白**。查表是 Trim 后比对、整段替换，`CI-22 CRICKET炸毁了`
  就是这么粘上的。
- **多行单位描述先整体查表**，整段 miss 再逐行；并剥两侧反引号。
- **关闭翻译后 mod HUD / 数据链仍是中文**：altScope 快捷路绕过了 `Enabled` 判定。
- **`■` 加入分隔符**：色块字符粘在实体名前面导致整段查不中。
- **HUD 被 FitText 截断的串先还原再查表**；**切片空段越界**会让 TMP 调用方整条初始化炸掉。
- **防回写**：只对成功翻译过的组件记账；某组件 1 秒内被覆盖 >5 次就主动放弃，
  宁可显示英文也不让每帧读写拖垮帧率。

### 性能

- **拖动视角时的周期性卡顿**：去掉每 2 秒两次全内存枚举（`FindObjectsOfTypeAll`）。
- **即时自愈通道不再被「曾经登记过」的 ID 挡住**，出字延迟从 1~2 秒降到 1 帧。
- **实测（本版新增，见 `docs/RISKS.md`）**：低负载平飞 **0.18 ms/帧**、中高负载（全面战场）
  **0.29 ms/帧**，分别占帧预算 **1.93% / 1.72%**；GC 4~5 次/分钟。
  同时做了整帧 A/B，结论是**该方法分辨不了这个量级**（噪声 ±0.8 ms 是信号的 4 倍以上，
  95% 置信区间 [−0.93, +0.73] 跨零）—— 这个负面结论本身也写进了文档，免得后人重复踩。

### 数据

- **词表 4677 → 14481 条**（普通 13974 / 整段模板 290 / 拼接片段 217）。
- 塔台/指挥/AWACS 与敌台两个广播网 **293 条**；vanilla 任务播报 **130 条**（源：`resources.assets`
  任务脚本 JSON）；mod HUD 其余页面 **182 条 + 4 条模板**；单词型 UI 标签 **784 条**。
- 单位描述作用域改名 `Description` → `UnitDescription`（此前 12 条键从未生效）。
- 数据链记录单位名 identity **68 条**（`BS:EvtLog`），保持英文不动。
- 片段表去通用短词（234 → 197），新增 `~END {#}H{#}` 使模板门禁从 11 字符降到 **7 字符**。

---

## [1.7.3] — 2026-10-28

### 修复【代码】
- **打开武器信息卡可能卡死**（`[UI] FixWeaponInfoCard`）。描述区适配会依据「右格内容宽」
  判断是否重新计算描述宽度，旧代码用 `!=` 直接比较 —— 而该值在 TMP 重排过程中会抖动
  （同一张卡连续几帧读到 144 / 155 / 166）。于是每帧都重算：改宽度 → TMP 重排 →
  下一帧又读到新值，形成自激循环。实测日志里描述宽在 572 → 583 → 594 之间反复，
  帧率被拖到个位数，表现为「卡片一出现就卡死、无法操作」。
  改为**死区 + 冷却**：右格内容宽变化超过 2px、且距上次重算超过 0.25s 才动手。
- **实例超过 32 个时的清理删错了对象**。旧代码 `_pinnedInstances.RemoveWhere(x => x != id)`
  之后紧跟 `_instStates.Remove(id)` —— 删的正是**当前**实例，它却仍留在钉死集合里，
  后续每帧走到「已钉但状态缺失 → 直接 return」，卡片再也拿不到几何。
  改为只丢弃被挤出集合的实例状态。

### 修复【数据】
- **击杀播报整条不翻**。`exclusions.scopes` 里登记了 `KillFeed`，而 `IsExcluded` 位于
  翻译流水线**最前面**——命中即原样返回，连裸键都不查，也**不记入漏译清单**，
  于是左上角战报 100% 保持英文且在全流程里毫无痕迹。
  该 scope 已移除；播报里的单位名本就是词表键，噪声远小于预期。
- **补三个从未登记过的动词**。`KillTypeExtensions.GetVerb` 的取值：

  | 有击杀者 | 无击杀者 |
  |---|---|
  | shot down / destroyed / demolished / intercepted / sank | crashed / **was destroyed** / **collapsed** / "" / sank |

  加粗三项从建库起就没进过词表（`sank` 只靠后缀片段 `<< sank` 覆盖了无击杀者的句式），
  补为「沉没了 / 被摧毁了 / 倒塌了」。
- **误伤播报前缀不翻**。`TeamkilledText` 与 `KillFeed` 是同一个坑：scope 排除挡住了
  `teamkillText.text = "Teamkilled by " + 玩家名`，使既有前缀片段 `>>Teamkilled by ` 永久失效。
  该 scope 已移除，现输出「被以下玩家误杀 玩家名」。
  已知限制：玩家昵称本身是中文时整行含汉字，入口守卫会跳过（前缀仍为英文）。

> 这三处的形状是同一个教训：**scope 排除的代价是「该对象下一切文本永久不翻且不可见」**，
> 比普通漏译难查得多。加之前先确认该 GameObject 名只服务于目标场景。

### 数据
- 二轮实机累积漏译 4 条（M12 Jackknife / HLT-CRAM / MSV MLRS 三条单位描述 + Super 530F）。
- 排除 `Super`（`AIM-9P-4 Super` 的型号后缀）与 `OAS`（`[OAS]` 标签缩写）两个专有名词。
- **百科里的舰船与武器**：`[Item Label]` 48 条 + `[Label]` 1 条迁为裸键（译文早已存在，
  只是锁在单一作用域，百科标题槽位查不到），补 9 条 mod 单位/武器描述、3 个武器绰号
  （`R-100N 天顶` / `HSM-N 落日`；`SLND-9 (20kt)` 保持原样，与 `GPO-N (1.5kt)` 同口径）。
- **mod 资产全量补齐 49 条**：遍历 `BepInEx/plugins` 下所有 dll 的内嵌 UnityFS
  （`UnityFS\0` 切段 → 解包 → `unitName` / `weaponName` / `shortName` / `description`），
  与词表比对后一次补齐。含 `203mm 舰炮` `130mm 轨道炮` `23mm 近防炮` `2000kg 高爆战斗部`
  `TNK 副油箱` `JMMR 干扰` `斯拉姆-ER` 等；纯型号名 18 条登记为原样。
  另修正 `Warhead` 与 `WARHEAD` 的大小写重复（统一为「战斗部」，与 `Warhead Yield:` 一致）。
- 词表 4610 → **4677** 条。

## [1.7.2] — 2026-10-28

### 适配【代码无需改动】
- **游戏更新至 0.34.5**（Steam 公告 2026-10-27，本机 10-28 下载安装）。
  逐个核对补丁点：`Harmony 补丁：8 个类安装成功，0 个失败`，
  自检通过；`TMP_Text` 的 `text` setter / `SetText` 两个重载 / `ParseInputText` /
  `TextMeshProUGUI.OnEnable` 全部仍命中，DLL 无需重编译即可工作。
  本版为纯数据更新，`F11` 热重载即生效。
- **版本号对不上是作者漏改，不是装错版本。** 0.34.4 / 0.34.5 都没有独立公告，
  作者也没同步 Unity 里的显示串 —— 主菜单仍写 `Early Access Version 0.34.3`，
  `globalgamemanagers` 的 `bundleVersion` 也停在 `0.34.3`。
  以 Steam 的 `Patch 0.34.5` 公告条目为准（本版改动与其逐条对应）。

### 数据
- **新增功能文案 55 条**。0.34.5 的四个新块全部是 `TextMeshProUGUI`（逐字段核实）：
  - 投票踢人：`VoteKickUI` 全部提示（投票进行中 / 冷却剩余 / 已投票 / `VOTE PASSED` / `VOTE FAILED`）
    与 `LeaderBoardRightClickMenu` 右键项。按钮文本是 `"YES [" + 键名 + "]"` 拼出来的，
    整句匹配打不中，改用前缀片段 `>>YES [` / `>>NO [`。
  - 聊天命令：内置命令的 `/help` 描述、自动补全面板（命令 / 提及玩家 / 建议 / N 个选项）、
    玩家悬停卡、参数报错。
  - 工坊上传向导：无法上传 / 无法更新 / 预览图大小限制 / 订阅按钮。
- **补实机漏译 16 条**（打开「累积漏译」实跑一轮，129 条里筛出真正需要翻的）：
  `History` / `Navigate` / `No Results` / `Select`；`Kick` 补裸键（原先只有
  `[KickButtonText]Kick`，作用域一变就失效）；`reason` 参数名；`Revoker`；
  `127mm Cannon`；涌浪级舰船描述；HQ 任务简报 2 条。
  聊天输入框占位符在资产里是分两段拼的（中间夹 `/`），用 `>>` 与 `==` 片段处理。
- **长描述提升为裸键（107 条）**。这类整段描述原先被锁在单一作用域下
  （`[Description]` 28 / `[Text (TMP)]` 43 / `[HQMessages]` 15 / `[MissionDescription]` 5 …），
  换个界面就永久匹配不到 —— 百科的单位描述（作用域 `UnitDescription`）因此整段不翻。
  按「整句 / 唯一无歧义的串一律登记裸键」的约定全部迁移。判据已收窄：只取正文长于
  80 字符的整段，与既有裸键零重复，同文本多译文的 9 组均为短词，不受影响。
- **退役 1 条**：`VOTE KICK`。0.34.5 程序集里已不存在（被 `Vote Kick` 取代），
  留着会与新键构成「大小写重复且译文不同」。
- **不翻译名单**：多人服务器名（`name text`）与服务器所选任务名（`mission text`）
  按作用域整体排除 —— 二者都是任意用户输入，且含玩家昵称与工坊作者名，
  不符合本文件公开分发的隐私约定。击杀 / 误伤播报（`KillFeed` / `TeamkilledText`）同理。

### 已知限制
- `EncyclopediaBrowser.unitName`（百科顶部单位名）**不可**按作用域排除：
  不翻译判定位于流水线最前端、先于裸键查询，排除它会让百科所有单位名永久停留在英文，
  且不进入漏译清单。内部单位名改用文本级精确排除。
- 玩家昵称按隐私约定一律不入表，会作为已知噪声留在运行期 `missing.json` 中。

## [1.7.1] — 2026-10-18

### 修复【代码】
- **捐款面板：选中车队后金额不刷新**（游戏 bug）。面板把「总价值 / 剩余资金」的刷新挂在内部状态
  `contributionType == 2`（车辆模式）上，而 `SelectConvoy` 只写 `selectedConvoy`、不设该状态；
  一旦它被 `ResetValues` / `CancelContribution` 重置，点选新车队就会出现「绿框走了、总价值仍是上一个车队的
  数字、剩余资金也不扣减」，而 `PurchaseConvoy` 只读 `selectedConvoy`，所以实扣金额始终正常。
  **实机探针确认的触发路径**：面板首次打开时页签会自动调用一次 `SetContributeVehicles`（状态=2），
  所以第一次点行是对的；关掉再打开时 `OnEnable → ResetValues` 把状态打回 0，页签已在选中态不会再发
  `onValueChanged`，于是「再次打开后点行」必现。新增 `UiMods/ContributePanelPatches.cs`：
  在 `SelectConvoy` 前置把状态修正回 2，显示与实际一致。
  配置项 `UI.FixContributePanel`（默认 `true`）。

### 数据
- **补齐实机漏译 26 条**：武器名 4 条（轻机枪 / 40mm 榴弹 / 70mm 轻型反坦克 / 20mm 转管炮台）、
  MFD 与 HUD 短标签 21 条、HQ 播报 1 条。对应新增作用域已归位
  （`WeaponText` → `units`；6 个 MFD 读数 → `hud`），不再落进兜底文件。
- **`REV` 由裸键迁为 `[throttleReading]` 作用域键** —— 修掉单位名 `REV` 被误译成「反推」。
- **地图/模式名 `Escalation`：冲突升级 → 全面冲突**（含两个合作模式标题与两条引用该模式名的描述）；
  旧译「冲突升级」已登记进废弃术语表，`check_data.py` 会挡住回流。

### 工具
- **人工审核台**：`identity`（原文等同译文）标签现在也覆盖 scoped 键 —— 剥掉 `[Scope]` 前缀后与译文相等的
  也算，可见条目 77 → 137。

---

## [1.7.0] — 2026-09-28

**大版本：内部结构与代码质量重构。对玩家可见行为零变化**（几何数值、步长、阈值、正则语义一律等价搬迁）。
对应《代码优化与结构调整方案》的 B0–B8 批次，每批单独提交、可独立回退，逐批通过
`-t:Rebuild`（0 警告 0 错误）+ 权威测试台（`tools/_excl_test`，47/47）+ 实机回归。

### 结构【代码】
- 新增分层目录：`UiMods/`（界面修整）、`Hosting/`（逐帧宿主）、`Ui/`（F11 窗口）；
  `Resources/` 只保留路径解析与字体加载。依赖方向收敛为单向。
- 拆分 1156 行的 `WeaponInfoCardPatches.cs` → `UiMods/` 四文件（几何 / 打点 / 表格 / 稳定器），
  消掉全仓唯一的构建警告 `Harmony003`（helper 与 `[HarmonyPatch]` 类分家）。
- `PluginHost.LateTick` 事件化，由入口单向接线，断掉 `Patching ⇄ Hosting` 双向依赖
  （防回写补偿必须晚于游戏自身刷新，改由入口 `LateTick += RewriteGuard.Tick` 注入）。

### 清理【代码】
- 正则全部收敛到 `Core/TokenPatterns.cs`（唯一出处）：`Tag` 三合一、`ReadoutTail`≡`TermReadout` 合一。
- 删 5 处死代码与过期注释。
- `PatchHelpers` 的 `LocalizeInPlace` / `RevertInPlace` 双胞胎各并为 1 份；
  `JsonFile` 泛型化；`LocalizePart` 别名移除；`Clip` 改单趟 `StringBuilder`。
- `RewriteGuard` 由 List 线性查找改字典（`Track` 由 O(n) 降到 O(1)）。
- `float[]` 魔法下标 → 命名结构体 `RectPin` / `TableGeom`（顺带免掉逐帧的小数组分配）。
- 新增 `.editorconfig`，把既有代码风格（缩进 / 大括号 / 命名 / usings）机读化。

### 性能【代码】
- 新增**默认关闭的性能探针**（`src/Diagnostics/PerfProbe.cs`，`F11` →「性能探针」）：热路径五段
  计时 + 每秒调用次数 / GC / 分配量。关闭时热路径只多一次静态分支；**不落盘、无配置项**。
  峰值按窗口重置并剔除 GC 污染样本，分配按逐帧增长累加（不用堆差，避免负读数）。
- `TextCanonicalizer.Canonicalize` 的空白折叠加**无损快路径**：文本不含 `\t`、也没有连续空格时
  直接 `Trim` 返回，不再跑正则替换。整份词表 5231 条语料里只有 **6 条（0.12%）** 真需要跑正则
  —— 此前 99.9% 的文本都在做「换完与原文一字不差」的恒等替换。
- `LocalizationTable.LookupScoped` 的可证死回落（`translation.json` 中以 `[` 开头的键为 0 条）
  改为加载期标志位，不再每次未命中都白分配两个字符串。
- **实测收益**（测试台 10.5 万次赋值）：单次赋值 3.402 → **2.500 µs**（−26.5%）、
  分配 3152.5 → **1627.9 B**（−48.4%）、Gen0 52 → **27 次**（−48.1%）。
- **实机实测**：翻译全流程占单核 **0.63%–2.34%**，采样窗口内 **GC 0/0/0**
  ⇒ 热路径已无「值得继续加码」的项。测量口径、局限与自行复现的方法见 `docs/RISKS.md` 的「性能影响」。

### 数据
- 新增**参数化模板 `{#}`**：「除一个数字外其余全同」的文本（如 `Requisition via Rank (3)`）
  走独立索引匹配，键与译文里用 `{#}` 表示数字段。详见 `docs/ARCHITECTURE.md` §2.1。
- 购买/出售按钮一行化：`Purchase for\n${0}m` 走参数化模板合成一行（`购买需 ${#}m`）；
  `Sell <机型>` 登记前缀片段（剩余部分递归命中机型裸键，一条覆盖全部机型）。
- 补漏：HQ 捐赠播报（`X donated $… to the war effort` → `X 捐款 $… 用于战争事业`，
  后缀 + 中缀双片段）、联机大厅占位符 `Lobby Name` → `大厅名称`。
- 术语统一（双侧扫英文原文族 + 中文旧译法）：**ECM → 电子对抗**（含教程叙述句、
  `HiPower ECM`、美杜莎吊舱描述）；notching=侧转（修掉首版「转向 39」老错译）；
  连级编制名统一为 装甲连级战斗群 / 合成化步兵连 / 机械化连级战斗群，编队名 8 条迁裸键。
- 排除名单：图标字体 PUA 私用区字符 ×3（不翻也不记漏译）；好友昵称作用域
  `NOXFriendName` 整体排除（隐私约定：玩家昵称一律不入表）。
- 目标筛选图标标签：`LCV` → `战车`（窄槽位缩译）；`R\nSAM` 保持英文
  （单字符行受噪声守卫拦阻 + 整段模板会拉低模板门禁，权衡后用户裁决保留英文）。
- `force_scopes.json` 精简为纯 JSON（移除文档注释，名单内容不变）。
- 词表规模 **4396 条**（通用 3122 / 模板 126 / 片段 66 / 作用域 1082）；
  权威测试台扩至 **65 例**；`check_data.py` 废弃译法扫描扩至 28 项、新增模板门禁检查。

### 文档
- 新增本 `CHANGELOG.md`；同步 `docs/ARCHITECTURE.md`、`docs/`、`README.md` 的
  条数与结构；明确 README 与 `docs/` 的分工
  （README 只给「是什么 / 怎么装 / 怎么用」，技术论证在 `docs/`）。

---

## [1.6.0] – [1.6.20] — 2026-09-27

**界面修整特性的完整迭代链。** 核心是「基地武器信息卡」在切换武器时几何不漂移、
参数区表格对齐、描述不溢出并可滚动；期间修复了 19 个实机可见的观感缺陷（v3 → v21）。
以下只列**结论**，逐版争论过程见 git 提交历史。

### 界面修整（最终形态）
- **信息卡参数区表格化**：六格参数（左格「标签：数值」+ 右格）按四列对齐，
  同列数值跨行垂直对齐。列位在**翻译后的显示文本**上实测（`tmp.text` 恒为英文原文，
  用英文量宽会让 `<pos>` 落进中文标签内部、数值压住标签）。
- **几何按实例钉死**：每个菜单实例等自身布局稳定后快照并钉住，切换武器不再漂移；
  分辨率变化 / 持续退化（宽 < 1px 超 60 帧）自动解除重记。
- **参数块整体平移贴图**：按「左列左缘 = 图片右缘 + 间距」求世界位移，消除左侧空档。
- **描述区**：强制自动换行、左缘让位（参数内容右缘 + 固定间距）、右缘钳到右侧相邻面板；
  整体右移屏幕宽 3%（用户裁决 2~4% 取中）。
- **描述滚动视图**：视口（`RectMask2D`）接管钉死矩形，描述移入作滚动内容，
  滚轮直接读指针位置（不依赖 `EventSystem`），右缘内侧 6px 滚动条（内容装得下自动隐藏）。
- **无武器分支**：描述独占卡片全宽并居中，右缘仍钳右侧面板。
- **挂架下拉弹出列表加宽 + 滚轮驱动**（`DropdownWheelDriver`，不依赖 `EventSystem`）。

### 数据
- 词表 4426 → **5231 条**（通用 3012 / 模板 129 / 片段 61 / 作用域 2029）。
- 补齐教程弹窗、载入提示、战报、任务描述等长句；清理实机漏译清单。

---

## [1.5.0] – [1.5.5] — 2026-09-25 ~ 09-26

- **v1.5.0** 修「A 开头的整句被静默排除」根因（A 阶段子串守卫）；补齐载入提示。
- **v1.5.1** 修「开启翻译后自由拖动视角会跳」—— 兜底扫描的 1 Hz 卡顿。
- **v1.5.2** 兜底扫描**默认关闭**（该 API 单次数毫秒～数十毫秒，不是每个玩家都愿常年在后台付这笔开销）；
  README 面向发布重写，新增性能影响分析与「仅限单人游戏」警示。
- **v1.5.3** 清理实机漏译清单：补 71 条译文 + 修两处漏译记录缺口。
- **v1.5.4** 模板匹配增加「去标签指纹回落」，修教程弹窗**整行英文**
  （`<bind=X>` 在进插件前已被游戏解析掉，键里标签数与实机字符串不一致）。
- **v1.5.5** 兜底扫描与诊断项收尾；发布首个正式 Release。

---

## [1.4.0] — 2026-09-25

- 按「不翻译玩家看不到的字符」收口 348 条漏译记录（零宽 / 控制字符等）。

## [1.2.0] — 2026-09-25

- 修「标签夹在中间时 `Replace` 静默空操作」导致的整行漏译（判据改用几何位置）。
- 补 `TMP_Text.SetText(StringBuilder)` 通路 —— 左上角击杀战报恢复中文。
- F11 改为弹出设置窗口；诊断区改为按帧快照，消除 `GUILayout` 布局错配。

## [1.1.0] — 2026-09-25

- 恢复「自愈逐帧宿主」，修掉「热键无反应 / 翻译不生效」（承载 `Update` 的组件被场景加载销毁）。
- 词表载入改为「先解析后替换」；作用域剥离 Unity 重名后缀 `(Clone)`。

## [1.0.0] — 2026-09-25

- 首个版本：独立实现的简体中文本地化插件（基于 BepInEx 5 + Harmony）。
  运行期拦截 `TMP_Text` / `UnityEngine.UI.Text` 的文本赋值，不修改任何游戏文件。

---

[Keep a Changelog]: https://keepachangelog.com/zh-CN/1.1.0/
