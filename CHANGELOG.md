# 更新日志

本文件记录本插件的版本改动，供维护与排查时回看。格式参考 [Keep a Changelog]。

> **数据与代码分离**：绝大多数改动只涉及 `data/` 词表 —— 这类改动在游戏里按 `F11` 热重载即生效，
> **不必重编译、不必重启游戏**。只有标注 **【代码】** 的改动才需要重新编译 DLL 并重启游戏。
> 术语变更与词表补录集中在各版本的「数据」小节。

版本号含义：**大版本** = 结构级变化（目录分层、加载机制）；**小版本** = 功能与缺陷修复；
**补丁** = 词表补录与文案。标签与 GitHub Release 一一对应。

---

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
