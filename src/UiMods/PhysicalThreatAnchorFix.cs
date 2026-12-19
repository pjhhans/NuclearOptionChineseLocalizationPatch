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
    /// <para><b>本修复：</b>在 <c>LateUpdate</c> 后读取当前告警文本的 <c>textBounds</c>，
    /// 投影到主摄像机的像素屏幕；首次处于稳定可见状态时，若左缘越过安全边距，就沿相机
    /// 水平方向把 <c>threatStackRoot</c> 一次性推回屏幕内。<b>只做一次，不再逐帧追踪</b>：
    /// HUD 锚点会随头部/机动轻微移动，逐帧按屏幕范围回拉会把每次左移都变成永久右移
    /// （实测越来越靠右）；镜头切换或离屏瞬态下还会算出上千 px 的偏移，把整列拖到
    /// 屏幕中央。因此竖向保持原锚点、离屏瞬态直接忽略。改动的是运行期 Transform，
    /// 不改预制体、不回复制文本、不依赖语言；只作用在当前激活的 Physical3D 告警实例上。</para>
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

    /// <summary>纯几何辅助：首次稳定可见时对当前激活的威胁文本做一次性水平回拉。</summary>
    internal static class PhysicalThreatAnchorGeometry
    {
        private static int _logLeft = 20;

        // 每个 root 只校正一次。HUD 本身会随头部/机动在屏幕上移动；每帧按当前范围回拉
        // 会把“向左移动”不断转成永久右移，造成越来越靠右。记下基线，只在首次稳定可见
        // 时改一次；若游戏再次 PlaceThreatList 把 localPosition 归位，则重新评估。
        private static Transform _trackedRoot;
        private static int _trackedW, _trackedH;
        private static Vector3 _baseLocalPos;
        private static Vector3 _localShift;
        private static bool _evaluated;

        internal static void Stabilize(Transform root)
        {
            if (root == null || !root.gameObject.activeInHierarchy || root.childCount == 0) return;

            Camera cam = Camera.main;
            if (cam == null || cam.pixelWidth <= 0 || cam.pixelHeight <= 0) return;

            if (_trackedRoot != root || _trackedW != cam.pixelWidth || _trackedH != cam.pixelHeight)
            {
                _trackedRoot = root;
                _trackedW = cam.pixelWidth;
                _trackedH = cam.pixelHeight;
                _baseLocalPos = root.localPosition;
                _localShift = Vector3.zero;
                _evaluated = false;
            }

            // PlaceThreatList 被重新调用（改选项等）会把 root 归位；此时丢弃旧位移重评。
            Vector3 expectedLocal = _baseLocalPos + _localShift;
            if (_evaluated && (root.localPosition - expectedLocal).sqrMagnitude > 0.0001f)
            {
                _baseLocalPos = root.localPosition;
                _localShift = Vector3.zero;
                _evaluated = false;
            }
            if (_evaluated) return;

            // 没有活跃告警时（池中只剩 inactive 子项）直接返回，不进入每帧投影。
            bool hasActiveChild = false;
            for (int i = 0; i < root.childCount; i++)
            {
                if (root.GetChild(i).gameObject.activeInHierarchy) { hasActiveChild = true; break; }
            }
            if (!hasActiveChild) return;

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

            // 只在告警栈至少一半高度位于屏幕内、且横向没有远离屏幕时做一次性校正。
            // 镜头切换/头转到画面外的瞬态里文本可能跑到 x=-1500,y=-380；此时若按
            // minX 回拉，会一次加上千 px，把 root 永久拖到屏幕中间（2026-12-19 实测）。
            float totalH = maxY - minY;
            float visibleH = Mathf.Min(maxY, cam.pixelHeight) - Mathf.Max(minY, 0f);
            if (totalH <= 0.001f || visibleH < totalH * 0.5f) return;
            float guard = cam.pixelWidth * 0.15f;
            if (minX < -guard || maxX > cam.pixelWidth + guard) return;

            float margin = Mathf.Max(12f, cam.pixelHeight * 0.01f);
            // 只修左右越界。垂直位置保持 PlaceThreatList 给的原锚点：整栈上推虽能让
            // 最底一行露出来，却会把排在前面的告警推到顶边，落进左上角战报下面。
            // 多留 24px 余量，给同一轮里距离读数变长造成的少量宽度变化。
            float safeLeft = margin + 24f;
            float dx = 0f;
            if (minX < safeLeft) dx = safeLeft - minX;
            if (maxX + dx > cam.pixelWidth - margin) dx = cam.pixelWidth - margin - maxX;
            if (Mathf.Abs(dx) < 1f) { _evaluated = true; return; }

            if (firstValid == null) return;
            Vector3 centerScreen = cam.WorldToScreenPoint(firstValid.transform.position);
            if (centerScreen.z <= 0.0001f) return;

            // 在相同相机深度比较屏幕位移前后的世界点，得到精确的水平平移向量。
            Vector3 before = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, centerScreen.z));
            Vector3 after = cam.ViewportToWorldPoint(new Vector3(
                0.5f + dx / cam.pixelWidth,
                0.5f,
                centerScreen.z));
            root.position += after - before;
            _localShift = root.localPosition - _baseLocalPos;
            _evaluated = true;

            if (_logLeft > 0)
            {
                _logLeft--;
                Diagnostics.Log.Info(
                    $"[威胁告警锚点] 一次性水平校正 dx={dx:F0}px；文本屏幕范围 "
                    + $"({minX:F0}..{maxX:F0}, {minY:F0}..{maxY:F0})，画幅 {cam.pixelWidth}×{cam.pixelHeight}");
            }
        }

        private static bool IsFinite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
