using System;
using System.Collections.Generic;
using System.Text;

namespace NuclearOptionChineseLocalizationPatch.Diagnostics
{
    /// <summary>
    /// 「为什么这个界面没有拿到大修 mod 作用域前缀」的取证探针。
    ///
    /// <para><b>要回答的问题。</b>2026-12-12 实机采集里，Boscali Summer 的**新**界面
    /// （战略指挥 / 战争内阁 / 编队名册等）有一大批文本落进了本体作用域
    /// （<c>[Text]</c> 82 条、<c>[Title]</c> 23 条、<c>[Label]</c> 22 条…），
    /// 而不是 <c>[BS:Text]</c> 这类隔离域。同一批数据里同名列<b>两种前缀都有</b>
    /// （<c>[Text]</c> 82 条对 <c>[BS:Text]</c> 78 条），说明隔离判据对新界面部分失灵。</para>
    ///
    /// <para><b>可疑成因（按可能性排序）。</b></para>
    /// <list type="number">
    /// <item><b>父链深度不足。</b><c>IsModUi</c> 只向上走 <see cref="MaxDepth"/> 层。
    ///       新界面的文本层级比老界面深（页眉/卡片/表格/行/单元格/标签），
    ///       根节点 <c>BoscaliStrategic.Screen</c> 可能落在 12 层之外。</item>
    /// <item><b>判定时机早于挂载。</b>文本在预制体实例化、还没挂进 mod 子树时就
    ///       被 set_text 翻译了一次 —— 那时祖先链上根本没有 <c>Boscali*</c>。
    ///       之后若游戏再 set 一次，会走「已含中文」短路，于是永远停在英文/错域。</item>
    /// <item><b>根节点名不以 <c>Boscali</c> 开头。</b>例如中间夹了一层中性名的
    ///       Canvas（<c>Canvas</c> / <c>Panel</c> / <c>Root</c>）。</item>
    /// </list>
    ///
    /// <para><b>为什么用「按原文样本」的形式记录。</b>探针每秒会被调用上万次，
    /// 不能对每次都打日志。这里只对**未拿到前缀**的文本做采样：同一原文只记一次，
    /// 总预算有限；每条记录带上完整父链与两种判定结果，足以区分上面三种成因。</para>
    ///
    /// <para>开关：配置 <c>[Diagnostics] ScopeProbe</c>，默认关；也可在 F11 窗口里临时勾选。
    /// 关掉时整条路径只剩一次 <c>if</c>，对性能无影响。</para>
    /// </summary>
    internal static class ScopeProbe
    {
        /// <summary>是否启用。由配置或 F11 窗口设置。</summary>
        internal static bool Enabled;

        /// <summary>记录总预算（条）。用尽后不再记录，只累计计数。</summary>
        private const int Budget = 400;

        /// <summary>父链展示的最大层数（比判定用的深度多走几层，便于看出真正的根）。</summary>
        internal const int ChainDepth = 24;

        private static readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);
        private static int _used;
        private static int _total;

        /// <summary>因「不是 mod UI」而落进本体作用域的文本条数（累计）。</summary>
        internal static int UnscopedTotal { get { return _total; } }

        /// <summary>记过明细的条数。</summary>
        internal static int RecordedCount { get { return _used; } }

        internal static void Reset()
        {
            _seen.Clear();
            _used = 0;
            _total = 0;
        }

        /// <summary>
        /// 带「判定实况」的版本：除了父链，还记下 <c>ModOf</c> 当时的**实际返回值**
        /// 与总开关状态。
        ///
        /// <para><b>为什么必须加。</b>2026-12-13 出现过自相矛盾的记录：
        /// 父链里第 5 层明明有 <c>NOAvionics.PanelDock</c>（深度远小于 24），
        /// 结论却写「判定深度不足」。只看父链无法区分三种成因 ——
        /// ① 真的没找到根节点；② 找到了但 <c>LargeMod.Active</c> 为 false（没装/被关）；
        /// ③ <c>ModScopeEnabled</c> 总开关被关掉。三者的修法完全不同。</para>
        /// </summary>
        internal static void NoteWithVerdict(string original, string scope, string chain,
            int hitDepth, string modId, bool modScopeEnabled)
        {
            if (!Enabled) return;
            _total++;
            if (_used >= Budget) return;
            if (original == null) original = string.Empty;
            string key = scope + "\u0001" + original;
            if (_seen.Add(key)) _used++;

            string trimmed = original.Length > 50 ? original.Substring(0, 50) + "…" : original;
            Log.DiagInfo("[作用域探针] 「" + trimmed + "」→ [" + scope + "]"
                     + "  ModOf=" + (modId ?? "null")
                     + "  总开关=" + (modScopeEnabled ? "开" : "关")
                     + "  父链最深层命中=" + (hitDepth >= 0 ? hitDepth.ToString() : "无"));
            Log.DiagInfo("[作用域探针]   父链：" + chain);
        }

        /// <summary>
        /// 记录「判定当时」的父节点，以及判定之后父节点是否又变了。
        ///
        /// <para><b>为什么要记这个。</b>BS 的界面是逐步挂装的：文本控件先在临时根下
        /// 被 set_text 一次，随后整棵子树才被挂到 NOAvionics.* 下。
        /// 如果判定发生在挂载之前，那一刻父链上确实没有 mod 根节点 —— 判定是对的，
        /// 问题在**时机**，而不是判据。把它记下来就能把这两者彻底分开。</para>
        /// </summary>
        internal static void NoteTiming(string nodeName, string parentName, int hitDepth, bool modHit)
        {
            if (!Enabled) return;
            if (_timingUsed >= 30) return;
            // 只记「父链上确实有 mod 根节点、却没判成 mod UI」的 —— 那才是异常。
            // 本体文本（父链根本没有 mod 节点）不记，否则清单瞬间被主菜单淹掉。
            if (hitDepth < 0) return;
            string key = nodeName + "\u0001" + (parentName ?? string.Empty);
            if (!_timingSeen.Add(key)) return;
            _timingUsed++;

            // ★ 把注册表里每个 mod 的 Enabled / Installed / Active 全打出来。
            //   「父链有根节点 + ModOf=null」只剩两种可能：
            //   ① 前缀没匹配上（判据问题） ② 匹配上了但 Active=false（开关/检测问题）。
            //   不带这组数值，就只能靠猜 —— 前面已经因此绕了四轮。
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Core.LargeMods.All.Length; i++)
            {
                Core.LargeMod m = Core.LargeMods.All[i];
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(m.Id).Append("[En=").Append(m.Enabled ? '1' : '0')
                  .Append(",In=").Append(m.Installed ? '1' : '0')
                  .Append(",Ac=").Append(m.Active ? '1' : '0').Append(']');
                sb.Append("(前缀=").Append(string.Join("/", m.RootNamePrefixes ?? new string[0])).Append(')');
            }

            Log.DiagInfo("[作用域探针·时机] 节点=" + nodeName
                     + "  父节点=" + (parentName ?? "<无>")
                     + "  父链最深命中=" + hitDepth
                     + "  ModOf=" + (modHit ? "命中" : "★null")
                     + "  | " + sb);
        }

        private static readonly System.Collections.Generic.HashSet<string> _timingSeen =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        private static int _timingUsed;

        /// <summary>
        /// 记一条「归属判定自愈」的日志：先前判成「不是 mod UI」，重算时命中了。
        ///
        /// <para>这条出现即证明 <c>ModUiCache</c> 的负结果重算机制在起作用，
        /// 也反证了「控件从未移动、但祖先被挂进 mod 子树」确实是那批文本
        /// 拿不到 <c>BS:</c> 前缀的真正原因。</para>
        /// </summary>
        internal static void NoteSelfHeal(string nodeName, int hitDepth, string modId)
        {
            if (!Enabled) return;
            if (_healUsed >= 40) return;
            _healUsed++;
            Log.DiagInfo("[作用域探针·自愈] 节点=" + nodeName
                     + "  先前判为非 mod，重算命中=" + modId
                     + "  当前父链最深命中=" + hitDepth);
        }

        private static int _healUsed;

        /// <summary>
        /// 记一条「父链上找不到任何已登记 mod 根」的文本，附**容器层父链**。
        ///
        /// <para><b>为什么要打到容器层，而不是根节点。</b>2026-12-14 第一版只记了整棵树的
        /// 根名，结果 205 条全是 <c>SceneEssentials</c> / <c>MainCanvas</c> —— 那是**所有** UI 的
        /// 共同祖先，对定位毫无用处。真正有用的是「这个控件挂在哪块面板下」，
        /// 也就是父链第 2~6 层那一段有辨识度的名字。</para>
        ///
        /// <para>按「第 3 层名字」去重：一屏里的控件通常共享同一块面板，
        /// 日志量因此稳定在「面板数量」量级。</para>
        /// </summary>
        internal static void NoteUnknownContainer(string nodeName, string panelKey, string chain)
        {
            if (!Enabled) return;
            if (string.IsNullOrEmpty(panelKey)) return;
            if (!_rootsSeen.Add(panelKey)) return;
            Log.DiagInfo("[作用域探针·容器] 关键层=" + panelKey
                     + "  样本=" + nodeName + "  父链：" + chain);
        }

        private static readonly System.Collections.Generic.HashSet<string> _rootsSeen =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

        /// <summary>记一条「溢出适配」的结果（字号被自动缩小）。</summary>
        internal static void NoteOverflowFit(string nodeName, float need, float box, float scale)
        {
            if (!Enabled) return;
            if (_fitUsed >= 30) return;
            _fitUsed++;
            Log.DiagInfo("[溢出适配] 节点=" + nodeName
                     + "  需要高=" + need.ToString("F0") + "  控件高=" + box.ToString("F0")
                     + "  缩放=" + scale.ToString("F2"));
        }

        private static int _fitUsed;

        /// <summary>
        /// 记录「某段文本被翻成了『按住』」时的作用域名。
        ///
        /// <para>用途：<c>HOLD</c> 在操作说明里是「按住」，在战区状态里应是「据守」。
        /// 裸键把两处一起包了，而战区那处的控件作用域名未知（它被裸键命中，所以
        /// 不进漏译清单，也就无从得知）。这条日志把作用域名打出来，就能精确覆盖。</para>
        /// </summary>
        internal static void NoteHoldScope(string scope, string original)
        {
            if (!_holdScopes.Add(scope + "\u0001" + original)) return;
            Log.DiagInfo("[按住来源] scope=" + scope + "  原文=" + original);
        }

        private static readonly System.Collections.Generic.HashSet<string> _holdScopes =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// 环形菜单两项（武器 / 通讯）专用诊断：记录它们经过的**写入路径**与判定结果。
        ///
        /// <para>这两项始终慢一拍，而其它项已正常。盲猜路径（text setter / SetCharArray /
        /// SetText）已经错了两轮，这里把实际走过的补丁点名、作用域、ModOf 结果全部打出来，
        /// 一次定位。</para>
        /// </summary>
        internal static void NoteRingDiag(string path, string original, string scope,
            bool modHit, bool hudHit, string chain = null)
        {
            if (!Enabled) return;
            if (_ringUsed >= 40) return;
            _ringUsed++;
            Log.DiagInfo("[环形诊断] 路径=" + path
                     + "  原文=" + original
                     + "  scope=" + scope
                     + "  ModOf=" + (modHit ? "命中" : "null")
                     + "  HudWord=" + (hudHit ? "是" : "否"));
            // 判定失败时才打父链 —— 目的就是找出「动画期间这些控件挂在谁下面」，
            // 把那个容器名补进 LargeMod.RootNamePrefixes，动画一开始就能正确归属。
            if (!modHit && !string.IsNullOrEmpty(chain))
            {
                Log.DiagInfo("[环形诊断]   父链：" + chain);
            }
        }

        private static int _ringUsed;

        /// <summary>是否为环形菜单那两个关键字（武器 / 通讯）的原文。</summary>
        internal static bool IsRingKeyword(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            switch (text)
            {
                case "WPN":
                case "COMM":
                case "WEAPON":
                case "WEAPONS":
                case "COMMS":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 记一条「没拿到大修 mod 前缀」的文本。
        /// </summary>
        /// <param name="original">原文（用于去重与展示）。</param>
        /// <param name="scope">最终得到的作用域（本该是 <c>BS:xxx</c>）。</param>
        /// <param name="chain">从节点自身向根的父链，已按 <c>名字 (层号)</c> 拼好。</param>
        /// <param name="hitDepth">若在更深处找到了 mod 根节点，这里给出层号；-1 表示走完都没找到。</param>
        internal static void Note(string original, string scope, string chain, int hitDepth)
        {
            if (!Enabled) return;

            // ★ 只记**可疑**的：父链里出现过 mod 字样，或深度不足导致没认出 mod 根。
            //
            //   2026-12-12 首轮实机证明必须收窄：游戏刚进主菜单时全是本体界面文本，
            //   它们「整条父链都没有 mod 根节点」是**正确判定**，不是失灵；照单全收只会
            //   把 60 条预算在 MainCanvas 那几屏上烧光，真正要查的 mod 界面一条都进不来。
            //   判据：父链里含 mod 根名字前缀（说明确实在 mod 子树里，只是深度/时机不对），
            //   或者 hitDepth >= 0（找到了但超出门槛）。两者都排除后大概率是本体文本，跳过。
            bool looksLikeMod = hitDepth >= 0 || ContainsAnyRootHint(chain);
            if (!looksLikeMod)
            {
                _skipped++;
                return;
            }

            _total++;
            if (_used >= Budget) return;
            if (original == null) original = string.Empty;
            string key = scope + "\u0001" + original;
            if (!_seen.Add(key)) return;
            _used++;

            string trimmed = original.Length > 60 ? original.Substring(0, 60) + "…" : original;
            string verdict;
            if (hitDepth >= 0)
            {
                verdict = "在父链第 " + hitDepth + " 层才命中 mod 根节点 —— 判定深度不足";
            }
            else if (ContainsAnyRootHint(chain))
            {
                verdict = "父链里有 mod 字样但未被判为 mod —— 见 chain 与判定条件";
            }
            else
            {
                verdict = "整条父链都没有 mod 根节点 —— 判定时该文本尚未挂进 mod 子树";
            }

            Log.DiagInfo("[作用域探针] 「" + trimmed + "」→ 作用域 [" + scope + "]　" + verdict);
            Log.DiagInfo("[作用域探针]   父链：" + chain);
        }

        /// <summary>累积跳过（判为本体文本）的条数。用于核对「残余英文是不是压根不属于 mod」。</summary>
        private static int _skipped;

        /// <summary>父链里是否出现过任何一个已登记大修 mod 的根名字前缀。</summary>
        private static bool ContainsAnyRootHint(string chain)
        {
            if (string.IsNullOrEmpty(chain)) return false;
            for (int i = 0; i < Core.LargeMods.All.Length; i++)
            {
                string[] prefixes = Core.LargeMods.All[i].RootNamePrefixes;
                if (prefixes == null) continue;
                for (int j = 0; j < prefixes.Length; j++)
                {
                    string p = prefixes[j];
                    if (!string.IsNullOrEmpty(p)
                        && chain.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 把父链拼成一行：<c>叶子(层0) &lt; 父(层1) &lt; … &lt; 根(层N)</c>。
        /// 由调用方传入 <paramref name="walk"/> 委托以避免 Core 层依赖 UnityEngine。
        /// </summary>
        internal static string DescribeChain(System.Func<int, string> nameAt)
        {
            if (nameAt == null) return "（无）";
            var sb = new StringBuilder(160);
            for (int i = 0; i < ChainDepth; i++)
            {
                string n = nameAt(i);
                if (n == null) break;
                if (sb.Length > 0) sb.Append(" < ");
                sb.Append(n).Append('(').Append(i).Append(')');
            }
            return sb.Length == 0 ? "（无）" : sb.ToString();
        }

        internal static string SummaryLine()
        {
            if (!Enabled) return "　（未开启）";
            return string.Format("　获疑点 {0} 条（已记明细 {1}/{2}），判为本体跳过 {3} 条（见日志「作用域探针」）",
                _total, _used, Budget, _skipped);
        }
    }
}