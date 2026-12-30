using System;
using System.Collections.Generic;
using System.Text;
using TMPro;

namespace NuclearOptionChineseLocalizationPatch.Resources
{
    /// <summary>
    /// 中文字体**图集预热**：启动后分批把词表里用到的汉字灌进 TMP 动态图集。
    ///
    /// <para><b>解决什么。</b>2026-12-14 实机：WMC 航电控制台的 <c>武器</c> / <c>通讯</c>
    /// 两个页签**第一次**显示时要卡几秒，之后再打开就是瞬时的。同一份日志里能看到
    /// <c>[卡顿] 本帧 418.2 ms（近期均值 16.4，26.2×）</c>，而插件自己的作业
    /// （空白巡检 / 自愈扫 / 防回写）合计只有 0.09 ms —— 说明时间花在别处。</para>
    ///
    /// <para>花在字体上。中文字体资产是 <c>AtlasPopulationMode.Dynamic</c>：
    /// 某个汉字**第一次**要画时，TMP 才现场从 TTF 取字形、按 90px 做 SDF 光栅化、
    /// 写进 4096×4096 图集、再把整张纹理上传 GPU。一批新字集中出现（比如菜单展开）
    /// 就是几百毫秒的停顿。之后这些字已在图集里，自然就快了 —— 与「首次慢、后续快」
    /// 完全吻合。</para>
    ///
    /// <para><b>做法。</b>启动后把词表里所有译文的汉字去重，切成小批，**每帧只灌一批**
    /// （<see cref="BatchSize"/> 个），既不会自己造成卡顿，又能在一两秒内准备完毕。
    /// 等玩家真正打开菜单时，字形早就在图集里了。</para>
    ///
    /// <para><b>为什么要去重。</b>词表 1.6 万条译文，汉字总量几十万，
    /// 但唯一汉字只有三千出头。不去重等于把图集反复灌几十遍。</para>
    /// </summary>
    internal static class CjkFontPrewarm
    {
        /// <summary>每帧灌多少个字。太小拖长预热时间，太大又会自己造成掉帧。</summary>
        private const int BatchSize = 96;

        private static readonly Queue<string> _pending = new Queue<string>();
        private static bool _finished;
        private static int _totalChars;
        private static int _addedChars;

        /// <summary>是否已经预热完毕（供诊断显示）。</summary>
        internal static bool Finished { get { return _finished; } }

        /// <summary>
        /// 收集译文里的汉字并排好批次。可重复调用（已开始过就忽略）。
        /// </summary>
        internal static void Begin(IEnumerable<string> translatedTexts)
        {
            if (_finished || _pending.Count > 0 || translatedTexts == null) return;

            var unique = new HashSet<char>();
            foreach (string text in translatedTexts)
            {
                if (string.IsNullOrEmpty(text)) continue;
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    // 只收 CJK 统一表意文字；标点、拉丁、全角符号交给回退链按需处理。
                    if (c >= '\u4E00' && c <= '\u9FFF') unique.Add(c);
                }
            }

            if (unique.Count == 0)
            {
                _finished = true;
                return;
            }

            var all = new char[unique.Count];
            unique.CopyTo(all);
            _totalChars = all.Length;

            for (int i = 0; i < all.Length; i += BatchSize)
            {
                int n = Math.Min(BatchSize, all.Length - i);
                _pending.Enqueue(new string(all, i, n));
            }

            Diagnostics.Log.StartupInfo("中文字体预热开始：唯一汉字 " + _totalChars
                                 + " 个，分 " + ((_totalChars + BatchSize - 1) / BatchSize) + " 批。");
        }

        /// <summary>
        /// 每帧调一次：取出下一批灌进图集。没有待办时只做一次静态布尔判断。
        /// </summary>
        internal static void Tick()
        {
            if (_finished) return;
            if (_pending.Count == 0)
            {
                if (_totalChars > 0)
                {
                    _finished = true;
                    Diagnostics.Log.StartupInfo("中文字体预热完成：已灌入 " + _addedChars + " 字。");
                }
                return;
            }

            TMP_FontAsset font = CjkFontProvider.Font;
            if (font == null) return;   // 字体还没就绪，下一帧再试

            string batch = _pending.Dequeue();
            try
            {
                string missingChars;
                if (font.TryAddCharacters(batch, out missingChars, false))
                {
                    _addedChars += batch.Length - (missingChars != null ? missingChars.Length : 0);
                }
                else if (missingChars != null && missingChars.Length == batch.Length)
                {
                    // 整批都没加进去：字体资产可能不支持动态扩充。
                    // 直接放弃，别每帧白跑 —— 那才是真的会拖慢游戏。
                    Diagnostics.Log.StartupWarn("字体预热中止：字体资产无法动态扩充字形。");
                    _pending.Clear();
                    _finished = true;
                }
            }
            catch (Exception ex)
            {
                Diagnostics.Log.StartupWarn("字体预热异常（已停止）：" + ex.Message);
                _pending.Clear();
                _finished = true;
            }
        }
    }
}
