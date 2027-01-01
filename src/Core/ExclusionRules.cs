using System;
using System.Collections.Generic;

namespace NuclearOptionChineseLocalizationPatch.Core
{
    /// <summary>
    /// 不翻译名单。三个互相独立的维度：
    ///
    /// <list type="bullet">
    /// <item><b>Scopes</b> —— 整个作用域不翻译。用于每帧回写型 HUD 组件，
    ///       它们的文本由游戏持续覆盖，翻译只会造成拉锯。</item>
    /// <item><b>Texts</b> —— 精确排除的整条文本（以及以它 + 空格开头的读数）。</item>
    /// <item><b>Terms</b> —— 保持英文的术语（RCS / NEZ / SARH 这类缩写）。
    ///       它们写在固定宽度的槽位里，中文全称宽度是原文数倍，塞进去必然溢出；
    ///       而且保留英文缩写本身就是业界惯例。</item>
    /// </list>
    ///
    /// <para>三个集合的判定都必须**严格**，否则会把该翻译的东西一起放过。
    /// 判据细则见各方法注释。</para>
    /// </summary>
    internal sealed class ExclusionRules
    {
        /// <summary>术语尾部可能带的标点。去掉后仍是术语即整体放过。</summary>
        private const string TrailingPunctuation = " :.= -/";

        private readonly HashSet<string> _scopes =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _texts =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _terms =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 名单首字符索引（大小写不敏感）。前缀读数规则与术语+分隔符规则都要
        /// 「以某条名单项开头」；旧实现每次未命中都线性扫 78 / 25 条。
        /// 首字符不同必然不可能命中，因此按首字符分桶不改变任何判定。
        /// </summary>
        private readonly Dictionary<char, string[]> _textsByFirstChar =
            new Dictionary<char, string[]>();
        private readonly Dictionary<char, string[]> _termsByFirstChar =
            new Dictionary<char, string[]>();

        private int _minTextLength = int.MaxValue;
        private int _minTermLength = int.MaxValue;

        internal int ScopeCount => _scopes.Count;
        internal int TextCount => _texts.Count;
        internal int TermCount => _terms.Count;

        private static Dictionary<char, string[]> IndexByFirstChar(HashSet<string> source)
        {
            Dictionary<char, List<string>> bucket = new Dictionary<char, List<string>>();
            foreach (string s in source)
            {
                if (string.IsNullOrEmpty(s)) continue;
                char key = char.ToUpperInvariant(s[0]);
                List<string> list;
                if (!bucket.TryGetValue(key, out list))
                {
                    list = new List<string>();
                    bucket[key] = list;
                }
                list.Add(s);
            }

            Dictionary<char, string[]> result = new Dictionary<char, string[]>(bucket.Count);
            foreach (KeyValuePair<char, List<string>> kv in bucket) result[kv.Key] = kv.Value.ToArray();
            return result;
        }

        /// <summary>重建首字符索引与最短长度；每次名单文件载入后调用一次。</summary>
        private void RebuildIndexes()
        {
            _minTextLength = int.MaxValue;
            _minTermLength = int.MaxValue;
            foreach (string s in _texts)
                if (s.Length > 0 && s.Length < _minTextLength) _minTextLength = s.Length;
            foreach (string s in _terms)
                if (s.Length > 0 && s.Length < _minTermLength) _minTermLength = s.Length;

            _textsByFirstChar.Clear();
            foreach (KeyValuePair<char, string[]> kv in IndexByFirstChar(_texts))
                _textsByFirstChar[kv.Key] = kv.Value;
            _termsByFirstChar.Clear();
            foreach (KeyValuePair<char, string[]> kv in IndexByFirstChar(_terms))
                _termsByFirstChar[kv.Key] = kv.Value;
        }

        /// <summary>从文件重新载入。可重复调用（热重载用），会先清空现有名单。</summary>
        internal void LoadFile(string path)
        {
            try
            {
                if (!System.IO.File.Exists(path))
                {
                    Diagnostics.Log.Warn("找不到排除名单，按空名单继续：" + path);
                    return;
                }
                Load(System.IO.File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Warn("排除名单载入失败：" + ex.Message);
            }
        }

        internal void Load(string json)
        {
            _scopes.Clear();
            _texts.Clear();
            _terms.Clear();
            _textsByFirstChar.Clear();
            _termsByFirstChar.Clear();
            try
            {
                var dto = Newtonsoft.Json.JsonConvert.DeserializeObject<ExclusionDto>(json);
                if (dto == null) return;
                AddAll(_scopes, dto.scopes);
                AddAll(_texts, dto.texts, scrub: true);
                AddAll(_terms, dto.terms);
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Warn("exclusions.json 解析失败，按空名单继续：" + ex.Message);
            }
            finally
            {
                RebuildIndexes();
            }
        }

        /// <summary>
        /// 加入集合。<paramref name="scrub"/> 为 true 时先过一遍
        /// <see cref="KeyScrubber"/> —— texts 名单必须洗掉零宽空格 / BOM / LRM / RLM，
        /// 否则名单里的 <c>008FFF\u200B</c> 与运行时来的 <c>008FFF</c> 是两个不同的字符串，
        /// 表现为「名单里明明登记了，却因为一个看不见的字符而匹配不上」。
        /// </summary>
        private static void AddAll(HashSet<string> set, List<string> items, bool scrub = false)
        {
            if (items == null) return;
            foreach (string s in items)
            {
                if (string.IsNullOrEmpty(s)) continue;
                string item = scrub ? KeyScrubber.Scrub(s) : s;
                if (item.Length > 0) set.Add(item);
            }
        }

        /// <summary>该作用域是否整体不翻译。</summary>
        internal bool IsScopeExcluded(string scope)
        {
            return !string.IsNullOrEmpty(scope) && _scopes.Contains(scope);
        }

        /// <summary>
        /// 整条文本是否需要排除。<paramref name="scope"/> 命中名单时直接返回 true。
        /// </summary>
        internal bool IsExcluded(string text, string scope)
        {
            // 「名单」段（性能探针，默认关）。多条提前返回路径统一由 finally 收口。
            long probe = Diagnostics.PerfProbe.Begin();
            try
            {
                if (string.IsNullOrEmpty(text)) return false;
                if (IsScopeExcluded(scope)) return true;

                if (_texts.Count == 0) return false;

                // 与名单同一套清洗（见 AddAll 的说明）：游戏会给输入框里的名字追加
                // \u200B（`airbase 1\u200B`、`玩家名\u200B`），不洗掉的话名单永远匹配不上。
                text = KeyScrubber.Scrub(text);
                string trimmed = text.Trim();
                if (_texts.Contains(text)) return true;
                if (trimmed != text && _texts.Contains(trimmed)) return true;

                // 「某项 + 空格开头」的读数一并排除：登记了 SPD 673，
                // 那么 SPD 673 km/h 也应当跟着排除，否则同一读数会一半中文一半英文。
                //
                // ★ 必须确认空格之后确实是**读数**，不能只要求「前缀 + 一个空格」。
                //   旧判据漏掉了后半句，于是名单里的**单字母条目**（`A` / `AA` / `HI` / `LO`
                //   —— 都是任务编辑器里的默认名，本身还带零宽空格）把一切以「A 」开头的
                //   **整句**都判进了不翻译名单。受害实例（词表里明明有译文）：
                //     A Piledriver may cross the Karman line at the top of its ballistic flight.
                //     A Shard Class Corvette can supply munitions to aircraft landing on its deck.
                //     A 155mm slug fired from the Dynamo Class' railgun …
                //   它们的表现是最难查的一类：**既不出中文，也不进漏译清单**——
                //   因为走的是"刻意排除"，日志与清单里都看不出任何异常。
                //   现在只认「数字（可带符号）+ 最多 4 字符的短单位」，`A 155mm slug …`
                //   这种后面跟词句的整句会正常进入翻译流程。
                // 前缀 + 空格 + 读数才可能命中。空名单或最短名单项都不允许时直接退出。
                string[] prefixCandidates;
                if (trimmed.Length > _minTextLength + 1
                    && trimmed.IndexOf(' ') >= 0
                    && _textsByFirstChar.TryGetValue(char.ToUpperInvariant(trimmed[0]), out prefixCandidates))
                {
                    for (int i = 0; i < prefixCandidates.Length; i++)
                    {
                        string candidate = prefixCandidates[i];
                        if (trimmed.Length <= candidate.Length + 1) continue;
                        if (trimmed[candidate.Length] != ' ') continue;
                        if (string.Compare(trimmed, 0, candidate, 0, candidate.Length,
                                           StringComparison.OrdinalIgnoreCase) != 0) continue;

                        string rest = trimmed.Substring(candidate.Length + 1).TrimStart();
                        if (rest.Length > 0 && TokenPatterns.ReadoutTail.IsMatch(rest)) return true;
                    }
                }
                return false;
            }
            finally
            {
                Diagnostics.PerfProbe.End(Diagnostics.PerfProbe.Seg.NameList, probe);
            }
        }

        /// <summary>
        /// 是否属于「保持英文」的术语。判据是**收窄**的，只有三种形态才算：
        ///
        /// <list type="number">
        /// <item>文本本身就是术语；</item>
        /// <item>术语 + 尾随标点；</item>
        /// <item>术语 + 分隔符（<c> </c> <c>:</c> <c>=</c>）+ 其余部分**含数字或纯符号**
        ///       —— 即后面跟的是读数而不是词。所以登记 <c>FS-3</c> 不会屏蔽
        ///       <c>FS-3 Ternion</c>（后者照常翻译）。</item>
        /// </list>
        /// </summary>
        internal bool IsKeptTerm(string text)
        {
            // 「名单」段（性能探针，默认关）。
            long probe = Diagnostics.PerfProbe.Begin();
            try
            {
                if (string.IsNullOrEmpty(text) || _terms.Count == 0) return false;

                string t = StripScopePrefix(text);
                if (t.IndexOf('<') >= 0) t = TokenPatterns.Tag.Replace(t, string.Empty);
                t = t.Trim();
                if (t.Length == 0) return false;

                if (_terms.Contains(t)) return true;

                // 形态 2：去掉尾随标点后仍是术语
                int end = t.Length;
                while (end > 0 && TrailingPunctuation.IndexOf(t[end - 1]) >= 0) end--;
                if (end != t.Length && end > 0)
                {
                    string head = t.Substring(0, end).TrimEnd();
                    if (head.Length > 0 && _terms.Contains(head)) return true;
                }

                // 形态 3：术语 + 分隔符 + 读数
                //
                // ★ 判据必须收窄。旧写法是「rest 里**任意位置**出现数字就算读数」，
                //   于是术语后面跟一整句话时也会被整条判成"保持英文"。真实受害例子
                //   （都已写进 check_report_pipeline.py 的用例）：
                //     `VT-7 Vagrant +1.9`  —— 术语 VT-7 + 空格 + 后面带数字的一段话（击杀得分行）
                //     `… Airport / Ab12`   —— 术语 VT-7 + 空格 + 后面的格子坐标（部署播报）
                //   两条都是**整条不翻译**：结果里没有中文，也不进漏译清单，从界面到日志都看不出异常。
                //   现在只认真正的读数形状：纯数字/纯符号，或「数字 + 紧跟其后的短单位」
                //   （5.2、+1.9、40 km、12kJ）。
                string[] terms;
                if (t.Length <= _minTermLength
                    || (t.IndexOf(' ') < 0 && t.IndexOf(':') < 0 && t.IndexOf('=') < 0)
                    || !_termsByFirstChar.TryGetValue(char.ToUpperInvariant(t[0]), out terms))
                {
                    return false;
                }

                for (int i = 0; i < terms.Length; i++)
                {
                    string term = terms[i];
                    int len = term.Length;
                    if (t.Length <= len) continue;
                    if (string.Compare(t, 0, term, 0, len,
                                       StringComparison.OrdinalIgnoreCase) != 0) continue;

                    char sep = t[len];
                    if (sep != ' ' && sep != ':' && sep != '=') continue;

                    string rest = t.Substring(len).Trim(' ', ':', '=');
                    if (rest.Length == 0) return true;

                    bool hasDigit = false, hasLetter = false;
                    for (int j = 0; j < rest.Length; j++)
                    {
                        char c = rest[j];
                        if (c >= '0' && c <= '9') hasDigit = true;
                        else if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) hasLetter = true;
                    }
                    if (!hasLetter) return true;                             // 纯数字 / 纯符号
                    if (hasDigit && TokenPatterns.ReadoutTail.IsMatch(rest)) return true;   // 数字 + 短单位
                    // 其余是「术语后面跟词句」，属正文，继续走后续翻译流程
                }
                return false;
            }
            finally
            {
                Diagnostics.PerfProbe.End(Diagnostics.PerfProbe.Seg.NameList, probe);
            }
        }

        /// <summary>剥掉形如 <c>[Scope]</c> 的前缀。作用域名长度设为 1–40，避免把正文里的方括号误当作用域。</summary>
        internal static string StripScopePrefix(string text)
        {
            string scope, rest;
            return TrySplitScopePrefix(text, out scope, out rest) ? rest : text;
        }

        /// <summary>
        /// 拆分 <c>[Scope]原文</c>。判据与 <see cref="StripScopePrefix"/> 完全一致
        /// （<c>[</c> 开头、<c>]</c> 落在第 2–41 个字符、且作用域名非空）——
        /// 两处口径必须一致，否则「词表里算作用域、加载时算通用词条」会分叉。
        ///
        /// <para>词表加载器用它把作用域词条直接放进对应分表（<c>_scoped</c>），
        /// 于是通用的 <c>_global</c> 不再被 2000 条带前缀的键撑大。</para>
        /// </summary>
        internal static bool TrySplitScopePrefix(string text, out string scope, out string rest)
        {
            scope = null;
            rest = null;
            if (string.IsNullOrEmpty(text) || text[0] != '[') return false;
            int close = text.IndexOf(']');
            if (close <= 0 || close > 41) return false;

            string inner = text.Substring(1, close - 1);

            // ★ 作用域名必须是「标识符样式」：至少 2 个字符，且含至少一个字母。
            //   否则游戏原文里的按键提示会被误判成作用域词条 —— 它们与 [Scope]原文 形状完全一样：
            //   "[1] Fronts: status, blocker, readiness…"、"[2] Click a perk to arm it…"、
            //   "[1-8]  SELECT AIRCRAFT"、"[R]  ACCEPT DEFEAT"。
            //   一旦误判，这些键会被分流进 _scoped["1"]，通用表里再也查不到，
            //   而运行时的作用域是 GameObject 名（永远不会是 "1"），于是**永久翻不出来**，
            //   且漏译清单里也不会出现（连查表的机会都没有）。
            if (inner.Length < 2) return false;
            bool hasLetter = false;
            for (int i = 0; i < inner.Length; i++)
            {
                char c = inner[i];
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) { hasLetter = true; break; }
            }
            if (!hasLetter) return false;

            scope = inner;
            rest = text.Substring(close + 1);
            return scope.Length > 0;
        }

        private sealed class ExclusionDto
        {
            public List<string> scopes { get; set; }
            public List<string> texts { get; set; }
            public List<string> terms { get; set; }
        }
    }
}
