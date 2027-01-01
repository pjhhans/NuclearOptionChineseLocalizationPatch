# Nuclear Option 简体中文汉化补丁

Nuclear Option 的**非官方**简体中文本地化插件，基于 BepInEx 5。

它在**运行期**把界面文本替换成中文，**不修改任何游戏本体文件**。

> 本项目由玩家社区维护，与 Nuclear Option 的开发者无关；游戏内容与原文版权归其开发商所有。

> 本项目未使用通用翻译方案，采取了更自由且激进的方式进行汉化，性能可能在不同配置上不同，在安装前请三思。

| 区块             | 内容                                                         |
| ---------------- | ------------------------------------------------------------ |
| **适配游戏版本** | 0.35                                                       |
| **当前插件版本** | v3.0.1                                                       |
| **词表规模**     | 34424 条（基础 12261 + Boscali Summer 16215 + NOInfantry/BattleSpace 5948；按实际检测到已加载的 mod 自动载入对应独立目录） |
| **翻译覆盖**     | 座舱 HUD、主菜单与联机大厅、工坊界面、任务编辑器、设置菜单、教程弹窗、机场与航路点名称、载具与武器描述、击杀战报、任务播报；**65 个第三方 mod**（见下；独立 mod 词表随实际加载自动启用） |
| **安装方式**     | 解压到 `BepInEx/plugins/`                                    |
| **前提**         | 已安装 BepInEx 5（x64）                                      |

四个需要先知道的性质：

- **数据与代码分离。** 译文是一份可读的 JSON，改完在游戏里按 `F11` 并重载即可生效，不必重启游戏。
- **自带诊断窗口。** `F11` 呼出设置与诊断窗口，含「最近命中」与「最近漏译」（两者默认不记录，需要时在窗口里勾选），另有性能探针可现场量出翻译成本，并把每个 1 秒窗口落成 CSV 供事后分析。
- **部分 mod 使用独立词表，按实际加载自动启用。见「第三方 mod 支持」。**
  Boscali Summer 与 NOInfantry（含 BattleSpace）的译文各自放在 `data/mods/<mod>/`；检测到对应插件已加载就自动载入，未加载则整个目录不读，不再需要 `F11` 手动勾选。
- **会连带影响创意工坊内容。** 创意工坊物件的名字也会被翻译，且只覆盖一部分 —— 见下。

> 数据契约、模块分层、性能成本模型与联机风险的**完整论证**见 [`docs/`](docs/)（[`ARCHITECTURE.md`](docs/ARCHITECTURE.md) /  
> [`RISKS.md`](docs/RISKS.md)）。

---

## 安装

1. 安装 [BepInEx 5](https://github.com/BepInEx/BepInEx/releases)（**x64**）到游戏根目录，  
   先启动一次游戏以生成 `BepInEx/plugins/`。
2. 把本插件的目录整个放进 `BepInEx/plugins/`（目录内容见「文件结构」）。
3. 启动游戏。

> ⚠️ **不要与其他汉化插件同时启用。** 多个插件会同时挂钩同一个文本组件，行为无法预测。  
> 安装前请先移除旧的中文插件目录。

> ⚠️ **升级插件版本时必须重启游戏，而不是重载词表。** 插件本体（DLL）只在启动时加载，  
> 重载只重读 JSON 数据。

## 使用

按 `F11` 呼出「设置与诊断」窗口：

| 区块 | 内容                                                                          |
| ---- | ----------------------------------------------------------------------------- |
| 操作 | 开关翻译（关闭会把屏上中文还原成英文）／重新载入词表／立即扫描场景／清空缓存／清空漏译记录；调节区的兜底扫描、记录最近命中、累积漏译、日志开关、性能探针与「可选界面修复」 |
| 适配 mod | **只读**显示自动检测结果：Boscali Summer、NOInfantry（含 BattleSpace）是否已加载并自动启用词表（`[✓]` / `[  ]`），以及当前词表总条数；不提供手动勾选 |
| 诊断 | 逐帧宿主与词表状态、**最近命中**（原文 → 译文）与**最近漏译**（`<作用域>片段`）各 12 条；需先勾选「记录最近命中」/「累积漏译」。开启性能探针后另有三行热路径读数 |

## 翻译质量声明（请务必读）

**目前所有译文均由 AI 翻译＋人工审核，作者正在实际游玩中逐批校对和修正。**

- 大部分文本能看懂，但**措辞可能生硬、术语可能不统一、个别句子可能翻错**；
- 译名口径（型号 + 汉化代号、缩写保持英文等）在逐步统一，前后批次可能有差异；
- 游戏更新会改动原文措辞，导致一部分词条**静默失效**（表现为个别句子仍是英文）。
- 词表中有些词条取自第三方参照包的词表。

**欢迎反馈。** 提交 issue 时附上截图。若想给作者一份完整的漏翻清单，  
先在 `F11` 窗口里勾上**「累积漏译到 missing.json / untranslated.json」**（默认关，见「配置」一节），  
它会把未命中的**片段**写进 `missing.json`、未命中的**整段长文本**写进 `untranslated.json`。  
词表是纯 JSON，也直接接受译文 PR。

### 目前可能的问题

按出现概率排列：

1. **个别句子仍是英文** —— 游戏更新改了原文，或该文本走了未覆盖的通路。
2. **译文措辞生硬或术语不统一** —— AI 翻译的历史遗留，实机游玩中逐步替换。
3. **创意工坊物件名半中半英** —— 见下，属预期行为。
4. **个别界面文本长度变化导致的显示溢出** —— 中文通常比英文短，但个别短槽位标签  
   （座舱 HUD 的 2 字槽位）译文过长会显示不全。  
5. **第三方 mod 的部分文本仍是英文** —— 已适配的 mod 覆盖单位名、武器名、挂载点、涂装名、
   描述与已登记的界面文本；未登记的仍会是英文。若某个 mod 的界面基本没翻，多半是它用了
   自定义控件名，反馈时附上 `F11` 漏译清单与 mod 名称/版本即可定位。
6. **第一次显示某个新汉字时轻微卡顿** —— 字体图集现场栅格化，一次性开销，之后不再发生。
7. **游戏更新后插件可能整体失效** —— 补丁目标方法被改名/移除时，对应补丁装不上，需要等适配。

---

## 界面修整（可开关）

除了替换文本，插件还会顺手修几处**游戏自带的界面缺陷**（默认开启，可在配置里关）：

1. **挂架武器下拉列表宽度自适应。** 原版下拉列表宽度写死，武器名过长展开时会被截断。插件在列表展开时  
   按所有选项译文实测需要的宽度自动加宽，并把列表钳回屏幕范围内。
2. **下拉列表滚动条方向修复 + 滚轮。** 原版弹出列表的滚动条拖动方向与位置整组反向，  
   属游戏预制体缺陷，插件在运行期规范化为正确方向；原版列表不支持滚轮，  
   插件补上了指针悬停滚轮翻页。
3. **基地武器信息卡稳定化。** 原版切换武器时，参数与描述的位置、宽度都随内容漂移。  
   插件按首次布局把参数区固定成**表格**（参数一列、数值一列，列位跨武器对齐），  
   描述区位置固定、宽度延伸到右侧面板边界；描述过长超出卡片时自动出现  
   **滚动视图**（滚轮 + 右侧滚动条，内容装得下时自动隐藏），不再上下溢出。
   无武器/有武器切换时按实际激活状态当帧重钉几何，避免机体简介的全宽描述与武器参数重叠；
   “有图标+描述但无参数”的图标型模块卡保留原生布局，之后切到武器卡或纯信息卡时先强制刷新
   布局再取快照，并在重置时还原描述的原生换行/对齐/缩放模式，避免沿用上一张卡的几何。
4. **Physical3D HUD 威胁告警列表屏幕边界修复。** 原版把旧 HUD `CombatHUD.ThreatListRect.rect.min`
   当作 3D 告警栈的固定锚点且只算一次；但旧 `HUDCanvas` 在 0.35 里 `localScale = (0, 0, 0)`，
   `TransformPoint(rect.min)` 的矩形偏移被归零，告警塌到左下角原点并被屏幕裁切（原版英文也会）。
   开启后在告警首次稳定可见时，按当前激活文字的实际包围盒投影到屏幕，仅在左/右越界时把
   `threatStackRoot` 沿相机水平方向**一次性**推回安全边距；之后不再逐帧追踪（HUD 会随头部/
   机动移动，逐帧回拉会累积成向右漂移，离屏瞬态下还会一次拖动上千 px）。垂直位置保持原版
   锚点（左侧偏中下、地图上方本来就是正常位置，整体上推会顶到左上角战报区）。只作用于
   Physical3D 告警，不改预制体、不处理 LegacyCanvas。
5. **百科长描述自适应滚动条。** 原版百科把「单位/武器背景信息」直接塞在底部 `BottomPanel` 里，
   描述越长面板越高，长文会被屏幕底缘裁掉或挤到其它界面元素上。插件把描述文本包进带遮罩的
   视口：短描述仍按内容自然高度显示，超过底部面板可用高度时自动出现右侧滚动条并支持滚轮；
   可用高度按窗口/画布和面板其它子项动态计算，而不是写死某个分辨率。
6. **出击挂载名称自适应字号。** 出击界面的 `WeaponSelector` 原本按英文短名排，挂点标题与
   当前武器名换成中文长名后会换行，而每格标题/按钮只有约 40px 高，第二行会顶出格子。插件对
   这两个文本启用**自动换行 + 水平居中 + TMP 自动字号**：先用格内换行，再按固定高度缩小
   字号（保留原字号为上限，8px 下限，仍放不下时用省略号兜底），尽量保持较大的可读字号；
   弹出武器列表仍由第 1、2 项独立处理。

- 修的是**运行时几何 / 状态**，不修改任何游戏资产文件；
- 只作用于机库挂架下拉列表/挂点名称、基地武器信息卡、百科描述区与 Physical3D 威胁告警栈，
  不波及设置页、涂装等其它界面；
- 配置项 `UI.WidenWeaponDropdown`、`UI.FixWeaponInfoCard`、`UI.FixPhysicalThreatAnchor`、
  `UI.EncyclopediaAutoScroll`、`UI.FitLoadoutLabels`（默认均为 `true`），见「配置」。
- 以上 UI 修整项都可以在 **F11 →「操作」页 →「可选界面修复」**单独开关；切换后写回配置。
  多数修复对**之后新建/重开的界面**生效（开关旁有标注）。
- BS 的两项作用域兼容修复（`BS_Hangar`/`BS_*` 根前缀识别、`BS:` 缺项回落旧通用词条）不单独设开关，
  在检测到 Boscali Summer 实际加载时自动启用。

---

## ⚠️ 仅限单人游戏

**本插件只在单人游戏下经过验证。多人游戏（官方服务器、自建服务器、局域网联机）存在  
不可预见的风险，请自行判断后再决定是否使用。**

> *本插件会改写游戏「读回」的文本，这在联机路径上可能出现无法预见的行为。*

需要留意的三点：

- **未做多人测试** —— 所有验证都在单人环境完成。未测试不等于已证明安全。
- **注入式 DLL 与服务器规则** —— 部分服务器（尤其竞技 / 排位性质）把客户端注入视为  
  作弊或违规。**在要求客户端为原版的服务器上不要使用。**
- **联机前请先移除** `BepInEx/plugins/NuclearOptionChineseLocalizationPatch/` 整个目录。

完整风险分析见 [`docs/RISKS.md`](docs/RISKS.md)。

---

## ⚠️ 创意工坊里的名字为什么会被翻译

**现象：** 创意工坊浏览器（`任务` / `战机涂装` 两个标签页）里，一部分物件的名字显示成中文，  
而且常常**只翻一半**。例如某项显示为：

```
[XDF] 行动·北极星 //02
```

它原来的名字是 `[XDF] Operation Northstar //02`

这不是插件出错，而是它的工作方式的必然结果。

### 原因一：插件分不清「游戏写的」和「玩家写的」

插件是**运行期替换界面文本**：它钩住 Unity 的文本组件，任何文本被写进控件时都会先查一遍词表。  
判断依据只有两个 —— **文本内容**和**控件对象名**（词条里的 `[Scope]` 前缀）。

控件并不知道这段文字的作者是谁。**游戏本体的任务名、创意工坊的任务名、战机涂装名，  
用的是同一类文本控件**（对象名就是 `Name`，即词条里的 `[Name]` 作用域）。  
所以只要词表里存在同名键，工坊物件的名字就会被翻。

### 原因二：那些工坊名字是「游玩时采集」进来的，不是一份收录清单

早期版本靠**运行期记录未翻译文本**（`missing.json`）来发现缺口。当时订阅的创意工坊物件名  
混在记录里，与真正的游戏原文无法区分，于是被采集、翻译、入库，变成了一批 `[Name]…` 词条。

一个名字会不会被翻、翻多少，取决于「它有没有在采集时出现在屏幕上」。  
所以同一张列表里会有的中文、有的英文、有的半中半英。

### 这是预期行为

- **创意工坊内容不是本项目的翻译目标。** 工坊物件每天新增，名字由上传者自定、数量无上限，  
  词表不可能穷举，也不可能跟着更新。
- **不会做「只翻本体、跳过工坊」的开关。** 两者走同一个控件，运行期区分不出来；  
  按控件名整体排除，会连带干掉游戏本体任务名的翻译，得不偿失。
- **隐私。** 玩家昵称、账号 ID、上传者个人信息**一律不收录**（约定写在 `data/exclusions.json` 内）。
- **受理的反馈：**「请翻译某个工坊 mod」
- **采集噪声提示：** `missing.json` 里会堆进大量工坊物件名（形如 `[Name]PALA Fulcrum Two-Tone Symmetric`），  
  那是采集噪声、不是翻译缺口，可以随时删掉。

---

## 第三方 mod 支持

### 已适配的 mod

下表列出全部已适配的 mod 与版本（包含历史适配项）；纯工具与兼容驱动不计入内容 mod。

| mod | 已适配版本 |
| --- | --- |
| AC8_LandBattleship（AC8 Land Battleship (Balios Boss & Tarpan Unit)） | 1.0.2 |
| ACOBOSS_AerialFleet（Aerial Fleet IV (Black) Phased Boss Cruisers） | 1.1.8 |
| ACOBOSS_Alicorn（ACI Alicorn） | 1.1.8 |
| ACOBOSS_ArsenalBird（ACI Arsenal Bird / AC7 International Space Elevator (ISEV)） | 1.1.8 |
| ACOBOSS_Excalibur（Excalibur IV (Black) Superweapon Boss） | 1.1.8 |
| ACOBOSS_SOLG（MOD_SOLG Strategic Orbital Linear Gun） | 1.1.8 |
| ACOBOSS_Stonehenge（Stonehenge Turret Network (MS04) Boss） | 1.1.8 |
| ADA-01B ADLER | 2.0.58 |
| ADF-01 FALKEN | 2.0.59 |
| ADF-11F Raven | 1.0.2 |
| ADFX-02 Morgan | 2.0.57 |
| Aerial Fleet | 2.0.59 |
| Aryx F-16M King Viper | 1.2.7 |
| Aryx F-22E Strike Raptor | 1.0.6 |
| Aryx F-99 Shrike | 1.1.8 |
| Aryx FS-41 Eclipse | 1.2.5 |
| Aryx MC-260 Chimera | 1.2.9 |
| Aryx Naval Expansion | 1.0.5 |
| Aryx OA-27 Cavalier | 1.0.4 |
| Aryx RAH-72 Knockout | 1.1.4 |
| Aryx Weaponry Expansion | 1.1.3 |
| ASF-X Shinden II | 2.0.61 |
| Boscali Summer | 0.3.0.1 |
| C-31F Heavy Transport | 1.10.0 |
| CFA-44 / CFA-44E Nosferatu | 2.0.71 |
| Dassault Mirage 4000 | 1.1.8 |
| Dassault Rafale M | 1.0.14 |
| EA-36 | 2.0.56 |
| Eroge J-20A Weilong | 0.1.3 |
| Eroge J-35 Lansha | 0.2.6 |
| Eroge J-36 Yulong | 0.1.4 |
| Eroge Naval Collection | 0.2.0 |
| Eroge Type 004 | 0.0.4 |
| Eroge Weapon Pack | 0.3.6.1 |
| F-15EX/MTD | 1.2.29 |
| F-16XL Strike Viper | 1.0.13 |
| F-35C Lightning II | 2.0.12 |
| F-4E Phantom II | 1.5.0 |
| FB-22 Strike Raptor | 1.0.4 |
| FS-3 Ternion | 1.1.0 |
| FS-85C Bullshark | 1.1.0 |
| J-16 Strike Flanker | 0.35 Flagship Compat 1.0.0 |
| J-20S Weilong | 1.3.13 |
| JF-17 Thunder | 0.35 Compat 1.21.6 |
| Ka50III | 0.7.2 |
| MH-60L | 1.0.1 |
| MiG-29 Fulcrum | 0.9.6 |
| MiG-29SMT | 0.3.0 |
| MiG-31B Foxhound | 2.0.10 |
| NOInfantry | 0.9.37 |
| NOInfantry: BattleSpace | 0.14.1 |
| P220 Primrose | 1.1.0 |
| PB-22 Trident | 1.3.0 |
| Project Nucleus | 1.0.4 |
| Rockwell B-1B Lancer | 1.1.6 |
| Saab JAS 39E Gripen | 1.0.5 |
| Solar Su-30 | 1.0.2 |
| Su-33M Flanker-D | 1.0.31 |
| Su-47 Berkut | 1.1.5 |
| Sukhoi Su-57 Felon | 1.1.10 |
| UL-2 Airtrike | 1.2.0 |
| X-02S Strike Wyvern | 2.0.60 |
| X-36O | 0.1.1 |
| XFA-27 Scarface | 1.0.6 |
| XFA-33B Fenrir | 2.0.67 |

> `Eroge Weapon Pack` 包含 AGM84H、PL-10/15/16E/17E、Shahed136、YJ-18、YJ20ASBM、Additional Missiles、KF-21 Boramae 等子插件；`C-31F Heavy Transport` 附带 `C-31F ERS compatibility`（1.10.0）与 `Harpy Landing ERS`（1.6.0）组件，不单独计为 mod。

**独立 mod 词表按实际加载自动启用。** Boscali Summer 与 NOInfantry（含 BattleSpace）各自的译文放在
`data/mods/<mod>/`；插件启动及场景加载时检测对应插件是否实际加载 —— 加载了就自动载入其词表，
未加载则整个目录不读。**不再提供 F11 或配置文件里的手动开关。**

当前词表 34424 条 = 基础 12261 + Boscali Summer 16215 + NOInfantry/BattleSpace 5948。
只装基础内容时表内 12261 条（按大小写合并 62 条重复键后实载 12199 条）；检测到对应 mod 加载时自动加上它的目录（例如同时装有 BS 与 NOInfantry 时
全部 34424 条参与载入；载入时按大小写不敏感合并 62 条重复键，因此仅 NOInfantry 时日志与 F11
显示 18147 条。未加载该 mod 时，其专用词表不读，`HudBus.Notice` 等专属钩子不安装，
节点归属/自绘 HUD/控制台/专属作用域回落均不执行；旧版本配置文件里残留的 `[LargeMods]` 项会被忽略。

> F11 的「适配 mod」页只读显示每个独立 mod 的检测结果：[✓] 表示检测到实际加载并自动启用词表，
> `[  ]` 表示未检测到、词表不载入。若首次场景加载后才识别到 mod，插件会自动重载词表，无需手动操作。

NOInfantry 的可选扩展 BattleSpace 自绘 HUD、命令菜单、控制条与载具读数走 IMGUI `GUI.Label`，
由专用的 IMGUI 本地化路径翻译（固定作用域 `NOI:IMGUI`），并自动切换系统中文动态字体；
单字符按键（如 `E`、`N`）保持原字母，不会被当成方位词“东/北”翻译；顶部居中加粗的罗盘刻度
`N/E/S/W` 仍按中文方位显示（按样式与屏幕位置单独判定，不波及按键帽）。

---

## 性能影响

**结论：开销很小，且已用两种独立方法量过。** 两类典型场景的实测：

| 场景（2026-10 实机读数，早于本轮优化） | 每帧开销（P50） | 占帧预算 |
| ---- | --------------- | -------- |
| 低负载平飞（自由帧率 109 fps） | **0.18 ms** | 1.93% |
| 中高负载平飞（全面战场 60 fps） | **0.29 ms** | 1.72% |

其余四点需要知道：

> **2027-01-01 冷路径优化：** 纯数字/符号读数在作用域推断之前直接返回；排除名单与参数/通配模板改用首字符索引；
> 参数模板失败路径不再分配 `List`；诊断与逐帧 UI 的无效计算已收口。离线微基准（.NET Framework 4.7.2、
> 基准语料 32,037 个唯一文本、三轮中位数）：冷路径 **526 → 134 ms/批**（GC0 147 → 4.3 次/批），纯数字读数
> **36 → 0.12 ms**，动态带字母读数 **257 → 144 ms**（GC0 23.6 → 1.0），模板查询 **348 → 63 ms**。
> 这是纯 CLR 流水线数据，**不是实机 ms/帧**；Unity、磁盘、字体预热与探针开销不在其中。完整拆解见
> [`docs/RISKS.md`](docs/RISKS.md) 与 `CHANGELOG.md`。

- **显存** —— 中文字体图集是主要占用，估算 **24–40 MB**。
- **每次文本赋值**都会走一遍翻译流水线，绝大多数请求在命中缓存或前置短路后就返回；  
  只有需要进入流水线的文本才付名单/模板/切片成本。本轮实机探针中进入流水线的调用单次 P50 为
  **7.46 µs**（轻度自由飞行）/ **4.61 µs**（全面战场）。
- **开销主要由「进入流水线的文本刷新频次」决定，不由画质或场景复杂度的画面负载直接决定。**
  逐帧变化的纯数字/符号读数会在流水线入口被快路径拦下。GC 为全进程口径：2026-10 旧版测得
  4–5 次/分钟；2027-01-01 纯原版复测为 **14.4 次/分钟**（轻度）/ **9.7 次/分钟**（全面战场），
  包含游戏本体与其它插件分配，不能全部归因于汉化。
- **兜底扫描** —— 每隔一段时间遍历场景所有文本组件，是可调节的周期开销。  
  需在 F11 窗口开启（**默认关**），间隔 0.1–5 秒实时可调；关闭它不影响翻译主体。

### 2027-01-01 实机探针复测（纯原版）

数据：`probe-20270101-195121.csv`，333 个 1 秒窗口、共 334.6 s；纯原版运行（日志只载入基础词表
**12,167 条**，没有 NOInfantry/BattleSpace/BS 等内容 mod）。按场景剔除启动 0–8 s 与任务切换
182–198 s 后，分「轻度自由飞行」与「全面战场」两段：

| 场景 | 平均 FPS | Total 每帧 P50 / P90 / P99 | Total + 作用域推断 每帧均值 / P99 | 占实际时间 | 进入流水线 调用/秒 P50 | 单次 P50 |
|---|---:|---:|---:|---:|---:|---:|
| 轻度自由飞行（174.7 s） | 122.7 | 0.0219 / 0.0297 / 0.0459 ms | **0.0257 / 0.0541 ms** | **0.31%** | 312 | 7.46 µs |
| 全面战场（135.8 s） | 82.2 | 0.0178 / 0.0327 / 0.0622 ms | **0.0272 / 0.0709 ms** | **0.21%** | 286 | 4.61 µs |

口径说明与结论：

- **Total** 是 `TextLocalizer.Localize` 最外层一次调用的墙钟；**作用域推断**（读取 `gameObject.name`）
  发生在其外，上表把它加回成「Total + 作用域推断」。`TryLocalize` 其余包装与早退判断仍未单独计时，
  但离线微基准显示它们是几十 ns 量级；各分段明细是递归累计，占比不可直接与 Total 对齐。
- 实测**轻度与全面战场的本地化成本基本恒定**：全面战场平均帧率从 122.7 降至 82.2（P50 87.6，最低窗口 40.5），
  Total+作用域推断从 0.0257 仅变为 0.0272 ms/帧（最大单窗均值两段均约 0.0718 ms）。
  全面战场的帧率下降不是本插件造成的。
- 本轮纯数字/符号快路径在进入 `Localize` 前返回，因此探针的调用/秒只有约 300；它**不再等于全部文本赋值次数**。
  这也意味着 2026-10 的旧探针 `0.18/0.29 ms/帧`、`2558/1724 次/秒` 与本表**不可直接横比**；
  同代码 A/B 的结论以离线微基准为准。
- 成本归因（占五段累计之和）：轻度自由飞行——作用域推断 23.3%、名单 6.4%、模板 11.4%、分表 7.7%、
  主体流水线 51.2%；全面战场——作用域推断 34.1%、名单 5.5%、模板 8.5%、分表 5.8%、主体流水线 46.2%。
  最大两项是主体流水线与作用域推断，但绝对量分别只有约 0.7–1.2 ms/秒与 0.5 ms/秒，
  继续优化已进入收益递减区；更高代价的作用域名缓存 / `RewriteGuard` 分片本轮仍跳过。
- 纯原版结果不代表 mod 场景：NOInfantry 的 IMGUI 路径与独立词表目录本次未加载；
  上一节的离线基准覆盖了这些路径，但**未在本 CSV 中实测**。

### 自己量：探针 + 落盘

`F11` →「性能探针」勾选即开始采样，**同时自动落盘**到插件目录下的 `probe-<时间>.csv`  
（每行一个 1 秒窗口：赋值次数、全流程耗时、五段分解、GC、分配）。取消勾选或退出游戏即停止。

仓库里带分析脚本：

```bash
python tools/analyze_probe.py "<插件目录>/probe-<时间>.csv"
```

输出每帧本地化耗时的均值/分位、赋值频次分布、成本归因与逐 5 秒曲线。

> ⚠️ **探针读数偏「高」**：每次赋值多两次 `Stopwatch.GetTimestamp`（20–30 ns），  
> 且会打乱指令缓存局部性。真实开销只会更小。  
> 完整成本模型、显存估算依据与复现方法见 [`docs/RISKS.md`](docs/RISKS.md)。

---

## 配置

首次启动后生成 `BepInEx/config/com.nuclearoption.zhcn.localization.cfg`。  
**配置只在启动时读取**，热重载词表不会重读配置。

| 分区          | 项                       | 默认      | 说明                                                        |
| ------------- | ------------------------ | --------- | ----------------------------------------------------------- |
| General     | `Enabled`               | `true`  | 关闭后会把屏上已有的中文还原成原文                                         |
| General     | `ToggleWindowHotkey`    | `F11`   | 呼出设置窗口的热键                                                 |
| General     | `ReloadDataHotkey`      | 空       | 不打开窗口、直接热重载词表的热键。留空表示只用窗口按钮                               |
| UI          | `WidenWeaponDropdown`   | `true`  | 挂架武器下拉列表宽度自适应 + 滚动条方向修复（见「界面修整」）                          |
| UI          | `FixWeaponInfoCard`     | `true`  | 基地武器信息卡几何稳定：切换武器时参数不漂移（见「界面修整」）                           |
| UI          | `FixPhysicalThreatAnchor` | `true` | Physical3D HUD 威胁告警列表屏幕边界修复：越界时按实际文字包围盒推回安全区（见「界面修整」），重启生效 |
| UI          | `EncyclopediaAutoScroll` | `true`  | 百科长描述自适应滚动条 + 滚轮（见「界面修整」），重启生效                          |
| UI          | `FitLoadoutLabels`      | `true`  | 出击挂载的挂点标题/当前武器名居中换行 + 自适应字号（见「界面修整」），重启生效                |
| Diagnostics | `RuntimeLogging`        | `false` | **运行期日志总开关**：启动完成后的 Info/Warn/Error、调试与信息卡明细均需开启本项；启动日志始终保留 |
| Diagnostics | `VerboseLogging`        | `false` | 调试级日志（需 `RuntimeLogging` 开启；F11 勾选时会自动打开总开关）。仅排障时开 |
| Diagnostics | `InfoCardLayoutLog`     | `false` | `[信息卡·表格]` 布局/描述适配明细日志（需 `RuntimeLogging` 开启；F11 勾选时会自动打开总开关） |
| Diagnostics | `LogMisses`             | `false` | 把未翻译文本累积到 `missing.json` / `untranslated.json`。**默认关**，见下 |
| Diagnostics | `ScopeProbe`            | `false` | 作用域探针：记录「本该属于某个独立 mod、却没拿到它的作用域前缀」的文本与完整父链。仅排查 mod 隔离问题用 |
| Performance | `ScanIntervalSeconds`   | `0`     | 兜底扫描间隔（秒）。`0` = **关闭兜底扫描**（默认）；> 0 时作为窗口滑块的初值             |
| Performance | `TranslationCacheLimit` | `20000` | 翻译结果缓存条目上限。`0` 表示禁用缓存（不推荐）                                |

**安装后的默认状态：只开翻译。** 兜底扫描、运行期日志、调试日志、信息卡布局日志、漏译记录、最近命中、性能探针（需要额外性能） **全部默认关闭** ——

插件唯一的常驻成本就是中文字体图集。需要排查问题或给作者报漏翻时，在 `F11` 窗口里逐项打开即可  
（改动立即生效，配置文件的改动则需重启游戏）。独立 mod 词表不需要手动设置：检测到对应插件实际加载就会自动启用。

这些开关关掉后**并非不可用**，只是要先手动打开：

| 诊断项               | 默认 | 关掉后仍照常工作的部分                         | 重开方式                           |
| -------------------- | ---- | ---------------------------------------------- | ---------------------------------- |
| `LogMisses`（漏译记录） | 关  | `F11` 的「最近漏译」列表 —— 内存里 12 条环形缓冲，不落盘 | 窗口勾选「累积漏译」，或改配置（重启生效）          |
| 「记录最近命中」          | 关  | 窗口里的「累计 N 条」计数                      | 窗口勾选「记录最近命中」（**无配置项，仅本次运行有效**） |
| 性能探针              | 关  | 翻译功能完全不受影响（探针只负责读数）                 | 窗口勾选「性能探针」（**无配置项，仅本次运行有效**）   |

---

## 文件结构

### 安装后：插件目录

`<游戏>/BepInEx/plugins/NuclearOptionChineseLocalizationPatch/`

```
├─ NuclearOptionChineseLocalizationPatch.dll   插件本体
├─ Newtonsoft.Json.dll                         JSON 解析依赖
├─ translation.json                            通用词条
├─ templates.json                              整段模板（`~` 前缀）
├─ fragments.json                              拼接片段（`>>` / `<<` / `==` 前缀）
├─ scopes/                                     作用域词条（按语义域分文件）
│   ├─ ui.json                                界面控件
│   ├─ units.json                             单位兵器
│   ├─ world.json                             地图战报
│   ├─ mission.json                           任务目标
│   ├─ hud.json                               座舱读数
│   ├─ editor.json                            编辑器与多人
│   └─ misc.json                              未归类兜底
├─ mods/                                       独立 mod 词条目录（按实际加载自动载入）
│   ├─ boscali/                              Boscali Summer
│   │   ├─ general.json                       普通词条（9235 条）
│   │   ├─ scopes.json                        作用域词条（BS: 前缀，6139 条）
│   │   ├─ templates.json                     模板（674 条）
│   │   └─ fragments.json                     拼接片段（167 条）
│   └─ noinfantry/                           NOInfantry（含 BattleSpace）
│       ├─ general.json                       普通词条（1033 条）
│       ├─ scopes.json                        作用域词条（4136 条）
│       ├─ templates.json                     模板（605 条）
│       └─ fragments.json                     拼接片段（174 条）
├─ exclusions.json                             不翻译 / 保持英文名单
├─ force_scopes.json                           强制作用域名单
├─ font.ttf                                    中文字体
├─ missing.json                                ← 默认不生成（开启「累积漏译」后才写盘，可随时删）
└─ untranslated.json                           ← 同上
```

> 插件目录是**扁平**的：原版词表直接放在根下；独立 mod 的词条在 `mods/<mod>/` 里独立存放，
> 便于按实际加载的 mod 自动整目录启用/跳过。
>
> 词表为什么拆成多个文件、为什么按**语义域**拆作用域、以及独立 mod 为什么按**目录**分，
> 见 [`docs/ARCHITECTURE.md` §2.1](docs/ARCHITECTURE.md)。

### 仓库结构

```
├─ src/                              插件源码（35 个文件，约 10400 行）
│   ├─ LocalizationPlugin.cs             入口：启动编排、静态状态、热重载
│   ├─ Configuration/
│   │   └─ ModSettings.cs                    BepInEx ConfigEntry 封装
│   ├─ Core/                             翻译核心
│   │   ├─ TextLocalizer.cs                  流水线：整串 → 句式 → 片段 → 切片 + 结果缓存
│   │   ├─ LocalizationTable.cs              词表容器：载入、分类、三级回落查询
│   │   ├─ LargeMods.cs                      独立 mod 注册表（作用域前缀 / 根节点 / 词表目录 / 自动检测）
│   │   ├─ ExclusionRules.cs                 不翻译与保持英文名单
│   │   ├─ TextCanonicalizer.cs              模板键归一化与指纹
│   │   ├─ CaptureRules.cs                   通配捕获段的实值转写
│   │   ├─ KeyScrubber.cs                    键清洗
│   │   └─ TokenPatterns.cs                  全部正则的唯一出处
│   ├─ Patching/                         Harmony 补丁与防回写
│   │   ├─ TmpPatches.cs                     TMP 打点
│   │   ├─ LegacyUiPatches.cs                旧版 UI.Text 打点
│   │   ├─ PatchHelpers.cs                   补丁层公共入口
│   │   └─ RewriteGuard.cs                   防回写守护
│   ├─ UiMods/                           界面修整（几何 / 表格 / 滚动）
│   │   ├─ WeaponInfoCardPatches.cs          基地武器信息卡
│   │   ├─ WeaponInfoCardTable.cs            信息卡参数区表格化
│   │   ├─ WeaponInfoCardStabilizer.cs       信息卡几何稳定 + 描述滚动视图
│   │   ├─ PhysicalThreatAnchorFix.cs        Physical3D 威胁告警列表屏幕边界修复
│   │   ├─ PylonDropdownPatches.cs           挂架下拉框
│   │   ├─ PylonDropdownPopupPatches.cs      下拉弹层加宽与滚轮装配
│   │   ├─ DropdownWheelDriver.cs            弹层滚轮驱动组件
│   │   ├─ DropdownGeom.cs                   下拉弹层几何工具
│   │   ├─ RectGeom.cs                       矩形几何工具 + RectPin 快照
│   │   └─ WidgetWheel.cs                    滚轮轮询
│   ├─ Hosting/
│   │   └─ PluginHost.cs                     逐帧宿主：热键 / 兜底扫描 / 防回写驱动
│   ├─ Ui/
│   │   └─ SettingsWindow.cs                 F11 设置与诊断窗口
│   ├─ Diagnostics/
│   │   ├─ Log.cs                            日志封装
│   │   ├─ MissLog.cs                        漏译记录
│   │   ├─ HarmonySelfTest.cs                自打补丁验证 Harmony 是否真生效
│   │   ├─ RuntimeStatus.cs                  运行期状态快照
│   │   ├─ FrameWatch.cs                     卡顿取证：抓慢帧 + 三个周期性作业耗时
│   │   ├─ ScopeProbe.cs                     作用域探针：查「mod 文本为何没拿到它的前缀」
│   │   ├─ PerfProbe.cs                      性能探针
│   │   └─ ProbeDump.cs                      探针窗口落盘
│   └─ Resources/
│       ├─ PluginPaths.cs                    数据文件路径解析
│       └─ CjkFontProvider.cs                中文字体加载与 TMP 回退注册
├─ data/                             词表与资源
│   ├─ translation.json                  通用词条（原版 + 小 mod）
│   ├─ templates.json                    整段模板
│   ├─ fragments.json                    拼接片段
│   ├─ scopes/                           作用域词条，按语义域分 7 个文件（原版 + 小 mod）
│   ├─ mods/                             独立 mod 词条目录（功能边界，按实际加载整目录载入或跳过）
│   │   ├─ boscali/                        Boscali Summer
│   │   │   ├─ general.json                  普通词条（9235 条）
│   │   │   ├─ scopes.json                   作用域词条（BS: 前缀，6139 条）
│   │   │   ├─ templates.json                模板（674 条）
│   │   │   └─ fragments.json                拼接片段（167 条）
│   │   └─ noinfantry/                     NOInfantry（含 BattleSpace）
│   │       ├─ general.json                  普通词条（1033 条）
│   │       ├─ scopes.json                   作用域词条（4136 条）
│   │       ├─ templates.json                模板（605 条）
│   │       └─ fragments.json                拼接片段（174 条）
│   ├─ exclusions.json                   不翻译 / 保持英文名单
│   ├─ force_scopes.json                 强制作用域名单
│   └─ fonts/font.ttf                    中文字体
├─ docs/
│   ├─ ARCHITECTURE.md               架构、数据契约与实现理由
│   └─ RISKS.md                      性能与多人游戏风险详述
├─ tools/
│   ├─ check_data.py                 词表自检
│   ├─ _table_layout.py              词表布局的**唯一事实来源**
│   ├─ split_table.py                按布局规则切分 / 校验词表
│   ├─ make_release_zip.py           打包发布用的插件 zip
│   ├─ analyze_probe.py              分析探针落盘的 CSV
│   └─ review/                       翻译审核台（本机可视化校对工具，见其 README）
├─ README.md
├─ CHANGELOG.md                      版本改动记录
├─ LICENSE                           MIT 许可
├─ THIRD-PARTY-NOTICES.md            第三方组件声明
└─ NuclearOptionChineseLocalizationPatch.csproj
```

### 运行时生成的文件

| 文件                                        | 位置                | 说明                               |
| ------------------------------------------- | ------------------- | ---------------------------------- |
| `missing.json`                            | 插件目录              | 未翻译的**片段**（切片后的最小可翻译单元），补词表的工作清单 |
| `untranslated.json`                       | 插件目录              | 未翻译的**整段长文本**（≥ 80 字符）           |
| `probe-<时间>.csv`                         | 插件目录              | 性能探针的每秒窗口（仅开启探针时生成，见「自己量」）       |
| `LogOutput.log`                           | `BepInEx/`        | 启动与自检信息、补丁安装结果                   |
| `com.nuclearoption.zhcn.localization.cfg` | `BepInEx/config/` | 配置文件                             |

三个诊断文件**可以随时删除**，需要时会自动重建。

### 数据格式

词表是扁平的 `{ "原文": "译文" }`。除普通词条外还有五类特殊键：

| 前缀        | 用途                     | 例子                            |
| ----------- | ------------------------ | ------------------------------- |
| `[Scope]` | 限定作用域，区分同名不同义的原文（详见下节） | `[KillFeed]sank`              |
| `~`       | 整段模板（教程弹窗、含标签的长句）      | `~<b>Return</b>\nAlkyon AB-4` |
| `>>`      | 拼接前缀片段                 | `>>Warning : `                |
| `<<`      | 拼接后缀片段                 | `<< sank`                     |
| `==`      | 拼接中段片段                 | `== deployed at `             |

除键前缀外，模板键（`~`）里还有两个占位标记：

- **`{#}`** —— 一段**变化的数字**。查词时先试精确匹配，再试指纹，最后落到参数化模板：
  把原文中的数字段填进 `{#}` 完成匹配，译文里的 `{#}` 再按顺序回填这些数字。
  适合「除了一个数字全同」的文本（如 `~Requisition\n via Rank ({#})`）；
  模板键的固定段不能以数字开头，否则无法匹配。
- **`{*}`** —— 任意一段**变化的文本**（v2.0 新增）。用于「只有中间一段是变量」的句子，
  例如 mod 台词 `~{*} destroyed {*}`。它有两条守卫，避免吞掉本来该精确匹配的长文本：
  **精确整串词条优先**；原文超过 **180 字符**不适用通配。

片段键的长度与空格**都是语义的一部分**，写错一个空格就永不命中。完整规则见 [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md)。

### 作用域体系

游戏侧的「原始事实」只有两样：控件的 GameObject 名字，和往控件上设置的字符串。  
「作用域」是本插件借控件名造出来的匹配机制，分两层：

**运行时层（键里的 `[控件名]` 前缀，真正参与匹配）。** 补丁截获文本时，从被翻译  
的那个文本控件身上取 GameObject 名字当作用域（剥掉 Unity 克隆后缀 `(Clone)`）。  
比如飞行 HUD 武器名控件叫 `weaponName`，其词条就写成 `[weaponName]AGM-48`。  
查找顺序：先试 `[当前控件名]原文`，未命中回落裸键。`force_scopes.json` 是  
**强制作用域**名单——列在里面的控件仍然翻译，但只认「本作用域词条」与「裸键」  
两条**精确**路径，标签剥离 / 句式 / 片段 / 切片 / 模板等一切模糊处理一律绕过。  
这些控件是固定宽度的窄槽位（如 MFD 屏幕短缩写），一旦被改写就会拼出半中半英的  
残局或撑破原生排版，所以宁可整条保持英文。定义与副作用见  
[`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) 的 §2.5。

**维护层（分文件只是组织手段，与运行时无对应关系）。** 一个文件里混着多个控件的词条，
方括号里的名字才是真正的运行时作用域。词表按**两种不同的维度**拆开，别混为一谈：

| 维度 | 位置 | 拆分依据 | 是不是功能边界 |
| ---- | ---- | -------- | -------------- |
| 语义域 | `scopes/*.json` | 界面控件 / 单位兵器 / 座舱读数 … | **不是**。只为组织与加载性能，换成单个大文件行为完全一致 |
| 独立 mod | `mods/<mod>/*.json` | 按**所属 mod** 归目录 | **是**。检测到实际加载时整目录载入，未加载时不载入 |

**原版词条**（含小 mod，如 Aryx / Eroge / PB-22）在 `scopes/` 与 `translation.json`：

| 文件             | 条数 | 收录内容                                     |
| ---------------- | ----:| -------------------------------------------- |
| `ui.json`      | 1355 | 界面控件：按钮、标签、标题、提示、买卖与设置项                  |
| `units.json`   | 2564 | 单位兵器：飞机、武器、挂载、涂装、单位简介                    |
| `hud.json`     | 104 | 座舱读数：HUD 标签、飞控配平、发动机告警、雷达读数              |
| `world.json`   | 156 | 地图战报：基地与地图标签、击杀战报、HQ 播报                  |
| `misc.json`    | 1088 | **未归类兜底**（见下）                            |
| `editor.json`  | 61 | 编辑器与多人：任务/涂装编辑器、房间列表、输入设置                |
| `mission.json` | 36 | 任务目标：任务标题、目标、简报、升级态势                     |
| 合计             | 5364 | 另有 6231 条普通裸键（`translation.json`）与 666 条模板/片段 |

**独立 mod 词条**在 `mods/<mod>/`，与上面完全隔离：

| 文件 | 条数 | 说明 |
| ---- | ----:| ---- |
| `mods/boscali/general.json` | 9235 | Boscali Summer 的普通词条（**裸键，无 `[Scope]` 前缀**） |
| `mods/boscali/scopes.json`  | 6139 | Boscali Summer 的作用域词条（`BS:` 前缀） |
| `mods/boscali/templates.json` | 674 | Boscali Summer 的整段模板 |
| `mods/boscali/fragments.json` | 167 | Boscali Summer 的拼接片段 |
| `mods/noinfantry/general.json` | 1033 | NOInfantry（含 BattleSpace）的普通词条（裸键） |
| `mods/noinfantry/scopes.json`  | 4136 | NOInfantry 的作用域词条（`NOI:IMGUI` 与 `Label` 等） |
| `mods/noinfantry/templates.json` | 605 | NOInfantry 的整段模板 |
| `mods/noinfantry/fragments.json` | 174 | NOInfantry 的拼接片段 |

> **关于历史包袱。** 游戏本体没有 i18n 文件，词表最初是把「界面上见到的英文」连同 mod 文本一起
> 采集进来的，所以 `translation.json` / `scopes/` 里确实混进了约 50 条来自小 mod 的词条
> （机型名、武器名等），**目前无法按来源精确区分**。这是历史遗留，不是刻意的设计。
>
> 现在新增/独立的 mod 会按 `mods/<mod>/` 独立成目录并隔离（见上表），不再混入原版词表。
> 已迁出的有 Boscali Summer（16215 条）与 NOInfantry（含 BattleSpace，5948 条）——它们的大量
> **裸键**没有统一前缀、无从按作用域分文件，只能按目录整体隔离：未检测到对应 mod 加载时整个目录不读
> （此时只载入基础表 12199 条），界面上的相关文本保持英文。
> 其余小 mod（Aryx / Eroge / PB-22 等）体积小、更新少，仍留在原版词表里，暂不单独成目录。

> `misc.json` 是代码里的兜底分类（`FALLBACK_CATEGORY`）：某个作用域没进
> `_table_layout.py::SCOPE_GROUPS` 才会落到那里。当前装着 **656 个**未归类作用域
> （`Ares` / `Chatter` / `Operations` / `BoscaliSummer` 等，多是 mod 自己的日志与提示）。
> 它们能翻、但归置不整齐；补一个映射就会自动搬进对应文件。

**为什么大多数词条没有作用域（`translation.json` 里 6098 条裸键）？** 这是刻意的设计决策：

1. **裸键是全局兜底，一条顶多条。** 裸键对一切控件生效——"CONFIRM" 这类串无论出现在  
   哪个界面含义都一样，登记一条就覆盖所有出现位置；
2. **scoped 有静默漏译风险。** scoped 未命中时只回落裸键，若裸键也不存在就是无声缺口  
   （飞行 HUD 武器名曾因此整批漏译）。所以默认策略是**裸键优先，scoped 仅在必要时用**；
3. **「必要时」只有三种情况**：

   - **同串异义** —— 同一英文在不同控件含义不同（`LEFT` 在指标卡是「剩余」，在别处是「左侧」）；
   - **译文只在特定控件成立** —— 短槽位字数受限、格式化行；
   - **来自运行期漏译采集** —— `missing.json` 记录漏译时连控件名一起记了，补录时顺手写成
     scoped（295 个作用域里有 243 个只有一两条，这类长尾就是这么来的）。

---

## 从源码构建

需要 .NET SDK。仓库放在 `<游戏>/Git/<本仓库>` 时**零配置**即可构建：

```bash
dotnet build -c Release                 # 编译并部署 DLL
dotnet build -c Release -t:DeployData   # 全量同步数据文件到插件目录
```

> ⚠️ `-t:DeployData` **只同步数据文件、不触发编译**。改了 C# 之后想连数据一起部署，  
> 先 `-t:Rebuild`（强制重新编译并推 DLL），再 `-t:DeployData`。

游戏不在默认位置时，用 `-p:GameDir="D:\Games\Nuclear Option"`、设置环境变量  
`NUCLEAR_OPTION_DIR`，或复制 `GameDir.props.example` 为 `GameDir.props` 填入路径。

改完词表后跑一遍数据自检：

```bash
python tools/check_data.py
```

需要校对词表时，用自带的审核台：

```bash
python tools/review/review_server.py
```

## 反馈与贡献

- **报告漏翻**：按 `F11` 打开窗口，勾选「累积漏译到 missing.json / untranslated.json」，复现后把这两个文件附上。  
  （创意工坊物件名堆进清单属采集噪声，可以忽略。）
- **提交译文**：直接 PR 修改 `data/translation.json`；规模较大时先开 issue 说明口径。
- **改完词表**：跑 `python tools/check_data.py`，它会把编码、键唯一性、键序、  
  括号规范、废弃译法回流一次列出。

## 授权

本项目采用 **MIT 许可**，全文见 [`LICENSE`](LICENSE)。

**在 MIT 之下，你可以自由地使用、修改、再分发本项目（包括商业用途），只需保留版权声明。**

各部分的权利归属：

| 组成                    | 许可              | 权利方                |
| ----------------------- | ----------------- | --------------------- |
| 代码、工具、文档              | MIT             | 本项目                |
| `data/` 下的译文          | MIT             | 本项目译者              |
| `data/fonts/font.ttf` | **SIL OFL 1.1** | Adobe（思源黑体 CN）     |
| `Newtonsoft.Json.dll` | **MIT**         | James Newton-King  |
| 游戏原文（词表的键）            | 不在本项目可授权范围内     | Nuclear Option 开发商 |

> 本项目与 Nuclear Option 的开发方无任何关联，亦未获其授权或背书。

> 词表中有部分词条可追溯至**前身项目**（HunterCHCL），该项目未附许可证。  
> 对本项目而言这部分权利不在自己手中，故单独作出声明，详见  
> [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) 第 6 节。

第三方组件的完整声明（含许可全文）见 [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md)。

## 致谢

- [HunterCHCL](https://github.com/HunterCHCL) —— 前身汉化项目，本项目的翻译工作由此起步。
- [9138noms](https://github.com/9138noms) —— Nuclear Option 本地化工具链与游戏字符串清单，  
  发现了运行期采集覆盖不到的文本。
- **「核选项」第三方汉化包（XUnity.AutoTranslator 路线）的作者与贡献者** ——  
  其词表被用作**缺口清单与术语参照**：  
  英文原文是游戏事实、取自其词表，**全部译文由本项目自行撰写**，未复制其任何译文。  
  该包未附许可证，因此本项目的词表与代码**不包含也不继承**其任何内容；  
  两者的译名取舍差异（如舰级命名）以本仓库口径为准。  
  术语对照与差异分析见仓库外的工作报告，不随本仓库分发。  
  ⚠️ 该包与本插件**不能同时安装**（会双重翻译并互相破坏加载），详见「安装」一节。
- 所有提交 issue 反馈错译、漏译，以及提交译文 PR 的玩家。
