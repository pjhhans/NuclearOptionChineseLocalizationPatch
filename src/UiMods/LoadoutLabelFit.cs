using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace NuclearOptionChineseLocalizationPatch.UiMods
{
    /// <summary>
    /// 出击页挂载选择器的名称自适应字号。
    ///
    /// <para><b>问题：</b><c>WeaponSelector</c> 的挂点标题（<c>hardpointName</c>）与当前
    /// 武器名（<c>dropdownText</c>）原本按英文短名设计：中文长名会折行，而标题/按钮的
    /// 高度只有 40px 左右，第二行会顶出格子、被上下裁切或与下一行重叠（实机截图可见）。</para>
    ///
    /// <para><b>做法：</b>在这两个 TMP 控件上同时启用自动换行、水平居中与 TMP 自带的
    /// Auto Size。排版优先级是「先用允许的格内行数换行，再把剩余空间用于尽量大的字号」：
    /// 保留原字号作为 <c>fontSizeMax</c>，Auto Size 只负责在固定格子高度内逐级缩小，
    /// 不再强制单行，因此长中文名不会一开始就被压到 8px。设 <c>Ellipsis</c> 作为最小
    /// 字号仍放不下时的兜底，避免再次溢出格子。</para>
    ///
    /// <para><b>作用范围：</b>只处理 <c>WeaponSelector.Initialize</c> 之后登记的
    /// 挂点标题与选中项文本；弹出列表的宽度/字号仍由 <see cref="PylonDropdownPopupPatches"/>
    /// 负责，两者互不覆盖。普通出击页与 mod 的新挂点都走同一套 <c>WeaponSelector</c>，
    /// 不依赖具体机型或语言。</para>
    /// </summary>
    [HarmonyPatch]
    internal static class LoadoutLabelFitPatches
    {
        internal static bool Enabled = true;

        private static FieldInfo _hardpointNameField;
        private static FieldInfo _dropdownTextField;

        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = AccessTools.TypeByName("WeaponSelector");
            if (type == null)
            {
                Diagnostics.Log.Info("[挂载字号] 未找到 WeaponSelector，补丁空转");
                yield break;
            }

            _hardpointNameField = AccessTools.Field(type, "hardpointName");
            _dropdownTextField = AccessTools.Field(type, "dropdownText");
            if (_hardpointNameField == null || _dropdownTextField == null)
            {
                Diagnostics.Log.Info("[挂载字号] 未找到 hardpointName/dropdownText 字段，补丁空转");
                yield break;
            }

            foreach (MethodInfo method in AccessTools.GetDeclaredMethods(type))
            {
                if (method.Name == "Initialize")
                    yield return method;
            }
        }

        [HarmonyPostfix]
        private static void Postfix(object __instance)
        {
            if (!Enabled || __instance == null)
                return;

            try
            {
                LoadoutLabelFitter.Apply(_hardpointNameField?.GetValue(__instance) as TMP_Text, "挂点");
                LoadoutLabelFitter.Apply(_dropdownTextField?.GetValue(__instance) as TMP_Text, "武器");
            }
            catch (Exception ex)
            {
                // UI 适配失败不应影响游戏本身；保留一条 Warn 供实机定位。
                Diagnostics.Log.Warn("[挂载字号] 适配失败：" + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }

    internal static class LoadoutLabelFitter
    {
        /// <summary>最小字号：再小就看不清，交给 TMP 的 Ellipsis 兜底。</summary>
        private const float MinFontSize = 8f;

        private static readonly HashSet<int> _logged = new HashSet<int>();

        internal static void Apply(TMP_Text text, string kind)
        {
            if (text == null)
                return;

            LoadoutAutoSizeLabel marker = text.GetComponent<LoadoutAutoSizeLabel>();
            if (marker == null)
            {
                float max = text.enableAutoSizing && text.fontSizeMax > 0.01f
                    ? text.fontSizeMax
                    : text.fontSize;
                if (max <= 0.01f)
                    max = Mathf.Max(text.fontSizeMax, 20f);

                marker = text.gameObject.AddComponent<LoadoutAutoSizeLabel>();
                marker.MaxFont = max;
                marker.MinFont = Mathf.Min(MinFontSize, max);
            }

            marker.ApplyTo(text);

            if (_logged.Add(text.GetInstanceID()))
            {
                Diagnostics.Log.Debug(string.Format(
                    "[挂载字号] {0} {1}：原文 {2}，字号 {3:F1}~{4:F1}，自动换行开 + 居中",
                    kind, text.name, text.text, marker.MinFont, marker.MaxFont));
            }
        }
    }

    /// <summary>
    /// 挂在挂点标题/当前武器名上的设置标记。TMP 的 Auto Size 会在每次文本变化时
    /// 自行重新计算字号，无需逐帧干预；这里只在 Initialize 再次到来时把被外部脚本
    /// 改回去的开关重新对齐。
    /// </summary>
    internal sealed class LoadoutAutoSizeLabel : MonoBehaviour
    {
        internal float MaxFont = 20f;
        internal float MinFont = 8f;

        internal void ApplyTo(TMP_Text text)
        {
            if (text == null)
                return;

            if (!text.enableWordWrapping)
                text.enableWordWrapping = true;
            if (text.alignment != TextAlignmentOptions.Center)
                text.alignment = TextAlignmentOptions.Center;
            if (text.overflowMode != TextOverflowModes.Ellipsis)
                text.overflowMode = TextOverflowModes.Ellipsis;
            if (Mathf.Abs(text.fontSizeMin - MinFont) > 0.01f)
                text.fontSizeMin = MinFont;
            if (Mathf.Abs(text.fontSizeMax - MaxFont) > 0.01f)
                text.fontSizeMax = MaxFont;
            if (!text.enableAutoSizing)
                text.enableAutoSizing = true;
        }
    }
}
