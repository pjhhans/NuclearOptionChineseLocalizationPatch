using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NuclearOptionChineseLocalizationPatch.UiMods
{
    /// <summary>
    /// 百科浏览器（<c>EncyclopediaBrowser</c>）的单位描述自适应滚动。
    ///
    /// <para><b>原版结构（level4 场景实测）：</b><c>BottomPanel</c>（VerticalLayoutGroup +
    /// ContentSizeFitter）下依次是 <c>UnitName</c>、<c>UnitDescription</c>（TMP +
    /// ContentSizeFitter）、<c>DescriptionBackground</c> 与 <c>Outline</c>。描述文本会随
    /// 中文长度自由长高，整个 BottomPanel 跟着变高；长描述最终会被屏幕底缘裁掉/挤出。</para>
    ///
    /// <para><b>做法：</b>把 <c>UnitDescription</c> 包进一个带 RectMask2D 的视口，
    /// 视口高度 = min(描述真实高度, 可用高度)，超出部分通过滚轮和右侧滚动条查看。
    /// 可用高度从当前画布、BottomPanel 的固定上缘与其余子项占用动态计算，而不是写死
    /// 某个分辨率；内容短于上限时视口就按内容高度收缩，视觉上保持原版的自适应面板。</para>
    ///
    /// <para><b>与武器信息卡的区别：</b>百科描述位于底部面板的纵向布局里，所以
    /// <c>EncyclopediaDescriptionScrollView</c> 必须同时驱动视口的 LayoutElement
    /// preferredHeight；滚动条/滚轮仍复用 <see cref="WidgetWheel"/> 的轮询方案，
    /// 不依赖游戏未派发的 EventSystem 滚轮事件。</para>
    /// </summary>
    [HarmonyPatch]
    internal static class EncyclopediaDescriptionPatches
    {
        internal static bool Enabled = true;

        private static FieldInfo _descriptionField;
        private static FieldInfo _descriptionPanelField;

        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type type = AccessTools.TypeByName("EncyclopediaBrowser");
            if (type == null)
            {
                Diagnostics.Log.Info("[百科滚动] 未找到 EncyclopediaBrowser，补丁空转");
                yield break;
            }

            _descriptionField = AccessTools.Field(type, "unitDescription");
            _descriptionPanelField = AccessTools.Field(type, "descriptionPanel");
            if (_descriptionField == null || _descriptionPanelField == null)
            {
                Diagnostics.Log.Info("[百科滚动] 未找到 unitDescription/descriptionPanel 字段，补丁空转");
                yield break;
            }

            foreach (MethodInfo method in AccessTools.GetDeclaredMethods(type))
            {
                if (method.Name == "SpawnUnit")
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
                TMP_Text description = _descriptionField?.GetValue(__instance) as TMP_Text;
                RectTransform panel = _descriptionPanelField?.GetValue(__instance) as RectTransform;
                EncyclopediaDescriptionAdapter.Ensure(description, panel);
            }
            catch (Exception ex)
            {
                Diagnostics.Log.Warn("[百科滚动] 适配失败：" + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }

    internal static class EncyclopediaDescriptionAdapter
    {
        private const float ScrollbarReserve = 14f;

        internal static void Ensure(TMP_Text description, RectTransform panel)
        {
            if (description == null)
                return;
            if (panel == null)
                panel = description.transform.parent as RectTransform;

            EncyclopediaDescriptionScrollView existing =
                description.GetComponentInParent<EncyclopediaDescriptionScrollView>();
            if (existing != null)
            {
                existing.ResetForNewUnit();
                return;
            }

            // 只接管结构符合预期的目标；若已有其它 mod 把描述包进别处，不贸然搬动。
            if (panel == null || description.transform.parent != panel)
                return;

            RectTransform descRt = description.rectTransform;
            if (descRt == null)
                return;

            // 先量原布局：面板高度 - 描述高度 = 单位名/背景/间距/描边的占位。
            float panelHeight = panel.rect.height;
            float descriptionHeight = descRt.rect.height;
            if (descriptionHeight < 0.5f)
                descriptionHeight = description.preferredHeight;
            if (descriptionHeight < 0.5f)
                descriptionHeight = Mathf.Max(1f, panelHeight - 40f);
            float otherHeight = Mathf.Max(0f, panelHeight - descriptionHeight);

            Canvas canvas = panel.GetComponentInParent<Canvas>();
            RectTransform canvasRt = canvas != null ? canvas.transform as RectTransform : null;
            if (canvasRt == null)
                return;

            int layer = description.gameObject.layer;

            // 视口：放在 BottomPanel 中 UnitDescription 原位置，由纵向布局接管尺寸。
            var viewportGo = new GameObject("DescriptionScrollViewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.layer = layer;
            RectTransform viewport = viewportGo.GetComponent<RectTransform>();
            viewport.SetParent(panel, false);
            viewport.SetSiblingIndex(descRt.GetSiblingIndex());
            viewport.anchorMin = descRt.anchorMin;
            viewport.anchorMax = descRt.anchorMax;
            viewport.pivot = descRt.pivot;
            viewport.anchoredPosition = descRt.anchoredPosition;
            viewport.sizeDelta = new Vector2(descRt.sizeDelta.x, descriptionHeight);

            LayoutElement layout = viewportGo.AddComponent<LayoutElement>();
            layout.minHeight = descriptionHeight;
            layout.preferredHeight = descriptionHeight;
            layout.flexibleHeight = 0f;
            layout.flexibleWidth = 1f;

            // 滚动条：背景 + 滑块，与武器信息卡描述滚动条同一套颜色/尺寸。
            var barGo = new GameObject("DescriptionScrollbar", typeof(RectTransform), typeof(Image));
            barGo.layer = layer;
            RectTransform bar = barGo.GetComponent<RectTransform>();
            bar.SetParent(viewport, false);
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(1f, 0.5f);
            bar.anchoredPosition = new Vector2(-2f, 0f);
            bar.sizeDelta = new Vector2(6f, -8f);
            Image barImage = barGo.GetComponent<Image>();
            barImage.color = new Color(0f, 0f, 0f, 0.35f);
            barImage.raycastTarget = false;

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.layer = layer;
            RectTransform handle = handleGo.GetComponent<RectTransform>();
            handle.SetParent(bar, false);
            handle.anchorMin = new Vector2(0f, 1f);
            handle.anchorMax = new Vector2(1f, 1f);
            handle.pivot = new Vector2(0.5f, 1f);
            handle.anchoredPosition = Vector2.zero;
            handle.sizeDelta = new Vector2(0f, 40f);
            Image handleImage = handleGo.GetComponent<Image>();
            handleImage.color = new Color(0.62f, 0.78f, 0.62f, 0.9f);
            handleImage.raycastTarget = false;
            barGo.SetActive(false);

            // 描述文本移入视口：水平撑满（右侧留出滚动条位），顶端对齐滚动。
            // ContentSizeFitter 负责让文本高度始终等于真实内容高度。
            ContentSizeFitter fitter = description.GetComponent<ContentSizeFitter>();
            if (fitter == null)
                fitter = description.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            descRt.SetParent(viewport, false);
            descRt.anchorMin = new Vector2(0f, 1f);
            descRt.anchorMax = new Vector2(1f, 1f);
            descRt.pivot = new Vector2(0.5f, 1f);
            descRt.anchoredPosition = Vector2.zero;
            descRt.sizeDelta = new Vector2(-ScrollbarReserve, descriptionHeight);
            description.enableWordWrapping = true;
            description.overflowMode = TextOverflowModes.Overflow;

            var view = viewportGo.AddComponent<EncyclopediaDescriptionScrollView>();
            view.Init(description, panel, canvasRt, layout, bar, handle, otherHeight);

            LayoutRebuilder.MarkLayoutForRebuild(panel);
            Diagnostics.Log.Info(string.Format(
                "[百科滚动] 已安装描述滚动视图：原描述高 {0:F0}px，面板高 {1:F0}px，其余占位 {2:F0}px",
                descriptionHeight, panelHeight, otherHeight));
        }
    }

    internal sealed class EncyclopediaDescriptionScrollView : MonoBehaviour
    {
        private const float BottomMargin = 14f;
        private const float MinViewportHeight = 72f;
        private const float MaxCanvasShare = 0.35f;
        private const float WheelStep = 45f;

        private TMP_Text _description;
        private RectTransform _descriptionRt;
        private RectTransform _viewport;
        private RectTransform _panel;
        private RectTransform _canvasRt;
        private LayoutElement _layout;
        private RectTransform _bar;
        private RectTransform _handle;
        private float _otherHeight;
        private float _scrollOffset;
        private string _lastText;
        private bool _loggedFirstLayout;
        private float _lastContentHeight;
        private float _lastWidth = -1f;
        private float _lastHandleHeight = -1f;

        internal void Init(
            TMP_Text description,
            RectTransform panel,
            RectTransform canvasRt,
            LayoutElement layout,
            RectTransform bar,
            RectTransform handle,
            float otherHeight)
        {
            _description = description;
            _descriptionRt = description != null ? description.rectTransform : null;
            _viewport = description != null ? description.transform.parent as RectTransform : null;
            _panel = panel;
            _canvasRt = canvasRt;
            _layout = layout;
            _bar = bar;
            _handle = handle;
            _otherHeight = Mathf.Max(0f, otherHeight);
            _scrollOffset = 0f;
            _lastText = description != null ? CurrentText() : null;
            _lastWidth = -1f;
            _lastHandleHeight = -1f;
        }

        internal void ResetForNewUnit()
        {
            _scrollOffset = 0f;
            _lastText = _description != null ? CurrentText() : null;
            _lastWidth = -1f;
            _lastHandleHeight = -1f;
            _loggedFirstLayout = false;
        }

        /// <summary>
        /// 直接读 TMP 底层当前文本（不走被补丁改写、可能还原成英文的 text getter），
        /// 字段不可用时才退回公开 getter。
        /// </summary>
        private string CurrentText()
        {
            if (_description == null) return null;
            string direct = Patching.PatchHelpers.Read(_description);
            return direct ?? _description.text;
        }

        private void LateUpdate()
        {
            if (_description == null || _descriptionRt == null || _panel == null
                || _canvasRt == null || _layout == null || _bar == null || _handle == null)
                return;
            if (!_description.gameObject.activeInHierarchy || !_panel.gameObject.activeInHierarchy)
                return;

            string text = CurrentText();
            bool textChanged = !string.Equals(_lastText, text, StringComparison.Ordinal);
            if (textChanged)
            {
                _lastText = text;
                _scrollOffset = 0f;
            }

            // preferredHeight 会让 TMP 对整段长描述做一次排版量测；每帧都算没必要。
            // 文本、宽度变化或首次布局时才重新量，其余帧用 ContentSizeFitter 已排好的
            // rect.height。这样切换条目/窗口缩放仍能立即得到新高度，而静止阅读不再
            // 每帧重排整段描述。
            float contentHeight = _descriptionRt.rect.height;
            bool widthChanged = Mathf.Abs(_descriptionRt.rect.width - _lastWidth) > 0.5f;
            if (textChanged || widthChanged || !_loggedFirstLayout || contentHeight <= 0.5f)
                contentHeight = Mathf.Max(contentHeight, _description.preferredHeight);
            _lastWidth = _descriptionRt.rect.width;
            if (contentHeight <= 0.5f || float.IsNaN(contentHeight))
                return;

            float maxHeight = ComputeMaxContentHeight();
            float targetHeight = Mathf.Min(contentHeight, maxHeight);
            if (targetHeight < 1f)
                targetHeight = 1f;

            if (Mathf.Abs(_layout.minHeight - targetHeight) > 0.5f
                || Mathf.Abs(_layout.preferredHeight - targetHeight) > 0.5f)
            {
                _layout.minHeight = targetHeight;
                _layout.preferredHeight = targetHeight;
                // 双保险：若 BottomPanel 的 VerticalLayoutGroup 未启用 childControlHeight，
                // 仍由这里把视口实际高度设到目标；启用时下一趟布局会按 LayoutElement 回写同值。
                if (_viewport != null)
                    _viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);
                LayoutRebuilder.MarkLayoutForRebuild(_panel);
            }

            float maxScroll = Mathf.Max(0f, contentHeight - targetHeight);
            if (maxScroll > 0f && _viewport != null)
            {
                int wheel = WidgetWheel.Poll(_viewport);
                if (wheel > 0)
                    _scrollOffset -= WheelStep;
                else if (wheel < 0)
                    _scrollOffset += WheelStep;
            }
            _scrollOffset = Mathf.Clamp(_scrollOffset, 0f, maxScroll);

            Vector2 ap = _descriptionRt.anchoredPosition;
            if (Mathf.Abs(ap.y - _scrollOffset) > 0.25f)
                _descriptionRt.anchoredPosition = new Vector2(ap.x, _scrollOffset);

            bool showBar = maxScroll > 0.5f;
            if (_bar.gameObject.activeSelf != showBar)
                _bar.gameObject.SetActive(showBar);
            if (showBar)
            {
                float barH = _bar.rect.height;
                float handleH = Mathf.Max(24f, barH * Mathf.Clamp01(targetHeight / contentHeight));
                if (Mathf.Abs(handleH - _lastHandleHeight) > 0.01f)
                {
                    _handle.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, handleH);
                    _lastHandleHeight = handleH;
                }
                float travel = Mathf.Max(1f, barH - handleH);
                Vector2 hp = _handle.anchoredPosition;
                Vector2 target = new Vector2(hp.x, -(maxScroll > 0f ? _scrollOffset / maxScroll : 0f) * travel);
                if ((hp - target).sqrMagnitude > 0.25f)
                    _handle.anchoredPosition = target;
            }

            if (!_loggedFirstLayout)
            {
                _loggedFirstLayout = true;
                _lastContentHeight = contentHeight;
                Diagnostics.Log.Debug(string.Format(
                    "[百科滚动] 内容 {0:F0}px，视口上限 {1:F0}px，当前视口 {2:F0}px",
                    contentHeight, maxHeight, targetHeight));
            }
        }

        /// <summary>
        /// 可用高度 = BottomPanel 固定上缘到画布底缘之间的空间，扣掉其它子项与底边距。
        /// 若实际布局朝上生长，则再用画布高度的 35% 作上限，保证长描述仍会进入滚动。
        /// </summary>
        private float ComputeMaxContentHeight()
        {
            Rect canvasWorld = RectGeom.WorldRect(_canvasRt);
            Rect panelWorld = RectGeom.WorldRect(_panel);
            float scale = _panel.lossyScale.y;
            if (scale <= 0.0001f)
                scale = 1f;

            float canvasHeight = canvasWorld.height / scale;
            float availablePanel = (panelWorld.yMax - canvasWorld.yMin - BottomMargin * scale) / scale;
            float maxContent = availablePanel - _otherHeight - 4f;
            maxContent = Mathf.Min(maxContent, canvasHeight * MaxCanvasShare);
            if (float.IsNaN(maxContent) || maxContent < MinViewportHeight)
                maxContent = Mathf.Min(canvasHeight * MaxCanvasShare, MinViewportHeight + 80f);
            return Mathf.Max(MinViewportHeight, maxContent);
        }
    }
}
