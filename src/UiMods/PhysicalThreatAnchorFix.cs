using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace NuclearOptionChineseLocalizationPatch.UiMods
{
    /// <summary>
    /// 0.35 Physical3D HUD 的威胁告警列表屏幕边界修复（原版布局缺陷，独立开关）。
    ///
    /// <para><b>原版问题：</b><c>PhysicalThreatDisplayOverlay.PlaceThreatList()</c> 把旧 HUD
    /// <c>CombatHUD.ThreatListRect.rect.min</c> 当成 3D 告警栈的固定锚点，只在
    /// <c>Start()</c> 和设置应用时计算一次，没有任何屏幕安全区 clamp。旧 <c>ThreatList</c>
    /// 容器本身位置就可能让告警站靠近/越过左缘；实测在 16:10 等窗口下，告警文本左边
    /// 会被裁掉（原版英文同样发生）。 <c>PhysicalThreatItem.RefreshBox()</c> 只重算背景框，
    /// 不会重定位 <c>threatStackRoot</c>。</para>
    ///
    /// <para><b>本修复：</b>每帧在 <c>LateUpdate</c> 后读取当前实际显示中的告警文本
    /// <c>textBounds</c>，投影到主摄像机的像素屏幕；只要并集越过安全边距，就沿相机的
    /// 右/上方向把 <c>threatStackRoot</c> 推回屏幕内。改动的是运行期 Transform，不改
    /// 预制体、不回复制文本、不依赖语言；只作用在当前激活的 Physical3D 告警实例上。</para>
    ///
    /// <para><b>开关：</b>配置 <c>[UI] FixPhysicalThreatAnchor</c>（默认 true），启动时由
    /// <c>ModSettings</c> 注入 <see cref="Enabled"/>；与滚动条/信息卡修复一样只在此插件里生效。</para>
    /// </summary>
    [HarmonyPatch]
    internal static class PhysicalThreatAnchorFix
    {
        internal static bool Enabled = true;

        private static FieldInfo _rootField;

        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = AccessTools.TypeByName("NuclearOption.PhysicalHUD.PhysicalThreatDisplayOverlay");
            if (type == null)
            {
                Diagnostics.Log.Info("[威胁告警锚点] 未找到 PhysicalThreatDisplayOverlay，补丁空转");
                yield break;
            }

            _rootField = AccessTools.Field(type, "threatStackRoot");
            if (_rootField == null)
            {
                Diagnostics.Log.Info("[威胁告警锚点] 未找到 threatStackRoot 字段，补丁空转");
                yield break;
            }

            MethodInfo lateUpdate = AccessTools.Method(type, "LateUpdate");
            if (lateUpdate != null) yield return lateUpdate;
        }

        [HarmonyPostfix]
        private static void LateUpdatePostfix(object __instance)
        {
            if (!Enabled || __instance == null || _rootField == null) return;
            try
            {
                PhysicalThreatAnchorGeometry.Stabilize((Transform)_rootField.GetValue(__instance));
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Debug("[威胁告警锚点] 稳定化异常（忽略）：" + ex.Message);
            }
        }
    }

    /// <summary>纯几何辅助：把当前激活的威胁文本包围盒约束在主摄像机安全区内。</summary>
    internal static class PhysicalThreatAnchorGeometry
    {
        private static int _logLeft = 3;

        internal static void Stabilize(Transform root)
        {
            if (root == null || !root.gameObject.activeInHierarchy || root.childCount == 0) return;

            // 没有活跃告警时（池中只剩 inactive 子项）直接返回，不进入每帧投影。
            bool hasActiveChild = false;
            for (int i = 0; i < root.childCount; i++)
            {
                if (root.GetChild(i).gameObject.activeInHierarchy) { hasActiveChild = true; break; }
            }
            if (!hasActiveChild) return;

            Camera cam = Camera.main;
            if (cam == null || cam.pixelWidth <= 0 || cam.pixelHeight <= 0) return;

            float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
            bool any = false;
            TextMeshPro firstValid = null;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (!child.gameObject.activeInHierarchy) continue;
                TextMeshPro tmp = child.GetComponentInChildren<TextMeshPro>(false);
                if (tmp == null || !tmp.enabled) continue;
                if (tmp.textInfo == null || tmp.textInfo.characterCount == 0) continue;

                Bounds b = tmp.textBounds;
                if (!IsFinite(b.min.x) || !IsFinite(b.min.y) || !IsFinite(b.max.x) || !IsFinite(b.max.y)) continue;
                if (b.size.x <= 0.0001f || b.size.y <= 0.0001f || b.size.x > 1000f || b.size.y > 1000f) continue;

                float ix = float.PositiveInfinity, iy = float.PositiveInfinity;
                float ax = float.NegativeInfinity, ay = float.NegativeInfinity;
                bool valid = true;
                float z = b.center.z;
                for (int c = 0; c < 4 && valid; c++)
                {
                    Vector3 local = new Vector3(
                        (c & 1) == 0 ? b.min.x : b.max.x,
                        (c & 2) == 0 ? b.min.y : b.max.y,
                        z);
                    Vector3 sp = cam.WorldToScreenPoint(tmp.transform.TransformPoint(local));
                    if (sp.z <= 0.0001f || !IsFinite(sp.x) || !IsFinite(sp.y)) { valid = false; break; }
                    if (sp.x < ix) ix = sp.x;
                    if (sp.y < iy) iy = sp.y;
                    if (sp.x > ax) ax = sp.x;
                    if (sp.y > ay) ay = sp.y;
                }
                if (!valid) continue;
                if (firstValid == null) firstValid = tmp;
                any = true;
                if (ix < minX) minX = ix;
                if (iy < minY) minY = iy;
                if (ax > maxX) maxX = ax;
                if (ay > maxY) maxY = ay;
            }

            if (!any) return;

            float margin = Mathf.Max(12f, cam.pixelHeight * 0.01f);
            float dx = 0f, dy = 0f;
            if (minX < margin - 0.5f) dx = margin - minX;
            else if (maxX > cam.pixelWidth - margin + 0.5f) dx = cam.pixelWidth - margin - maxX;
            if (minY < margin - 0.5f) dy = margin - minY;
            else if (maxY > cam.pixelHeight - margin + 0.5f) dy = cam.pixelHeight - margin - maxY;
            if (dx == 0f && dy == 0f) return;

            if (firstValid == null) return;
            Vector3 centerScreen = cam.WorldToScreenPoint(firstValid.transform.position);
            if (centerScreen.z <= 0.0001f) return;

            // 在相同相机深度比较屏幕位移前后的世界点，得到精确的右/上平移向量。
            Vector3 before = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, centerScreen.z));
            Vector3 after = cam.ViewportToWorldPoint(new Vector3(
                0.5f + dx / cam.pixelWidth,
                0.5f + dy / cam.pixelHeight,
                centerScreen.z));
            root.position += after - before;

            if (_logLeft > 0)
            {
                _logLeft--;
                Diagnostics.Log.Info(
                    $"[威胁告警锚点] 校正越界 dx={dx:F0}px dy={dy:F0}px；文本屏幕范围 "
                    + $"({minX:F0}..{maxX:F0}, {minY:F0}..{maxY:F0})，画幅 {cam.pixelWidth}×{cam.pixelHeight}");
            }
        }

        private static bool IsFinite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
