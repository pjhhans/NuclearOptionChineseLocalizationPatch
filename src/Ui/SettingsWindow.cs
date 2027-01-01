using System;
using NuclearOptionChineseLocalizationPatch.Core;
using NuclearOptionChineseLocalizationPatch.Diagnostics;
using NuclearOptionChineseLocalizationPatch.Patching;
using UnityEngine;

namespace NuclearOptionChineseLocalizationPatch.Ui
{
    /// <summary>
    /// 设置与诊断窗口（F11 呼出）。
    ///
    /// <para><b>它存在的理由不只是"设置"。</b>这个插件最难排查的一类问题是
    /// 「日志干净但界面上什么都没发生」—— 翻译明明没生效，而日志里看不出异常。
    /// 把状态和最近的实际翻译结果<b>直接画在屏幕上</b>，用户一眼就能判断：
    /// 宿主有没有活、词表有没有载入、某条文本到底是命中了还是漏掉了。</para>
    ///
    /// <para>纯 IMGUI 实现（<c>OnGUI</c> + <c>GUILayout</c>）：不依赖任何预制体或资源，
    /// 插件目录里只有 DLL 和数据文件也能工作。</para>
    /// </summary>
    internal static class SettingsWindow
    {
        internal static bool Visible { get; private set; }

        /// <summary>F11 窗口自身绘制期间为 true；IMGUI 本地化补丁据此跳过本插件自己的界面。</summary>
        internal static bool Drawing { get; private set; }

        internal static void Toggle()
        {
            Visible = !Visible;
            Log.Info(Visible ? "设置窗口已打开。" : "设置窗口已关闭。");
        }

        /// <summary>没有窗口对象可以 Destroy，宿主重建时只需把可见性收起来。</summary>
        internal static void Hide()
        {
            Visible = false;
        }

        private static Rect _rect = new Rect(24f, 24f, 560f, 660f);
        private static Vector2 _scroll;
        private const int WindowId = 0x4E4F5A43; // "NOZC"

        /// <summary>实时生效的扫描间隔（秒）。初值取自配置。</summary>
        internal static float ScanInterval = 1f;

        /// <summary>兜底扫描总开关。默认关闭（配置 ScanIntervalSeconds = 0），窗口里可实时开合。</summary>
        internal static bool ScanEnabled;

        // ------------------------------------------------------------------ 每帧快照

        // IMGUI 一帧之内会为 Layout / Repaint / 各种输入事件多次调用 OnGUI。
        // 诊断区是**变长**的（逐条 Label），只要两个 pass 之间条数不一样，Unity 就抛
        // "GUILayout: Mismatched LayoutGroup"，窗口当场画坏 —— 而「窗口画坏」对正在
        // 验证"到底生效了没有"的人来说是一次假阴性，代价比多几行代码高得多。
        // 所以每帧第一次进入时取一份快照，之后整个帧只读这份快照，条数恒定。
        private static long _snapshotFrame = -1;
        private static long _hitTotal;
        private static bool _hitRecording;
        private static long _missTotal;
        private static string[] _hitLines = new string[0];
        private static string[] _missLines = new string[0];

        private static void RefreshSnapshot()
        {
            // 注意：本 Unity 版本里 Time.frameCount 是 long，别写成 int。
            long frame = Time.frameCount;
            if (frame == _snapshotFrame) return;
            _snapshotFrame = frame;

            TextLocalizer localizer = LocalizationPlugin.Localizer;
            _hitLines = localizer == null ? new string[0] : localizer.SnapshotRecentHits();
            _hitTotal = localizer == null ? 0 : localizer.HitCount;
            _hitRecording = localizer != null && localizer.CaptureRecent;

            MissLog missLog = LocalizationPlugin.MissLog;
            _missLines = missLog == null ? new string[0] : missLog.SnapshotRecent();
            _missTotal = missLog == null ? 0 : missLog.FragmentCount;
        }

        // ------------------------------------------------------------------ 字体

        private static Font _cjkFont;
        private static bool _fontResolved;

        /// <summary>
        /// IMGUI 用的是旧版 <see cref="Font"/>，跟 TMP 那套回退链完全无关 ——
        /// 不额外准备一个含中日韩字形的字体，窗口里的中文会全是方块。
        /// </summary>
        private static void ResolveFont()
        {
            if (_fontResolved) return;
            _fontResolved = true;
            try
            {
                _cjkFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei UI", "Microsoft YaHei", "微软雅黑", "SimHei", "SimSun", "Noto Sans CJK SC" },
                    14);
            }
            catch (Exception ex)
            {
                Log.Warn("设置窗口：系统字体加载失败，窗口内中文可能显示为方块：" + ex.Message);
            }
        }

        // ------------------------------------------------------------------ 绘制入口

        internal static void Draw()
        {
            if (!Visible) return;

            ResolveFont();
            Font previous = GUI.skin.font;
            if (_cjkFont != null) GUI.skin.font = _cjkFont;
            Drawing = true;
            try
            {
                _rect = GUI.Window(WindowId, _rect, DrawContents, "核选项 汉化 · 设置与诊断　　　F11 关闭");
            }
            finally
            {
                Drawing = false;
                GUI.skin.font = previous;
            }
        }

        private static void DrawContents(int windowId)
        {
            RefreshSnapshot();

            GUILayout.BeginVertical();

            // ── 页签 ──
            // 「适配 mod」曾经混在「调节」区里，和其它诊断开关挤在一起。
            // 现在单独成页，显示每个独立 mod 词表的自动检测结果（不再提供手动开关）。
            GUILayout.BeginHorizontal();
            TabPage[] pages = TabPages;
            for (int i = 0; i < pages.Length; i++)
            {
                bool active = _page == (int)pages[i];
                if (GUILayout.Toggle(active, (active ? "● " : "") + TabTitle(pages[i]), "Button",
                                     GUILayout.Height(24f)) && !active)
                {
                    _page = (int)pages[i];
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(4);

            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));

            switch ((TabPage)_page)
            {
                case TabPage.Mods:
                    DrawLargeMods();
                    break;

                case TabPage.Diagnostics:
                    DrawStatus();
                    GUILayout.Space(6);
                    DrawDiagnostics();
                    break;

                default:   // TabPage.Main
                    DrawActions();
                    GUILayout.Space(6);
                    DrawTuning();
                    break;
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
        }

        /// <summary>窗口页签。顺序即显示顺序。</summary>
        private enum TabPage
        {
            /// <summary>操作与调节（翻译总开关、重载、扫描、诊断开关）。</summary>
            Main = 0,
            /// <summary>适配 mod 的独立词表自动检测状态 —— 单独成页。</summary>
            Mods = 1,
            /// <summary>状态与最近命中 / 漏译。</summary>
            Diagnostics = 2,
        }

        private static readonly TabPage[] TabPages =
            { TabPage.Main, TabPage.Mods, TabPage.Diagnostics };

        /// <summary>当前页签（用 int 存：IMGUI 的热重载会重置静态字段，用枚举也没有额外好处）。</summary>
        private static int _page;

        private static string TabTitle(TabPage page)
        {
            switch (page)
            {
                case TabPage.Mods: return "适配 mod";
                case TabPage.Diagnostics: return "诊断";
                default: return "操作";
            }
        }

        // ------------------------------------------------------------------ 操作

        private static void DrawActions()
        {
            GUILayout.Label("── 操作 ──");

            GUILayout.BeginHorizontal();

            bool enabled = LocalizationPlugin.Localizer != null && LocalizationPlugin.Localizer.Enabled;
            if (GUILayout.Button(enabled ? "关闭翻译（还原英文）" : "开启翻译", GUILayout.Height(26f)))
            {
                LocalizationPlugin.SetEnabled(!enabled);
            }

            if (GUILayout.Button("重新载入词表", GUILayout.Height(26f)))
            {
                LocalizationPlugin.ReloadFromDisk();
                LocalizationPlugin.ScanScene();
            }

            if (GUILayout.Button("立即扫描场景", GUILayout.Height(26f)))
            {
                LocalizationPlugin.ScanScene();
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("清空翻译缓存", GUILayout.Height(24f)))
            {
                LocalizationPlugin.ClearCaches();
                Log.Info("翻译缓存已清空。");
            }

            if (GUILayout.Button("清空漏译记录", GUILayout.Height(24f)))
            {
                LocalizationPlugin.MissLog?.Clear();
                LocalizationPlugin.MissLog?.Flush();
                // 入口缓存里存着「不改写」的结果，不清的话后续同一文本不会再次走到
                // Record，清空后的清单会一直空着，直到缓存自然淘汰。
                LocalizationPlugin.Localizer?.ClearCache();
                Log.Info("漏译记录已清空并重写。");
            }

            if (GUILayout.Button("巡检空白文本（当前画面）", GUILayout.Height(24f)))
            {
                LocalizationPlugin.InspectBlankNow();
            }

            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------ 状态

        private static void DrawStatus()
        {
            GUILayout.Label("── 状态 ──");

            TextLocalizer localizer = LocalizationPlugin.Localizer;
            LocalizationTable table = LocalizationPlugin.Table;
            ExclusionRules exclusions = LocalizationPlugin.Exclusions;
            MissLog missLog = LocalizationPlugin.MissLog;

            Row("逐帧宿主", RuntimeStatus.HostAlive
                ? $"已就绪（第 {RuntimeStatus.HostBuilds} 次创建）—— 热键/兜底扫描/防回写工作中"
                : "未就绪（等待下一个场景加载时重建）");

            Row("翻译开关", localizer == null ? "未初始化" : (localizer.Enabled ? "已启用" : "已关闭（正在还原英文）"));

            Row("词表", table == null
                ? "未载入"
                : $"共 {table.TotalEntryCount} 条（大小写重复键已合并）　通用 {table.GlobalCount} ／ 模板 {table.TemplateCount} ／ 片段 {table.FragmentCount}"
                  + $"　作用域词条 {table.ScopedEntryCount}（{table.ScopeCount} 个）"
                  + $"　模板指纹 {table.TemplateFingerprintCount}（回落命中 {table.TemplateFingerprintHits}）");

            Row("排除名单", exclusions == null
                ? "未载入"
                : $"scopes {exclusions.ScopeCount} ／ terms {exclusions.TermCount} ／ texts {exclusions.TextCount}");

            Row("最近载入", RuntimeStatus.LastReloadAt + " · " + RuntimeStatus.LastReloadDetail
                           + $"（共 {RuntimeStatus.ReloadCount} 次）");

            Row("场景", RuntimeStatus.LastScene + $"（共 {RuntimeStatus.SceneLoads} 次加载，兜底扫描 {RuntimeStatus.Scans} 次）");

            Row("运行统计", localizer == null
                ? "未初始化"
                : $"命中 {localizer.HitCount} ／ 漏译 {localizer.MissCount} ／ 缓存 {localizer.CacheCount} ／ 放过 {localizer.PassThroughCount}"
                  + (localizer.FailureCount > 0
                      ? $" ／ ⚠ 流水线异常 {localizer.FailureCount}（已兜底，详见日志）"
                      : ""));

            Row("防回写", $"跟踪 {RewriteGuard.TrackedCount} 个组件，已放弃 {RewriteGuard.GivenUpCount} 个"
                          + (RewriteGuard.Disabled ? "（已停用）" : ""));

            Row("漏译记录", missLog == null
                ? "未初始化"
                : $"片段 {missLog.FragmentCount} 条 ／ 长文本 {missLog.LongTextCount} 条"
                  + (missLog.Recording ? "" : "（已暂停记录）"));

            Row("数据目录", RuntimeStatus.DataDir);

            Row("适配 mod", Core.LargeMods.Describe());
        }

        private static void Row(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label + "：", GUILayout.Width(84f));
            GUILayout.Label(value);
            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------ 调参

        private static void DrawTuning()
        {
            GUILayout.Label("── 调节 ──");

            ScanEnabled = GUILayout.Toggle(ScanEnabled, " 兜底扫描（默认关；某些文本一直英文时打开）");
            if (ScanEnabled)
            {
                GUILayout.Label($"兜底扫描间隔：{ScanInterval:F2} 秒　（决定新出现的文本多久变中文）");
                ScanInterval = GUILayout.HorizontalSlider(ScanInterval, 0.1f, 5f);
                GUILayout.Label("界面稳定时扫描自动放慢（最长 8 倍间隔）；拖动视角时暂停，松开即恢复。");
            }

            TextLocalizer localizer = LocalizationPlugin.Localizer;
            if (localizer != null)
            {
                localizer.CaptureRecent = GUILayout.Toggle(localizer.CaptureRecent, " 记录最近命中（默认关；排查时再开）");
            }

            MissLog missLog = LocalizationPlugin.MissLog;
            if (missLog != null)
            {
                bool recording = GUILayout.Toggle(missLog.Recording, " 累积漏译到 missing.json / untranslated.json（默认关）");
                if (recording != missLog.Recording)
                {
                    missLog.Recording = recording;
                    // 入口缓存在 Recording 打开之前已经把「没翻出来」的文本也缓存了；
                    // 不在这里清一次，本次会话新开启「累积漏译」后就再也记不到这些文本
                    // （旧实现漏的是模板/作用域路径，入口缓存上线后连所有短句都会中招）。
                    if (recording && localizer != null) localizer.ClearCache();
                    // ★ 必须写回配置。以前只改内存，于是出现一个很难查的陷阱：
                    //   配置文件里是 true 时，用户在窗口里关掉只是「本次会话不记」，
                    //   重启后照样恢复成 true —— 而界面上「默认关」的说法让他以为已经关掉了。
                    //   实际踩过：2026-12-13 用户反馈「默认关闭但我打开游戏却是开启的」。
                    Configuration.ModSettings settings = LocalizationPlugin.Settings;
                    if (settings != null) settings.PersistLogMisses(recording);
                    Log.Info(recording
                        ? "已开启累积漏译（写入 missing.json / untranslated.json），设置已保存。"
                        : "已关闭累积漏译，设置已保存。");
                }

                // 把「配置文件里记的值」显式写出来：否则用户无法判断
                // 现在这个开关是「临时勾选」还是「持久生效」。
                Configuration.ModSettings s = LocalizationPlugin.Settings;
                if (s != null && s.LogMisses.Value != missLog.Recording)
                {
                    GUILayout.Label("　⚠ 配置文件里记录的是「" + (s.LogMisses.Value ? "开" : "关")
                                    + "」，与当前状态不一致（重新勾选一次即可同步）。");
                }
            }

            bool runtimeLog = GUILayout.Toggle(Log.Runtime,
                " 输出运行期日志（默认关；启动日志始终保留，开启后才输出 Info/Warn/Error）");
            if (runtimeLog != Log.Runtime)
            {
                Log.Runtime = runtimeLog;
                Configuration.ModSettings settings = LocalizationPlugin.Settings;
                if (settings != null) settings.PersistRuntimeLogging(runtimeLog);
                Log.DiagInfo(runtimeLog
                    ? "已开启运行期日志（Info/Warn/Error），设置已保存。"
                    : "已关闭运行期日志（启动日志仍输出；信息卡/调试/探针子开关保留但不会输出常规日志），设置已保存。");
            }

            bool verbose = GUILayout.Toggle(Log.Verbose,
                " 输出调试级日志（默认关；开启时自动打开运行期日志，写盘频繁）");
            if (verbose != Log.Verbose)
            {
                Log.Verbose = verbose;
                Configuration.ModSettings settings = LocalizationPlugin.Settings;
                if (settings != null)
                {
                    settings.PersistVerboseLogging(verbose);
                    if (verbose && !Log.Runtime)
                    {
                        Log.Runtime = true;
                        settings.PersistRuntimeLogging(true);
                        Log.DiagInfo("已自动开启运行期日志总开关。");
                    }
                }
                Log.DiagInfo(verbose ? "已开启调试级日志，设置已保存。" : "已关闭调试级日志，设置已保存。");
            }

            bool infoCardLog = GUILayout.Toggle(Log.InfoCardLayout,
                " 输出信息卡表格布局日志（默认关；开启时自动打开运行期日志，仅排查描述适配时用）");
            if (infoCardLog != Log.InfoCardLayout)
            {
                Log.InfoCardLayout = infoCardLog;
                Configuration.ModSettings settings = LocalizationPlugin.Settings;
                if (settings != null)
                {
                    settings.PersistInfoCardLayoutLog(infoCardLog);
                    if (infoCardLog && !Log.Runtime)
                    {
                        Log.Runtime = true;
                        settings.PersistRuntimeLogging(true);
                        Log.DiagInfo("已自动开启运行期日志总开关。");
                    }
                }
                Log.DiagInfo(infoCardLog
                    ? "已开启信息卡表格布局日志（[信息卡·表格]），设置已保存。"
                    : "已关闭信息卡表格布局日志，设置已保存。");
            }

            // 适配 mod 的词表状态不在这里 —— 它在独立的「适配 mod」页签（见 DrawLargeMods）。

            // ---- 作用域探针（默认关）----
            // 用来查「某个大修 mod 的文本为什么没拿到它的作用域前缀」。
            // 与性能探针同样必须保持控件条数恒定，所以常驻一个 Toggle + 一个 Label。
            bool scopeProbe = GUILayout.Toggle(ScopeProbe.Enabled,
                " 作用域探针（默认关；记录没拿到大修 mod 前缀的文本与完整父链）");
            if (scopeProbe != ScopeProbe.Enabled)
            {
                ScopeProbe.Enabled = scopeProbe;
                if (LocalizationPlugin.Settings != null) LocalizationPlugin.Settings.PersistScopeProbe(scopeProbe);
            }
            GUILayout.Label(ScopeProbe.SummaryLine());

            // ---- 性能探针（默认关）----
            // 开启期间热路径每次赋值多一次计时，仅供取样；量完就关。
            // ★ 控件数量必须恒定：两个 Label 与一个按钮**始终存在**，只让文本随状态变。
            //   若按 Enabled 决定要不要画，Layout / Repaint 两趟的条数就会不一致，
            //   Unity 抛 "GUILayout: Mismatched LayoutGroup"，窗口当场画坏（见快照区说明）。
            bool probe = GUILayout.Toggle(PerfProbe.Enabled, " 性能探针（默认关；开启后有额外计时开销，仅供取样）");
            if (probe != PerfProbe.Enabled) PerfProbe.SetEnabled(probe);

            GUILayout.Label(PerfProbe.Enabled ? PerfProbe.SummaryLine() : "　（未开启 —— 勾选后约 1 秒出数）");
            GUILayout.Label(PerfProbe.Enabled ? PerfProbe.SegmentLine() : string.Empty);
            GUILayout.Label(PerfProbe.Enabled ? PerfProbe.PeakLine() : string.Empty);
            // 落盘状态也必须占一个恒定条数（同上：按状态增减控件会让 Layout/Repaint 两趟不一致）。
            GUILayout.Label(!PerfProbe.Enabled
                ? string.Empty
                : ProbeDump.Active
                    ? "　落盘 " + ProbeDump.Rows + " 个窗口 → " + ProbeDump.CurrentPath
                    : "　落盘不可用（见日志；面板读数仍然有效）");
            if (GUILayout.Button("清零探针统计", GUILayout.Height(22f)))
            {
                PerfProbe.Reset();
                Log.Info("性能探针统计已清零。");
            }

            DrawUiFixes();
        }

        // ------------------------------------------------------------ 可选修复

        /// <summary>
        /// 「可选界面修复」：每项修复都是独立开关，切换即写回配置。
        /// 控件条数恒定（固定 5 个 Toggle + 固定说明文字），不随开关状态增减控件，
        /// 避免 Layout / Repaint 两趟不一致导致 GUILayout 窗口异常。
        /// 大修 mod 的作用域兼容修复不在这里单列，跟随「大修 mod」页的汉化主开关。
        /// </summary>
        private static void DrawUiFixes()
        {
            GUILayout.Space(8);
            GUILayout.Label("── 可选界面修复（每项独立开关）──");
            GUILayout.Label("　只停用对应修整，不影响翻译词表；切换后写入配置，下次启动继续生效。");

            Configuration.ModSettings settings = LocalizationPlugin.Settings;

            DrawFixToggle("挂架下拉：宽度自适应 + 滚动条/滚轮（重开界面生效）",
                UiMods.PylonDropdownPatches.Enabled, on =>
                {
                    UiMods.PylonDropdownPatches.Enabled = on;
                    if (settings != null) settings.WidenWeaponDropdown.Value = on;
                    Log.Info("可选修复「挂架下拉」已" + (on ? "开启" : "关闭") + "（设置已保存）。");
                });

            DrawFixToggle("武器信息卡：表格稳定 + 描述滚动（重开信息卡生效）",
                UiMods.WeaponInfoCardPatches.Enabled, on =>
                {
                    UiMods.WeaponInfoCardPatches.Enabled = on;
                    if (settings != null) settings.FixWeaponInfoCard.Value = on;
                    Log.Info("可选修复「武器信息卡」已" + (on ? "开启" : "关闭") + "（设置已保存）。");
                });

            DrawFixToggle("Physical3D 威胁告警：屏幕边界回拉（新告警生效）",
                UiMods.PhysicalThreatAnchorFix.Enabled, on =>
                {
                    UiMods.PhysicalThreatAnchorFix.Enabled = on;
                    if (settings != null) settings.FixPhysicalThreatAnchor.Value = on;
                    Log.Info("可选修复「威胁告警锚点」已" + (on ? "开启" : "关闭") + "（设置已保存）。");
                });

            DrawFixToggle("百科长描述：自适应滚动条 + 滚轮（重开百科生效）",
                UiMods.EncyclopediaDescriptionPatches.Enabled, on =>
                {
                    UiMods.EncyclopediaDescriptionPatches.Enabled = on;
                    if (settings != null) settings.EncyclopediaAutoScroll.Value = on;
                    Log.Info("可选修复「百科描述滚动」已" + (on ? "开启" : "关闭") + "（设置已保存）。");
                });

            DrawFixToggle("挂载名称：居中换行 + 自适应字号（重开界面生效）",
                UiMods.LoadoutLabelFitPatches.Enabled, on =>
                {
                    UiMods.LoadoutLabelFitPatches.Enabled = on;
                    if (settings != null) settings.FitLoadoutLabels.Value = on;
                    Log.Info("可选修复「挂载字号」已" + (on ? "开启" : "关闭") + "（设置已保存）。");
                });
        }

        private static void DrawFixToggle(string label, bool current, Action<bool> apply)
        {
            bool next = GUILayout.Toggle(current, " " + label);
            if (next != current)
                apply(next);
        }

        // ------------------------------------------------------------ 大修 mod

        /// <summary>
        /// 「适配 mod」状态区：按实际加载的 mod 自动启用其独立词表，不再提供手动选择。
        ///
        /// <para><b>只读展示。</b>检测到实际加载的 mod 就显示 [✓]（词表已自动载入），
        /// 未检测到则显示 [  ]（词表不载入）。没有可点击的 Toggle，因此不会出现
        /// “勾了却没生效”或“关闭后重启又自动打开”的歧义。</para>
        ///
        /// <para><b>控件条数恒定。</b>每个 mod 固定一行状态 Label，不按检测结果增减控件；
        /// Layout / Repaint 两趟条数一致，避免 Unity 抛
        /// <c>GUILayout: Mismatched LayoutGroup</c>。</para>
        /// </summary>
        private static void DrawLargeMods()
        {
            Core.LargeMod[] mods = Core.LargeMods.All;

            GUILayout.Label("── 适配 mod 词表（自动检测） ──");
            GUILayout.Label("　按实际加载的 mod 自动启用对应词表，无需手动选择；未加载的 mod 其词表不载入。");

            if (mods.Length == 0)
            {
                GUILayout.Label("　（未登记任何适配 mod）");
                return;
            }

            GUILayout.Space(4);

            for (int i = 0; i < mods.Length; i++)
            {
                Core.LargeMod mod = mods[i];
                GUILayout.Label((mod.Installed ? "[✓] " : "[  ] ") + mod.DisplayName
                    + (mod.Installed ? "：已检测到，词表已自动载入" : "：未检测到，词表不载入"));
            }

            GUILayout.Space(6);
            GUILayout.Label("　当前词表共 " + LocalizationPlugin.TableEntryCount + " 条。");
            GUILayout.Label("　启动/场景加载时自动检测；状态变化会自动重载词表，无需重启或手动操作。");
        }

        // ------------------------------------------------------------------ 诊断

        private static void DrawDiagnostics()
        {
            // 只读 RefreshSnapshot() 取的快照，绝不再直接问 Localizer / MissLog ——
            // 否则条数可能在两个 pass 之间变化，见快照区的说明。
            GUILayout.Label($"── 最近命中（原文 → 译文）　累计 {_hitTotal} 条 ──");
            if (_hitLines.Length == 0)
            {
                // 两种「空」必须区分：记录关掉时空列表不代表没翻过，否则会把用户引向错误结论。
                GUILayout.Label(_hitRecording
                    ? "　（还没有任何一条文本被翻成中文 —— 若界面上确实有英文，问题在补丁没被执行）"
                    : "　（记录已关闭 —— 勾选上方「记录最近命中」后再复现一次就能看到）");
            }
            else
            {
                for (int i = _hitLines.Length - 1; i >= 0; i--) GUILayout.Label("　" + _hitLines[i]);
            }

            GUILayout.Space(6);
            GUILayout.Label($"── 最近漏译（<作用域>片段）　累计 {_missTotal} 条 ──");
            if (_missLines.Length == 0)
            {
                GUILayout.Label("　（无）");
            }
            else
            {
                for (int i = _missLines.Length - 1; i >= 0; i--) GUILayout.Label("　" + _missLines[i]);
            }
        }
    }
}
