using BepInEx.Configuration;

namespace NuclearOptionChineseLocalizationPatch.Configuration
{
    /// <summary>
    /// 插件配置。全部项都可以在 <c>BepInEx/config/&lt;GUID&gt;.cfg</c> 里改，
    /// 改动在下次启动生效（热重载只重读词表，不重读配置）。
    /// </summary>
    internal sealed class ModSettings
    {
        internal readonly ConfigEntry<bool> Enabled;
        internal readonly ConfigEntry<bool> RuntimeLogging;
        internal readonly ConfigEntry<bool> VerboseLogging;
        internal readonly ConfigEntry<string> ToggleWindowHotkey;
        internal readonly ConfigEntry<string> ReloadDataHotkey;
        internal readonly ConfigEntry<int> TranslationCacheLimit;
        internal readonly ConfigEntry<bool> LogMisses;
        internal readonly ConfigEntry<bool> InfoCardLayoutLog;
        internal readonly ConfigEntry<float> ScanIntervalSeconds;
        internal readonly ConfigEntry<bool> WidenWeaponDropdown;
        internal readonly ConfigEntry<bool> FixWeaponInfoCard;
        internal readonly ConfigEntry<bool> FixPhysicalThreatAnchor;
        internal readonly ConfigEntry<bool> ScopeProbe;

        /// <summary>
        /// 各大修 mod 的开关，键 = <c>LargeMods</c> 里的稳定 id。
        /// 与 <c>LargeMods.All</c> 一一对应，在 <see cref="BindLargeMods"/> 里填。
        /// </summary>
        internal readonly System.Collections.Generic.Dictionary<string, ConfigEntry<bool>> LargeModSwitches =
            new System.Collections.Generic.Dictionary<string, ConfigEntry<bool>>(System.StringComparer.OrdinalIgnoreCase);

        internal ModSettings(ConfigFile config)
        {
            Enabled = config.Bind(
                "General", "Enabled", true,
                "是否启用翻译。关闭后已显示的中文会被还原成原文。");

            ToggleWindowHotkey = config.Bind(
                "General", "ToggleWindowHotkey", "F11",
                "显示/隐藏设置窗口的热键。留空则只能用配置文件控制。");

            ReloadDataHotkey = config.Bind(
                "General", "ReloadDataHotkey", "",
                "不打开窗口、直接重新载入词表的热键。留空表示只通过窗口里的按钮重载。");

            VerboseLogging = config.Bind(
                "Diagnostics", "VerboseLogging", false,
                "输出调试级日志（需同时开启 RuntimeLogging）。翻译路径在渲染期间被高频调用，日常使用请保持关闭。");

            InfoCardLayoutLog = config.Bind(
                "Diagnostics", "InfoCardLayoutLog", false,
                "输出信息卡表格布局适配明细日志（[信息卡·表格]）。默认关闭："
                + "描述适配会随尺寸/内容变化反复重算，逐条写盘会淹没真正需要定位的异常。"
                + "需同时开启 RuntimeLogging；仅排查基地武器信息卡布局时在 F11 窗口或配置里打开。");

            RuntimeLogging = config.Bind(
                "Diagnostics", "RuntimeLogging", false,
                "运行期日志总开关（Info/Warn/Error 及子开关控制的日志）。默认关闭："
                + "启动阶段（插件 Awake）的版本、词表载入、字体预热、Harmony 自检等启动日志不受影响；"
                + "启动完成后的所有运行期日志只有打开本开关才会输出。"
                + "排查运行期问题或查看 InfoCard 明细时在 F11 窗口或配置里打开。");

            LogMisses = config.Bind(
                "Diagnostics", "LogMisses", false,
                "把未翻译的文本累积到 missing.json / untranslated.json，供补词表用。"
                + "默认关闭：插件分不清游戏原文与第三方文本（创意工坊物件名、玩家呼号等会被一并记进来），"
                + "清单噪声很大，且写盘本身是常驻开销。"
                + "需要向作者报漏翻、或自己补词表时再打开（也可在 F11 窗口里临时勾选）。");

            ScanIntervalSeconds = config.Bind(
                "Performance", "ScanIntervalSeconds", 0f,
                "兜底扫描间隔（秒）。0 = 关闭（默认，省性能；大多数文本由补丁路径覆盖）。"
                + "0.1~5 = 周期性扫描场景补翻漏网文本；界面稳定时还会自动放慢。"
                + "若发现某些文本开机后一直是英文，可在 F11 窗口里临时打开扫描。");

            TranslationCacheLimit = config.Bind(
                "Performance", "TranslationCacheLimit", 20000,
                "翻译结果缓存条目上限。0 表示禁用缓存（不推荐）。");

            WidenWeaponDropdown = config.Bind(
                "UI", "WidenWeaponDropdown", true,
                "挂架武器下拉列表宽度自适应：弹出列表装不下中文武器名时自动加宽到刚好够"
                + "（收起态按钮不变；超出屏幕右缘由 TMP 自带的翻转逻辑处理）。"
                + "顺带把该列表滚动条方向规范化为 BottomToTop——游戏预制体方向是反的，属游戏 bug。");

            FixWeaponInfoCard = config.Bind(
                "UI", "FixWeaponInfoCard", true,
                "基地武器信息卡几何稳定：切换武器时描述与参数行数不同会导致参数漂移，"
                + "开启后按首次布局固定描述与六个统计槽的位置和尺寸，切换武器时参数不再移动。"
                + "描述过长时保持原高度（超出部分可能不显示）。");

            FixPhysicalThreatAnchor = config.Bind(
                "UI", "FixPhysicalThreatAnchor", true,
                "Physical3D HUD 威胁告警列表屏幕边界修复。原版把旧 ThreatListRect.rect.min 当作锚点，"
                + "在部分窗口比例下告警文字左侧会被屏幕裁切；开启后按当前实际文字包围盒把告警栈推回屏幕安全区。"
                + "仅作用于 3D 物理 HUD，不修改预制体或其它界面。");

            ScopeProbe = config.Bind(
                "Diagnostics", "ScopeProbe", false,
                "记录「本该属于某个大修 mod、却没拿到它的作用域前缀」的文本（默认关）。"
                + "开启后日志里会出现「作用域探针」行，含完整父链与判定结论，用来定位隔离判据失灵的原因。"
                + "只在装了对应大修 mod 时有输出；日常保持关闭。");

            BindLargeMods(config);
        }

        /// <summary>
        /// 为每个已登记的大修 mod 绑定一个开关。
        ///
        /// <para><b>语义是「翻译不翻它」而不是「装不装它」。</b>该 mod 没装时开关无效
        /// （见 <c>LargeMod.Active</c>）。关掉后：它的文本不再加作用域前缀、专用词表文件整个不载入、
        /// 已经显示的中文在下次重载词表后回到英文。</para>
        ///
        /// <para><b>默认关闭（2026-12-12 用户裁决）。</b>大修 mod 的汉化完成度还低：
        /// 字体错位（自绘 HUD 的等宽格子按拉丁字宽算死，中文一字 1 em 塞不进去）、
        /// 语义误译（同一英文在中英语境下含义不同，批量翻译难以逐条核准）。
        /// 与其默认开着让玩家撞见错位与错译，不如默认关、由用户在 F11 里按需打开。
        /// 这同时也是「没装该 mod 的玩家完全不受影响」的自然结果。</para>
        ///
        /// <para>这里遍历 <c>LargeMods.All</c> 而不是逐个手写，新增 mod 只要在注册表加一条。</para>
        /// </summary>
        private void BindLargeMods(ConfigFile config)
        {
            foreach (Core.LargeMod mod in Core.LargeMods.All)
            {
                ConfigEntry<bool> entry = config.Bind(
                    "LargeMods", mod.Id, false,
                    "是否翻译 " + mod.DisplayName + "。**默认关闭** —— 该大修 mod 的汉化完成度还低"
                    + "（存在字体错位、语义误译等问题），建议实际看过效果再决定是否长期开启。"
                    + "未检测到该 mod 时本项无效；关闭时它的词表整个不载入（不占内存、不占启动时间）。"
                    + "也可在游戏内按 F11 →「大修 mod」区实时切换。");
                LargeModSwitches[mod.Id] = entry;
            }
        }

        /// <summary>
        /// 把配置里的开关值推给 <c>LargeMods</c> 注册表，并做一次「装没装」的检测。
        /// 启动时与热重载时各调一次。
        ///
        /// <para><b>取不到配置项时按「关」处理。</b>默认关闭是本轮的裁决（见
        /// <see cref="BindLargeMods"/>），所以这里的兜底也必须与之一致 ——
        /// 早期版本写的是 <c>|| true</c>，那会让「配置项缺失」等价于「开启」，
        /// 与默认值相反。</para>
        /// </summary>
        internal void ApplyLargeMods()
        {
            foreach (Core.LargeMod mod in Core.LargeMods.All)
            {
                ConfigEntry<bool> entry;
                mod.Enabled = LargeModSwitches.TryGetValue(mod.Id, out entry) && entry.Value;
                mod.Installed = Core.LargeMods.DetectInstalled(mod);
            }
        }

        /// <summary>
        /// 把「累积漏译」的开关写回配置文件（F11 窗口勾选后调用）。
        ///
        /// <para><b>为什么要写回。</b>以前 F11 只改内存里的 <c>MissLog.Recording</c>，
        /// 配置不动。这在「临时开一下看看」的场景下是对的，但它制造了一个很难查的陷阱：
        /// 只要配置文件里是 <c>true</c>，用户在窗口里关掉只是本次会话不记，重启又恢复 ——
        /// 而窗口上写着「默认关」，他自然以为自己已经关掉了。
        /// 2026-12-13 就是这样被反馈「默认关闭但我打开游戏却是开启的」。</para>
        ///
        /// <para><b>语义变更。</b>现在窗口里的勾选即「持久设置」，与配置项等价；
        /// 想临时开一下就勾上、用完记得取消 —— 有写盘动作，用户必须能看见后果。</para>
        /// </summary>
        internal void PersistLogMisses(bool value)
        {
            if (LogMisses != null && LogMisses.Value != value) LogMisses.Value = value;
        }

        /// <summary>
        /// 把「作用域探针」的开关写回配置（F11 窗口切换后调用）。
        /// 以前只改 <c>Diagnostics.ScopeProbe.Enabled</c>，配置始终保持上次的 true：
        /// 下次启动或在窗口里重载词表都会被 <see cref="LocalizationPlugin"/> 按配置重置回开启。
        /// </summary>
        internal void PersistScopeProbe(bool value)
        {
            if (ScopeProbe != null && ScopeProbe.Value != value) ScopeProbe.Value = value;
        }

        /// <summary>
        /// 把「信息卡表格布局日志」开关写回配置（F11 窗口切换后调用）。
        /// 默认关闭，只在排查信息卡描述适配时打开，避免填满日志。
        /// </summary>
        internal void PersistInfoCardLayoutLog(bool value)
        {
            if (InfoCardLayoutLog != null && InfoCardLayoutLog.Value != value) InfoCardLayoutLog.Value = value;
        }

        /// <summary>把「调试级日志」开关写回配置（F11 窗口切换后调用）。</summary>
        internal void PersistVerboseLogging(bool value)
        {
            if (VerboseLogging != null && VerboseLogging.Value != value) VerboseLogging.Value = value;
        }

        /// <summary>把「运行期日志总开关」写回配置（F11 窗口切换后调用）。</summary>
        internal void PersistRuntimeLogging(bool value)
        {
            if (RuntimeLogging != null && RuntimeLogging.Value != value) RuntimeLogging.Value = value;
        }

        /// <summary>
        /// 把注册表里的某个开关<b>写回配置文件</b>（F11 窗口切换后调用）。
        ///
        /// <para>不写回的话，用户这次改的只活在内存里，重启游戏又按默认值（关）来 ——
        /// 而他明明刚在窗口里打开过。配置项本身的 <c>Value</c> 写盘由 BepInEx 负责
        /// （<c>ConfigFile.Save</c> 会随 <c>ConfigEntry</c> 的 setter 触发）。</para>
        /// </summary>
        internal void PersistLargeMod(Core.LargeMod mod)
        {
            if (mod == null) return;
            ConfigEntry<bool> entry;
            if (LargeModSwitches.TryGetValue(mod.Id, out entry) && entry.Value != mod.Enabled)
            {
                entry.Value = mod.Enabled;
            }
        }
    }
}
