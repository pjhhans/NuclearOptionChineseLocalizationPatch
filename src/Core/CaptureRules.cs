using System;
using System.Text;

namespace NuclearOptionChineseLocalizationPatch.Core
{
    /// <summary>
    /// 把「通配模板捕获到的运行时实值」按固定格式转成中文。
    ///
    /// <para><b>为什么需要它。</b>第三方 mod 的台词模板是数据资产，运行时把占位符替换成实值：
    /// <c>&lt;bra&gt;</c> 由 <c>Core/Math/Bra.cs</c> 拼成
    /// <c>BRA 090, 40 kilometres, 1500 metres, hot</c>，<c>&lt;clock&gt;</c> 是
    /// <c>three o'clock</c>，<c>&lt;runway&gt;</c> 是 <c>Runway 21</c>。
    /// 这些串每次数字都不同，永远不会有精确词条；不做规则，整句就只能是
    /// 「敌机，BRA 090, 40 kilometres, 1500 metres, hot。」这种半中半英。</para>
    ///
    /// <para><b>边界。</b>只认**明确的结构**（前缀 <c>BRA </c>、结尾 <c>o'clock</c>、
    /// 整串就是 <c>Runway N</c>），匹配不上就返回 <c>null</c> 交给精确查表 ——
    /// 宁可不改，也不能把呼号、玩家名这类自由文本改坏。</para>
    ///
    /// <para><b>成本。</b>只在通配段回译时调用，且先看首/尾几个字符再决定是否深入解析；
    /// 一次调用是常数级字符串操作，没有正则、没有分配（除结果串本身）。</para>
    /// </summary>
    internal static class CaptureRules
    {
        /// <summary>返回转换结果；没有匹配的格式返回 <c>null</c>。</summary>
        internal static string Convert(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;

            string bra = Bra(s);
            if (bra != null) return bra;

            string clock = Clock(s);
            if (clock != null) return clock;

            string runway = Runway(s);
            if (runway != null) return runway;

            return null;
        }

        /// <summary>
        /// <c>BRA 090, 40 kilometres, 1500 metres, hot</c> →
        /// <c>方位 090，40 公里，1500 米，迎头</c>。
        ///
        /// <para>格式来自 <c>Core/Math/Bra.cs</c>：方位三位数；距离公制带 <c>kilometres</c>、
        /// 英制只写数字（海里）；高度公制带 <c>metres</c>、英制是 <c>NN thousand</c>（千英尺）；
        /// 最后一段是目标航向（<c>hot/flanking/beaming/cold</c>），目标太慢时没有这一段。</para>
        /// </summary>
        private static string Bra(string s)
        {
            string braPart, tail;
            if (!TrySplitBraTail(s, out braPart, out tail)) return null;

            string[] parts = braPart.Substring(4).Split(new[] { ", " }, StringSplitOptions.None);
            if (parts.Length < 2) return null;

            var sb = new StringBuilder(s.Length + 8);
            sb.Append("方位 ").Append(parts[0].Trim());

            if (parts.Length > 1)
            {
                sb.Append('，').Append(Measure(parts[1], "公里"));
            }
            if (parts.Length > 2)
            {
                string alt = parts[2];
                if (EndsWithWord(alt, "thousand"))
                    sb.Append('，').Append(TrimWord(alt, "thousand")).Append(" 千英尺");
                else
                    sb.Append('，').Append(Measure(alt, "米"));
            }
            if (parts.Length > 3)
            {
                string aspect = Aspect(parts[3].Trim());
                if (aspect != null) sb.Append('，').Append(aspect);
            }
            return sb.ToString();
        }

        /// <summary>
        /// 把「<c>BRA …</c> + 可能的尾随文本」拆成 BRA 字段与尾部。
        ///
        /// <para><b>为什么需要拆分。</b>台词模板常把 <c>&lt;bra&gt;</c> 与 <c>&lt;type&gt;</c>
        /// 一起交给一个 <c>{*}</c> 捕获（例如 <c>Skywatch, bandit, &lt;bra&gt;, &lt;type&gt;</c>），
        /// 于是捕获段长成 <c>BRA 011, 13 KILOMETRES, 300 METRES, FLANKING, CI-22 CRICKET</c>。
        /// BRA 自身也含多个「逗号 + 空格」，不能靠简单切分判断尾部。本方法按固定字段数识别：
        /// 方位、距离、高度，可选态势（hot/flanking/beaming/cold），其后就是其它文本。</para>
        ///
        /// <para>输入大小写不敏感 —— 默认 HUD 会把整行转成大写，而源数据与 `<c>Bra.cs</c>`
        /// 生成本身使用小写单位与态势词。</para>
        /// </summary>
        internal static bool TrySplitBraTail(string s, out string braPart, out string tail)
        {
            braPart = null;
            tail = null;
            if (s == null || s.Length < 5) return false;
            if (string.Compare(s, 0, "BRA ", 0, 4, StringComparison.OrdinalIgnoreCase) != 0) return false;

            string[] parts = s.Substring(4).Split(new[] { ", " }, StringSplitOptions.None);
            if (parts.Length < 2) return false;

            int take;
            if (parts.Length >= 5) take = 4;
            else if (parts.Length == 4) take = IsAspectWord(parts[3].Trim()) ? 4 : 3;
            else take = parts.Length;

            braPart = "BRA " + string.Join(", ", parts, 0, take);
            if (take < parts.Length)
                tail = string.Join(", ", parts, take, parts.Length - take);
            return true;
        }

        /// <summary>「N kilometres」→「N 公里」；纯数字（英制海里）原样保留；其它一律放弃。</summary>
        private static string Measure(string text, string unit)
        {
            if (EndsWithWord(text, "kilometres") || EndsWithWord(text, "kilometers"))
                return TrimWord(text, text.EndsWith("kilometers", StringComparison.OrdinalIgnoreCase) ? "kilometers" : "kilometres") + " " + unit;
            if (EndsWithWord(text, "metres") || EndsWithWord(text, "meters"))
                return TrimWord(text, text.EndsWith("meters", StringComparison.OrdinalIgnoreCase) ? "meters" : "metres") + " " + unit;

            string t = text.Trim();
            for (int i = 0; i < t.Length; i++)
            {
                if (t[i] < '0' || t[i] > '9') return t;   // 不是纯数字：原样吐回去
            }
            return t;
        }

        private static bool EndsWithWord(string text, string word)
        {
            if (text.Length <= word.Length) return false;
            if (string.Compare(text, text.Length - word.Length, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) != 0) return false;
            return text[text.Length - word.Length - 1] == ' ';
        }

        private static string TrimWord(string text, string word)
        {
            return text.Substring(0, text.Length - word.Length).Trim();
        }

        private static string Aspect(string word)
        {
            switch (word.ToLowerInvariant())
            {
                case "hot": return "迎头";
                case "flanking": return "侧向";
                case "beaming": return "横切";
                case "cold": return "尾追";
                default: return null;
            }
        }

        private static bool IsAspectWord(string word)
        {
            string lower = word.ToLowerInvariant();
            return lower == "hot" || lower == "flanking" || lower == "beaming" || lower == "cold";
        }

        /// <summary><c>three o'clock</c> / <c>12 o'clock</c> → <c>3 点方向</c>。</summary>
        private static string Clock(string s)
        {
            const string suffix = " o'clock";
            if (s.Length <= suffix.Length) return null;
            if (string.Compare(s, s.Length - suffix.Length, suffix, 0, suffix.Length, StringComparison.OrdinalIgnoreCase) != 0) return null;

            string word = s.Substring(0, s.Length - suffix.Length).Trim();
            string number = ClockNumber(word);
            return number == null ? null : number + " 点方向";
        }

        private static string ClockNumber(string word)
        {
            switch (word.ToLowerInvariant())
            {
                case "twelve": return "12";
                case "one": return "1";
                case "two": return "2";
                case "three": return "3";
                case "four": return "4";
                case "five": return "5";
                case "six": return "6";
                case "seven": return "7";
                case "eight": return "8";
                case "nine": return "9";
                case "ten": return "10";
                case "eleven": return "11";
            }
            // 也接受直接写数字的版本（其它 mod / 后续版本可能改成 "3 o'clock"）
            if (word.Length == 0 || word.Length > 2) return null;
            for (int i = 0; i < word.Length; i++)
            {
                if (word[i] < '0' || word[i] > '9') return null;
            }
            return word;
        }

        /// <summary><c>Runway 21</c> / <c>Runway 09L</c> → <c>21 号跑道</c>。</summary>
        private static string Runway(string s)
        {
            const string head = "Runway ";
            if (s.Length <= head.Length) return null;
            if (string.Compare(s, 0, head, 0, head.Length, StringComparison.OrdinalIgnoreCase) != 0) return null;

            string rest = s.Substring(head.Length).Trim();
            if (rest.Length == 0 || rest.Length > 3) return null;
            for (int i = 0; i < rest.Length; i++)
            {
                char c = rest[i];
                char u = char.ToUpperInvariant(c);
                bool ok = (c >= '0' && c <= '9') || (i == rest.Length - 1 && (u == 'L' || u == 'R' || u == 'C'));
                if (!ok) return null;
            }
            return rest.ToUpperInvariant() + " 号跑道";
        }

        /// <summary>
        /// <c>SW OF Maris Airport</c> → 地名 <c>Maris Airport</c> + 方位 <c>西南</c>。
        ///
        /// <para><b>为什么只拆不拼。</b>地名本身要查表（<c>Maris Airport</c> = 马里斯机场），
        /// 而本类拿不到词表，所以这里只做「结构识别」，拼装在
        /// <c>TextLocalizer.TranslateCapture</c> 里完成。</para>
        ///
        /// <para><b>为什么不会误伤。</b>判据卡死三个条件：方位必须是 8 个罗经点之一、
        /// 必须是大写的 <c> OF </c>、地名 3–40 字符且不得再含 <c> OF </c>。
        /// 台词里形如「X OF Y」的句子（<c>LOSS OF …</c>）第一段不是罗经点，直接不命中。</para>
        /// </summary>
        internal static bool TrySplitSector(string s, out string place, out string directionCn)
        {
            place = null;
            directionCn = null;
            if (string.IsNullOrEmpty(s) || s.Length < 9) return false;

            int of = s.IndexOf(" OF ", StringComparison.Ordinal);
            if (of < 1 || of > 2) return false;          // 方位最长 2 字符（NE/SW）

            string dir = s.Substring(0, of);
            directionCn = DirectionCn(dir);
            if (directionCn == null) return false;

            string rest = s.Substring(of + 4).Trim();
            if (rest.Length < 3 || rest.Length > 40) return false;
            if (rest.IndexOf(" OF ", StringComparison.Ordinal) >= 0) return false;

            char first = rest[0];
            if (!((first >= 'A' && first <= 'Z') || (first >= 'a' && first <= 'z') || (first >= '0' && first <= '9')))
                return false;
            for (int i = 0; i < rest.Length; i++)
            {
                char c = rest[i];
                bool ok = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')
                          || c == ' ' || c == '\'' || c == '-' || c == '.' || c == '/';
                if (!ok) return false;
            }

            place = rest;
            return true;
        }

        /// <summary>罗经点 → 中文方位（放在地名之后：马里斯机场西南）。</summary>
        private static string DirectionCn(string dir)
        {
            switch (dir)
            {
                case "N": return "以北";
                case "NE": return "东北";
                case "E": return "以东";
                case "SE": return "东南";
                case "S": return "以南";
                case "SW": return "西南";
                case "W": return "以西";
                case "NW": return "西北";
                default: return null;
            }
        }
    }
}
