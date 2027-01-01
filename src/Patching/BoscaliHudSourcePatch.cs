using System;
using System.Reflection;
using HarmonyLib;
using NuclearOptionChineseLocalizationPatch.Core;
using NuclearOptionChineseLocalizationPatch.Diagnostics;

namespace NuclearOptionChineseLocalizationPatch.Patching
{
    /// <summary>
    /// 在 Boscali Summer 的 <c>HudBus.Notice</c> 入口先翻译播报文本。
    ///
    /// <para><b>为什么要在源文本处翻。</b>BS 的 HUD 播报不是直接交给 TMP 的：
    /// <c>StatusPanel</c> 会先用 <c>NoticeTicker.Page/WrapNotice</c> 按英文词边界
    /// 把长句拆成两行，再把两段分别写进标签池。插件原先只能在标签池里逐段查表，
    /// 于是动态长句被拦腰截断后两半都查不到（<c>OUR SUPPLY CONVOY CUT BETWEEN
    /// DUSTBOWL HIGHWAY</c> / <c>STRIP AND VEHICLE DEPOT</c>）。
    /// 在进入 HUD 队列前翻好，折行、显示时长与标签复用都基于中文全文，
    /// 不再让半句英文漏出来。</para>
    ///
    /// <para><b>只在 BS 生效时安装。</b>方法通过反射安装，但入口先检查
    /// <see cref="LargeMod.Active"/>（已加载 <b>且</b> 汉化开关开启）：未加载或关闭时
    /// 连外部类型都不查询，自然不装钩子、也不产生 HarmonyX 的 TypeByName 警告。
    /// 用户在 F11 里开启 BS 汉化后由 <see cref="LocalizationPlugin.ReloadData"/> 补装。
    /// 对已安装但随后关闭的情况，<see cref="Prefix"/> 也会再次检查 Active，保持空操作。
    /// 文本查询仍走 <see cref="TextLocalizer"/> 的标准流水线（作用域 <c>BS:HUD</c>），
    /// 因此不会绕开模板 / 片段 / 大小写规则，也不会影响原版或其它 mod。</para>
    /// </summary>
    internal static class BoscaliHudSourcePatch
    {
        private static bool _installed;
        private static bool _warned;

        /// <summary>尝试给 <c>BoscaliSummer.Core.State.HudBus.Notice</c> 安装前缀；可重复调用。</summary>
        internal static bool TryInstall(Harmony harmony)
        {
            if (_installed) return true;
            if (harmony == null) return false;

            // 未加载 / 未开启 BS 汉化：不查询类型、不装钩子、不写任何日志。
            // 这样 BS 缺席时和「本插件没有 BS 专属功能」完全等价，日志也不会被
            // AccessTools 的可选类型探测刷出警告。
            LargeMod mod = LargeMods.BoscaliSummer;
            if (mod == null || !mod.Active) return false;

            try
            {
                Type type = AccessTools.TypeByName("BoscaliSummer.Core.State.HudBus");
                if (type == null) return false;

                MethodInfo target = null;
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                {
                    if (method.Name != "Notice") continue;
                    ParameterInfo[] ps = method.GetParameters();
                    if (ps.Length != 4) continue;
                    if (ps[0].ParameterType != typeof(string)) continue;
                    if (ps[2].ParameterType != typeof(string) || ps[3].ParameterType != typeof(string)) continue;
                    target = method;
                    break;
                }
                if (target == null) return false;

                MethodInfo prefix = typeof(BoscaliHudSourcePatch).GetMethod(
                    nameof(Prefix), BindingFlags.NonPublic | BindingFlags.Static);
                if (prefix == null) return false;
                harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                _installed = true;
                Log.Info("[大修 mod] 已挂接 BS HudBus.Notice 源文本预翻译（长播报在折行前先翻译）。");
                return true;
            }
            catch (Exception ex)
            {
                if (!_warned)
                {
                    _warned = true;
                    Log.Warn("[大修 mod] HudBus.Notice 预翻译挂接失败：" + ex.GetType().Name + ": " + ex.Message);
                }
                return false;
            }
        }

        /// <summary>
        /// Harmony 按参数名绑定；原方法签名是
        /// <c>Notice(string channel, HudTone tone, string text, string detail = null)</c>。
        /// 只声明要改写的两个字符串参数，不依赖 BS 的枚举类型。
        /// </summary>
        private static void Prefix(ref string text, ref string detail)
        {
            try
            {
                LargeMod mod = LargeMods.BoscaliSummer;
                if (mod == null || !mod.Active || mod.HudScope == null) return;
                TextLocalizer localizer = LocalizationPlugin.Localizer;
                if (localizer == null || !localizer.Enabled) return;

                if (!string.IsNullOrEmpty(text)) text = localizer.Localize(text, mod.HudScope);
                if (!string.IsNullOrEmpty(detail)) detail = localizer.Localize(detail, mod.HudScope);
            }
            catch
            {
                // 旁挂本地化不允许把异常抛回游戏代码；失败时保留原文。
            }
        }
    }
}
