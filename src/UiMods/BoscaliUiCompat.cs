namespace NuclearOptionChineseLocalizationPatch.UiMods
{
    /// <summary>
    /// Boscali Summer 0.3.0.1 起重写了出击页面（<c>BS_Hangar</c>，挂在
    /// <c>SelectionMenu(Clone)</c> 下，仍复用原版 <c>AircraftSelectionMenu</c> 组件）。
    /// 原版出击页的那几项 UI 修复只针对未装 BS 的界面；BS 加载后由 BS 自己管理
    /// 信息卡、下拉框与弹窗布局，继续施加原版修复会覆盖 BS 新布局、产生冲突。
    ///
    /// <para>判据用 <see cref="Core.LargeMods.BoscaliSummer"/>.Installed（BS 插件是否
    /// 已加载），而不是汉化总开关 Active —— 即使用户关掉 BS 汉化，BS 的出击页
    /// 仍然是 BS 的新布局，原版 UI 修复同样不该介入。</para>
    /// </summary>
    internal static class BoscaliUiCompat
    {
        private static bool _logged;

        /// <summary>BS 已加载时，原版出击页的 UI 修复（信息卡/挂架下拉/弹窗）一律跳过。</summary>
        internal static bool SuppressVanillaSortieFixes
        {
            get
            {
                if (!Core.LargeMods.BoscaliSummer.Installed)
                    return false;
                if (!_logged)
                {
                    _logged = true;
                    Diagnostics.Log.Info(
                        "[BS 兼容] 检测到 Boscali Summer 已加载：跳过原版出击页 UI 修复（武器信息卡/挂架下拉/弹出列表），布局交由 BS 自管。");
                }
                return true;
            }
        }
    }
}
