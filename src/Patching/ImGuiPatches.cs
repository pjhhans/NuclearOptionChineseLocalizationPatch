using System;
using System.Reflection;
using HarmonyLib;
using NuclearOptionChineseLocalizationPatch.Diagnostics;
using UnityEngine;

namespace NuclearOptionChineseLocalizationPatch.Patching
{
    /// <summary>
    /// IMGUI 文本补丁。NOInfantry 的可选扩展 BattleSpace 用 <c>GUI.Label</c>
    /// 自绘 HUD、命令菜单、控制条和载具读数，不经过 TMP，也不生成 GameObject 作用域。
    ///
    /// <para>Unity 的六个 <c>GUI.Label</c> 重载最终都汇入
    /// <c>Label(Rect, GUIContent, GUIStyle)</c>（字符串与贴图重载会先用
    /// <c>Temp(...)</c> 转成 GUIContent，再调用该重载），因此只在终点打一个补丁，
    /// 既覆盖所有重载，也避免同一条文本在转调链上被反复送进翻译流水线。</para>
    ///
    /// <para>替换的是本次调用的 GUIContent 引用，不修改调用方复用的
    /// <c>GUIContent</c>（mod 大量使用静态 <c>copy/content</c> 对象）；图像与
    /// tooltip 原样保留。布局仍由 mod 自己按原文计算，这里不擅改 Rect / GUIStyle。</para>
    /// </summary>
    [HarmonyPatch]
    internal static class ImGuiPatches
    {
        private static Font _cjkFont;
        private static bool _fontPatchInstalled;

        [HarmonyPatch(typeof(GUI), nameof(GUI.Label),
            new[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) })]
        [HarmonyPrefix]
        internal static void LabelPrefix(Rect position, ref GUIContent content, GUIStyle style)
        {
            // 本插件自己的 F11 窗口已自行处理中文；不要把它再送进 IMGUI 作用域查表。
            if (NuclearOptionChineseLocalizationPatch.Ui.SettingsWindow.Drawing) return;
            if (content == null) return;
            string original = content.text;
            string translated;
            // 罗盘刻度是粗体、居中、位于屏幕顶部的 N/E/S/W 单字母；控制条按键帽
            // 靠左、非粗体、位于底部。只有前者放行单字符译文，E/N 键帽继续保留。
            bool allowSingle = IsCompassTick(original, position, style);
            if (!PatchHelpers.TryLocalizeImGui(original, allowSingle, out translated)) return;
            content = new GUIContent(translated, content.image, content.tooltip);

            // BattleSpace 的字体是 Segoe UI / Consolas / Courier New，均没有中日韩字形；
            // 不加这一步，中文会被画成方框或空白。只在本条确实翻译命中时替换字体，
            // 且字体按样式对象缓存，后续帧的 CalcSize 也按中文字体计算，避免持续裁切。
            if (style != null)
            {
                Font cjk = CjkFont;
                if (cjk != null && style.font != cjk) style.font = cjk;
            }
        }

        /// <summary>
        /// 判定一个单字母标签是否为 BattleSpace 顶部的罗盘刻度（N/E/S/W）。
        /// 位置与样式都收窄到顶部刻度条，避免把底部控制条的键帽 E/N 冠成东/北。
        /// </summary>
        private static bool IsCompassTick(string text, Rect position, GUIStyle style)
        {
            if (text == null || text.Length != 1) return false;
            char c = text[0];
            if (c != 'N' && c != 'E' && c != 'S' && c != 'W') return false;
            if (style == null
                || style.alignment != TextAnchor.MiddleCenter
                || style.fontStyle != FontStyle.Bold) return false;
            // 罗盘刻度条位于屏幕顶端（y 约 5~23 × uiScale）；键位提示在底部。
            return position.y >= 0f && position.y < Mathf.Max(80f, Screen.height * 0.15f);
        }

        /// <summary>
        /// 懒加载一个带中日韩字形的系统动态字体。优先微软雅黑 UI（Windows 自带），
        /// 依次回退到雅黑、等线、黑体、宋体；全部不可用时返回 null，保持原字体。
        /// </summary>
        private static Font CjkFont
        {
            get
            {
                if (_cjkFont != null) return _cjkFont;
                string[] candidates = { "Microsoft YaHei UI", "Microsoft YaHei", "DengXian", "SimHei", "SimSun" };
                try
                {
                    string[] installed = Font.GetOSInstalledFontNames();
                    if (installed != null)
                    {
                        foreach (string candidate in candidates)
                        {
                            bool found = false;
                            foreach (string name in installed)
                            {
                                if (string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase))
                                {
                                    found = true;
                                    break;
                                }
                            }
                            if (!found) continue;
                            _cjkFont = Font.CreateDynamicFontFromOSFont(candidate, 16);
                            if (_cjkFont != null) break;
                        }
                    }
                    if (_cjkFont == null)
                        _cjkFont = Font.CreateDynamicFontFromOSFont(candidates, 16);
                    if (_cjkFont != null)
                    {
                        _cjkFont.hideFlags = HideFlags.HideAndDontSave;
                        Log.Info("[IMGUI] 已启用中文字体：" + _cjkFont.name);
                    }
                    else
                    {
                        Log.Warn("[IMGUI] 找不到可用的中文字体，BattleSpace 自绘文本可能无法显示中文。");
                    }
                }
                catch (Exception ex)
                {
                    Log.Warn("[IMGUI] 创建中文字体失败：" + ex.Message);
                }
                return _cjkFont;
            }
        }

        /// <summary>
        /// BattleSpace 的 <c>VcsInterface.Face(int)</c> 缓存的是 Segoe UI / Consolas 动态字体。
        /// 在该方法返回后替换成中文字体，这样 mod 自己用 <c>Face.CalcSize</c> 计算的宽度
        /// 也基于中文字体，和后来实际绘制保持一致。类型通过反射按名称安装：
        /// 没装 BattleSpace 时静默跳过，也不产生 Harmony 的缺类型警告。
        /// </summary>
        internal static void TryInstall(Harmony harmony)
        {
            if (_fontPatchInstalled || harmony == null) return;
            try
            {
                // 用 AppDomain 自己枚举已加载程序集，避免 BattleSpace 尚未载入时
                // AccessTools.TypeByName 往日志里写一条 "Could not find type" 警告；
                // 后续场景加载时会再次调用，等程序集到位后再挂钩。
                Type type = null;
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    type = assembly.GetType("NOInfantry.Squads.VcsInterface", false);
                    if (type != null) break;
                }
                if (type == null) return;
                MethodInfo target = null;
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (method.Name != "Face" || method.ReturnType != typeof(Font)) continue;
                    ParameterInfo[] ps = method.GetParameters();
                    if (ps.Length == 1 && ps[0].ParameterType == typeof(int))
                    {
                        target = method;
                        break;
                    }
                }
                if (target == null) return;
                MethodInfo postfix = typeof(ImGuiPatches).GetMethod(
                    nameof(FacePostfix), BindingFlags.NonPublic | BindingFlags.Static);
                if (postfix == null) return;
                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                _fontPatchInstalled = true;
                Log.Info("[IMGUI] 已为 BattleSpace 的 VcsInterface.Face 挂接中文字体回退。");
            }
            catch (Exception ex)
            {
                Log.Debug("[IMGUI] VcsInterface.Face 挂接跳过：" + ex.Message);
            }
        }

        private static void FacePostfix(ref Font __result)
        {
            try
            {
                if (!Core.LargeMods.NoInfantry.Active) return;
                var localizer = LocalizationPlugin.Localizer;
                if (localizer == null || !localizer.Enabled) return;
                Font cjk = CjkFont;
                if (cjk != null) __result = cjk;
            }
            catch
            {
                // 字体替换失败时保持 mod 原字体。
            }
        }
    }
}
