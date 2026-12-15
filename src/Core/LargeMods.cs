using System;
using System.Collections.Generic;

namespace NuclearOptionChineseLocalizationPatch.Core
{
    /// <summary>
    /// 一个「大型 mod」的汉化画像 —— 把原本散落在代码里的 <c>BS:</c> 字面量收拢成一处。
    ///
    /// <para><b>为什么要有这一层。</b>2026-12-12 之前的写法是把 Boscali Summer 的特征
    /// 硬编码在通用代码里：前缀字符串 <c>"BS:"</c>、判据 <c>StartsWith("Boscali")</c>、
    /// 自绘 HUD 的节点名 <c>"Word"</c>、数据链记录的根 <c>"BoscaliEventLog"</c>、
    /// 控制台前缀 <c>"AvConsole "</c>、以及 <c>BS:EvtLog → BS:HUD</c> 的父域回落。
    /// 这些字面量分散在 <c>PatchHelpers</c> 与 <c>LocalizationTable</c> 两个通用类里，
    /// 于是「原版逻辑」和「大修 mod 逻辑」在代码层完全没有边界：
    /// 没装该 mod 的玩家也要为这些判据付钱，改一个 mod 名要动好几个文件。</para>
    ///
    /// <para><b>本类只描述「这个 mod 长什么样」，不描述「怎么翻译」。</b>
    /// 判定与翻译仍由 <c>PatchHelpers</c> / <c>LocalizationTable</c> 负责，
    /// 但它们不再认识任何具体 mod 的名字 —— 只查这张表。</para>
    ///
    /// <para><b>开关语义（两级）。</b>
    /// <see cref="Installed"/> = 运行期是否检测到该 mod 的插件（不由用户改）；
    /// <see cref="Enabled"/> = 用户在配置 / F11 窗口里的开关；
    /// <see cref="Active"/> = 两者皆真才生效。未安装时即使开关是开也不生效 ——
    /// 这样「没装 mod 却开了开关」不会把 mod 的词条塞进界面。</para>
    /// </summary>
    internal sealed class LargeMod
    {
        /// <summary>稳定标识：配置项名、数据文件名、日志里的代号。全小写无空格。</summary>
        internal readonly string Id;

        /// <summary>给人看的名字（日志与 F11 窗口）。</summary>
        internal readonly string DisplayName;

        /// <summary>作用域前缀，如 <c>"BS:"</c>；代码里不再出现这个字面量。</summary>
        internal readonly string ScopePrefix;

        /// <summary>
        /// 判定「这棵 UI 属于该 mod」的祖先节点名前缀，可以有多个。
        ///
        /// <para><b>为什么是多个。</b>实体机取证（2026-12-13）：Boscali Summer 的界面
        /// 挂在**两套不同的根**下 ——</para>
        /// <list type="bullet">
        /// <item><c>BoscaliStrategic.Screen</c> / <c>BoscaliRadio.Screen</c> /
        ///       <c>BoscaliWeather.Screen</c> / <c>BoscaliMisc.Screen</c> —— 以 `Boscali` 开头；</item>
        /// <item><c>NOAvionics.Screen</c> / <c>NOAvionics.MapContext</c> /
        ///       <c>NOAvionics.CursorCue</c> / <c>NOAvionics.MapChrome</c> … —— **不以 `Boscali` 开头**。</item>
        /// </list>
        /// <para>而《联队配置》《航路》《机库》《飞行员》《战区》那几屏全在第二套下。
        /// 只认 <c>Boscali</c> 的判据对它们完全失效，于是这些文本落进本体作用域
        /// （实测：同一批 929 条漏译里，715 条拿到 <c>BS:</c>、214 条没拿到）。</para>
        /// </summary>
        internal readonly string[] RootNamePrefixes;

        /// <summary>该 mod 的专用词表文件（<c>data/scopes/</c> 下的文件名）。</summary>
        internal readonly string DataFile;

        /// <summary>
        /// 该 mod 的专用词条目录名（<c>data/mods/&lt;这个&gt;/*.json</c>）。
        ///
        /// <para><b>为什么需要目录而不是单个文件。</b>《按作用域分文件》只能隔离带
        /// <c>BS:</c> 前缀的词条；而 BS 那批「反编译穷举」进来的七千多条是**裸键**，
        /// 没有前缀、直接参与全局匹配 —— 关掉 mod 汉化也关不掉。
        /// 按目录分 + 整目录按开关跳过，才真的能把它们卸载掉。</para>
        /// </summary>
        internal readonly string ModDirectory;

        /// <summary>mod 自建航电控制台的节点名前缀（<c>"AvConsole "</c>），无则 null。</summary>
        internal readonly string ConsoleNodePrefix;

        /// <summary>mod 自绘 HUD 标签池的节点名（<c>"Word"</c>），无则 null。</summary>
        internal readonly string HudWordNodeName;

        /// <summary>自绘 HUD 的专用作用域，如 <c>"BS:HUD"</c>；无则 null。</summary>
        internal readonly string HudScope;

        /// <summary>数据链记录面板的根节点名（<c>"BoscaliEventLog"</c>），无则 null。</summary>
        internal readonly string EventLogRootName;

        /// <summary>数据链记录的细分作用域，如 <c>"BS:EvtLog"</c>；无则 null。</summary>
        internal readonly string EventLogScope;

        /// <summary>BepInEx 插件 GUID，用于「装没装」的权威检测。</summary>
        internal readonly string PluginGuid;

        /// <summary>插件/程序集名片段，GUID 查不到时的回退检测。</summary>
        internal readonly string AssemblyHint;

        /// <summary>运行期是否检测到该插件。由 <c>LocalizationPlugin</c> 在启动时填充。</summary>
        internal bool Installed;

        /// <summary>
        /// 用户开关（配置项）。<b>默认关闭</b> —— 大修 mod 的汉化完成度还低
        /// （字体错位 / 语义误译），由用户在 F11 里按需打开。
        ///
        /// <para>这里的初始值是「配置尚未绑定」时的兜底；配置绑定后由
        /// <c>ModSettings.ApplyLargeMods</c> 覆盖。两处都必须默认 false，
        /// 否则早期路径（例如配置读取前就有人查询）会短暂地按「开」处理。</para>
        /// </summary>
        internal bool Enabled = false;

        /// <summary>
        /// 真正生效：装了 <b>且</b> 用户没关。
        ///
        /// <para><b>为什么把 <see cref="Enabled"/> 放前面短路。</b>用户关掉时无论装没装都不生效，
        /// 语义最直接。未检测到安装则直接不生效 —— 否则「没装 mod 却开了开关」会把
        /// mod 词条塞进原版界面。</para>
        /// </summary>
        internal bool Active { get { return Enabled && Installed; } }

        internal LargeMod(
            string id, string displayName, string scopePrefix, string[] rootNamePrefixes,
            string dataFile, string modDirectory,
            string consoleNodePrefix, string hudWordNodeName, string hudScope,
            string eventLogRootName, string eventLogScope,
            string pluginGuid, string assemblyHint)
        {
            Id = id;
            DisplayName = displayName;
            ScopePrefix = scopePrefix;
            RootNamePrefixes = rootNamePrefixes;
            DataFile = dataFile;
            ModDirectory = modDirectory;
            ConsoleNodePrefix = consoleNodePrefix;
            HudWordNodeName = hudWordNodeName;
            HudScope = hudScope;
            EventLogRootName = eventLogRootName;
            EventLogScope = eventLogScope;
            PluginGuid = pluginGuid;
            AssemblyHint = assemblyHint;
        }
    }

    /// <summary>
    /// 大型 mod 注册表。**新增一个大修 mod 只要在这里加一条**，其余代码不需要改。
    ///
    /// <para><b>数据布局（2026-12-12 起）：一个大修 mod 独占一个目录。</b></para>
    /// <code>
    /// data/
    ///   translation.json   原版 + 小 mod（小 mod 不拆）
    ///   templates.json     原版模板
    ///   fragments.json     原版片段
    ///   scopes/*.json      原版作用域词条
    ///   mods/
    ///     boscali/         ← 大修 mod 各自一个文件夹
    ///       general.json   普通词条（含裸键）
    ///       scopes.json    作用域词条（BS: 前缀）
    /// </code>
    ///
    /// <para><b>为什么必须按 mod 分文件夹。</b>此前 BS 的词条有两种形态：带 <c>BS:</c> 前缀的
    /// 进了 <c>scopes/bs.json</c>（可分离），而 2026-10 那次「反编译穷举」一次性加进来的
    /// **七千多条裸键**没有前缀、直接躺在 <c>translation.json</c> 里 —— 于是「关掉 BS 汉化」
    /// 根本关不掉，那批词条仍然参与全局匹配。按目录分 + 整目录按开关跳过，才真的能卸载。</para>
    ///
    /// <para><b>小 mod 不拆。</b>Aryx / Eroge / PB-22 等体积小、更新少，它们的词条常与本体文本
    /// 交织（同一机型名多处出现）。拆分收益有限而维护成本高，统一留在原版词表。</para>
    /// </summary>
    internal static class LargeMods
    {
        /// <summary>Boscali Summer（波斯卡利之夏）。</summary>
        internal static readonly LargeMod BoscaliSummer = new LargeMod(
            id: "boscali",
            displayName: "Boscali Summer（波斯卡利之夏）",
            scopePrefix: "BS:",
            rootNamePrefixes: new[] { "Boscali", "NOAvionics" },
            dataFile: "bs.json",
            modDirectory: "boscali",
            consoleNodePrefix: "AvConsole ",
            hudWordNodeName: "Word",
            hudScope: "BS:HUD",
            eventLogRootName: "BoscaliEventLog",
            eventLogScope: "BS:EvtLog",
            pluginGuid: "com.marci.boscalisummer",
            assemblyHint: "BoscaliSummer");

        /// <summary>全部已登记的大修 mod。新增条目加在这里即可。</summary>
        internal static readonly LargeMod[] All = { BoscaliSummer };

        internal static LargeMod ById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < All.Length; i++)
                if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase)) return All[i];
            return null;
        }

        /// <summary>是否有任何大修 mod 处于生效状态。</summary>
        internal static bool AnyActive
        {
            get
            {
                for (int i = 0; i < All.Length; i++) if (All[i].Active) return true;
                return false;
            }
        }

        /// <summary>
        /// 按**祖先节点名**反查所属大修 mod。
        ///
        /// <para>判据：节点名长度 ≥ 前缀长度 + 2（避免 <c>Boscali</c> 这种裸前缀误命中），
        /// 且以该 mod 的**任一**根前缀开头。返回 null 表示「不是任何一个已登记大修 mod 的 UI」。</para>
        ///
        /// <para><b>为什么是「任一」而不是单值。</b>实测（2026-12-13）Boscali Summer 的界面
        /// 挂两套根：<c>Boscali*.Screen</c> 与 <c>NOAvionics.*</c>。只认后者会漏掉
        /// 联队/航路/机库/飞行员/战区那一整批 —— 它们占该 mod 漏译的 23%（214/929）。</para>
        /// </summary>
        internal static LargeMod ForNodeName(string nodeName)
        {
            if (string.IsNullOrEmpty(nodeName)) return null;
            for (int i = 0; i < All.Length; i++)
            {
                string[] prefixes = All[i].RootNamePrefixes;
                if (prefixes == null) continue;
                for (int j = 0; j < prefixes.Length; j++)
                {
                    string p = prefixes[j];
                    if (string.IsNullOrEmpty(p)) continue;
                    if (nodeName.Length >= p.Length + 2
                        && nodeName.StartsWith(p, StringComparison.Ordinal))
                    {
                        return All[i];
                    }
                }
            }
            return null;
        }

        /// <summary>按控制台节点名前缀反查（<c>AvConsole WMC</c> 之类）。</summary>
        internal static LargeMod ForConsoleNodeName(string nodeName)
        {
            if (string.IsNullOrEmpty(nodeName)) return null;
            for (int i = 0; i < All.Length; i++)
            {
                string p = All[i].ConsoleNodePrefix;
                if (p.Length > 0 && nodeName.Length > p.Length
                    && nodeName.StartsWith(p, StringComparison.Ordinal))
                {
                    return All[i];
                }
            }
            return null;
        }

        /// <summary>按作用域名反查（<c>BS:HUD</c> → Boscali Summer）。</summary>
        internal static LargeMod ForScope(string scope)
        {
            if (string.IsNullOrEmpty(scope)) return null;
            for (int i = 0; i < All.Length; i++)
            {
                string p = All[i].ScopePrefix;
                if (p.Length > 0 && scope.Length > p.Length
                    && scope.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                {
                    return All[i];
                }
            }
            return null;
        }

        /// <summary>
        /// <c>scopes/</c> 下这个文件名是否该被载入。
        ///
        /// <para>未安装 / 用户关掉的大修 mod ⇒ 它的专用文件**整个不读**。
        /// 这是「没装 mod 的玩家不为它付钱」在数据侧的唯一有效做法
        /// （加载器按键前缀分流、不看文件归属，所以只搬文件不改加载器等于白搬）。</para>
        /// </summary>
        internal static bool ShouldLoadDataFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return true;
            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i].DataFile, fileName, StringComparison.OrdinalIgnoreCase))
                    return All[i].Active;
            }
            return true;
        }

        /// <summary>
        /// <c>data/mods/&lt;目录&gt;</c> 这个目录是否该被载入（目录名 = 该 mod 的 <see cref="LargeMod.DataFile"/> 去掉 <c>.json</c>）。
        ///
        /// <para>未安装 / 用户关掉的大修 mod ⇒ 它的整个目录**跳过不读**。
        /// 这是「关掉就真的关掉」在数据侧的唯一有效做法：加载器是按键前缀分流的，
        /// 只把键搬进别的文件、不改这里，运行时一分钱都省不下来，界面上该翻的还会照翻。</para>
        /// </summary>
        internal static bool ShouldLoadModDirectory(string directoryName)
        {
            if (string.IsNullOrEmpty(directoryName)) return false;
            LargeMod mod = ByDirectory(directoryName);
            return mod == null || mod.Active;   // 未登记的子目录照读（向后兼容）
        }

        /// <summary>
        /// 目录名 → 大修 mod。<c>data/mods/</c> 下未登记的目录返回 null
        /// （照读，行为等同「不属于任何已登记 mod」）。
        /// </summary>
        internal static LargeMod ByDirectory(string directoryName)
        {
            if (string.IsNullOrEmpty(directoryName)) return null;
            for (int i = 0; i < All.Length; i++)
            {
                string dir = DirectoryNameOf(All[i]);
                if (string.Equals(dir, directoryName, StringComparison.OrdinalIgnoreCase)) return All[i];
            }
            return null;
        }

        /// <summary>
        /// 该 mod 的词条目录名（<c>data/mods/</c> 下的子目录名）。
        ///
        /// <para>由 <see cref="LargeMod.DataFile"/> 派生（<c>"bs.json"</c> → <c>"boscali"</c>
        /// 这种对应关系写死在这里会失去意义，所以取 <c>DataFile</c> 的文件名主干：
        /// 历史值是 <c>bs.json</c>，主干 <c>bs</c>。为了可读性，注册表里另行给出目录名。</para>
        /// </summary>
        private static string DirectoryNameOf(LargeMod mod)
        {
            return mod != null ? mod.ModDirectory : null;
        }

        /// <summary>该 mod 的词条目录（绝对路径）；未登记或未启用时为 null。</summary>
        internal static string DirectoryOf(string dataRoot, LargeMod mod)
        {
            if (string.IsNullOrEmpty(dataRoot) || mod == null || string.IsNullOrEmpty(mod.ModDirectory))
                return null;
            return System.IO.Path.Combine(dataRoot, "mods", mod.ModDirectory);
        }

        /// <summary>
        /// 检测某个大修 mod 是否已安装。
        ///
        /// <para><b>两条判据，先准后宽。</b>
        /// ① BepInEx 的插件 GUID 列表里有它 —— 权威；
        /// ② 已加载程序集里出现名字片段（<c>AssemblyHint</c>）—— 兜底，
        /// 用于插件以非标准方式注册、或 GUID 改版的情况。</para>
        ///
        /// <para>判「没装」的后果只是少翻一个 mod 的词，判「装了」的后果只是多付一份词表成本，
        /// 所以这里宁可放宽：任一判据成立即算装了。</para>
        /// </summary>
        internal static bool DetectInstalled(LargeMod mod)
        {
            if (mod == null) return false;
            if (mod.Installed) return true;          // 已确认过，不必反复探测

            if (IsPluginGuidLoaded(mod.PluginGuid)) return true;

            if (!string.IsNullOrEmpty(mod.AssemblyHint))
            {
                try
                {
                    System.Reflection.Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < asms.Length; i++)
                    {
                        string n = asms[i].GetName().Name;
                        if (n != null && n.IndexOf(mod.AssemblyHint, StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;
                    }
                }
                catch
                {
                    // 枚举程序集失败：当作未安装（保守），下次重载会再探一次。
                }
            }
            return false;
        }

        /// <summary>
        /// 查 BepInEx 的已加载插件表里有没有这个 GUID。
        ///
        /// <para><b>用反射而不是直接引用 <c>BepInEx.Bootstrap.Chainloader</c>。</b>
        /// 本类会被离线测试台（<c>tools/_excl_test</c>）以源码方式编译，
        /// 那个工程没有引用 BepInEx；直接引用会让测试台编译不过。
        /// 反射只在这里调用一次（每个 mod 一次），开销可以忽略。</para>
        /// </summary>
        private static bool IsPluginGuidLoaded(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return false;
            try
            {
                Type chainloader = Type.GetType(
                    "BepInEx.Bootstrap.Chainloader, BepInEx", throwOnError: false);
                if (chainloader == null) return false;

                System.Reflection.PropertyInfo infosProp =
                    chainloader.GetProperty("PluginInfos", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                object infos = infosProp != null ? infosProp.GetValue(null, null) : null;
                if (infos == null) return false;

                var dict = infos as System.Collections.IDictionary;
                if (dict != null)
                {
                    foreach (object key in dict.Keys)
                    {
                        string k = key as string;
                        if (k != null && string.Equals(k, guid, StringComparison.OrdinalIgnoreCase)) return true;
                    }
                    return false;
                }

                // 不是 IDictionary 时退到 IEnumerable + 反射取 Key。
                var enumerable = infos as System.Collections.IEnumerable;
                if (enumerable == null) return false;
                foreach (object kv in enumerable)
                {
                    if (kv == null) continue;
                    System.Reflection.PropertyInfo kp = kv.GetType().GetProperty("Key");
                    if (kp == null) continue;
                    string k = kp.GetValue(kv, null) as string;
                    if (k != null && string.Equals(k, guid, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch
            {
                // Chainloader 尚未初始化（早期调用）—— 落到程序集判据。
            }
            return false;
        }

        /// <summary>给日志与窗口用的一行状态。</summary>
        internal static string Describe()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < All.Length; i++)
            {
                LargeMod m = All[i];
                if (sb.Length > 0) sb.Append("；");
                sb.Append(m.DisplayName).Append('：');
                if (!m.Installed) sb.Append("未检测到");
                else sb.Append(m.Enabled ? "已开启" : "已关闭（默认，不翻译）");
            }
            return sb.ToString();
        }

        /// <summary>
        /// 已安装但被关掉的大修 mod 名字（逗号分隔）；全都没关时返回空串。
        /// 用于在启动日志里明确告诉用户「你装了它，但它的汉化默认是关的」——
        /// 否则用户会以为「装了汉化却还是英文」是插件没生效。
        /// </summary>
        internal static string DisabledButInstalled()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < All.Length; i++)
            {
                LargeMod m = All[i];
                if (m.Installed && !m.Enabled)
                {
                    if (sb.Length > 0) sb.Append('、');
                    sb.Append(m.DisplayName);
                }
            }
            return sb.ToString();
        }
    }
}