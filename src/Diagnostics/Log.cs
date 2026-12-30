using BepInEx.Logging;

namespace NuclearOptionChineseLocalizationPatch.Diagnostics
{
    /// <summary>
    /// 日志门面。默认静默掉调试级输出 —— 翻译路径在渲染期间被高频调用，
    /// 每条都写盘会直接拖慢帧率。
    /// </summary>
    internal static class Log
    {
        private static ManualLogSource _source;

        /// <summary>是否输出调试级日志（对应配置里的 VerboseLogging）。</summary>
        internal static bool Verbose;

        /// <summary>
        /// 运行期日志总开关（对应配置里的 RuntimeLogging，默认关）。
        /// 启动阶段由 <see cref="StartupPhase"/> 放行，启动完成后只有本开关打开才会输出
        /// Info/Warn/Error/InfoCard；专用探针（作用域/性能）通过 DiagInfo/DiagWarn 走各自开关。
        /// </summary>
        internal static bool Runtime;

        /// <summary>启动阶段（插件 Awake 内）为 true：启动日志始终输出，不受 Runtime 影响。</summary>
        internal static bool StartupPhase;

        /// <summary>
        /// 是否输出信息卡表格的布局适配明细（对应配置里的 InfoCardLayoutLog）。
        /// 默认关闭：描述适配会随尺寸/内容变化反复重算，逐条写盘会淹没真正需要定位的异常。
        /// </summary>
        internal static bool InfoCardLayout;

        internal static void Bind(ManualLogSource source) => _source = source;

        private static bool RuntimeEnabled => StartupPhase || Runtime;

        internal static void Info(string message)
        {
            if (RuntimeEnabled) _source?.LogInfo(message);
        }

        internal static void InfoCard(string message)
        {
            if (RuntimeEnabled && InfoCardLayout) _source?.LogInfo(message);
        }

        internal static void Warn(string message)
        {
            if (RuntimeEnabled) _source?.LogWarning(message);
        }

        internal static void Error(string message)
        {
            if (RuntimeEnabled) _source?.LogError(message);
        }

        internal static void Debug(string message)
        {
            if (RuntimeEnabled && Verbose) _source?.LogDebug(message);
        }

        /// <summary>始终输出的启动日志（Awake 内、异步字体预热完成等）。</summary>
        internal static void StartupInfo(string message) => _source?.LogInfo(message);
        internal static void StartupWarn(string message) => _source?.LogWarning(message);
        internal static void StartupError(string message) => _source?.LogError(message);

        /// <summary>专用探针日志：由 ScopeProbe / PerfProbe 各自的开关控制，不走运行期总开关。</summary>
        internal static void DiagInfo(string message) => _source?.LogInfo(message);
        internal static void DiagWarn(string message) => _source?.LogWarning(message);
    }
}
