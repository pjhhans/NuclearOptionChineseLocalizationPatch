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
        private static AccessTools.FieldRef<TMP_Text, bool> _tmpDirtyField;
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
                _tmpDirtyField = AccessTools.FieldRefAccess<TMP_Text, bool>("m_IsTextBackingStringDirty");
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

            // 没拿到前缀：记下「判定当时」的父节点与当时的父链命中深度。
            // 这条与 TryLocalize 里的探针互补 —— 后者看的是「最终结果」，
            // 这条看的是「做判定的那一刻树长什么样」，用来区分「判据错」与「时机错」。
            if (Diagnostics.ScopeProbe.Enabled && Core.LargeMods.AnyActiveRootNode)
            {
                Transform pt = comp != null ? comp.transform : null;
                int hit = FindModRootDepth(pt);
                Diagnostics.ScopeProbe.NoteTiming(
                    name,
                    pt != null && pt.parent != null ? pt.parent.name : null,
                    hit,
                    false);

                // 父链上完全没有 mod 根 —— 把「容器层」父链记下来，用于定位它究竟挂在哪块面板下。
                // （只记最顶层根名没用：所有 UI 的根都是 SceneEssentials / MainCanvas。）
                if (hit < 0 && pt != null)
                {
                    var sb = new System.Text.StringBuilder();
                    Transform c = pt;
                    string key = null;
                    for (int d = 0; d < 9 && c != null; d++, c = c.parent)
                    {
                        if (sb.Length > 0) sb.Append(" < ");
                        sb.Append('[').Append(d).Append(']').Append(c.name);
                        if (d == 3) key = c.name;   // 第 3 层通常就是「哪块面板」
                    }
                    if (key == null) key = sb.ToString();
                    Diagnostics.ScopeProbe.NoteUnknownContainer(name, key, sb.ToString());
                }
            }

            return name;
        }

        /// <summary>
        /// 大修 mod 隔离总开关。关掉后所有 mod 文本都退回本体作用域
        /// （仅用于排查「是不是隔离本身造成的问题」，日常不要动）。
        /// </summary>
        internal static bool ModScopeEnabled { get; set; } = true;

        /// <summary>
        /// 缓存一条「这个控件属不属于某个大修 mod」的判定。失效规则见 <see cref="ModOf"/>。
        /// </summary>
        private sealed class ModUiVerdict
        {
            internal string ModId;      // null = 不是 mod UI
            internal int Frame;         // 负结果是哪一帧算出来的
            internal Transform Parent;  // 判定时的父节点
        }

        /// <summary>祖先链归属判定的缓存（按控件自身 Transform）。</summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Transform, ModUiVerdict> ModUiCache =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Transform, ModUiVerdict>();

        /// <summary>
        /// 向上走多少层去找 mod 根节点。
        ///
        /// <para><b>2026-12-12 由 12 提到 24。</b>实机漏译证明 12 层不够：Boscali Summer 的
        /// 新界面（战略指挥 / 战争内阁 / 编队名册）文本层级是
        /// 「Screen &gt; 页 &gt; 卡片 &gt; 区块 &gt; 行 &gt; 单元格 &gt; 标签」，
        /// 根节点 <c>BoscaliStrategic.Screen</c> 经常落在 12 层之外。</para>
        /// </summary>
        private const int ModRootSearchDepth = 24;

        /// <summary>
        /// 祖先链上是否有某个**已生效大修 mod** 的节点；有则返回该 mod。
        ///
        /// <para><b>缓存规则（2026-12-14 定稿）。</b></para>
        /// <list type="bullet">
        /// <item><b>正结果永久缓存</b>：一旦确认属于某个 mod，控件不会自己脱离 mod 子树，
        ///       再查就是浪费。</item>
        /// <item><b>负结果只缓存一帧</b>：这是被实机逼出来的。BS 的静态文本
        ///       （<c>OPEN SUPPLY</c> / <c>Flight mode</c> / <c>AIRFRAMES</c> …）
        ///       整块界面只 <c>set_text</c> **一次**，此后再没有任何查询 ——
        ///       任何「靠查询次数把配额耗完再重算」的失效策略对它们永远不触发，
        ///       早期写下的「不是 mod UI」就此成为永久错误。
        ///       按帧作废则保证：只要界面挂载完成，下一帧的第一次查询就能拿到正确归属。</item>
        /// </list>
        ///
        /// <para><b>成本。</b>负结果最坏情况是「每个控件每帧算一次父链」。
        /// 父链 24 层、每层一次 <c>StartsWith</c>，而本体文本的节点名绝大多数
        /// 首字符就与 <c>Boscali</c>/<c>NOAvionics</c> 不符、当场失败。
        /// 相比「界面上整片英文永远翻不出来」，这个代价必须付。</para>
        /// </summary>
        private static LargeMod ModOf(Component comp)
        {
            if (comp == null || !ModScopeEnabled || !Core.LargeMods.AnyActiveRootNode) return null;
            Transform t = comp.transform;
            if (t == null) return null;

            int frameNow = Time.frameCount;
            Transform parentNow = t.parent;

            ModUiVerdict cached;
            if (ModUiCache.TryGetValue(t, out cached))
            {
                if (cached.ModId != null)
                    return LargeMods.ById(cached.ModId);      // 正结果：永久有效

                // 负结果：同帧且父节点未变才信它。
                //
                // ★ 2026-12-14：原来只看「同帧」。而环形菜单是**同一帧内**完成
                //   「创建控件 → set_text → 挂到 NOAvionics 下 → 再 set_text」的：
                //   第一次判定写下的负结果在同帧内一直有效，第二次明明已经挂好了
                //   却仍被告知「不是 mod」，于是那一项要等下一帧（甚至兜底扫描 1 秒）
                //   才出现中文。加上父节点比对后，挂载动作本身就会让缓存失效。
                if (cached.Frame == frameNow && ReferenceEquals(cached.Parent, parentNow))
                    return null;
            }

            LargeMod mod = null;
            Transform cur = t;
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

            // 自愈取证：先前判成「不是 mod」，后来重算却命中了 —— 说明它被挂进了 mod 子树。
            //
            // ★ 这类文本（BS 面板的标题/按钮、环形菜单的项）往往只在界面构建时 set_text 一次，
            //   错过那一次就永久停在英文；归属判定改对了，但**已经画上去的英文不会自己变中文**。
            //
            // ★ 2026-12-14 改：以前这里置一个「整场景重扫」的标志，由 PluginHost 调 ScanScene()。
            //   但 ScanScene 是 `Resources.FindObjectsOfTypeAll` 全内存枚举（几毫秒到几十毫秒），
            //   而环形菜单是**悬停即时弹出**的 —— 实机表现就是「第一次选中后要等一会儿才显示中文」。
            //   现在改成只把**这一个控件**排进待重译队列，下一帧原地重译它自己，
            //   开销从「全场景」降到「单个 TMP」。
            if (cached != null && cached.ModId == null && mod != null)
            {
                EnqueueRelocalize(comp);
                if (Diagnostics.ScopeProbe.Enabled)
                {
                    Diagnostics.ScopeProbe.NoteSelfHeal(t.name, FindModRootDepth(t), mod.Id);
                }
            }

            // 复用第一次分配的 verdict 对象：负数缓存每帧要重验，若每次 Remove+Add
            // 再 new 一个，每个文本组件每帧都会白分配一个对象（本体 HUD 也有上百个）。
            // 正结果在上面的分支已直接返回，这里 cached 只可能是上一帧的负结果。
            if (cached != null)
            {
                cached.ModId = mod != null ? mod.Id : null;
                cached.Frame = frameNow;
                cached.Parent = parentNow;
            }
            else
            {
                // CWT 没有 AddOrUpdate；首次才 Add，都在主线程，无并发问题。
                ModUiCache.Add(t, new ModUiVerdict
                {
                    ModId = mod != null ? mod.Id : null,
                    Frame = frameNow,
                    Parent = parentNow,
                });
            }
            return mod;
        }

        /// <summary>
        /// 待原地重译的控件队列（归属判定从「不是 mod」翻成「是 mod」时入队）。
        ///
        /// <para><b>为什么是队列而不是立刻重译。</b>`ModOf` 正处在 `TryLocalize` 的调用链里，
        /// 在这里直接再调 `LocalizeInPlace` 会重入同一个流水线。排到下一帧、由
        /// `PluginHost.Update` 统一冲刷，既避开重入，也把开销摊到帧末。</para>
        ///
        /// <para>上限 64：环形菜单一屏也就几十个控件，超出说明出了循环，宁可丢也不涨内存。</para>
        /// </summary>
        private static readonly System.Collections.Generic.List<Component> PendingRelocalize =
            new System.Collections.Generic.List<Component>(32);

        /// <summary>
        /// 翻译失败后的重试状态。
        ///
        /// <para><b>为什么要多次重试（2026-12-14 实机诊断）。</b>环形菜单的两项
        /// （<c>武器</c> / <c>通讯</c>）诊断结果是：</para>
        /// <code>
        /// 路径=text.setter  原文=WEAPONS  scope=Label      ModOf=null     ← 前几次
        /// 路径=text.setter  原文=WEAPONS  scope=BS:Label0  ModOf=命中     ← 之后才对
        /// </code>
        /// <para>也就是说菜单**展开动画期间**，控件还挂在临时父节点下、整棵子树尚未并入
        /// <c>NOAvionics.*</c>，归属判定必然拿到 null。动画结束（约 1 秒）后父链才正确。
        /// 之前只重试一次，正好落在动画还没结束的那一帧，于是这两项永远慢一拍。</para>
        ///
        /// <para>改成「失败就重排、成功才停，最多 120 次（约 2 秒）」——覆盖动画时长即可，
        /// 超过就放弃（说明它真的不是 mod 文本）。</para>
        /// </summary>
        private sealed class RetryState
        {
            internal int Count;
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Component, RetryState> RetryStates =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Component, RetryState>();

        private const int MaxRetries = 1;

        /// <summary>登记「这次没翻出来」，下一帧再试（最多 120 次，成功即停）。</summary>
        internal static void RequestOneRetry(Component comp)
        {
            if (comp == null) return;

            RetryState st;
            if (!RetryStates.TryGetValue(comp, out st))
            {
                st = new RetryState();
                RetryStates.Add(comp, st);
            }
            if (st.Count >= MaxRetries) return;
            st.Count++;
            EnqueueRelocalize(comp);
        }

        private static void EnqueueRelocalize(Component comp)
        {
            if (comp == null) return;
            if (PendingRelocalize.Count >= 64) return;
            for (int i = 0; i < PendingRelocalize.Count; i++)
            {
                if (ReferenceEquals(PendingRelocalize[i], comp)) return;
            }
            PendingRelocalize.Add(comp);
        }

        /// <summary>
        /// 冲刷待重译队列：只重译这些控件自己，**不做全场景枚举**。
        ///
        /// <para>2026-12-14：替代原来的 `ModUiAppeared` → `ScanScene()`。
        /// 后者在环形菜单首悬停时造成可感知的卡顿（画面停一下才出中文）。</para>
        /// </summary>
        internal static void FlushPendingRelocalize()
        {
            if (PendingRelocalize.Count == 0) return;

            // ★ 先取快照再清空：`LocalizeInPlace` 失败时会在内部重新 `RequestOneRetry`，
            //   直接遍历原列表会边遍历边增长（甚至死循环）。
            Component[] snapshot = PendingRelocalize.ToArray();
            PendingRelocalize.Clear();

            for (int i = 0; i < snapshot.Length; i++)
            {
                Component comp = snapshot[i];
                try
                {
                    if (comp == null) continue;
                    LocalizeInPlace(comp);
                }
                catch (Exception ex)
                {
                    Diagnostics.Log.Debug("重译待办失败：" + ex.Message);
                }
            }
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
            if (!Core.LargeMods.AnyActiveRootNode) return -1;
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
        /// <summary>控制台作用域判定缓存。负结果带帧号，跨帧重算（原因见 <see cref="ConsoleScopeOf"/>）。</summary>
        private sealed class ConsoleScopeVerdict
        {
            internal string Scope;
            internal int Frame;
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Transform, ConsoleScopeVerdict> ConsoleScopeCache =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Transform, ConsoleScopeVerdict>();

        /// <summary>
        /// mod 自建航电控制台（<c>AvConsole WMC</c> 这类）的**备选作用域**。
        ///
        /// <para><b>2026-12-14：负结果不能永久缓存。</b>实机诊断显示 WMC 控制台的两个页签
        /// （<c>武器</c> / <c>通讯</c>）第一次悬停时父链是
        /// <c>Label &lt; Tune WEAPONS &lt; Page 4 &lt; … &lt; AvConsole WMC &lt; …</c>，
        /// 但那棵子树在**菜单展开动画期间**还没完全并入 <c>AvConsole</c>，
        /// 首次调用扫不到、于是把 null 写死进缓存 —— 之后动画结束、父链明明正确了，
        /// 仍然一直返回 null，只能等兜底扫描。表现就是「等一秒才出中文」。</para>
        ///
        /// <para>现在负结果只在**同一帧内**有效：动画每推进一帧都会重算一次，
        /// 子树一挂上立刻就能拿到 <c>BS:AvConsole WMC</c>，当场翻译。</para>
        /// </summary>
        private static string ConsoleScopeOf(Component comp)
        {
            if (comp == null || !ModScopeEnabled || !Core.LargeMods.AnyActiveConsoleNode) return null;
            Transform t = comp.transform;
            if (t == null) return null;

            int frameNow = Time.frameCount;

            ConsoleScopeVerdict cached;
            if (ConsoleScopeCache.TryGetValue(t, out cached))
            {
                if (cached.Scope != null) return cached.Scope;      // 正结果：永久有效
                if (cached.Frame == frameNow) return null;          // 负结果：仅本帧
            }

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

            // 与 ModOf 同理：复用第一次的 verdict，避免每个组件每帧 new 一个。
            if (cached != null)
            {
                cached.Scope = scope;
                cached.Frame = frameNow;
            }
            else
            {
                ConsoleScopeCache.Add(t, new ConsoleScopeVerdict { Scope = scope, Frame = frameNow });
            }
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
            if (comp == null || !ModScopeEnabled || !Core.LargeMods.AnyActiveHudWordNode) return null;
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

        /// <summary>诊断用：直接算一次作用域名（仅探针开启时调用）。</summary>
        internal static string DebugScopeOf(Component comp)
        {
            try { return ScopeOf(comp); }
            catch { return "?ERR"; }
        }

        /// <summary>诊断用：前 10 层父链（仅探针开启时调用）。</summary>
        internal static string DebugChainOf(Component comp)
        {
            try
            {
                if (comp == null) return null;
                var sb = new System.Text.StringBuilder();
                Transform cur = comp.transform;
                for (int d = 0; d < 10 && cur != null; d++, cur = cur.parent)
                {
                    if (sb.Length > 0) sb.Append(" < ");
                    sb.Append('[').Append(d).Append(']').Append(cur.name);
                }
                return sb.ToString();
            }
            catch { return null; }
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

            // 纯数字/符号读数：没有 ASCII 字母也没有汉字，不可能翻译出中文。
            // 覆盖所有补丁入口（text setter / SetText / ParseInputText / OnEnable），
            // 在作用域推断（每次读 gameObject.name 都会分配托管串）之前直接放过。
            // 已含汉字且无 ASCII 字母的单行文本通常就是我们上一次写回的译文，
            // 不再进入模板/名单/作用域查询，避免下游 ParseInputText 等再次走全流水线。
            bool hasAscii = Core.TextLocalizer.HasAsciiLetter(original);
            if (!hasAscii)
            {
                bool hasChinese = Core.TextLocalizer.HasChinese(original);
                if (!hasChinese)
                {
                    // 仅纯读数字符走快路径；带斜杠/括号等的无字母文本可能命中模板或片段。
                    if (Core.TextLocalizer.IsFastPassCharsOnly(original)) return false;
                }
                else if (localizer.Enabled && !Core.TextLocalizer.IsMultiLine(original))
                {
                    return false;
                }
            }

            // 「作用域推断」段（性能探针，默认关）：每次潜在翻译一次，含原生 name 编组。
            long probeScope = Diagnostics.PerfProbe.Begin();
            string scope = ScopeOf(comp);
            // mod 自绘 HUD 的标签池：作用域直接换成 HUD 专用域。
            // 它每个标签的节点名都叫 "Word"（ScopeOf 会给出 "BS:Word"），
            // 拿这个当作用域既没意义、又让 HUD 的 CLEAR/GEAR/SAFE 落在本体同名词条上。
            string hudScope = HudWordScopeOf(comp);
            if (hudScope != null) scope = hudScope;
            // 自绘 HUD 的逐字动画行（VISOR SELF-TEST 等）不是 "Word" 标签池成员，
            // 它们的 GameObject 名就叫 "HUD"，ScopeOf 直接给出 BS:HUD，因此
            // hudScope 为 null。只认 hudScope 会让 HudLineTranslator 永远进不去
            // （2026-12-15 实机：BS:HUD 仍记 209 条漏译，全是这些前缀动画行）。
            bool isHudLine = hudScope != null
                || (Core.LargeMods.BoscaliSummer.Active
                    && string.Equals(scope, HudScopeName, StringComparison.Ordinal));
            Diagnostics.PerfProbe.End(Diagnostics.PerfProbe.Seg.ScopeOf, probeScope);

            // 作用域探针（默认关）：留一条「本该属于某个大修 mod、却没拿到它的前缀」的取证记录。
            // 只在已安装某个大修 mod、且当前文本落进本体作用域时记录，避免原版玩家的日志被灌满。
            //
            // ★ 2026-12-13：原来的条件是「scope 不属于任何大修 mod 才记」。
            //   但实测中有一批文本（联队/航路/机库那几屏）既没拿到 BS: 前缀、
            //   也不进探针 —— 说明它们被某个条件挡在外面，而**挡在哪一条完全看不出来**。
            //   现在改成「只要装了 mod 就记」，并把每条判定链路的实况都打出来：
            //   ModOf 返回值 / 总开关 / 父链最深层命中 / 原始 scope。
            //   宁可日志多一些，也不要再出现「看起来该记却没记」的黑洞。
            if (Diagnostics.ScopeProbe.Enabled && Core.LargeMods.AnyActiveRootNode)
            {
                LargeMod probeMod = ModOf(comp);
                Diagnostics.ScopeProbe.NoteWithVerdict(
                    original, scope,
                    Diagnostics.ScopeProbe.DescribeChain(d => NameAt(comp.transform, d)),
                    FindModRootDepth(comp.transform),
                    probeMod != null ? probeMod.Id : null,
                    ModScopeEnabled);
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
                    if (Diagnostics.ScopeProbe.Enabled) ProbeHoldScope(scope, original, translated);
                    return true;
                }
            }

            string result = localizer.Localize(original, scope);

            // HUD 逐字/混排行不只看「整条有没有中文」：Localizer 可能先把句中的目标名
            // 翻成中文（`OUR OFFENSIVE: 雷达站`），剩下的英文前缀仍要靠 HudLineTranslator。
            // 旧条件只在「整条完全没中文」时才调规则，于是这类半译行永远保留英文前缀
            // （2026-12-15 实机截图：通告 OUR BUILDUP / HOSTILE OFFENSIVE）。
            // 规则只替换英文固定串，对纯中文结果无副作用，因此对 HUD 结果再过一遍。
            if (isHudLine && Core.HudLineTranslator.TryTranslate(result, out string hudLine))
            {
                result = hudLine;
            }
            else if (result == original || !Core.TextLocalizer.HasChinese(result))
            {
                // 没翻出来 ⇒ 安排下一帧重试一次。
                // 环形菜单那类「挂载前就 set_text、之后再无写入」的控件靠这一步才能变成中文。
                RequestOneRetry(comp);
                return false;
            }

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
            if (Diagnostics.ScopeProbe.Enabled) ProbeHoldScope(scope, original, translated);
            return true;
        }

        /// <summary>
        /// IMGUI 文本入口。`GUI.Label` 没有 GameObject / Component，无法走
        /// <see cref="TryLocalize(string, Component, out string)"/> 的作用域推断，
        /// 因此由补丁层显式传入固定的 <c>NOI:IMGUI</c> 作用域。
        ///
        /// <para>BattleSpace 的 HUD、命令菜单、控制条与野战界面全部用
        /// <c>GUI.Label</c> 自绘。它们不是 TMP，现有的 TMP / 旧版 UI.Text 钩子
        /// 碰不到；本入口只负责把文案送进同一条本地化流水线，不改动任何布局参数。</para>
        ///
        /// <para>翻译关闭时直接返回原文，让 mod 每帧写入的英文自然显示出来；
        /// 只有结果确实含中文才替换，避免英文原地改写造成抖动。</para>
        /// </summary>
        internal static bool TryLocalizeImGui(string original, bool allowSingleChar, out string translated)
        {
            translated = original;
            if (string.IsNullOrEmpty(original)) return false;
            // IMGUI 补丁只为 BattleSpace/NOInfantry 的自绘界面服务；未加载 NOInfantry 时
            // 不碰其它插件的 IMGUI 文本，也不让全局词表误改它们的界面。
            if (!Core.LargeMods.NoInfantry.Active) return false;
            // 纯数字/纯中文标签（数字读数、已译结果、单字符符号）无需再进流水线；
            // 带斜杠/括号等无字母文本仍可能命中模板或片段，不能一律挡掉。
            if (!Core.TextLocalizer.HasAsciiLetter(original))
            {
                if (Core.TextLocalizer.HasChinese(original)
                    || Core.TextLocalizer.IsFastPassCharsOnly(original)) return false;
            }
            // 单字符 IMGUI 文本基本都是按键帽（E/N/G/W…）或罗盘刻度字母。
            // 按键帽必须保留原字母；只有调用方明确识别为“罗盘刻度”时才放行单字符译文。
            if (!allowSingleChar)
            {
                int first = 0, last = original.Length - 1;
                while (first <= last && char.IsWhiteSpace(original[first])) first++;
                while (last >= first && char.IsWhiteSpace(original[last])) last--;
                if (last - first + 1 <= 1) return false;
            }
            try
            {
                var localizer = LocalizationPlugin.Localizer;
                if (localizer == null || !localizer.Enabled) return false;
                string result = localizer.Localize(original, ImGuiScope);
                if (result == original || !Core.TextLocalizer.HasChinese(result)) return false;
                translated = result;
                return true;
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Debug("IMGUI 文本翻译失败：" + ex.Message);
                return false;
            }
        }

        /// <summary>BattleSpace 自绘 IMGUI 的固定作用域；与 TMP 的 GameObject 作用域分开。</summary>
        internal const string ImGuiScope = "NOI:IMGUI";

        /// <summary>
        /// 若这段文本被翻成了「按住」，把作用域名记下来。
        ///
        /// <para>用途见 <see cref="Diagnostics.ScopeProbe.NoteHoldScope"/>：
        /// <c>HOLD</c> 在操作说明里是「按住」、在战区状态里应是「据守」，
        /// 但战区那处被裸键命中、不进漏译清单，作用域名无从得知。这条日志补上这个缺口。</para>
        /// </summary>
        private static void ProbeHoldScope(string scope, string original, string translated)
        {
            if (translated != "按住" && translated != "据守" && translated != "据守中") return;
            Diagnostics.ScopeProbe.NoteHoldScope(scope, original);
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

        /// <summary>
        /// 0.35 数值格式化 SetText 重载的后处理。原方法已经生成最终展示文本（例如
        /// <c>NOZZLE 23°</c> 或 <c>Dustbowl Highway Strip 150m</c>），但它只写背衬数组、
        /// 不走 text setter。这里通过 text getter 读回格式化结果，再走同一套 TryLocalize；
        /// 命中后经 text setter 写中文，避免把数值参数本身当作可翻译对象。
        /// 只由 <c>TmpPatches.SetTextNumericPostfix</c> 调用，异常不得穿透回游戏。
        /// </summary>
        internal static void LocalizeFormattedSetText(TMP_Text tmp)
        {
            if (tmp == null) return;
            try
            {
                // 数值 SetText 只写 m_TextBackingArray（m_IsTextBackingStringDirty=true）；
                // TMP 的 text getter 此时返回已经格式化好的字符串。
                string formatted = tmp.text;
                // ★ TMP 的 text getter 会顺手把 m_IsTextBackingStringDirty 清成 false！
                //   下面的 text setter 只有在 dirty==true 时才会无条件接管输入源。
                //   若这次译文恰好与组件上一次的 m_text 相同（例如 21km→20km 但显示仍约 21.0km，
                //   或同一段文字被再次 SetText），setter 会因“内容相等”整个跳过，m_inputSource
                //   仍是 SetText，下一帧又被背衬数组里的英文覆盖 → 中英文来回闪。
                //   所以读完 getter 后立刻把 dirty 标志恢复成原方法留下的 true；翻译失败时也保持
                //   原状。这样 setter 必然执行并把 m_inputSource 切回 TextString。
                if (_tmpDirtyField != null) _tmpDirtyField(tmp) = true;
                if (string.IsNullOrEmpty(formatted)) return;

                string translated;
                if (!TryLocalize(formatted, tmp, out translated)) return;
                if (string.IsNullOrEmpty(translated) || translated == formatted) return;

                // 经常规 setter 写回：它会清掉 dirty 标志并更新 m_text，不再进入数值重载。
                tmp.text = translated;
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Debug("数值 SetText 后处理失败：" + ex.Message);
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
