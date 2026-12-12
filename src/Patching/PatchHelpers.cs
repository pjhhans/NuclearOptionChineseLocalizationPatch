using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NuclearOptionChineseLocalizationPatch.Core;
using Host = NuclearOptionChineseLocalizationPatch.Hosting.PluginHost;

namespace NuclearOptionChineseLocalizationPatch.Patching
{
    /// <summary>
    /// 补丁层的公共入口。所有钩子都经过这里，保证「翻译—写回」的行为完全一致。
    ///
    /// <para><b>只写回含中文的结果</b>是收敛性的关键。若把一种英文写成另一种英文，
    /// 就会形成 A→B→A 的来回改写，文本每帧重建，表现为抖动。</para>
    /// </summary>
    internal static class PatchHelpers
    {
        /// <summary>
        /// 直接读写组件的底层文本字段，绕开 <c>text</c> 属性。
        ///
        /// <para>用 Harmony 的 FieldRef 委托而不是反射 FieldInfo：这些钩子挂在每帧都会执行的
        /// 路径上，HUD 上几十个文本组件意味着每秒上万次访问，反射调用会成为可观开销。</para>
        /// </summary>
        private static AccessTools.FieldRef<TMP_Text, string> _tmpField;
        private static AccessTools.FieldRef<Text, string> _legacyField;

        /// <summary>
        /// 「我们写下去的译文 → 它对应的原文」。
        ///
        /// <para>读回还原靠它，靠词表的反向索引不够 —— 模板与片段拼接的结果
        /// 是运行期拼出来的，词表里并没有"译文→原文"这一项。</para>
        /// </summary>
        private static readonly System.Collections.Generic.Dictionary<string, string> WrittenOriginal =
            new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal);

        private const int WrittenOriginalLimit = 8192;

        private static void Remember(string translation, string original)
        {
            if (WrittenOriginal.Count >= WrittenOriginalLimit) WrittenOriginal.Clear();
            WrittenOriginal[translation] = original;
        }

        static PatchHelpers()
        {
            try
            {
                _tmpField = AccessTools.FieldRefAccess<TMP_Text, string>("m_text");
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Warn("无法访问 TMP_Text.m_text，原地翻译与防回写将不可用：" + ex.Message);
            }
            try
            {
                _legacyField = AccessTools.FieldRefAccess<Text, string>("m_Text");
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Warn("无法访问 UI.Text.m_Text：" + ex.Message);
            }
        }

        /// <summary>
        /// 从组件推断作用域。用 GameObject 名是有意的：游戏给 HUD 上每个文本对象都起了
        /// 有语义的名字（<c>countermeasureName</c> / <c>weaponName</c> / <c>InfoText</c> …），
        /// 而词表正是按这些名字分组登记的。
        ///
        /// <para><b>必须剥掉 Unity 自动加的重名后缀。</b>同一预制体被实例化多次时，Unity 会把
        /// 后续实例命名为 <c>average (1)</c> / <c>throttleLabel (2)</c>。这些名字永远命中不了
        /// 按 <c>average</c> / <c>throttleLabel</c> 登记的作用域词条，于是静默退化到全局匹配 ——
        /// 部分文本还能翻、部分翻不出，是最难排查的那种故障。</para>
        /// </summary>
        internal static string ScopeOf(Component comp)
        {
            if (comp == null) return "Unknown";
            string name = comp.gameObject.name;
            if (string.IsNullOrEmpty(name)) return "Unknown";

            // 先做一次字符速判，绝大多数名字不以 ')' 结尾，省掉正则。
            if (name[name.Length - 1] == ')') name = UnityDuplicateSuffix.Replace(name, string.Empty);
            if (name.Length == 0) return "Unknown";

            // ★ 第三方大修 mod 的 UI 对象名极其通用（Title / Value / Label / Text / Caption …），
            //   与游戏本体的作用域名**逐字重合**：本体有 [Label] 112 条、[Title] 63 条、
            //   [Name] 45 条、[Text] 35 条。不隔离的话，mod 的 "Label" 会直接查本体的
            //   [Label] 分表，命中即串味（同一串英文在两个界面含义不同，译文张冠李戴）。
            //   mod 文本因此得到 BS: 前缀，与本体彻底分表。
            //
            //   ★ 2026-12-12 重构：判据与前缀不再写死在这里，改为查 Core.LargeMods 注册表。
            //   未安装（或用户关掉）该 mod 时 ModOf 恒为 null，整条路径与「没有大修 mod」等价。
            LargeMod mod = ModOf(comp);
            if (mod != null)
            {
                int room = 40 - mod.ScopePrefix.Length;   // 作用域名上限 40（见 ScopePrefixMax）
                if (name.Length > room) name = name.Substring(0, room);
                return mod.ScopePrefix + name;
            }
            return name;
        }

        /// <summary>
        /// 大修 mod 隔离总开关。关掉后所有 mod 文本都退回本体作用域
        /// （仅用于排查「是不是隔离本身造成的问题」，日常不要动）。
        /// </summary>
        internal static bool ModScopeEnabled { get; set; } = true;

        /// <summary>
        /// 祖先链上是否有某个**已生效大修 mod** 的节点；有则返回该 mod。
        /// 结果按 Transform 缓存 —— 本方法在每次潜在翻译时都会被调用
        /// （HUD 上每秒上万次），向上遍历虽有缓存，仍要避免重复走父链。
        /// </summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Transform, string> ModUiCache =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Transform, string>();

        /// <summary>
        /// 向上走多少层去找 mod 根节点。
        ///
        /// <para><b>2026-12-12 由 12 提到 24。</b>实机漏译证明 12 层不够：Boscali Summer 的
        /// 新界面（战略指挥 / 战争内阁 / 编队名册）文本层级是
        /// 「Screen &gt; 页 &gt; 卡片 &gt; 区块 &gt; 行 &gt; 单元格 &gt; 标签」，
        /// 根节点 <c>BoscaliStrategic.Screen</c> 经常落在 12 层之外，
        /// 于是同一批文本里同名列一半带 <c>BS:</c>、一半不带（<c>[Text]</c> 82 vs <c>[BS:Text]</c> 78）。</para>
        ///
        /// <para>每次多走 12 层只是一次纯字符串比较，且**一生只走一次**（按 Transform 缓存）；
        /// 判定成本仍在原处。上限 24 层已覆盖实测最深的一条链（见日志「作用域探针」）。</para>
        /// </summary>
        private const int ModRootSearchDepth = 24;

        private static LargeMod ModOf(Component comp)
        {
            if (comp == null || !ModScopeEnabled) return null;
            Transform t = comp.transform;
            if (t == null) return null;

            string cached;
            if (ModUiCache.TryGetValue(t, out cached))
                return cached == null ? null : LargeMods.ById(cached);

            LargeMod mod = null;
            Transform cur = t;
            // 「不是 mod」也要缓存：本体 HUD 的文本每秒被查上万次，
            // 每次都向上走 24 层父链是不可接受的。缓存后每个 Transform 一生只走一次。
            for (int depth = 0; depth < ModRootSearchDepth && cur != null; depth++)
            {
                LargeMod m = LargeMods.ForNodeName(cur.name);
                if (m != null && m.Active)
                {
                    mod = m;
                    break;
                }
                cur = cur.parent;
            }

            // 目标框架是 .NET Framework（Mono），ConditionalWeakTable 没有 AddOrUpdate，
            // 用 Remove + Add 代替；都在主线程，无并发问题。
            ModUiCache.Remove(t);
            ModUiCache.Add(t, mod != null ? mod.Id : null);
            return mod;
        }

        /// <summary>父链第 <paramref name="depth"/> 层的节点名；越界返回 null。</summary>
        private static string NameAt(Transform t, int depth)
        {
            Transform cur = t;
            for (int i = 0; i < depth && cur != null; i++) cur = cur.parent;
            return cur != null ? cur.name : null;
        }

        /// <summary>
        /// 探针专用：不管 <see cref="ModRootSearchDepth"/> 的门槛，一直向上找 mod 根节点，
        /// 返回它所在的层号（0 = 自身）；走完都没找到返回 -1。
        ///
        /// <para><b>只在探针开启时调用</b>（每个节点一生一次，结果也进缓存外的旁路统计），
        /// 用来区分「深度不够」与「根本不在 mod 子树里」—— 这两种成因的修法完全不同。</para>
        /// </summary>
        private static int FindModRootDepth(Transform t)
        {
            Transform cur = t;
            for (int depth = 0; depth < Diagnostics.ScopeProbe.ChainDepth && cur != null; depth++, cur = cur.parent)
            {
                if (Core.LargeMods.ForNodeName(cur.name) != null) return depth;
            }
            return -1;
        }

        /// <summary>该组件是否属于某个已生效的大修 mod（供其它模块判定）。</summary>
        internal static bool IsLargeModUi(Component comp)
        {
            return ModOf(comp) != null;
        }

        /// <summary>Unity 的重名后缀，形如 <c>" (3)"</c>。</summary>
        private static readonly System.Text.RegularExpressions.Regex UnityDuplicateSuffix =
            new System.Text.RegularExpressions.Regex(
                @"\s*\(\d+\)$", System.Text.RegularExpressions.RegexOptions.Compiled);

        // ---------------------------------------------------------------- 控制台作用域

        /// <summary>
        /// mod 自建航电控制台（NOAvionics 的 <c>AvConsole</c>）的**备选作用域**，如
        /// <c>"BS:AvConsole WMC"</c>；不在控制台里则返回 null。
        ///
        /// <para><b>为什么需要这一层。</b>控制台整棵子树用的都是 mod 的通用节点名
        /// （<c>Title</c>/<c>Label</c>/<c>Value</c>…），逐字撞上本体的作用域名。
        /// 实锤：WMC 中队控制台标题是 <c>AvText.Make(root, "Title", …, "WING")</c>
        /// （<c>WmcPanel.cs:366</c> 的 <c>AvConsole.Build(content, "WMC", "WING", …)</c>），
        /// 于是命中挂载界面挂点组那条 <c>[Title]WING = 翼下</c>，控制台标题永远显示「翼下」；
        /// 五个选项卡同理，<c>Control WING</c> 里的 <c>Label</c> 命中 <c>[label]WING = 机翼</c>。
        /// 而控制台根节点叫 <c>"AvConsole WMC"</c>、不在 <c>Boscali*</c> 命名空间里，
        /// 上面那套 <c>BS:</c> 隔离对它不生效。</para>
        ///
        /// <para><b>为什么不在 <see cref="ScopeOf"/> 里直接换返回值。</b>那会把整棵子树的叶子
        /// 作用域一次全换掉，靠叶子名命中的既有译文会一起失效，回归面太大。这里只提供
        /// 「备选作用域」，由 <see cref="TryLocalize"/> **先精确查它、查不到再走原路** ——
        /// 只有显式登记过的键才会改变行为，其余逐字不变。</para>
        ///
        /// <para><b>成本。</b>按 Transform 缓存（<c>ConditionalWeakTable</c>），每个文本节点
        /// 一生只向上走一次父链；之后每条文本多一次字典探测（约 30 ns），
        /// 且只发生在 mod 航电控制台内部（几十个节点），不在 HUD 主路径上。</para>
        /// </summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Transform, string> ConsoleScopeCache =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Transform, string>();

        private static string ConsoleScopeOf(Component comp)
        {
            if (comp == null || !ModScopeEnabled) return null;
            Transform t = comp.transform;
            if (t == null) return null;

            string cached;
            if (ConsoleScopeCache.TryGetValue(t, out cached)) return cached;

            string scope = null;
            Transform cur = t;
            // 深度 8：Title 直接挂在根下（1 层）；选项卡标签是 根 > Tabs > Control X > Label（3 层）；
            // 页面内的按钮文字更深一头（根 > Page > Section > Row > Button > Label，5–6 层），
            // 原来卡在 5 层会把绘图工具栏那种按钮漏掉（2026-10-30）。缓存后每个节点只走一次。
            for (int depth = 0; depth < 8 && cur != null; depth++)
            {
                LargeMod mod = LargeMods.ForConsoleNodeName(cur.name);
                if (mod != null && mod.Active)
                {
                    int room = 40 - mod.ScopePrefix.Length;
                    string n = cur.name;
                    scope = mod.ScopePrefix + (n.Length > room ? n.Substring(0, room) : n);
                    break;
                }
                cur = cur.parent;
            }

            ConsoleScopeCache.Remove(t);
            ConsoleScopeCache.Add(t, scope);
            return scope;
        }

        /// <summary>
        /// mod 自绘 HUD 的**备选作用域**（Boscali Summer 的 <c>Hud</c> 模块），
        /// 值见 <see cref="LargeMod.HudScope"/>（<c>BS:HUD</c>）。
        ///
        /// <para><b>为什么要单独成域。</b>这个模块不是用 TMP 组件摆文字，而是
        /// <c>ScopeText</c> 自己开一个 <b>固定 12 px 网格</b> 的标签池，逐词
        /// <c>SetCharArray</c> 画上去（坐标、字号、列宽全部按 <c>DesignAdvance = 0.65 em</c>
        /// 的等宽拉丁字面算死）。所以它的词是**独立语义**，与本体同名词条冲突：
        /// HUD 的 <c>CLEAR</c> 是「无威胁」，本体词表里 <c>CLEAR = 清除</c>；
        /// HUD 的 <c>GEAR</c> 是起落架状态灯，<c>SAFE</c> 是武器保险，都落在本体
        /// 同名键上，一旦串味就是错的。</para>
        ///
        /// <para><b>判据。</b>这个模块的标签对象名固定是 <c>"Word"</c>
        /// （<c>ScopeText.NewLabel</c> 里 <c>new GameObject("Word", …)</c>），
        /// 且挂在 <c>Boscali*</c> 根下（<c>StatusPanel</c> 的根叫
        /// <c>"BoscaliStatusPanel"</c>），所以「名字 = Word 且在 mod 子树内」即可，
        /// 与本体任何节点都不会撞。</para>
        ///
        /// <para><b>成本。</b>按 Transform 缓存（<c>ConditionalWeakTable</c>），
        /// 每个标签对象一生只走一次父链；之后每条文本多一次表探测（约 30 ns）。
        /// HUD 上标签池是按帧复用的（几十个），且只在文字变化时才调
        /// <c>SetCharArray</c>，稳定画面下等于零。</para>
        /// </summary>
        internal static string HudScopeName
        {
            get { return LargeMods.BoscaliSummer.HudScope; }
        }

        /// <summary>
        /// 数据链记录（mod HUD 的 <c>DL EVT LOG</c> 面板）的独立作用域。
        ///
        /// <para><b>为什么要再切一层。</b>这个面板的每一行是「名字 + 连接词 + 名字」若干
        /// 独立 span，名字来自 vanilla 播报、被 mod 统一转成大写（<c>FGA-57 ANVIL</c>），
        /// 而 mod 排版把列位按 <c>ScopeText.DesignAdvance = 0.65 em</c> 的**英文字符宽度**
        /// 算死 —— 名字一旦翻成中文（一字 1 em），后续 span 的起点就错位：窄了留空洞、
        /// 宽了直接粘连（<c>冲击者防空导弹车拦截了</c>）。</para>
        ///
        /// <para><b>为什么不能直接放在 <see cref="HudScopeName"/> 里做。</b>那个域覆盖整个
        /// mod HUD（提示条、STORES 页签、状态栏…），把装备名在那里登记成「不译」会连带
        /// 把它们一起变回英文 —— 2026-10-30 实机就是这样误伤的。数据链记录有独立的根
        /// <c>BoscaliEventLog</c>（<c>StatusPanel</c> 里 <c>CornerRoot("BoscaliEventLog")</c>
        /// → <c>"Log"</c> → <c>"Words"</c> → 标签 <c>"Word"</c>），按父链就能隔开。</para>
        ///
        /// <para><b>失配降级。</b>mod 改名时这里认不出 <c>BoscaliEventLog</c>，一律退回
        /// <see cref="HudScopeName"/> —— 行为与加这一层之前完全一致（名字继续按中文显示），
        /// 不报错、不影响其它任何文本。</para>
        /// </summary>
        internal static string EventLogScopeName
        {
            get { return LargeMods.BoscaliSummer.EventLogScope; }
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Transform, string> HudWordCache =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Transform, string>();

        /// <summary>
        /// 这个组件是大修 mod 自绘 HUD 的哪个词，返回它的作用域名；不是 HUD 词则 <c>null</c>。
        ///
        /// <para><c>"Word"</c> 是 <c>ScopeText.NewLabel</c> 里写死的标签名，挂在
        /// mod 根子树下；数据链记录再往下认一层（<c>BoscaliEventLog</c>）。
        /// 两个名字都来自 <see cref="LargeMods"/> 注册表，本方法不认识具体 mod。</para>
        /// </summary>
        internal static string HudWordScopeOf(Component comp)
        {
            if (comp == null || !ModScopeEnabled) return null;
            Transform t = comp.transform;
            if (t == null) return null;

            string cached;
            if (HudWordCache.TryGetValue(t, out cached)) return cached;

            // 先比名字（一次比较，绝大多数节点当场退出），再判 mod 子树。
            string scope = null;
            string wordName = t.name;
            if (!string.IsNullOrEmpty(wordName))
            {
                LargeMod mod = ModOf(comp);
                if (mod != null
                    && string.Equals(wordName, mod.HudWordNodeName, StringComparison.Ordinal)
                    && mod.HudScope != null)
                {
                    scope = mod.HudScope;
                    // 数据链记录：BoscaliEventLog / Log / Words / Word —— 最多 4 层就到根。
                    if (mod.EventLogRootName != null && mod.EventLogScope != null)
                    {
                        Transform cur = t.parent;
                        for (int depth = 0; depth < 4 && cur != null; depth++, cur = cur.parent)
                        {
                            if (string.Equals(cur.name, mod.EventLogRootName, StringComparison.Ordinal))
                            {
                                scope = mod.EventLogScope;
                                break;
                            }
                        }
                    }
                }
            }

            HudWordCache.Remove(t);
            HudWordCache.Add(t, scope);
            return scope;
        }

        /// <summary>这个组件是不是 mod HUD 的一个词（<c>ScopeText</c> 的标签池成员）。</summary>
        internal static bool IsHudWord(Component comp)
        {
            return HudWordScopeOf(comp) != null;
        }

        /// <summary>已经报过「HUD 放不下」的原文（同一串只报一次）。</summary>
        private static readonly System.Collections.Generic.HashSet<string> HudTooWideSeen =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        private static int _hudTooWideBudget = 80;

        /// <summary>
        /// 记一条「译文比字格子宽，所以保持英文」。
        ///
        /// <para>HUD 的列宽是按等宽拉丁算死的（<c>ScopeText.DesignAdvance = 0.65 em</c>），
        /// 中文一字 1 em，超出就被 <c>RectMask2D</c> 裁掉半个字。这种情况下保持英文比
        /// 画一半更好，但必须留下线索 —— 否则「明明有译文却不显示」又会变成要靠猜的问题。
        /// 同一串只报一次，预算 80 条。</para>
        /// </summary>
        internal static void ReportHudTooWide(string original, string translated)
        {
            if (_hudTooWideBudget <= 0) return;
            if (!HudTooWideSeen.Add(original)) return;
            _hudTooWideBudget--;
            Diagnostics.Log.Warn("[HUD] 放不进格子，保持英文：「" + original + "」→「" + translated + "」");
        }

        /// <summary>
        /// 控件不解析富文本时，把译文里的标签剥掉。
        ///
        /// <para>mod 自绘 HUD（<c>ScopeText</c> 的标签池）是逐字上屏、且这些组件
        /// <c>richText = false</c>：标签不会被解析，只会<b>原样画出来</b>。
        /// 2026-10-30 实机屏幕上直接出现「武器保险 &lt;b&gt;已开启&lt;/b&gt;」。</para>
        ///
        /// <para>游戏自己的通报框是 <c>richText = true</c>，同一条词条在那里需要保留加粗 ——
        /// 所以剥不剥标签必须按<b>控件能力</b>决定，不能写死在词表里（写死就会牺牲另一处）。</para>
        /// </summary>
        private static string FitRichText(Component comp, string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('<') < 0) return text;

            bool parses;
            var tmp = comp as TMP_Text;
            if (tmp != null) parses = tmp.richText;
            else
            {
                var legacy = comp as Text;
                if (legacy == null) return text;   // 认不出控件类型：按「能解析」处理，保持原样
                parses = legacy.supportRichText;
            }
            if (parses) return text;

            return Core.TokenPatterns.Tag.Replace(text, string.Empty);
        }

        /// <summary>
        /// 多行译文 + 纵向截断（Ellipsis/Truncate）的预防放行。
        ///
        /// <para><b>形状。</b>mod 通讯行是「表头\n正文」一整个 TMP 对象，mod 在
        /// <c>Show()</c> 时用<b>英文原文</b> <c>GetPreferredValues</c> 算好行高、
        /// <c>overflowMode = Ellipsis</c>，此后每帧按这个高度摆放矩形。译文含中文后，
        /// 回退字体的行高（ascent+descent）比拉丁字体大 —— 第二行（正文）超出按英文算的框，
        /// TMP 纵向截断把正文整行的字符全部不生成。表头还在 ⇒ <c>characterCount &gt; 0</c>
        /// ⇒ 现有自愈通道（<c>RepairStuck</c>，只认「整条 0 字符」）对此失明。</para>
        ///
        /// <para><b>表现。</b>关翻译英文正常、开翻译正文消失（2026-10-30 实机：AWACS
        /// 通讯行空白）；此前「僚机紧急（黄色）台词整行蒸发」同此机制。</para>
        ///
        /// <para><b>为什么只放行多行。</b>宽度方向的 Ellipsis/Truncate 是刻意的排版设计
        /// （列表、长句单行省略），动它会溢出边框；纵向截断在这个游戏里
        /// 只在「mod 按英文算高 + 译文含中文」这一种组合下造成整行消失，
        /// 所以判据收在「译文含 \n」上。<see cref="RepairStuck"/> 的第①步
        /// （Ellipsis→Overflow）与本处是同一动作，那里是事后救、这里是事前防。</para>
        /// </summary>
        private static void RelaxVerticalTruncation(Component comp, string translated)
        {
            if (string.IsNullOrEmpty(translated) || translated.IndexOf('\n') < 0) return;
            var tmp = comp as TMP_Text;
            if (tmp == null) return;
            TextOverflowModes om = tmp.overflowMode;
            if (om == TextOverflowModes.Ellipsis || om == TextOverflowModes.Truncate)
                tmp.overflowMode = TextOverflowModes.Overflow;
        }

        /// <summary>
        /// 尝试翻译。返回 true 表示应当写回（结果与原文不同且确实含中文）。
        /// </summary>
        internal static bool TryLocalize(string original, Component comp, out string translated)
        {
            translated = original;
            if (string.IsNullOrEmpty(original)) return false;

            // 看门狗：逐帧宿主会在场景加载时被 Unity 一并销毁。这条路径是翻译命中的
            // 必经之处，也就是最后一道重建机会。宿主已存在时它只做一次静态字段比较。
            Host.Ensure();

            var localizer = LocalizationPlugin.Localizer;
            if (localizer == null) return false;

            // 「作用域推断」段（性能探针，默认关）：每次潜在翻译一次，含原生 name 编组。
            long probeScope = Diagnostics.PerfProbe.Begin();
            string scope = ScopeOf(comp);
            // mod 自绘 HUD 的标签池：作用域直接换成 HUD 专用域。
            // 它每个标签的节点名都叫 "Word"（ScopeOf 会给出 "BS:Word"），
            // 拿这个当作用域既没意义、又让 HUD 的 CLEAR/GEAR/SAFE 落在本体同名词条上。
            string hudScope = HudWordScopeOf(comp);
            if (hudScope != null) scope = hudScope;
            Diagnostics.PerfProbe.End(Diagnostics.PerfProbe.Seg.ScopeOf, probeScope);

            // 作用域探针（默认关）：留一条「本该属于某个大修 mod、却没拿到它的前缀」的取证记录。
            // 只在已安装某个大修 mod、且当前文本落进本体作用域时记录，避免原版玩家的日志被灌满。
            if (Diagnostics.ScopeProbe.Enabled && hudScope == null
                && Core.LargeMods.AnyActive
                && Core.LargeMods.ForScope(scope) == null)
            {
                Diagnostics.ScopeProbe.Note(
                    original, scope,
                    Diagnostics.ScopeProbe.DescribeChain(d => NameAt(comp.transform, d)),
                    FindModRootDepth(comp.transform));
            }

            // 备选作用域：先试「更细的那一层」，只认精确登记，未登记则原路返回、行为不变。
            //   · mod 航电控制台（AvConsole）—— 叶子名是 Title/Label，会被本体同名词条串味；
            //   · mod 自绘 HUD（ScopeText 的 "Word" 标签池）—— CLEAR/GEAR/SAFE 与本体
            //     同名不同义，见 HudScopeName 的注释。
            string altScope = ConsoleScopeOf(comp);
            if (altScope == null && hudScope != null) altScope = hudScope;

            // ★ 翻译关掉时**不能走这条快捷路**：它绕开了 LocalizeInner 的「关翻译就还原」分支
            //   （③ Restore），会继续把中文写回控件 —— 表现为「关了翻译，mod HUD 和数据链
            //   记录整片还是中文，而普通文本已经变回英文」（2026-10-30 实机）。
            //   这里让开，落到下面的 localizer.Localize 主路径，由 ③ 统一还原。
            if (altScope != null && localizer.Enabled)
            {
                string altHit = LocalizationPlugin.Table.LookupScoped(altScope, original);
                if (altHit != null && altHit != original && Core.TextLocalizer.HasChinese(altHit))
                {
                    translated = FitRichText(comp, Core.TextLocalizer.KeepEdgeSpaces(original, altHit));
                    RelaxVerticalTruncation(comp, translated);
                    Remember(altHit, original);
                    RewriteGuard.Track(comp, original, altHit);
                    Host.NotifyTranslationActivity();
                    LocalizationPlugin.NotifyLocalized(comp as TMP_Text);
                    return true;
                }
            }

            string result = localizer.Localize(original, scope);
            if (result == original || !Core.TextLocalizer.HasChinese(result)) return false;

            translated = FitRichText(comp, result);
            RelaxVerticalTruncation(comp, translated);
            Remember(result, original);
            RewriteGuard.Track(comp, original, result);
            // 新内容真的翻出来了 —— 告诉兜底扫描「界面在变」，把空闲退避清零，
            // 并让下一轮扫描尽快跟上（有些文本绕过 setter，只有扫描才够得着）。
            Host.NotifyTranslationActivity();
            // 翻译刚写进去就把对象登记下来：TMP 可能因为「行高不够 + Ellipsis」把整条中文清零，
            // 下一帧的自愈通道会立刻把它救回来（详见 LocalizationPlugin.RepairStuck）。
            LocalizationPlugin.NotifyLocalized(comp as TMP_Text);
            return true;
        }

        /// <summary>
        /// 原地翻译组件当前持有的文本。用于 <c>OnEnable</c> 这类"预制体自带英文默认值、
        /// 不经过任何 setter"的场景。
        /// </summary>
        /// <returns>是否真的改写了文本。兜底扫描靠它统计「本轮翻到东西没有」，
        /// 作为空闲退避的信号 —— 什么都不改的扫描才允许拉长间隔。</returns>
        internal static bool LocalizeInPlace(Component comp)
        {
            if (!IsSupported(comp)) return false;
            try
            {
                string current = Read(comp);
                if (string.IsNullOrEmpty(current)) return false;

                string translated;
                if (!TryLocalize(current, comp, out translated)) return false;

                // 直接写字段，避开 setter —— 否则会触发我们自己的 set_text 钩子，
                // 虽然幂等短路能兜住，但白白多走一遍完整流水线。
                Write(comp, translated);
                return true;
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Debug("原地翻译失败：" + ex.Message);
                return false;
            }
        }

        /// <summary>读取组件当前文本（优先走底层字段）。供防回写使用。</summary>
        internal static string Read(Component comp)
        {
            var tmp = comp as TMP_Text;
            if (tmp != null) return _tmpField == null ? null : _tmpField(tmp);

            var legacy = comp as Text;
            if (legacy != null) return _legacyField == null ? null : _legacyField(legacy);

            return null;
        }

        /// <summary>写回组件文本（优先走底层字段）。供防回写使用。</summary>
        internal static void Write(Component comp, string value)
        {
            var tmp = comp as TMP_Text;
            if (tmp != null) { if (_tmpField != null) _tmpField(tmp) = value; return; }

            var legacy = comp as Text;
            if (legacy != null) { if (_legacyField != null) _legacyField(legacy) = value; }
        }

        /// <summary>某个组件的文本能否被我们读写（字段反射成功且类型受支持）。</summary>
        internal static bool IsSupported(Component comp)
        {
            if (comp is TMP_Text) return _tmpField != null;
            if (comp is Text) return _legacyField != null;
            return false;
        }

        /// <summary>
        /// 把组件上的中文还原回英文。供「关闭翻译」使用。
        ///
        /// <para>这里<b>刻意不</b>套用 <see cref="TryLocalize"/> 的「只写含中文的结果」收敛性限制 ——
        /// 该限制的目的是防止英文↔英文来回改写，而这里的目标恰恰是写回英文。</para>
        /// </summary>
        internal static void RevertInPlace(Component comp)
        {
            if (!IsSupported(comp)) return;
            try
            {
                string current = Read(comp);
                string original;
                if (!TryLookupOriginal(current, out original)) return;
                Write(comp, original);
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Debug("还原失败：" + ex.Message);
            }
        }

        /// <summary>当前文本是中文时，反查出它对应的英文原文。</summary>
        private static bool TryLookupOriginal(string current, out string original)
        {
            original = null;
            if (string.IsNullOrEmpty(current)) return false;
            if (!Core.TextLocalizer.HasChinese(current)) return false;

            // 优先查「我们写下去的那一份」：模板与片段拼接的结果是运行期拼出来的，
            // 词表的反向索引里根本没有这一项。
            if (WrittenOriginal.TryGetValue(current, out original) && !string.IsNullOrEmpty(original))
            {
                return true;
            }

            var localizer = LocalizationPlugin.Localizer;
            return localizer != null && localizer.TryReverseLookup(current, out original)
                   && !string.IsNullOrEmpty(original);
        }

        /// <summary>
        /// 读回还原：把中文译文反查回英文原文。
        ///
        /// <para><b>为什么必须做。</b>游戏里大量「读回比较后再写回」的用法，例如
        /// <c>if (weaponName.text != info.shortName) weaponName.text = info.shortName;</c>。
        /// 只要读出来是中文，比较就恒为真，游戏每帧把英文重写一遍 ——
        /// 这就是右上角文本「一闪中文又变回英文」的根源。还原成原文后比较重新成立，回写自然停止。</para>
        ///
        /// <para><b>为什么只对 TMP 做、不动旧版 UI.Text。</b>TMP 的渲染走 <c>m_text</c> 字段，
        /// 不经过 <c>get_text</c>，所以改读回值不影响屏上显示；而旧版 UI.Text 的文本网格
        /// 就是直接读 <c>text</c> 生成的，改读回值会把显示也变成英文。</para>
        /// </summary>
        internal static void RestoreOriginalOnRead(ref string value)
        {
            string original;
            if (TryLookupOriginal(value, out original)) value = original;
        }

        /// <summary>
        /// 「量的是英文原文、实际装的是中文译文」时，把度量结果换成**实际文本**的度量。
        ///
        /// <para><b>形状。</b>mod 通讯行先 <c>set_text(英文)</c>（我们写进去中文），紧接着用
        /// <c>GetPreferredValues(英文原文, 宽度, 0)</c> 算行高、按这个高度摆矩形。
        /// 英文与中文的行高不同（回退字体 ascent+descent 更大），按英文量出来偏矮 ——
        /// 于是译文溢出自己的框，和下一行叠在一起（2026-10-30 实机：通讯行互相覆盖）。
        /// 同一形状也出现在 DL EVT LOG 的 <c>ResizeScrollContent</c>（读 <c>text</c> getter
        /// 拿到的是还原后的英文）。</para>
        ///
        /// <para><b>判据。</b>调用方传入的字符串与控件实际持有的文本不同、
        /// 且实际文本含中文 ⇒ 按实际文本重测。递归调用会在入口因「参数 == 实际文本」直接返回，
        /// 不会成环。没有命中翻译的控件（绝大多数）只多一次字段读取 + 一次序数比较。</para>
        /// </summary>
        internal static void AdjustPreferredValues(TMP_Text t, string measured, float width, float height,
            ref UnityEngine.Vector2 result)
        {
            if (t == null || string.IsNullOrEmpty(measured)) return;

            string actual = Read(t);
            if (string.IsNullOrEmpty(actual)) return;
            if (string.Equals(actual, measured, StringComparison.Ordinal)) return;
            if (!Core.TextLocalizer.HasChinese(actual)) return;

            result = t.GetPreferredValues(actual, width, height);
        }
    }
}
