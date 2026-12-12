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
        private const int Budget = 60;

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

            Log.Info("[作用域探针] 「" + trimmed + "」→ 作用域 [" + scope + "]　" + verdict);
            Log.Info("[作用域探针]   父链：" + chain);
        }

        /// <summary>累积跳过（判为本体文本）的条数。用于核对「残余英文是不是压根不属于 mod」。</summary>
        private static int _skipped;

        /// <summary>父链里是否出现过任何一个已登记大修 mod 的根名字前缀。</summary>
        private static bool ContainsAnyRootHint(string chain)
        {
            if (string.IsNullOrEmpty(chain)) return false;
            for (int i = 0; i < Core.LargeMods.All.Length; i++)
            {
                string p = Core.LargeMods.All[i].RootNamePrefix;
                if (!string.IsNullOrEmpty(p) && chain.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) return true;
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