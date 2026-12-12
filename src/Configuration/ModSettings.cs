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
        internal readonly ConfigEntry<bool> VerboseLogging;
        internal readonly ConfigEntry<string> ToggleWindowHotkey;
        internal readonly ConfigEntry<string> ReloadDataHotkey;
        internal readonly ConfigEntry<int> TranslationCacheLimit;
        internal readonly ConfigEntry<bool> LogMisses;
        internal readonly ConfigEntry<float> ScanIntervalSeconds;
        internal readonly ConfigEntry<bool> WidenWeaponDropdown;
        internal readonly ConfigEntry<bool> FixWeaponInfoCard;
        internal readonly ConfigEntry<bool> FixContributePanel;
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
                "输出调试级日志。翻译路径在渲染期间被高频调用，日常使用请保持关闭。");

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

            FixContributePanel = config.Bind(
                "UI", "FixContributePanel", true,
                "捐款面板选择车队后金额不刷新（游戏 bug）：面板把「总价值 / 剩余资金」的刷新挂在内部状态"
                + "contributionType（车辆模式）上，而它在部分路径下会被重置，于是点选新车队后仍显示上一个车队的"
                + "价格、剩余资金也不扣减（实际扣款正常）。开启后在选择车队时把该状态修正回车辆模式。");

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
        /// <para>这里遍历 <c>LargeMods.All</c> 而不是逐个手写，新增 mod 只要在注册表加一条。</para>
        /// </summary>
        private void BindLargeMods(ConfigFile config)
        {
            foreach (Core.LargeMod mod in Core.LargeMods.All)
            {
                ConfigEntry<bool> entry = config.Bind(
                    "LargeMods", mod.Id, true,
                    "是否翻译 " + mod.DisplayName + "。"
                    + "未检测到该 mod 时本项无效；关闭后它的词条不再生效（可省下它那份词表的载入与驻留开销）。");
                LargeModSwitches[mod.Id] = entry;
            }
        }

        /// <summary>
        /// 把配置里的开关值推给 <c>LargeMods</c> 注册表，并做一次「装没装」的检测。
        /// 启动时与热重载时各调一次。
        /// </summary>
        internal void ApplyLargeMods()
        {
            foreach (Core.LargeMod mod in Core.LargeMods.All)
            {
                ConfigEntry<bool> entry;
                mod.Enabled = !LargeModSwitches.TryGetValue(mod.Id, out entry) || entry.Value;
                mod.Installed = Core.LargeMods.DetectInstalled(mod);
            }
        }
    }
}
