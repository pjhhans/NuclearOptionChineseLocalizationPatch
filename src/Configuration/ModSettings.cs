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
        internal readonly ConfigEntry<bool> EncyclopediaAutoScroll;
        internal readonly ConfigEntry<bool> FitLoadoutLabels;
        internal readonly ConfigEntry<bool> ScopeProbe;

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

            EncyclopediaAutoScroll = config.Bind(
                "UI", "EncyclopediaAutoScroll", true,
                "百科长描述自适应滚动：机体/武器背景信息超过底部描述区可用高度时，"
                + "在该区域加入滚动条并支持滚轮查看；文字较短时保持原版自适应高度。"
                + "仅修改运行期界面，不改预制体或文本内容。");

            FitLoadoutLabels = config.Bind(
                "UI", "FitLoadoutLabels", true,
                "出击挂载选择器自适应字号：挂点标题与当前武器名过长时关闭自动换行，"
                + "通过 TMP 自动字号缩小到单行放进原格子，避免换行后字体被上下裁切。"
                + "弹出武器列表的宽度仍由 WidenWeaponDropdown 独立控制。");

            ScopeProbe = config.Bind(
                "Diagnostics", "ScopeProbe", false,
                "记录「本该属于某个大修 mod、却没拿到它的作用域前缀」的文本（默认关）。"
                + "开启后日志里会出现「作用域探针」行，含完整父链与判定结论，用来定位隔离判据失灵的原因。"
                + "只在装了对应大修 mod 时有输出；日常保持关闭。");

        }

        /// <summary>
        /// <summary>
        /// 重新检测每个已登记 mod 是否实际加载，并更新 <c>LargeMod.Installed</c>。
        /// 不再有配置文件 / F11 手动开关：装了并加载就自动启用，未加载就不载入其词表。
        ///
        /// <para>返回是否有 mod 的检测状态发生变化。启动早期 BepInEx 的插件表可能尚未
        /// 完整填充，所以 <c>OnSceneLoaded</c> 时会再调一次；一旦由未检测到变为检测到，
        /// 调用方会重载词表以补上该 mod 的独立目录。</para>
        /// </summary>
        internal bool RefreshInstalledMods()
        {
            bool changed = false;
            foreach (Core.LargeMod mod in Core.LargeMods.All)
            {
                bool was = mod.Installed;
                bool now = Core.LargeMods.DetectInstalled(mod);
                if (now != was) changed = true;
                mod.Installed = now;
            }
            return changed;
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

    }
}
