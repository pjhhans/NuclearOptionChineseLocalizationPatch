using System;

namespace NuclearOptionChineseLocalizationPatch.Core
{
    /// <summary>
    /// 大修 mod 自绘 HUD 的**逐字动画行**翻译。
    ///
    /// <para><b>为什么不能用词表。</b>Boscali Summer 的座舱自检面板
    /// （<c>VISOR SELF-TEST</c>）是<b>逐字画</b>出来的：每帧把一个更长的字符串写进同一个
    /// TMP 控件 ——</para>
    /// <code>
    /// HMD   SYNC .
    /// HMD   SYNC ..
    /// HMD   SYNC .......... 
    /// </code>
    /// <para>于是同一行文本每帧都不同，词表里只能追上其中某几种点数，
    /// 其余全部落成漏译（2026-12-14 实机：<c>BS:HUD</c> 一次采集 144 条，
    /// 其中绝大多数是点数递增的中间态）。</para>
    ///
    /// <para><b>也不能用片段。</b><c>check_data.py</c> 明确禁止通用短词片段
    /// （<c>== KILOMETRES</c>、<c>==, HOT</c> 这类会因为 <c>IndexOf</c> 任意位置命中
    /// 而改写正常句子），实测提交即被拦下。</para>
    ///
    /// <para><b>所以放在代码里，并且**只对 <c>BS:HUD</c> 这一个作用域生效**。</b>
    /// 逐条替换固定前缀与关键字，点数、百分比、站号、机场名等数值部分原样保留 ——
    /// 无论动画画到第几帧，翻出来的都是同一句中文。</para>
    ///
    /// <para>作用域限定是这里的关键：同样的 "NAV"、"FUEL" 在本体 HUD 里也有，
    /// 但只有进来 <c>BS:HUD</c> 才走这套规则，本体一个字符都不受影响。</para>
    /// </summary>
    internal static class HudLineTranslator
    {
        /// <summary>替换规则：从左到右依次应用，长串在前以免被短串抢先。</summary>
        private static readonly string[,] Rules =
        {
            // 自检 / 稳定性辅助 / 武器保险的完整状态（逐字动画的终点站）。
            // 必须排在通用前缀之前，否则 DISABLED 会被截成「… DISABLED」。
            { "STABILITY ASSIST DISABLED", "稳定性辅助已关闭" },
            { "STABILITY ASSIST ENABLED", "稳定性辅助已开启" },
            { "WEAPON SAFETY LOCK DISABLED", "武器保险锁定已解除" },
            { "WEAPON SAFETY LOCK ENABLED", "武器保险锁定已开启" },
            { "30MM GSH-6-30 ROTARY CANNON", "30mm GSh-6-30 转管机炮" },
            { "STABILITY ASSIST", "稳定性辅助" },
            { "RDR   RADAR", "雷达" },
            { "VISOR ONLINE", "面罩已启动" },
            { "CENTRE TANK", "中央油箱" },
            { "AFTERBURNER", "加力燃烧室" },
            { "ANNEX CLASS", "统合级" },
            { "ANNEX", "统合" },
            { "ALIGNED", "已对正" },
            { "ALIGN", "对正" },
            { "VISOR SELF-TEST", "面罩自检" },
            { "WEAPON SAFETY LOCK", "武器保险锁定" },
            { "WEAPON SAFETY", "武器保险" },
            { "FLIGHT ASSIST", "飞行辅助" },
            { "HMD   SYNC", "HMD   同步" },
            { "NET   SOLO", "网络   单机" },
            { "STORES ", "挂载 " },
            { " STN ", " 站 " },
            { "FUEL  ", "燃油  " },
            // 自绘 HUD 把 `NAV LIGHTS` 画成单空格；与上面的三分隔导航读数不同词。
            { "NAV LIGHTS", "航行灯" },
            { "NAV   ", "导航   " },
            { "EW    FLR ", "电子战    干扰弹 " },
            { " CHF ", " 箔条 " },
            // 通告行（`通告 OUR OFFENSIVE: 雷达站` 这类）：冒号前的类别词是固定串，
            // 冒号后的目标名由词表另行处理，所以只替换前缀。
            { "OUR OFFENSIVE:", "我方攻势：" },
            { "OUR BUILDUP:", "我方集结：" },
            { "HOSTILE OFFENSIVE:", "敌方攻势：" },
            { "HOSTILE BUILDUP:", "敌方集结：" },
            // 实机有时冒号不在同一片段里（2026-12-15 截图：`通告 ▎OUR OFFENSIVE: 雷达站`
            // 的前缀片段是 `OUR OFFENSIVE`，带冒号的规则接不住）——补无冒号版本。
            { "OUR OFFENSIVE", "我方攻势" },
            { "OUR BUILDUP", "我方集结" },
            { "HOSTILE OFFENSIVE", "敌方攻势" },
            { "HOSTILE BUILDUP", "敌方集结" },
            { "CONTRACT COMPLETE", "合同完成" },
            { "SEAD RADAR STATION", "压制雷达站" },
            { "30MM AUTOCANNON TURRET", "30mm 自动机炮炮塔" },
            { "IN RNG", "射程内" },
            { " FIRED", " 已发射" },
            // 进近页的固定词
            { "IGS LOW", "IGS低进近" },
            { "SINK ", "下降率 " },
            { "RWY ", "跑道 " },
            { "APP ", "进近 " },
        };

        /// <summary>
        /// 尝试翻译一行 HUD 逐字动画文本。
        /// </summary>
        /// <returns>命中并产生中文时返回 true。</returns>
        internal static bool TryTranslate(string line, out string result)
        {
            result = line;
            if (string.IsNullOrEmpty(line)) return false;
            // 所有规则源串都含 ASCII 字母；纯数字/符号与已译好的纯中文行不可能命中。
            // 该函数在 BS:HUD 每条缓存命中的结果上也会调用，早退能省掉 44 次 IndexOf。
            if (!TextLocalizer.HasAsciiLetter(line)) return false;

            string s = line;
            for (int i = 0; i < Rules.GetLength(0); i++)
            {
                string from = Rules[i, 0];
                if (s.IndexOf(from, StringComparison.Ordinal) >= 0)
                {
                    s = s.Replace(from, Rules[i, 1]);
                }
            }

            if (s == line) return false;
            result = s;
            return TextLocalizer.HasChinese(s);
        }
    }
}
