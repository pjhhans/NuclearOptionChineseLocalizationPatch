using System.Text;
using HarmonyLib;
using TMPro;

namespace NuclearOptionChineseLocalizationPatch.Patching
{
    /// <summary>
    /// TMP 补丁集。游戏里绝大多数界面文本都经由 TextMeshPro，这里是主战场。
    ///
    /// <para>打点选择的依据是"这个游戏用哪种方式写文本"：
    /// <list type="bullet">
    /// <item><c>text</c> setter —— 最常见的赋值方式，主入口。</item>
    /// <item><c>SetText(string)</c> / <c>SetText(string, bool)</c> —— 部分代码绕过属性直接调方法（它内部直接写字段）。</item>
    /// <item><c>SetText(string, float…)</c> —— 0.35 的 PhysicalHUD 用数值格式化重载写仪表读数；
    /// 不同参数个数的重载最终都会进入 8 个 float 的公共实现，必须在那个实现上补后处理。</item>
    /// <item><c>ParseInputText</c> —— TMP 解析文本的必经之处，兜住前两者都没覆盖的路径。</item>
    /// <item><c>OnEnable</c> —— 预制体自带的英文默认值不会经过任何 setter，只能在这里补一刀。</item>
    /// <item><c>text</c> getter —— 读回还原，见 <see cref="PatchHelpers.RestoreOriginalOnRead"/>。</item>
    /// </list></para>
    ///
    /// <para>TMP_Text 本身没有声明 <c>OnEnable</c>，需要分别在 TextMeshProUGUI 与 TextMeshPro
    /// 两个子类上补。</para>
    ///
    /// <para><b>本类只含补丁方法。</b>所有公共逻辑走 <see cref="PatchHelpers"/>，不要在本类内新增
    /// helper —— Harmony 分析器会把补丁类中的<b>所有</b>方法当候选补丁检查，helper 里对自身参数的
    /// 赋值会误报 <c>Harmony003</c>。</para>
    /// </summary>
    [HarmonyPatch]
    internal static class TmpPatches
    {
        [HarmonyPatch(typeof(TMP_Text), "text", MethodType.Getter)]
        [HarmonyPostfix]
        internal static void TextGetterPostfix(ref string __result)
        {
            PatchHelpers.RestoreOriginalOnRead(ref __result);
        }

        [HarmonyPatch(typeof(TMP_Text), "text", MethodType.Setter)]
        [HarmonyPrefix]
        internal static void TextSetterPrefix(TMP_Text __instance, ref string value)
        {
            if (Diagnostics.ScopeProbe.Enabled) DiagnoseRing("text.setter", __instance, value);
            string original = value;
            string translated;
            // 慢翻译诊断：No-alloc 时间戳。Stopwatch.StartNew() 会每次 set_text 分配一个对象，
            // 这是 2026-12-14 为查卡顿加的，属于热路径上只有诊断用途的分配，已去掉。
            // RuntimeLogging 关闭时 Log.Info 本来就会被丢弃，因此连时间戳也不取。
            bool slowDiag = Diagnostics.Log.Runtime || Diagnostics.Log.StartupPhase;
            long started = slowDiag ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
            bool hit = PatchHelpers.TryLocalize(value, __instance, out translated);
            if (hit) value = translated;
            if (slowDiag)
            {
                long elapsedMs = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000
                                 / System.Diagnostics.Stopwatch.Frequency;
                ReportSlowTranslate("text.setter", original, elapsedMs, hit);
            }
        }

        /// <summary>
        /// 翻译耗时诊断：单次超过 50ms 就记一条。
        ///
        /// <para>2026-12-14：实机卡顿日志显示 <c>本帧 1939.3 ms</c>，而插件的三个逐帧作业
        /// 合计只占 0.02ms。需要确定这 2 秒到底在不在翻译里 ——
        /// 在，就是查表/字体；不在，就是游戏或 mod 自己的加载开销，与汉化无关。</para>
        /// </summary>
        private static void ReportSlowTranslate(string path, string original, long ms, bool hit)
        {
            if (ms < 50) return;
            string head = original == null ? "" : (original.Length > 40 ? original.Substring(0, 40) : original);
            Diagnostics.Log.Info("[慢翻译] " + path + "  " + ms + " ms  命中=" + (hit ? "是" : "否")
                                 + "  原文=" + head);
        }

        [HarmonyPatch(typeof(TMP_Text), "SetText", typeof(string), typeof(bool))]
        [HarmonyPrefix]
        internal static void SetTextPrefix(TMP_Text __instance, ref string sourceText)
        {
            if (Diagnostics.ScopeProbe.Enabled) DiagnoseRing("SetText(string)", __instance, sourceText);
            string original = sourceText;
            string translated;
            bool slowDiag = Diagnostics.Log.Runtime || Diagnostics.Log.StartupPhase;
            long started = slowDiag ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
            bool hit = PatchHelpers.TryLocalize(sourceText, __instance, out translated);
            if (hit) sourceText = translated;
            if (slowDiag)
            {
                long elapsedMs = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000
                                 / System.Diagnostics.Stopwatch.Frequency;
                ReportSlowTranslate("SetText", original, elapsedMs, hit);
            }
        }

        /// <summary>
        /// 0.35 起 <c>SetText(string)</c> 成为官方推荐的 1 参重载（旧的 <c>SetText(string, bool)</c> 已标 Obsolete），
        /// 但两者是各自独立的实现，不能靠旧补丁接住。聊天补全表头、物理 HUD 的航班动作、
        /// 本地/任务时间标签与反推力标签都已改走这条 1 参重载，因此单独打点。
        /// </summary>
        [HarmonyPatch(typeof(TMP_Text), "SetText", new[] { typeof(string) })]
        [HarmonyPrefix]
        internal static void SetTextStringPrefix(TMP_Text __instance, ref string sourceText)
        {
            SetTextPrefix(__instance, ref sourceText);
        }

        /// <summary>
        /// 0.35 的 PhysicalHUD 大量改用 <c>SetText("{0}%", value)</c> 这类“数值格式化重载”。
        /// 它不经过 <c>text</c> setter，也不经过旧的 <c>SetText(string, bool)</c>；源码从格式化模板
        /// 直接写 <c>m_TextBackingArray</c>，整条翻译链被绕过（漏译清单里也没有记录）。
        ///
        /// <para>所有 1～7 个数值参数的重载最终都进入 <b>8 个 float 的公共实现</b>，
        /// 这里只在该公共实现加 Postfix：原方法先完成英文格式化，随后把 <c>text</c> getter
        /// 读出的最终文本按实例作用域翻译；命中就经普通 text setter 写回中文。
        /// 这样既能处理 <c>NOZZLE {0}°</c> 这类固定模板，也能处理
        /// <c>Dustbowl Highway Strip {0:0}m</c> 这类“动态地名 + 单位读数”的拼接。</para>
        /// </summary>
        [HarmonyPatch(typeof(TMP_Text), "SetText", new[]
        {
            typeof(string), typeof(float), typeof(float), typeof(float), typeof(float),
            typeof(float), typeof(float), typeof(float), typeof(float)
        })]
        [HarmonyPostfix]
        internal static void SetTextNumericPostfix(TMP_Text __instance, string sourceText)
        {
            // 格式串本身没有任何字母时（"{0}%" / "{0:0.0}"），结果只是一串数字/符号，
            // 不可能译出中文。此前每条这样的 HUD 读数都要读一次 tmp.text 再走全流水线。
            if (string.IsNullOrEmpty(sourceText) || !Core.TextLocalizer.HasAsciiLetter(sourceText)) return;
            PatchHelpers.LocalizeFormattedSetText(__instance);
        }

        /// <summary>环形菜单两项（武器/通讯）专用的写入路径诊断，其余文本零开销。</summary>
        private static void DiagnoseRing(string path, TMP_Text inst, string text)
        {
            if (!Diagnostics.ScopeProbe.Enabled) return;
            if (text == null || text.Length > 12) return;
            if (!Diagnostics.ScopeProbe.IsRingKeyword(text)) return;
            Diagnostics.ScopeProbe.NoteRingDiag(
                path, text,
                PatchHelpers.DebugScopeOf(inst),
                PatchHelpers.IsLargeModUi(inst),
                PatchHelpers.IsHudWord(inst),
                PatchHelpers.DebugChainOf(inst));
        }

        /// <summary>
        /// <c>SetText(StringBuilder)</c> —— <b>一条完全独立的通路，必须单独打点。</b>
        ///
        /// <para>它既不经过 <c>text</c> setter，也不经过 <c>SetText(string, bool)</c>：
        /// 实现只是 <c>PopulateTextBackingArray(sourceText, 0, sourceText.Length)</c>
        /// 然后 <c>m_inputSource = TextInputSources.SetText</c>，<b>全程不写 <c>m_text</c></b>。
        /// 所以 <see cref="ParseInputTextPrefix"/> 那个兜底也接不住它（它只处理 <c>m_text</c>）——
        /// 文本会彻底绕开整条流水线：既不命中、也不进漏译清单，日志干干净净。</para>
        ///
        /// <para><b>左上角战报（击杀信息）正是走这条。</b>
        /// <c>MessageManager.UserCode_RpcKillMessage</c> 把
        /// <c>&lt;color=#…&gt;杀伤者&lt;/color&gt; shot down &lt;color=#…&gt;受害者&lt;/color&gt;</c>
        /// 交给 <c>GameplayUI.KillFeed</c> → <c>MessageUI.KillFeed</c>（按 <c>\n</c> 拆行后
        /// <c>MessageFeed.Enqueue</c>）→ <c>MessageFeed.RefreshUI</c> 把队列拼进一个 StringBuilder
        /// 再 <c>_display.SetText(_sb)</c>。</para>
        ///
        /// <para>实测边界：整个 Assembly-CSharp 只引用了 <b>两个</b> <c>TMP_Text.SetText</c> 重载
        /// （<c>(string, bool)</c> 与 <c>(StringBuilder)</c>），所以补上本方法即已覆盖游戏的全部
        /// <c>SetText</c> 用法，不是打地鼠。</para>
        ///
        /// <para><b>用换引用而不是就地改写。</b>这个 builder 属于调用方（<c>MessageFeed._sb</c> 会被复用），
        /// 就地 <c>Clear/Append</c> 会把中文留在调用方的对象里。换成新实例后调用方自己的 builder 不受影响，
        /// 而 TMP 拿到的是译文。1 参重载是「先取 <c>sourceText.Length</c>、再委托给 3 参重载」，
        /// 换引用后长度自然按译文算，不会截断。</para>
        /// </summary>
        [HarmonyPatch(typeof(TMP_Text), "SetText", new[] { typeof(StringBuilder) })]
        [HarmonyPrefix]
        internal static void SetTextStringBuilderPrefix(TMP_Text __instance, ref StringBuilder sourceText, out string __state)
        {
            __state = null;
            if (__instance == null) return;

            // 原实现只写 m_TextBackingArray，不写 m_text。空 StringBuilder 亦然：
            // 旧 m_text（尤其是预制体自带的示例占位文字）会留在字段里，而 0.35 的
            // PhysicalAircraftActions.OnEnable → SyncFromReport 正是用空 StringBuilder
            // 清空“HLT 加油车/弹药卡车”提示。空白巡检的 DisplayText 读到残留 m_text
            // 后误以为“有中文却没画出来”，RepairStuck 再用 SetText 重灌，把原本隐藏的
            // 预制体占位文字永久复活（日志：自愈（SetText 重灌）「正在由 HLT 加油车补充燃…」）。
            // 因此这里把本次 SetText 的最终内容带给 Postfix，同步 m_text，清空时写空串。
            if (sourceText == null || sourceText.Length == 0)
            {
                __state = string.Empty;
                return;
            }

            string original = sourceText.ToString();
            // 1 参重载自己会算 length 并转调 3 参重载，所以这里只需要把 builder 换成译文版。
            string translated;
            if (!PatchHelpers.TryLocalize(original, __instance, out translated))
            {
                __state = original;
                return;
            }

            __state = translated;
            sourceText = new StringBuilder(translated);
        }

        /// <summary>同步原实现不写的 <c>m_text</c>，避免空 SetText(StringBuilder) 留下陈旧的预制体占位文字。</summary>
        [HarmonyPatch(typeof(TMP_Text), "SetText", new[] { typeof(StringBuilder) })]
        [HarmonyPostfix]
        internal static void SetTextStringBuilderPostfix(TMP_Text __instance, string __state)
        {
            if (__instance == null || __state == null) return;
            PatchHelpers.Write(__instance, __state);
        }

        /// <summary>
        /// <c>SetCharArray(char[], int, int)</c> —— mod 自绘 HUD 走的唯一通路。
        ///
        /// <para><b>为什么必须单独打点。</b>Boscali Summer 的 <c>Hud</c> 模块不用
        /// TMP 组件的 <c>text</c>：它自己维护一个标签池（<c>ScopeText</c>），每个词
        /// 走 <c>TextMeshProUGUI.SetCharArray(chars, 0, len)</c> 画上去。
        /// 这条路径既不经过 <c>text</c> setter，也不经过任何 <c>SetText</c> 重载，
        /// 于是整套 HUD（STORES MGMT / PWR BUS / EXPENDABLES / GEAR / SYSTEMS /
        /// THREAT / 告警条 …）在词表里明明有译文却**一个都不出中文**，
        /// 而且既不进命中、也不进漏译清单（日志干干净净）—— 2026-10-29 实机截图就是这样。</para>
        ///
        /// <para><b>只作用于 mod HUD。</b><c>SetCharArray</c> 是 TMP 的通用底层接口，
        /// 卡组、输入框、第三方 mod 都可能用；这里用 <see cref="PatchHelpers.IsHudWord"/>
        /// （节点名 <c>Word</c> 且在 <c>Boscali*</c> 子树内）把范围钉死，
        /// 其余调用一律原样放过 —— 与「只有显式登记的键才改变行为」的既有原则一致。</para>
        ///
        /// <para><b>宽度守卫。</b>HUD 的列宽是按等宽拉丁字面算死的
        /// （<c>ScopeText.DesignAdvance = 0.65 em</c>），外层还套了 <c>RectMask2D</c>：
        /// 中文一字 1 em，放不下就会被裁掉半个字，比不翻更难看。所以超出格子就
        /// **保持英文**，并把这条记进日志（去重、限次），由数据侧改成更短的译名。</para>
        /// </summary>
        [HarmonyPatch(typeof(TMP_Text), "SetCharArray", new[] { typeof(char[]), typeof(int), typeof(int) })]
        [HarmonyPrefix]
        internal static void SetCharArrayPrefix(TMP_Text __instance, ref char[] sourceText, ref int start, ref int length)
        {
            // BS 未加载 / 未开启时直接放过：SetCharArray 是通用接口，下面那条
            // 「未命中就登记下一帧重试」只对大修 mod 的延迟挂载有意义，不能在没有
            // 大修 mod 时给普通 TMP 不断排队，也不该跑 BS 的归属判定。
            if (!Core.LargeMods.AnyActive) return;

            if (sourceText == null || length <= 0 || length > MaxHudWord) return;
            if (start < 0 || start + length > sourceText.Length) return;

            // 环形菜单诊断：记录这条路径与当时的判定结果。
            if (Diagnostics.ScopeProbe.Enabled && length <= 12)
            {
                string probe = new string(sourceText, start, length);
                if (Diagnostics.ScopeProbe.IsRingKeyword(probe))
                {
                    Diagnostics.ScopeProbe.NoteRingDiag(
                        "SetCharArray", probe,
                        PatchHelpers.DebugScopeOf(__instance),
                        PatchHelpers.IsLargeModUi(__instance),
                        PatchHelpers.IsHudWord(__instance));
                }
            }

            // ★ 2026-12-14：作用面从「只认 HUD 标签池」放宽到「HUD 标签池 + 大修 mod 界面」。
            //   实机症状：环形菜单的项第一次悬停后要**等约 1 秒**才出中文 ——
            //   1 秒正是兜底扫描的默认间隔，说明这些文本根本没经过我们的补丁，
            //   只能靠扫描去捞。原因就是原来这一行：
            //       if (!PatchHelpers.IsHudWord(__instance)) return;
            //   BS 的环形菜单用 SetCharArray 写文本，却不在 `Word` 标签池子树里，
            //   于是被这条守卫整批挡掉。
            //   本体界面的 SetCharArray 仍然不碰（它们按英文宽度排好，动了会错位）。
            bool hudWord = PatchHelpers.IsHudWord(__instance);
            if (!hudWord && !PatchHelpers.IsLargeModUi(__instance))
            {
                // ★ 守卫也不能一票否决。`IsHudWord` / `IsLargeModUi` 都走 ModOf，
                //   而环形菜单的控件是**悬停即时创建**的：第一次写文本时父链还没挂好，
                //   两个判定都返回 false，于是这一行直接 return —— 比 TryLocalize 更早，
                //   连「失败后重试」都轮不到，只能等兜底扫描（约 1 秒）。
                //   实测 2026-12-14：`武器`/`通讯` 两项始终慢一拍，其余项已修好。
                //   这里补一次重试登记：下一帧父链就绪后，守卫放行、文本当场翻成中文。
                PatchHelpers.RequestOneRetry(__instance);
                return;
            }

            string original = new string(sourceText, start, length);

            // ★ 被 FitText 截断过的串要先还原再查表。
            //   `ScopeCanvas.FitText` 在宽度不够时是**先截断原文、再加省略号**，然后把
            //   `"DUSTBOWL HIGHWAY…"` 整条交给 Text/Draw —— 词表里当然没有这种带省略号的键，
            //   于是长名字（基地、机场、单位）永远保持英文。剥掉省略号再查，译文一般更短，
            //   正好放回原来那个格子。
            //   宽度仍按**带省略号的原文长度**算（那才是 Draw 给的框），否则会误判为放得下。
            string lookup = original;
            if (lookup.Length > 1 && lookup[lookup.Length - 1] == '\u2026')
            {
                lookup = lookup.Substring(0, lookup.Length - 1).TrimEnd();
                if (lookup.Length == 0) return;
            }

            string translated;
            if (!PatchHelpers.TryLocalize(lookup, __instance, out translated)) return;

            // ★ HUD 的标签池是**逐字**画上去的（自带 12 px 等宽格子），不解析富文本：
            //   标签会原样显示成「武器保险 <b>已开启</b>」，而且 `FitsHudGrid` 会把
            //   `<b>` 当成五个 0.65 em 的字符，把本来放得下的译文判成放不下。
            //   2026-10-30 实机截图就是这个形状。
            if (translated.IndexOf('<') >= 0)
                translated = Core.TokenPatterns.Tag.Replace(translated, string.Empty);

            // 等宽格子只在 HUD 标签池里存在；非 HUD 的 mod 文本按普通 TMP 排版，
            // 再做格子宽度检查会把本来能显示的译文误判成「放不下」而丢弃。
            if (hudWord)
            {
                if (!FitHudWord(__instance, original, translated, out float targetSize))
                {
                    PatchHelpers.ReportHudTooWide(lookup, translated);
                    return;
                }
                // 字号只在需要时写：缩小或恢复各一次 setter，其余帧不动。
                if (!UnityEngine.Mathf.Approximately(__instance.fontSize, targetSize))
                {
                    _sizeGuard = true;
                    __instance.fontSize = targetSize;
                    _sizeGuard = false;
                }
            }

            char[] buffer = translated.ToCharArray();
            sourceText = buffer;
            start = 0;
            length = buffer.Length;
        }

        /// <summary>HUD 的一个词最长也就几十个字符（整句不会走这条），超出的直接放过。</summary>
        private const int MaxHudWord = 96;

        /// <summary>缩小下限：译文再宽也不把字缩到七成半以下 —— 那不如保持英文。</summary>
        private const float MinHudScale = 0.75f;

        /// <summary>mod 在 <c>SetCharArray</c> 之前设置的「本意字号」。缩小是暂时的，恢复靠它。</summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TMP_Text, System.Runtime.CompilerServices.StrongBox<float>> IntendedSizes =
            new System.Runtime.CompilerServices.ConditionalWeakTable<TMP_Text, System.Runtime.CompilerServices.StrongBox<float>>();

        private static bool _sizeGuard;

        /// <summary>
        /// 记下每个标签的「本意字号」。mod 的标签池只在字号变化那一帧写
        /// <c>fontSize</c>（<c>slot.Size != num</c> 才写），我们缩小之后它不会改回来 ——
        /// 不记这个值，缩小的字号就会顺着标签池泄漏给下一个复用这条槽位的词。
        /// </summary>
        [HarmonyPatch(typeof(TMP_Text), "fontSize", MethodType.Setter)]
        [HarmonyPrefix]
        internal static void FontSizeSetterPrefix(TMP_Text __instance, float value)
        {
            if (_sizeGuard || !Core.LargeMods.AnyActive) return;
            IntendedSizes.GetOrCreateValue(__instance).Value = value;
        }

        /// <summary>
        /// 译文放得进 <c>ScopeText.Draw</c> 为原文预留的宽度吗；放不下就把字号等比
        /// 缩小到恰好放下（缩到七成半以下放弃、保持英文）。
        ///
        /// <para><b>度量必须用字体真实的拉丁步进。</b>mod 的 <c>ScopeText.Measure</c>
        /// 把字号放大到「每个拉丁字符恰好占 0.65 em 格」
        /// （<c>fontSize = size × 0.65 / advance</c>），汉字没有跟着这个比例缩 ——
        /// 它的渲染宽是 <c>1.0 em × fontSize</c>，折合 <b>1/advance 个格</b>。
        /// 实测 Boscali 字体 advance ≈ 0.47 ⇒ 一个汉字占 <b>2.1 格</b>，
        /// 不是旧公式假设的 1.54 格：8 个字的「冲击者防空导弹车」实占 17 格，
        /// 放进 "LINEBREAKER SAM" 的 15 格里溢出 2 格，正好把后面动词
        /// 「击落了」的「击」压住（2026-10-31 实机截图）。</para>
        ///
        /// <para>判据（单位都是 fontSize 的倍数）：预留 = 原文字符数 × advance；
        /// 译文 = 汉字 ×1.0 + 其余 ×advance。</para>
        /// </summary>
        private static bool FitHudWord(TMP_Text label, string original, string translated, out float targetSize)
        {
            // mod 预留的宽度按**剥掉标签后**的原文算 —— 小数标签（<space=…em>）
            // 的渲染宽度近似为零，不该按字符数占格。
            float gridChars = Core.TokenPatterns.Tag.Replace(original, string.Empty).Length;
            float advance = LatinAdvanceEm(label.font);
            // 只量可见宽度：动词条目尾随的全角空格是「占位不显形」的拼接垫片，
            // 把它们算进宽度会把所有动词判成超宽（2026-10-31 自检发现）。
            string visible = translated.TrimEnd();
            float need = 0f;
            for (int i = 0; i < visible.Length; i++)
                need += IsWideChar(visible[i]) ? 1f : advance;

            float intended = IntendedSizes.GetOrCreateValue(label).Value;
            if (intended <= 0f) intended = label.fontSize;

            if (need <= gridChars * advance)
            {
                targetSize = intended;      // 放得下：恢复 mod 给的字号（顺带治好槽位复用的残留）
                return true;
            }
            float scale = gridChars * advance / need;
            if (scale < MinHudScale) { targetSize = label.fontSize; return false; }
            targetSize = intended * scale;
            return true;
        }

        /// <summary>各字体资产的拉丁步进（em / 字符）。首次测量后缓存，每字体只测一次。</summary>
        private static readonly System.Collections.Generic.Dictionary<TMP_FontAsset, float> LatinAdvances =
            new System.Collections.Generic.Dictionary<TMP_FontAsset, float>();

        private static float LatinAdvanceEm(TMP_FontAsset font)
        {
            if (font == null) return 0.5f;
            if (LatinAdvances.TryGetValue(font, out float a)) return a;
            a = 0.5f;
            try
            {
                // 这个 TMP 版本没有 TryAddCharacter(uint, out)，直接翻字表找 'M'
                //（mod 的 Measure 用的就是 "MMMM…" 的步进），找不到退而求其次。
                foreach (TMP_Character ch in font.characterTable)
                {
                    if (ch.glyph == null || ch.unicode != 'M') continue;
                    a = ch.glyph.metrics.horizontalAdvance / font.faceInfo.pointSize;
                    break;
                }
            }
            catch { /* 读不到就按保守值 0.5 走：宁可多缩一点，不可溢出压字 */ }
            if (a <= 0.05f || a > 1.5f) a = 0.5f;
            LatinAdvances[font] = a;
            return a;
        }

        /// <summary>全角字符（汉字、全角标点、假名）。判据与 <see cref="TextLocalizer.HasChinese"/> 同源。</summary>
        private static bool IsWideChar(char c)
        {
            return (c >= 0x2E80 && c <= 0x9FFF)     // CJK 部首 / 假名 / 统一汉字
                || (c >= 0xF900 && c <= 0xFAFF)     // 兼容汉字
                || (c >= 0xFF00 && c <= 0xFFEF);    // 全角形式
        }

        [HarmonyPatch(typeof(TMP_Text), "ParseInputText")]
        [HarmonyPrefix]
        internal static void ParseInputTextPrefix(TMP_Text __instance)
        {
            PatchHelpers.LocalizeInPlace(__instance);
        }

        /// <summary>
        /// <c>GetPreferredValues(string, float, float)</c> —— 布局度量。
        ///
        /// <para><b>为什么必须打。</b>mod 通讯行先写英文（我们换成中文），紧接着用
        /// <b>英文原文</b>量行高、按这个高度摆矩形 —— 中文行高更大，量出来偏矮，
        /// 译文溢出自己的框与下一行叠在一起（2026-10-30 实机：通讯行互相覆盖）。
        /// 这是纯布局数据，不涉及渲染，改返回值不会污染任何文本内容。</para>
        /// </summary>
        [HarmonyPatch(typeof(TMP_Text), "GetPreferredValues", typeof(string), typeof(float), typeof(float))]
        [HarmonyPostfix]
        internal static void PreferredValuesPostfix(TMP_Text __instance, string text, float width, float height,
            ref UnityEngine.Vector2 __result)
        {
            PatchHelpers.AdjustPreferredValues(__instance, text, width, height, ref __result);
        }

        [HarmonyPatch(typeof(TextMeshProUGUI), "OnEnable")]
        [HarmonyPostfix]
        internal static void UguiOnEnablePostfix(TextMeshProUGUI __instance)
        {
            PatchHelpers.LocalizeInPlace(__instance);
        }

        [HarmonyPatch(typeof(TextMeshPro), "OnEnable")]
        [HarmonyPostfix]
        internal static void MeshOnEnablePostfix(TextMeshPro __instance)
        {
            PatchHelpers.LocalizeInPlace(__instance);
        }
    }
}
