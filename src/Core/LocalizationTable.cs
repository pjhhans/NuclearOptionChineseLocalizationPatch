using System;
using System.Collections.Generic;
using System.IO;

namespace NuclearOptionChineseLocalizationPatch.Core
{
    /// <summary>
    /// 词表容器。负责把四类键（普通 / <c>~</c> 模板 / <c>&gt;&gt;</c> <c>&lt;&lt;</c> <c>==</c> 片段 /
    /// <c>[Scope]</c> 作用域词条）分开索引，并回答"这条原文有没有译文"。
    ///
    /// <para><b>数据布局</b>（分类文件与下面的索引结构一一对应）：</para>
    /// <list type="bullet">
    /// <item><c>translation.json</c> —— 通用词条 → <see cref="_global"/></item>
    /// <item><c>templates.json</c> —— <c>~</c> 模板 → <see cref="_templates"/> + 指纹索引</item>
    /// <item><c>fragments.json</c> —— <c>&gt;&gt;</c> <c>&lt;&lt;</c> <c>==</c> → 三张片段表</item>
    /// <item><c>scopes/*.json</c> —— <c>[Scope]</c> 词条，按语义域分文件 → <see cref="_scoped"/></item>
    /// </list>
    /// <para>载入是**按键前缀分流**的，与键落在哪个文件无关，所以老的单文件布局照样能读。
    /// 布局的权威定义与写出规则在 <c>tools/_table_layout.py</c>。</para>
    ///
    /// <para>索引结构的选择理由：</para>
    /// <list type="bullet">
    /// <item>普通键用 <see cref="StringComparer.OrdinalIgnoreCase"/> 字典 —— 游戏原文大小写不稳定
    ///       （<c>Faction funds</c> / <c>Faction Funds</c> 是同一个键），大小写敏感会漏一半。</item>
    /// <item>作用域词条单独成表：最热的 <see cref="_global"/> 因此从 4600+ 条降到约 2700 条，
    ///       而 <see cref="LookupScoped"/> 的首次探测（每条要渲染的文本都会走）落在小表上。</item>
    /// <item>片段按**键长度降序**排列 —— 匹配时取第一个命中的，长键必须先于短键，
    ///       否则 <c>has been captured by</c> 会被更短的片段抢先切走。</item>
    /// <item>模板记下**最短键长**作为门禁 —— 短于它的文本不可能命中任何模板，
    ///       直接跳过归一化与查表，省掉渲染路径上最贵的一步。</item>
    /// </list>
    /// </summary>
    internal sealed class LocalizationTable
    {
        internal readonly struct Fragment
        {
            internal readonly string Key;
            internal readonly string Value;
            internal Fragment(string key, string value) { Key = key; Value = value; }
        }

        private readonly Dictionary<string, string> _global =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 事件日志逐字动画的全局候选索引：首两个字符（大写）→ 短标签。
        /// 数据链记录里的名称/动词一部分只登记在通用表（例如 <c>VT-7 Vagrant</c>），
        /// 但按前缀回查时不能每次遍历整张全局表；索引在第一次需要时构建，
        /// 重载时随其它索引一起丢弃。
        /// </summary>
        private Dictionary<string, List<KeyValuePair<string, string>>> _globalEventPrefix;

        private readonly Dictionary<string, string> _templates =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 通用表里是否混有 <c>[Scope]原文</c> 形态的键。
        ///
        /// <para>正常载入下恒为 false：<see cref="Ingest"/> 会把所有这类键分流进
        /// <see cref="Scoped"/> 分表，两者用的是同一套前缀判据。于是
        /// <see cref="LookupScoped"/> 末尾那段「主表里的 <c>[Scope]原文</c>」回落
        /// 是**可证死路径**（每次未命中都要白付两次字符串拼接与两次忽略大小写哈希）。</para>
        ///
        /// <para>唯一的例外是作用域名超过 41 字符 —— 那超出了
        /// <c>ExclusionRules.TrySplitScopePrefix</c> 的判据，载入时落进通用表。
        /// 这种情况只在真正发生时置位，回落才重新生效，语义与之前完全一致。</para>
        /// </summary>
        private bool _globalHasBracketKeys;

        /// <summary>
        /// 模板键的**去标签指纹**索引，用于「标签个数与词表键不一致」时的回落匹配。
        ///
        /// <para>值为 <c>null</c> 表示该指纹有**两个以上**模板键共用 ⇒ 无法判定是哪一个，
        /// 整组作废（宁可漏翻也不翻错）。</para>
        /// </summary>
        private readonly Dictionary<string, string> _templateFingerprints =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private int _fingerprintCollisions;

        /// <summary>
        /// 参数化模板（键含 <see cref="ParamMarker"/>，即 <c>{#}</c>），见 <see cref="AddParamTemplate"/>。
        /// 与精确/指纹索引**互斥**：带标记的键不会进那两个索引（真实文本里不会出现 <c>{#}</c>，
        /// 进了也永远命不中，白占内存）。
        /// </summary>
        private readonly List<ParamTemplate> _paramTemplates = new List<ParamTemplate>();

        /// <summary>
        /// 参数化模板按「首段固定文本的首字符」分桶；首段为空（以 {#} 开头）的单独一桶。
        /// 匹配要求整串开头与首段一致，所以首字符不同必然不可能命中。桶内与合并均按
        /// 注册序号保持「首个命中」语义，结果与逐条扫描 <see cref="_paramTemplates"/> 完全相同。
        /// </summary>
        private readonly Dictionary<char, List<ParamTemplate>> _paramByFirstChar =
            new Dictionary<char, List<ParamTemplate>>();
        private readonly List<ParamTemplate> _paramHeadless = new List<ParamTemplate>();

        /// <summary>参数化模板实际命中次数（诊断用；仅在命中时累加）。</summary>
        internal int ParamTemplateHits;

        /// <summary>
        /// 文本通配模板（键含 <see cref="WildMarker"/>，即 <c>{*}</c>）。
        ///
        /// <para>动机：第三方 mod 的台词是**运行时拼装**的，模板里写着
        /// <c>Operation &lt;name&gt;. Phase is now &lt;phase&gt;.</c>，装配后变成
        /// <c>Operation Maris Airport. Phase is now AWAITING FORCES.</c>。
        /// 中间那段是任意文本（不是数字，<c>{#}</c> 吃不下），
        /// 而中文语序与英文不同，靠固定前后缀片段拼接必错 —— 只能整句匹配。</para>
        ///
        /// <para><see cref="WildTemplateIndex"/> 按首段前 4 个字符分桶，
        /// 避免每次都对全表线性扫描（这是 2026-10-29 那次「通用短词片段」事故的教训：
        /// 任何「逐条尝试」的匹配路径都必须先有索引和门禁）。</para>
        /// </summary>
        private readonly Dictionary<string, List<WildTemplate>> _wildByHead =
            new Dictionary<string, List<WildTemplate>>(StringComparer.Ordinal);
        /// <summary>
        /// 每个首字符下可能命中的 head 键，按长度降序。原实现每次对
        /// canonical 切出 4/3/2/1 字符的 Substring 再查字典；这里改为直接按
        /// 首字符取键表、用 StartsWith 验证，顺序与「先长键后短键」完全一致，
        /// 且每次查询不再分配最多 4 个临时字符串。
        /// </summary>
        private readonly Dictionary<char, List<string>> _wildHeadKeysByFirstChar =
            new Dictionary<char, List<string>>();

        /// <summary>
        /// 首段为空（键以 <c>{*}</c> 开头）的模板。数量会随 mod 动态文案增加：
        /// 不能只靠限制数量，还要避免逐条全表试。非空尾段的模板按尾段最后一个字符分桶；
        /// 尾段为空（键以 <c>{*}</c> 结尾）的模板另放一表。查询时把命中的桶与无尾表
        /// 按原始注册顺序归并 —— 与旧实现的顺序完全一致，只是跳过绝不可能匹配的项。
        /// </summary>
        private readonly List<WildTemplate> _wildHeadless = new List<WildTemplate>();
        private readonly Dictionary<char, List<WildTemplate>> _wildHeadlessByLastChar =
            new Dictionary<char, List<WildTemplate>>();
        private readonly List<WildTemplate> _wildHeadlessNoTail = new List<WildTemplate>();
        private int _wildHeadlessSerial;

        /// <summary>
        /// 通配段（<c>{*}</c> 捕获到的那段文本）的译文钩子。
        ///
        /// <para>台词里的占位符替换上来的是**英文实值**（<c>Maris Airport</c> /
        /// <c>AWAITING FORCES</c>），它们本身在词表里有译文。不回译的话，
        /// 整句会变成「行动 Maris Airport。当前阶段：AWAITING FORCES。」这种半中半英。
        /// 由 <see cref="TextLocalizer"/> 注入，只做**精确查表**，绝不递归进模板路径。</para>
        /// </summary>
        internal Func<string, string> CaptureTranslator;

        /// <summary>文本通配模板条数 / 命中次数（诊断用）。</summary>
        internal int WildTemplateCount => _wildTemplateCount;
        internal int WildTemplateHits;
        private int _wildTemplateCount;

        private readonly Dictionary<string, string> _reverse =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private readonly List<Fragment> _prefixFragments = new List<Fragment>();
        private readonly List<Fragment> _suffixFragments = new List<Fragment>();

        /// <summary>
        /// 长度 ≤ 6 的后缀片段键（当前只有 <c> VEH</c>）。
        ///
        /// <para>只为「读数形状早退」放行：<c>25 VEH</c> 这类「数字 + 短单位」会被
        /// <see cref="TokenPatterns.NoiseValueUnit"/> 判成噪声、连片段都不试，
        /// 而数据侧登记后缀片段本身就是「这个词要翻」的显式声明。
        /// 逐条比较，但表里只有个位数条目，且只在已判定为读数的串上走。</para>
        /// </summary>
        private readonly List<string> _shortSuffixes = new List<string>();
        private readonly List<Fragment> _infixFragments = new List<Fragment>();

        private readonly Dictionary<string, Dictionary<string, string>> _scoped =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        private int _scopedEntries;

        private readonly HashSet<string> _forceScoped =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private int _minTemplateKeyLength = int.MaxValue;

        internal int GlobalCount => _global.Count;

        /// <summary>
        /// 枚举全部译文（供字体预热收集汉字用）。
        ///
        /// <para>字体是动态图集：某个汉字**第一次**要显示时，TMP 才去光栅化字形、写图集、
        /// 上传纹理 —— 几百毫秒的卡顿就发生在那一刻。启动后先把词表里所有译文扫一遍、
        /// 把用到的汉字分批灌进图集，首次显示就不会卡（见 <c>CjkFontPrewarm</c>）。</para>
        /// </summary>
        internal IEnumerable<string> EnumerateValues()
        {
            foreach (string v in _global.Values)
            {
                if (!string.IsNullOrEmpty(v)) yield return v;
            }
            foreach (string v in _templates.Values)
            {
                if (!string.IsNullOrEmpty(v)) yield return v;
            }
            foreach (Dictionary<string, string> dict in _scoped.Values)
            {
                foreach (string v in dict.Values)
                {
                    if (!string.IsNullOrEmpty(v)) yield return v;
                }
            }
        }

        /// <summary>
        /// 模板条数：精确模板 + 参数化模板（<c>{#}</c>）。
        /// 两者只是索引不同，都是真实存在于词表、也真能命中的键，计数必须一并算上。
        /// </summary>
        internal int TemplateCount => _templates.Count + _paramTemplates.Count + _wildTemplateCount;
        /// <summary>作用域分表里的词条总数（不含分表个数，个数见 <see cref="ScopeCount"/>）。</summary>
        internal int ScopedEntryCount => _scopedEntries;
        /// <summary>
        /// 全表词条总数：通用 + 模板（含参数化）+ 片段 + 作用域词条。用于给用户看的「词表 N 条」。
        ///
        /// <para>这是**索引条目数**：键仅大小写不同的会被合并成一条（四个索引都建在
        /// <see cref="StringComparer.OrdinalIgnoreCase"/> 上），所以会略小于词表文件的原始行数。</para>
        /// </summary>
        internal int TotalEntryCount =>
            _global.Count + _templates.Count + _paramTemplates.Count + _wildTemplateCount
            + FragmentCount + _scopedEntries;
        /// <summary>可用的去标签指纹条数（撞车作废的不计）。</summary>
        internal int TemplateFingerprintCount
        {
            get
            {
                int n = 0;
                foreach (string v in _templateFingerprints.Values) if (v != null) n++;
                return n;
            }
        }
        internal int FragmentCount =>
            _prefixFragments.Count + _suffixFragments.Count + _infixFragments.Count;
        internal int ScopeCount => _scoped.Count;
        internal IReadOnlyList<Fragment> PrefixFragments => _prefixFragments;
        internal IReadOnlyList<Fragment> SuffixFragments => _suffixFragments;
        internal IReadOnlyList<Fragment> InfixFragments => _infixFragments;

        // ------------------------------------------------------------------ 载入

        /// <summary>
        /// 从数据目录载入全部词表资源。单个文件损坏不影响其余部分。
        ///
        /// <para><b>主词表是先解析、后替换。</b>手改词表漏一个逗号时反序列化会抛异常；
        /// 若此时已经清空，游戏立刻全屏英文，而日志里只有一条 Warn（正常运行没人看日志）。
        /// 宁可保留上一份仍然可用的词表，把问题留在日志里。</para>
        ///
        /// <para><b>分类文件</b>（<c>templates.json</c> / <c>fragments.json</c> /
        /// <c>scopes/*.json</c>）是**可选**的：载入按键前缀分流，不看键来自哪个文件，
        /// 所以老的单文件布局、或者用户只搬走了一部分，都不会坏。但「文件在、内容却解析不出来」
        /// 必须**中止**本次载入 —— 否则会静默丢掉 127 条模板与 58 条片段，界面残缺而毫无提示。</para>
        /// </summary>
        /// <returns>主词表是否成功替换。false 表示本次载入已中止、现有词表原封未动。</returns>
        internal bool Load(string dataDir)
        {
            string mainPath = Path.Combine(dataDir, "translation.json");
            Dictionary<string, string> main = JsonFile.Read<Dictionary<string, string>>(mainPath);
            if (main == null || main.Count == 0)
            {
                Diagnostics.Log.Error(
                    "translation.json 解析失败或为空，未替换现有词表（现有普通 " + _global.Count + " 条）。" +
                    "若是按 F11 热重载后出现，请检查该文件语法。");
                return false;
            }

            string broken = null;
            Dictionary<string, string> templates =
                ReadOptional(Path.Combine(dataDir, "templates.json"), ref broken);
            Dictionary<string, string> fragments =
                ReadOptional(Path.Combine(dataDir, "fragments.json"), ref broken);
            if (broken != null)
            {
                Diagnostics.Log.Error(
                    broken + " 解析失败，本次载入已中止（现有词表仍在使用）。请检查该文件的 JSON 语法。");
                return false;
            }

            _global.Clear(); _templates.Clear(); _reverse.Clear();
            _templateFingerprints.Clear(); _fingerprintCollisions = 0;
            _paramTemplates.Clear(); _paramByFirstChar.Clear(); _paramHeadless.Clear();
            ParamTemplateHits = 0;
            _wildByHead.Clear(); _wildHeadKeysByFirstChar.Clear(); _wildHeadless.Clear();
            _wildHeadlessByLastChar.Clear(); _wildHeadlessNoTail.Clear(); _wildHeadlessSerial = 0;
            _wildTemplateCount = 0; WildTemplateHits = 0;
            _prefixFragments.Clear(); _suffixFragments.Clear(); _infixFragments.Clear();
            _shortSuffixes.Clear();
            _scoped.Clear(); _scopedEntries = 0; _forceScoped.Clear();
            _globalHasBracketKeys = false;
            _minTemplateKeyLength = int.MaxValue;
            _globalEventPrefix = null;

            Ingest(main);
            Ingest(templates);
            Ingest(fragments);
            LoadScopeFiles(Path.Combine(dataDir, "scopes"));
            // 大修 mod 的独立目录（data/mods/<目录>/*.json）。按开关整目录跳过 ——
            // 这是「关掉就真的关掉」的唯一有效位置：键前缀分流不看文件归属，
            // 只搬文件不改这里，运行时一分钱都省不下来。
            LoadModDirectories(Path.Combine(dataDir, "mods"));
            LoadForceScopes(Path.Combine(dataDir, "force_scopes.json"));

            _prefixFragments.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            _suffixFragments.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            _infixFragments.Sort((a, b) => b.Key.Length - a.Key.Length);
            foreach (KeyValuePair<char, List<string>> kv in _wildHeadKeysByFirstChar)
                kv.Value.Sort((a, b) => b.Length.CompareTo(a.Length));

            foreach (Dictionary<string, string> dict in _scoped.Values) _scopedEntries += dict.Count;
            return true;
        }

        /// <summary>
        /// 读一个**可选**的分类文件。不存在 → 返回 null 并放行（老布局里这些键就在主表里）；
        /// 存在但解析不出来 → 记进 <paramref name="failure"/>，由调用方中止载入。
        /// </summary>
        private static Dictionary<string, string> ReadOptional(string path, ref string failure)
        {
            if (!File.Exists(path)) return null;
            Dictionary<string, string> dict = JsonFile.Read<Dictionary<string, string>>(path);
            if (dict == null && failure == null) failure = Path.GetFileName(path);
            return dict;
        }

        /// <summary>
        /// 载入 <c>data/mods/</c> 下各大修 mod 的独立目录。
        ///
        /// <para><b>为什么要按目录而不是按作用域分。</b>按作用域分（沿用 <c>scopes/</c>）
        /// 只能隔离**带前缀**的词条；而 BS 那批 2026-10 反编译穷举进来的 7533 条是**裸键**，
        /// 没有前缀、直接参与全局匹配 —— 关掉 mod 汉化也关不掉它们。
        /// 按目录分 + 整目录按开关跳过，才能做到「关掉 = 词条真的不在表里」。</para>
        ///
        /// <para><b>目录内文件按名排序读</b>，文件名不限；未登记的子目录一律照读
        /// （向后兼容，也方便临时塞文件）。单个文件解析失败只跳过它自己，
        /// 不中止整次载入 —— 一个 mod 的数据坏了不该连原版词表都载不进来。</para>
        /// </summary>
        private void LoadModDirectories(string modsDir)
        {
            if (!Directory.Exists(modsDir)) return;

            string[] dirs = Directory.GetDirectories(modsDir);
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);

            foreach (string dir in dirs)
            {
                if (!LargeMods.ShouldLoadModDirectory(Path.GetFileName(dir))) continue;

                string[] files = Directory.GetFiles(dir, "*.json", SearchOption.AllDirectories);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string file in files)
                {
                    Dictionary<string, string> raw = JsonFile.Read<Dictionary<string, string>>(file);
                    if (raw == null) continue;
                    Ingest(raw);
                }
            }
        }

        /// <summary>
        /// 吃下一份词表文件。**按键前缀分流，与键来自哪个文件无关** —— 这是「读宽松」的全部：
        /// <c>~</c> → 模板；<c>&gt;&gt;</c> <c>&lt;&lt;</c> <c>==</c> → 片段；
        /// <c>[Scope]原文</c> → 该作用域的分表；其余 → 通用词条。
        ///
        /// <para>前缀判定的**顺序**不能动（<c>~</c> 必须最先），与
        /// <c>tools/_table_layout.py</c> 的 <c>kind_of()</c> 逐条对应。</para>
        /// </summary>
        private void Ingest(Dictionary<string, string> raw)
        {
            if (raw == null) return;
            foreach (KeyValuePair<string, string> kv in raw)
            {
                string key = kv.Key;
                string value = kv.Value;
                if (string.IsNullOrEmpty(key) || value == null) continue;

                if (key[0] == '~' && key.Length > 1)
                {
                    string canonical = TextCanonicalizer.Canonicalize(key.Substring(1));
                    if (canonical.Length == 0) continue;

                    // 参数化模板（{#} = 一段数字）：走独立索引，不进精确/指纹。
                    // 键里的数字位是变化的（如「via Rank ({0})」运行时填等级），
                    // 精确/指纹都对它无能为力。门禁仍用 _minTemplateKeyLength，
                    // 所以这里也要参与最短键长统计（按 {#} 取最短可能 —— 1 位数字）。
                    if (canonical.IndexOf(WildMarker, StringComparison.Ordinal) >= 0)
                    {
                        WildTemplate wt = AddWildTemplate(canonical, value);
                        if (wt != null && wt.MinLength < _minTemplateKeyLength)
                            _minTemplateKeyLength = wt.MinLength;
                        continue;
                    }

                    if (canonical.IndexOf(ParamMarker, StringComparison.Ordinal) >= 0)
                    {
                        AddParamTemplate(canonical, value);
                        int minLength = ParamMinLength(canonical);
                        if (minLength < _minTemplateKeyLength) _minTemplateKeyLength = minLength;
                        continue;
                    }

                    _templates[canonical] = value;
                    if (canonical.Length < _minTemplateKeyLength) _minTemplateKeyLength = canonical.Length;

                    // 顺带建指纹索引。撞车（两个键去掉标签后一模一样）⇒ 整组置 null 作废：
                    // 无法判定该用哪一条译文时，宁可让这条回落失效，也不能翻错。
                    string fingerprint = TextCanonicalizer.Fingerprint(canonical);
                    if (fingerprint.Length >= TextCanonicalizer.MinFingerprintLength)
                    {
                        if (_templateFingerprints.ContainsKey(fingerprint))
                        {
                            if (_templateFingerprints[fingerprint] != null) _fingerprintCollisions++;
                            _templateFingerprints[fingerprint] = null;
                        }
                        else
                        {
                            _templateFingerprints[fingerprint] = value;
                        }
                    }
                }
                else if (key.Length > 2 && key[0] == '>' && key[1] == '>')
                {
                    _prefixFragments.Add(new Fragment(key.Substring(2), value));
                }
                else if (key.Length > 2 && key[0] == '<' && key[1] == '<')
                {
                    _suffixFragments.Add(new Fragment(key.Substring(2), value));
                    if (key.Length - 2 <= 6) _shortSuffixes.Add(key.Substring(2));
                }
                else if (key.Length > 2 && key[0] == '=' && key[1] == '=')
                {
                    _infixFragments.Add(new Fragment(key.Substring(2), value));
                }
                else
                {
                    string scopeName, text;
                    if (ExclusionRules.TrySplitScopePrefix(key, out scopeName, out text))
                    {
                        AddScoped(scopeName, text, value);
                        continue;
                    }

                    string cleaned = KeyScrubber.Scrub(key).Trim();
                    if (cleaned.Length == 0) continue;
                    _global[cleaned] = value;
                    // 只有超出作用域前缀判据（作用域名 > 41 字符）的键会走到这里还带 '['，
                    // 它就是 LookupScoped 末尾那段回落的唯一服务对象。
                    if (cleaned[0] == '[') _globalHasBracketKeys = true;
                    RegisterReverse(ExclusionRules.StripScopePrefix(cleaned), value);
                }
            }
        }

        /// <summary>
        /// 登记一条作用域词条。作用域名来自键上的 <c>[Scope]</c> 前缀，或分表文件名
        /// （文件名即作用域名是历史约定，见 <see cref="LoadScopeFiles"/>）。
        /// </summary>
        private void AddScoped(string scope, string text, string value)
        {
            if (string.IsNullOrEmpty(scope) || text == null) return;
            string cleaned = KeyScrubber.Scrub(text).Trim();
            if (cleaned.Length == 0) return;

            Dictionary<string, string> dict;
            if (!_scoped.TryGetValue(scope, out dict))
            {
                dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                _scoped[scope] = dict;
            }
            dict[cleaned] = value;
            RegisterReverse(cleaned, value);
        }

        /// <summary>
        /// 建反向索引（关闭翻译时把已显示的中文还原回原文）。
        /// <paramref name="plainOriginal"/> 必须是**已经剥掉作用域前缀**的原文。
        ///
        /// <para>★ 作用域词条**也要**登记：它们以前躺在主表里，靠主表那一步顺手建；
        /// 分表之后若不在这里补一次，「关闭翻译」对这些条目会永久失效 ——
        /// 中文一动不动，而且没有任何日志可查。</para>
        /// </summary>
        private void RegisterReverse(string plainOriginal, string value)
        {
            string visible = TokenPatterns.Tag.Replace(value, string.Empty).Trim();
            if (plainOriginal.Length > 0 && visible.Length > 0 && !_reverse.ContainsKey(visible))
            {
                _reverse[visible] = plainOriginal;
            }
        }

        /// <summary>
        /// 载入 <c>scopes/</c> 下的作用域分表。两种写法都认：
        /// <list type="bullet">
        /// <item>键自带 <c>[Scope]</c> 前缀 → 用键里的作用域（现在仓库里用的是这种）；</item>
        /// <item>键不带前缀 → 用**文件名**当作用域名（历史约定，例如 <c>TypeText.json</c>）。</item>
        /// </list>
        ///
        /// <para><b>大修 mod 的专用文件按开关跳过。</b>加载器本身是「按键前缀分流、不看文件归属」的，
        /// 所以<b>只把键搬进单独文件并不会让没装 mod 的玩家少付任何成本</b>。
        /// 真正省下成本必须在这里拦：该 mod 未安装（或用户关掉）时，它的专用文件整个不读 ——
        /// 省掉 JSON 解析、建字典与常驻内存。未登记的文件名一律照读，向后兼容。</para>
        /// </summary>
        private void LoadScopeFiles(string scopesDir)
        {
            if (!Directory.Exists(scopesDir)) return;
            string[] files = Directory.GetFiles(scopesDir, "*.json");
            // 排序：反向索引是「先到先得」，顺序必须确定，否则同一份数据在不同机器上
            // 可能给出不同的反向结果（"关闭翻译"时表现为个别条目还原成另一个原文）。
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (string file in files)
            {
                if (!LargeMods.ShouldLoadDataFile(Path.GetFileName(file))) continue;

                Dictionary<string, string> raw = JsonFile.Read<Dictionary<string, string>>(file);
                if (raw == null) continue;

                string stem = Path.GetFileNameWithoutExtension(file);
                foreach (KeyValuePair<string, string> kv in raw)
                {
                    string scopeName, text;
                    if (!ExclusionRules.TrySplitScopePrefix(kv.Key, out scopeName, out text))
                    {
                        scopeName = stem;
                        text = kv.Key;
                    }
                    AddScoped(scopeName, text, kv.Value);
                }
            }
        }

        private void LoadForceScopes(string path)
        {
            List<string> list = JsonFile.Read<List<string>>(path);
            if (list == null) return;
            foreach (string s in list)
            {
                if (!string.IsNullOrEmpty(s)) _forceScoped.Add(s);
            }
        }

        // ------------------------------------------------------------------ 查询

        /// <summary>全局精确查表（清洗 + Trim 后）。</summary>
        internal string LookupGlobal(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string key = KeyScrubber.Scrub(text).Trim();
            if (key.Length == 0) return null;
            string value;
            return _global.TryGetValue(key, out value) ? value : null;
        }

        /// <summary>
        /// 作用域查询：分表（文件名即作用域名）优先，其次主表里的 <c>[Scope]原文</c> 形式。
        /// 返回 null 表示该作用域下没有登记。
        /// </summary>
        /// <summary>
        /// 作用域层级：细分域 → 它的父域。只有一层，没有父域时返回 <c>null</c>。
        ///
        /// <para>典型形状：大修 mod 自绘 HUD 把「数据链记录」那一个面板单独切成细分域，
        /// 用途只有一个 —— 让该面板里的装备名保持英文原样。它的其余文本
        /// （<c>INTCP</c> / <c>DEMO</c> / <c>CRASH</c> / 动词 / 表头）都还登记在
        /// **父域**里，所以查不到必须回落到父域，否则切域当天这些词会整批变回英文。</para>
        ///
        /// <para><b>2026-12-12 重构：关系来自 <see cref="LargeMods"/> 注册表，
        /// 不再写死在 Core 层。</b>以前这里是两条 <c>"BS:EvtLog" → "BS:HUD"</c> 字面量，
        /// 与 <c>Patching.PatchHelpers</c> 各存一份、必须手工同步。
        /// 现在父域由 <see cref="LargeMod.EventLogScope"/> / <see cref="LargeMod.HudScope"/>
        /// 给出，两处共用一个来源。</para>
        /// </summary>
        private static string ParentScopeOf(string scope)
        {
            if (string.IsNullOrEmpty(scope) || !LargeMods.AnyActiveEventLogScope) return null;
            for (int i = 0; i < LargeMods.All.Length; i++)
            {
                LargeMod mod = LargeMods.All[i];
                if (!mod.Active) continue;
                if (mod.EventLogScope != null && mod.HudScope != null
                    && string.Equals(scope, mod.EventLogScope, StringComparison.OrdinalIgnoreCase))
                {
                    return mod.HudScope;
                }
            }
            return null;
        }

        /// <summary>
        /// 大修 mod 作用域（如 <c>BS:Label</c>）对应的旧版通用作用域（<c>Label</c>）。
        ///
        /// <para><b>为什么需要这层兼容回落。</b>0.3.0.1 之前，大修 mod 的一部分界面没有被
        /// 「祖先节点前缀」识别出来，它们的译文以 <c>[Label]</c> / <c>[Text]</c> 等
        /// <b>通用作用域</b>登记在 BS 词表里。0.3.0.1 新增 <c>BS_Hangar</c> 等根并补齐
        /// <c>BS_</c> 前缀后，同一批节点会改拿 <c>BS:Label</c> / <c>BS:Text</c>；
        /// 若只查新作用域，这些已有译文会整批失效。按「新作用域优先、旧作用域兜底」
        /// 查一次，既能让 <c>[BS:…]</c> 的专用译文覆盖旧值，也不会在升级当天丢翻译。</para>
        /// </summary>
        private static string LegacyScopeOf(string scope)
        {
            if (string.IsNullOrEmpty(scope) || !LargeMods.AnyActiveLegacyScopeFallback) return null;
            for (int i = 0; i < LargeMods.All.Length; i++)
            {
                LargeMod mod = LargeMods.All[i];
                if (!mod.Active || !mod.LegacyScopeFallback) continue;
                string prefix = mod.ScopePrefix;
                if (!string.IsNullOrEmpty(prefix) && scope.Length > prefix.Length
                    && scope.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    // HUD / 数据链记录是刻意隔离的专用域，不能因为缺项就回落到
                    // 同名通用作用域（例如 BS:HUD 的 CLEAR 与本体 [HUD] 的 CLEAR 语义不同）。
                    if ((mod.HudScope != null && string.Equals(scope, mod.HudScope, StringComparison.OrdinalIgnoreCase))
                        || (mod.EventLogScope != null && string.Equals(scope, mod.EventLogScope, StringComparison.OrdinalIgnoreCase)))
                    {
                        return null;
                    }
                    return scope.Substring(prefix.Length);
                }
            }
            return null;
        }

        /// <summary>
        /// 大修 mod 的「前缀 + 递增数字」文本池槽位（如环形菜单的
        /// <c>BS:Label39</c>）对应的共享作用域（<c>BS:RadialLabel</c>）。
        ///
        /// <para><b>为什么槽位不能单独登记。</b>BS 的 <c>MenuTextPool</c> 按需创建
        /// <c>Label1…LabelN</c> 并循环复用：同一菜单文案这次落在 Label39，下次可能落在
        /// Label12。按槽位登记会随池的复用顺序不断漏译，且历史槽位里还留着旧译文，
        /// 改一处要同步十几份。这里在编号槽位精确查询未命中时回落到专用共享域；
        /// 精确槽位仍优先，便于过渡期保留临时覆盖。</para>
        ///
        /// <para>只认 <c>ScopePrefix + "Label" + 纯数字</c>，不碰带空格的
        /// <c>BS:Label 1</c> 等其它界面节点。</para>
        /// </summary>
        private static string SharedLabelScopeOf(string scope)
        {
            if (string.IsNullOrEmpty(scope) || !LargeMods.AnyActiveSharedLabelScope) return null;
            for (int i = 0; i < LargeMods.All.Length; i++)
            {
                LargeMod mod = LargeMods.All[i];
                if (!mod.Active) continue;
                if (string.IsNullOrEmpty(mod.SharedLabelScope) || string.IsNullOrEmpty(mod.ScopePrefix)) continue;
                string prefix = mod.ScopePrefix + "Label";
                if (scope.Length <= prefix.Length || !scope.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                bool digits = true;
                for (int j = prefix.Length; j < scope.Length; j++)
                {
                    if (scope[j] < '0' || scope[j] > '9') { digits = false; break; }
                }
                if (digits) return mod.SharedLabelScope;
            }
            return null;
        }

        /// <summary>
        /// 该作用域若是某个大修 mod 的「数据链记录」细分域，返回它的规范名；
        /// 否则返回 <c>null</c>。用于唯一前缀回落（只看这个细分域）。
        /// </summary>
        private static string EventLogScopeOf(string scope)
        {
            if (string.IsNullOrEmpty(scope) || !LargeMods.AnyActiveEventLogScope) return null;
            for (int i = 0; i < LargeMods.All.Length; i++)
            {
                LargeMod mod = LargeMods.All[i];
                if (!mod.Active) continue;
                if (mod.EventLogScope != null
                    && string.Equals(scope, mod.EventLogScope, StringComparison.OrdinalIgnoreCase))
                {
                    return mod.EventLogScope;
                }
            }
            return null;
        }

        /// <summary>
        /// 数据链记录逐字 wipe 的前缀回落。
        ///
        /// <para>BS 的 <c>EventParser</c> 把每个 span 按**字符前缀**逐帧交给 TMP
        /// （<c>LINEBREAKER</c> 依次是 <c>L</c>、<c>LI</c>、<c>LIN</c>…）。
        /// 完整键只在动画最后一帧才命中，所以直接拿前缀查表必然全 miss。
        /// 这里在长键上做字面前缀匹配，并按已显示的字符比例截取一段译文；
        /// 全部候选译文共有的前缀优先，以避免在歧义前缀上翻错。</para>
        ///
        /// <para>候选来源依次是 <c>BS:EvtLog</c> 自己的表、父域（HUD 词）、
        /// 以及通用表中的短标签（单位名只在通用表里的情况，如 <c>VT-7 Vagrant</c>）。
        /// 只调用在数据链域，且只处理 2 字符以上的前缀，避免把普通 UI 的短文本
        /// 当作动画前缀。</para>
        /// </summary>
        private bool TryEventLogPrefix(string evtLogScope, string text, out string result)
        {
            result = null;
            string probe = KeyScrubber.Scrub(text).Trim();
            if (probe.Length < 2 || probe.Length > 80) return false;

            // 当前串若已经是通用表的完整键，交给常规全局精确查询 —— 不能被「它同时
            // 是某个更长键的前缀」抢走。例：事件类别词 KILL 是 HUD 里 KILLED 的前缀，
            // 但完整 KILL 的正确译文是「击杀」，不是「已击」。
            string globalExact;
            if (_global.TryGetValue(probe, out globalExact)
                && !string.Equals(globalExact, probe, StringComparison.OrdinalIgnoreCase))
                return false;

            List<KeyValuePair<string, string>> candidates = new List<KeyValuePair<string, string>>();
            Dictionary<string, string> dict;
            if (_scoped.TryGetValue(evtLogScope, out dict))
                AddPrefixCandidates(dict, probe, candidates);

            if (candidates.Count == 0)
            {
                string parent = ParentScopeOf(evtLogScope);
                if (parent != null && _scoped.TryGetValue(parent, out dict))
                    AddPrefixCandidates(dict, probe, candidates);
            }

            if (candidates.Count == 0)
                AddGlobalPrefixCandidates(probe, candidates);

            if (candidates.Count == 0) return false;

            // 最短候选决定「预计完整键长」，也避免长句键（如 "LINEBREAKER..." 后面
            // 很长的单位全名）把前缀的译文进度拉得过慢。
            KeyValuePair<string, string> best = candidates[0];
            for (int i = 1; i < candidates.Count; i++)
                if (candidates[i].Key.Length < best.Key.Length) best = candidates[i];

            string common = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                string visible = candidates[i].Value.TrimEnd();
                if (visible.Length == 0) return false;
                if (common == null) { common = visible; continue; }
                int n = 0, limit = Math.Min(common.Length, visible.Length);
                while (n < limit && common[n] == visible[n]) n++;
                if (n == 0) { common = string.Empty; break; }
                if (n < common.Length) common = common.Substring(0, n);
            }

            // 多个候选若共享一段译文前缀，就先只显示共有的部分，等歧义消失再扩展；
            // 若前缀毫无共识（如 DE 之于 destroyed/demolished），用最短候选作一次猜测，
            // 只在最初 1–2 个字符的动画帧里出现，随后会被更长的前缀纠正。
            string bestVisible = best.Value.TrimEnd();
            string target = !string.IsNullOrEmpty(common) ? common : bestVisible;
            int need = (int)Math.Ceiling(probe.Length * (double)target.Length / Math.Max(1, best.Key.Length));
            if (need < 1) need = 1;

            if (need >= target.Length)
            {
                // 完整译文优先（动词条目尾部的全角空格是排版垫片，不能丢）。
                result = (!string.IsNullOrEmpty(common) && common.Length < bestVisible.Length)
                    ? common
                    : best.Value;
                return true;
            }
            result = target.Substring(0, need);
            return true;
        }

        private static bool EventPrefixValueAllowed(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '<' || c == '>' || c == '\u0001' || c == '{' || c == '}' || c == '\r' || c == '\n')
                    return false;
            }
            return true;
        }

        private static void AddPrefixCandidates(
            Dictionary<string, string> dict, string probe, List<KeyValuePair<string, string>> into)
        {
            foreach (KeyValuePair<string, string> kv in dict)
            {
                string key = kv.Key;
                if (key.Length <= probe.Length) continue;
                if (key.Length > 80) continue;
                if (string.Compare(key, 0, probe, 0, probe.Length, StringComparison.OrdinalIgnoreCase) != 0)
                    continue;
                if (!EventPrefixValueAllowed(kv.Value)) continue;
                into.Add(kv);
            }
        }

        private void AddGlobalPrefixCandidates(string probe, List<KeyValuePair<string, string>> into)
        {
            if (_globalEventPrefix == null) BuildGlobalEventPrefixIndex();
            List<KeyValuePair<string, string>> bucket;
            string head = probe.Substring(0, 2).ToUpperInvariant();
            if (!_globalEventPrefix.TryGetValue(head, out bucket)) return;
            for (int i = 0; i < bucket.Count; i++)
            {
                KeyValuePair<string, string> kv = bucket[i];
                if (kv.Key.Length <= probe.Length) continue;
                if (string.Compare(kv.Key, 0, probe, 0, probe.Length, StringComparison.OrdinalIgnoreCase) != 0)
                    continue;
                into.Add(kv);
            }
        }

        /// <summary>
        /// 给逐字动画的候选建立首两字符索引。只收「像标签/短句」的键
        /// （≤60 字符、≤8 个词、无模板占位与换行）；单位名、动词完全够用，
        /// 同时排除长描述，免得候选和误配爆炸。
        /// </summary>
        private void BuildGlobalEventPrefixIndex()
        {
            var index = new Dictionary<string, List<KeyValuePair<string, string>>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> kv in _global)
            {
                string key = kv.Key;
                if (key.Length < 3 || key.Length > 60) continue;
                if (key[0] == '[' || key[0] == '~' || key[0] == '>' || key[0] == '<' || key[0] == '=') continue;
                if (key.IndexOf('{') >= 0 || key.IndexOf('}') >= 0 || key.IndexOf('\n') >= 0 || key.IndexOf('\r') >= 0)
                    continue;
                int spaces = 0;
                for (int i = 0; i < key.Length; i++) if (key[i] == ' ') spaces++;
                if (spaces > 7) continue;
                if (!EventPrefixValueAllowed(kv.Value)) continue;

                string head = key.Substring(0, 2).ToUpperInvariant();
                List<KeyValuePair<string, string>> bucket;
                if (!index.TryGetValue(head, out bucket))
                {
                    bucket = new List<KeyValuePair<string, string>>(8);
                    index[head] = bucket;
                }
                bucket.Add(kv);
            }
            _globalEventPrefix = index;
        }

        internal string LookupScoped(string scope, string text)
        {
            // 「作用域查询」段（性能探针，默认关）。这是本文件被调用最频繁的方法之一，
            // 单次成本很低，所以判读时以探针给出的**次数**为主、毫秒数为辅。
            long probe = Diagnostics.PerfProbe.Begin();
            try
            {
                if (string.IsNullOrEmpty(scope) || string.IsNullOrEmpty(text)) return null;

                Dictionary<string, string> dict;
                if (_scoped.TryGetValue(scope, out dict))
                {
                    string hit;
                    if (dict.TryGetValue(text, out hit)) return hit;

                    string cleaned = KeyScrubber.Scrub(text).Trim();
                    if (cleaned.Length > 0 && dict.TryGetValue(cleaned, out hit)) return hit;
                }

                // 环形菜单等 LabelN 槽位：精确槽位没登记时，回落到环形菜单专用共享域。
                // 槽位编号随对象池复用漂移，共享域才能覆盖全部槽位与后续新增标签。
                string sharedLabelScope = SharedLabelScopeOf(scope);
                if (sharedLabelScope != null && _scoped.TryGetValue(sharedLabelScope, out dict))
                {
                    string hit;
                    if (dict.TryGetValue(text, out hit)) return hit;

                    string cleaned = KeyScrubber.Scrub(text).Trim();
                    if (cleaned.Length > 0 && dict.TryGetValue(cleaned, out hit)) return hit;
                }

                // 子域回落父域：mod HUD 里「数据链记录」那一个面板单独成域（BS:EvtLog），
                // 只用来登记「这些名字保持英文」；它的类别词（INTCP/DEMO/CRASH…）、
                // 动词、表头仍然登记在父域 BS:HUD 里。不回落的话，切域当天这些词
                // 就全变回英文（2026-10-30 实机：01:26 CRASH / 01:33 DEMO）。
                string parent = ParentScopeOf(scope);
                if (parent != null && _scoped.TryGetValue(parent, out dict))
                {
                    string hit;
                    if (dict.TryGetValue(text, out hit)) return hit;

                    string cleaned = KeyScrubber.Scrub(text).Trim();
                    if (cleaned.Length > 0 && dict.TryGetValue(cleaned, out hit)) return hit;
                }

                // 大修 mod 细分域的「逐字 wipe 前缀」与 Fit 截断名。
                // EventParser 把每个 span 按字符前缀逐帧送进 TMP；完整键只在最后一帧命中。
                // 具体按比例截取与候选优先级见 TryEventLogPrefix。
                string evtLogScope = EventLogScopeOf(scope);
                if (evtLogScope != null)
                {
                    string prefixHit;
                    if (TryEventLogPrefix(evtLogScope, text, out prefixHit)) return prefixHit;
                }

                // 大修 mod 新作用域的旧通用作用域兜底：新 [BS:Label] 优先，缺项时再看
                // 旧 [Label]（0.3.0.1 前未识别到 BS 根时登记的译文）。只认精确与去空白键。
                string legacyScope = LegacyScopeOf(scope);
                if (legacyScope != null && _scoped.TryGetValue(legacyScope, out dict))
                {
                    string hit;
                    if (dict.TryGetValue(text, out hit)) return hit;

                    string cleaned = KeyScrubber.Scrub(text).Trim();
                    if (cleaned.Length > 0 && dict.TryGetValue(cleaned, out hit)) return hit;
                }

                // 主表里的 [Scope]原文 形态。载入期已证明通用表里不会有这类键
                // （见 _globalHasBracketKeys），所以这里默认整段跳过 ——
                // 省掉每次未命中的两次拼接与两次忽略大小写哈希。
                if (!_globalHasBracketKeys) return null;
                string scopedKey = "[" + scope + "]" + text;
                string value;
                if (_global.TryGetValue(scopedKey, out value)) return value;

                string clean = KeyScrubber.Scrub(text).Trim();
                if (clean.Length > 0 && _global.TryGetValue("[" + scope + "]" + clean, out value))
                {
                    return value;
                }
                return null;
            }
            finally
            {
                Diagnostics.PerfProbe.End(Diagnostics.PerfProbe.Seg.Scoped, probe);
            }
        }

        /// <summary>
        /// 串尾是否落在一条「短后缀片段」上（见 <see cref="_shortSuffixes"/>）。
        /// 读数早退用它决定要不要放行 —— 放过的是数据侧显式登记过的单位词。
        /// </summary>
        internal bool EndsWithShortSuffix(string text)
        {
            for (int i = 0; i < _shortSuffixes.Count; i++)
            {
                string k = _shortSuffixes[i];
                if (text.Length < k.Length) continue;
                if (string.CompareOrdinal(text, text.Length - k.Length, k, 0, k.Length) == 0) return true;
            }
            return false;
        }

        /// <summary>该作用域是否被声明为强制作用域（只走本作用域词条 + 全局精确，不做模糊匹配）。</summary>
        internal bool IsForceScoped(string scope)
        {
            return !string.IsNullOrEmpty(scope) && _forceScoped.Contains(scope);
        }

        /// <summary>
        /// 整段模板查询。<paramref name="text"/> 会先归一化；
        /// 短于最短模板键长的文本直接判否（门禁）。
        ///
        /// <para><b>三步</b>：先逐字符精确匹配；失配则退到<b>去标签指纹</b>匹配 ——
        /// 教程弹窗的 <c>&lt;bind=X&gt;</c> 会被游戏在写入控件前解析成字形 / 文本 / 空，
        /// 标签个数因此与词表键不一致。没有这一步的话，那类卡片会整行停留在英文，
        /// 而且日志干净、只留一条漏译记录（查不出来源）。
        /// 再失配则退到<b>参数化模板</b>（键含 <c>{#}</c>，见 <see cref="AddParamTemplate"/>）。</para>
        /// </summary>
        internal bool TryGetTemplate(string text, out string value)
        {
            bool wildcard;
            return TryGetTemplate(text, out value, out wildcard);
        }

        /// <summary>
        /// 同上，另外告诉调用方命中是不是来自**文本通配模板**。
        ///
        /// <para>区分的原因：通配模板是「按句型的猜测」，而整串精确词条是「确知」。
        /// 一条长句里恰好含 <c>destroyed</c> 时，<c>~{*} destroyed {*}</c> 会抢在
        /// 整串词条之前把句子拆成两半填进去 —— 调用方拿到 <c>wildcard=true</c> 后
        /// 应先用精确词条试一次，成功就以精确词条为准。</para>
        /// </summary>
        internal bool TryGetTemplate(string text, out string value, out bool wildcard)
        {
            // 「模板」段（性能探针，默认关）：整段套计时，多条提前返回路径都由 finally 收口。
            long probe = Diagnostics.PerfProbe.Begin();
            try
            {
                value = null;
                wildcard = false;
                if (string.IsNullOrEmpty(text)) return false;
                if (_templates.Count == 0 && _paramTemplates.Count == 0) return false;
                if (text.Length < _minTemplateKeyLength) return false;

                string canonical = TextCanonicalizer.Canonicalize(text);
                if (canonical.Length < _minTemplateKeyLength) return false;
                if (_templates.TryGetValue(canonical, out value) && value != null) return true;

                // ---- 回落一：去标签指纹
                if (_templateFingerprints.Count > 0)
                {
                    string fingerprint = TextCanonicalizer.Fingerprint(canonical);
                    if (fingerprint.Length >= TextCanonicalizer.MinFingerprintLength
                        && _templateFingerprints.TryGetValue(fingerprint, out value)
                        && value != null)
                    {
                        TemplateFingerprintHits++;
                        return true;
                    }
                }

                // ---- 回落二：文本通配模板（{*} = 任意一段文本）。命中即回填成最终译文。
                if (_wildTemplateCount > 0)
                {
                    string expandedWild = MatchWildTemplates(canonical);
                    if (expandedWild != null)
                    {
                        WildTemplateHits++;
                        value = expandedWild;
                        wildcard = true;
                        return true;
                    }
                }

                // ---- 回落三：参数化模板（{#} = 一段数字）。命中即展开成最终译文。
                if (_paramTemplates.Count > 0)
                {
                    string expanded = MatchParamTemplates(canonical);
                    if (expanded != null)
                    {
                        ParamTemplateHits++;
                        value = expanded;
                        return true;
                    }
                }

                value = null;
                return false;
            }
            finally
            {
                Diagnostics.PerfProbe.End(Diagnostics.PerfProbe.Seg.Template, probe);
            }
        }

        /// <summary>
        /// 参数化模板的占位标记（<c>{#}</c>）：键里表示「这里是一段**变化**的数字」，
        /// 译文里表示「把命中的数字原样填回来」。
        ///
        /// <para>动机：游戏会把运行期数字直接格式化进文本再写控件
        /// （如 <c>Requisition\n via Rank ({0})</c> → <c>…(2)</c>），
        /// 数字逐机不同 ⇒ 精确键与去标签指纹都命不中，而多行文本又被逐行切分，
        /// 换行拆不掉 —— 表现就是按钮文字两行、溢出边框。
        /// 参数化模板在多行切分**之前**的模板路径整串命中，译文写成一行即可合并换行。</para>
        ///
        /// <para><b>约束（加载时校验，违反即丢弃该键）</b>：固定段不得以数字**开头**
        /// —— 否则前一个 <c>{#}</c> 贪婪吃位后会失配；<c>{#}</c> 至少匹配一位数字。</para>
        /// </summary>
        internal const string ParamMarker = "{#}";

        /// <summary>
        /// 文本通配占位符：键里的 <c>{*}</c> 表示「这里是一段**任意文本**」，
        /// 译文里用 <c>{0}</c> <c>{1}</c> … 按出现顺序回填。
        /// 与 <see cref="ParamMarker"/>（只吃数字）互补，见 <see cref="AddWildTemplate"/>。
        /// </summary>
        internal const string WildMarker = "{*}";

        /// <summary>键按 1 位数字展开后的最短可能长度（供模板路径的门禁）。</summary>
        private static int ParamMinLength(string canonical)
        {
            return canonical.Length
                   - (Occurrences(canonical, ParamMarker) * (ParamMarker.Length - 1));
        }

        /// <summary>
        /// 注册一条参数化模板。<paramref name="canonical"/> 是**已归一化**的键（含 <c>{#}</c>），
        /// <paramref name="value"/> 是译文（也可含 <c>{#}</c>，命中后按顺序回填数字；
        /// 若还含标签占位符，会在 <see cref="TextCanonicalizer.ExpandTemplate"/> 里照常回填标签）。
        /// </summary>
        private void AddParamTemplate(string canonical, string value)
        {
            string[] segments = canonical.Split(new[] { ParamMarker }, StringSplitOptions.None);
            if (segments.Length < 2) return;                 // 没有 {#}，不该走到这

            // 固定段不得以数字开头：前一个 {#} 贪婪吃完数字后，剩余数字会被误判进固定段。
            // （首段允许任意，因为 {#} 前没有贪婪问题；尾段同理只看开头。）
            for (int i = 1; i < segments.Length; i++)
            {
                if (segments[i].Length > 0 && IsAsciiDigit(segments[i][0])) return;
            }

            var pt = new ParamTemplate(segments, value, ParamMinLength(canonical), _paramTemplates.Count);
            _paramTemplates.Add(pt);
            if (segments[0].Length == 0)
            {
                _paramHeadless.Add(pt);
            }
            else
            {
                char first = segments[0][0];
                List<ParamTemplate> bucket;
                if (!_paramByFirstChar.TryGetValue(first, out bucket))
                {
                    bucket = new List<ParamTemplate>();
                    _paramByFirstChar[first] = bucket;
                }
                bucket.Add(pt);
            }
        }

        /// <summary>
        /// 注册一条文本通配模板。键形如 <c>Operation {*}. Phase is now {*}.</c>，
        /// 译文用 <c>{0}</c>/<c>{1}</c> 回填。
        ///
        /// <para><b>加载期校验（不合法直接丢弃，宁可漏翻也不翻错）</b>：</para>
        /// <list type="bullet">
        /// <item>必须至少一个 <c>{*}</c>；</item>
        /// <item>每个 <c>{*}</c> 至少吃 1 个字符，所以 <c>MinLength = 固定段总长 + 通配个数</c>；</item>
        /// <item>译文必须逐个引用 <c>{0}</c>…<c>{n-1}</c> —— 少引用就意味着把运行时值丢了，
        /// 那种「半句中文 + 少了主角」的译文比不翻更糟。</item>
        /// </list>
        /// </summary>
        private WildTemplate AddWildTemplate(string canonical, string value)
        {
            string[] segments = canonical.Split(new[] { WildMarker }, StringSplitOptions.None);
            if (segments.Length < 2) return null;

            int captures = segments.Length - 1;
            for (int i = 0; i < captures; i++)
            {
                if (!value.Contains("{" + i + "}")) return null;   // 漏引用运行时值
            }

            var wt = new WildTemplate(segments, value);
            wt.Owner = this;
            _wildTemplateCount++;

            string head = segments[0];
            if (head.Length == 0)
            {
                wt.HeadlessOrder = _wildHeadlessSerial++;
                _wildHeadless.Add(wt);
                string tail = segments[segments.Length - 1];
                if (tail.Length > 0)
                {
                    char last = tail[tail.Length - 1];
                    List<WildTemplate> bucket;
                    if (!_wildHeadlessByLastChar.TryGetValue(last, out bucket))
                    {
                        bucket = new List<WildTemplate>();
                        _wildHeadlessByLastChar[last] = bucket;
                    }
                    bucket.Add(wt);
                }
                else
                {
                    _wildHeadlessNoTail.Add(wt);
                }
            }
            else
            {
                string key = head.Length > WildHeadLength ? head.Substring(0, WildHeadLength) : head;
                List<WildTemplate> list;
                if (!_wildByHead.TryGetValue(key, out list))
                {
                    list = new List<WildTemplate>(2);
                    _wildByHead[key] = list;
                    List<string> keys;
                    if (!_wildHeadKeysByFirstChar.TryGetValue(key[0], out keys))
                    {
                        keys = new List<string>();
                        _wildHeadKeysByFirstChar[key[0]] = keys;
                    }
                    keys.Add(key);
                }
                list.Add(wt);
            }
            return wt;
        }

        /// <summary>分桶用的首段前缀长度。4 个字符足够把 6 百多条台词摊薄，也不会漏掉短前缀的键。</summary>
        private const int WildHeadLength = 4;

        /// <summary>
        /// 通配模板能作用的文本最长长度。
        ///
        /// <para><b>为什么需要上限。</b>通配模板服务的是**战报短行**
        /// （<c>甲 destroyed 乙</c>，mod 截断后不超过 55 字符）。而单位描述是
        /// 200 字符上下的整段话，里面可能恰好含 <c>destroyed</c>：
        /// <c>~{*} destroyed {*}</c> 于是把整段按 <c>{0} 摧毁了 {1}</c> 展开，
        /// 得到「…the repair and reconstruction of 摧毁了 hangars, helipads and vehicle depots.」
        /// 这种夹生句 —— 而且它**先于整串精确词条执行**，把本该命中的整段译文也挡掉了
        /// （2026-10-30 实机：M12 折叠刀描述）。</para>
        ///
        /// <para>180 是「战报行上限 55 / 一般 UI 句子 &lt; 120」与「描述段落 &gt; 200」之间的空档。</para>
        /// </summary>
        private const int MaxWildcardSubjectLength = 180;

        private string MatchWildTemplates(string canonical)
        {
            // 长文本不是通配模板的适用对象（见 MaxWildcardSubjectLength）。
            if (canonical.Length > MaxWildcardSubjectLength) return null;

            // ★ 顺序：**先查有固定前缀的**，再查首段为空的兜底。
            //   反过来的话，`~{*}. Phase is now {*}.` 会把
            //   「Operation Maris Airport. Phase is now AWAITING FORCES.」
            //   整句吃成「Maris Airport。当前阶段：…」，丢掉「行动」两个字（实测踩过）。
            List<string> headKeys;
            if (canonical.Length > 0
                && _wildHeadKeysByFirstChar.TryGetValue(canonical[0], out headKeys))
            {
                for (int k = 0; k < headKeys.Count; k++)
                {
                    string key = headKeys[k];
                    if (canonical.Length < key.Length
                        || !canonical.StartsWith(key, StringComparison.Ordinal)) continue;
                    List<WildTemplate> list = _wildByHead[key];
                    for (int i = 0; i < list.Count; i++)
                    {
                        string r = list[i].Match(canonical);
                        if (r != null) return r;
                    }
                }
            }

            // 首段为空的（键以 {*} 开头）按尾段最后一个字符分桶；固定尾段为空的另放。
            // 两路按原始注册顺序归并，保留旧实现的判定优先级，同时跳过不可能匹配的模板。
            List<WildTemplate> byLast = null;
            if (canonical.Length > 0) _wildHeadlessByLastChar.TryGetValue(canonical[canonical.Length - 1], out byLast);
            int bi = 0, ni = 0;
            int bn = byLast != null ? byLast.Count : 0;
            int nn = _wildHeadlessNoTail.Count;
            while (bi < bn || ni < nn)
            {
                WildTemplate wt;
                if (ni >= nn || (bi < bn && byLast[bi].HeadlessOrder < _wildHeadlessNoTail[ni].HeadlessOrder))
                    wt = byLast[bi++];
                else
                    wt = _wildHeadlessNoTail[ni++];
                string r = wt.Match(canonical);
                if (r != null) return r;
            }
            return null;
        }

        /// <summary>文本通配模板：固定段 + 每段之间一段任意文本。见 <see cref="AddWildTemplate"/>。</summary>
        private sealed class WildTemplate
        {
        internal readonly string[] Segments;
        internal readonly string Value;
        internal readonly int MinLength;
        /// <summary>首段为空模板的注册序号；用于尾字符分桶后仍按旧顺序归并。</summary>
        internal int HeadlessOrder = -1;

            /// <summary>
            /// 所属表。通配段译文钩子（<see cref="LocalizationTable.CaptureTranslator"/>）
            /// 是 <b>载入之后</b> 由 TextLocalizer 注入的，所以这里只能存表引用、
            /// 匹配时再取 —— 注册那一刻取的话永远是 null（踩过一次）。
            /// </summary>
            internal LocalizationTable Owner;

            internal WildTemplate(string[] segments, string value)
            {
                Segments = segments;
                Value = value;
                int fixedLen = 0;
                for (int i = 0; i < segments.Length; i++) fixedLen += segments[i].Length;
                MinLength = fixedLen + (segments.Length - 1);
            }

            internal string Match(string canonical)
            {
                int n = Segments.Length;
                if (canonical.Length < MinLength) return null;

                string head = Segments[0];
                if (head.Length > 0 && !canonical.StartsWith(head, StringComparison.Ordinal)) return null;

                string tail = Segments[n - 1];
                if (tail.Length > 0)
                {
                    if (canonical.Length - tail.Length < head.Length) return null;
                    if (string.CompareOrdinal(canonical, canonical.Length - tail.Length, tail, 0, tail.Length) != 0)
                        return null;
                }

                int pos = head.Length;
                int end = canonical.Length - tail.Length;
                if (end - pos < n - 1) return null;              // 每个通配至少 1 个字符

                string[] caps = new string[n - 1];
                for (int i = 1; i < n - 1; i++)
                {
                    string seg = Segments[i];
                    int at = seg.Length == 0 ? pos : canonical.IndexOf(seg, pos, end - pos, StringComparison.Ordinal);
                    if (at < 0) return null;
                    if (at <= pos) return null;                  // 通配段不能为空
                    caps[i - 1] = canonical.Substring(pos, at - pos);
                    pos = at + seg.Length;
                }
                if (end <= pos) return null;
                caps[n - 2] = canonical.Substring(pos, end - pos);

                // 通配段里出现换行说明匹配跨了行 —— 台词都是单行，跨行必有误。
                for (int i = 0; i < caps.Length; i++)
                {
                    if (caps[i].IndexOf('\n') >= 0 || caps[i].IndexOf('\r') >= 0) return null;
                }

                // 被动语态守卫（**所有**通配模板通用，不只裸二元）：
                // ① 捕获段以 be 动词收尾 —— "…factories are destroyed…" 被
                //    `{*} destroyed {*}` 吃成 {0}="…are"（victory 文本，2026-10-30 实机）；
                //    片段级通配放开后受害面更大：「X was TAKEN」会被 `~{*} TAKEN`
                //    吃成「X was 已被夺取」。
                // ② 捕获段以 "by " 开头 —— 主动句的施动者被当成了受动者。
                // 命中即放弃：主动语态的值模板套在被动句上必然支离破碎。
                for (int i = 0; i < caps.Length; i++)
                {
                    if (EndsWithBeVerb(caps[i]) || StartsWithBy(caps[i])) return null;
                }

                Func<string, string> tr = Owner != null ? Owner.CaptureTranslator : null;
                string result = Value;
                for (int i = 0; i < caps.Length; i++)
                {
                    string cap = caps[i];
                    if (tr != null) cap = TranslateCaptureKeepingTags(cap, tr);
                    result = result.Replace("{" + i + "}", cap);
                }
                return result;
            }

            /// <summary>
            /// 捕获段带富文本占位符时，只翻占位符之间的正文。
            ///
            /// <para><b>为什么必须做这一步。</b><see cref="TextCanonicalizer.Canonicalize"/>
            /// 把标签换成了 <see cref="TextCanonicalizer.TagPlaceholder"/>，捕获段因此长成
            /// 「占位符 + AFV8 Mobile Air Defense + 占位符」。
            /// 直接交给 <see cref="LocalizationTable.CaptureTranslator"/> 会整段 miss ——
            /// 词表里没有带占位符的键 —— 于是整句模板虽然命中，<b>被着色的那一段却原样保留英文</b>。</para>
            ///
            /// <para><b>实机症状（2026-10-30）。</b>原版战报
            /// <c>&lt;color=#F05&gt;AFV8 Mobile Air Defense&lt;/color&gt; intercepted &lt;color=#5CF&gt;AGM-48&lt;/color&gt;</c>
            /// 显示成「AFV8 Mobile Air Defense 拦截了 AGM-48」：动词是模板固定段、翻了；
            /// 两个单位名都是捕获段、没翻。带标签的整行之所以还能翻名字，是因为它走的是切片那条路
            /// （标签块分支），而模板这条路抢在切片**之前**，把整句吃掉了。</para>
            ///
            /// <para><b>占位符处理。</b>只认「前导 + 尾随」两组：颜色标签包住整段正文就是这种形状，
            /// 个数与顺序原样保留，<see cref="TextCanonicalizer.ExpandTemplate"/> 回填时才能对上原文标签。
            /// 正文**中间**还夹着占位符的（正文被标签切断）结构无法复原，原样返回 —— 宁可少翻一次，
            /// 也不要把标签顺序搞乱、把颜色糊到别的词上。</para>
            /// </summary>
            private static string TranslateCaptureKeepingTags(string cap, Func<string, string> tr)
            {
                const char Tag = TextCanonicalizer.TagPlaceholder;

                int lead = 0;
                while (lead < cap.Length && cap[lead] == Tag) lead++;
                int trail = 0;
                while (trail < cap.Length - lead && cap[cap.Length - 1 - trail] == Tag) trail++;

                string core = cap.Substring(lead, cap.Length - lead - trail);
                if (core.Length == 0) return cap;                       // 整段都是标签
                if (core.IndexOf(Tag) >= 0) return cap;                  // 正文中间还夹着标签

                string translated = tr(core);
                if (translated == core || translated.Length == 0) return cap;

                var sb = new System.Text.StringBuilder(translated.Length + lead + trail);
                sb.Append(Tag, lead);
                sb.Append(translated);
                sb.Append(Tag, trail);
                return sb.ToString();
            }

            /// <summary>{0} 是否以 be 动词收尾（被动语态的前半句）。
            /// 词表自带前导空格 —— 「factories are」的尾 4 字符就是「 are」，
            /// 前一个字符是主语的词尾字母，**不能**再要求空格。</summary>
            private static bool EndsWithBeVerb(string s)
            {
                for (int i = 0; i < beVerbs.Length; i++)
                {
                    string v = beVerbs[i];
                    if (s.Length < v.Length) continue;
                    if (string.Compare(s, s.Length - v.Length, v, 0, v.Length,
                                       StringComparison.OrdinalIgnoreCase) == 0) return true;
                }
                return false;
            }

            private static readonly string[] beVerbs = { " is", " are", " was", " were", " be", " been", " am",
                                                          " isn't", " aren't", " wasn't", " weren't" };

            private static bool StartsWithBy(string s)
            {
                if (s.Length < 3) return false;
                return (s[0] == 'b' || s[0] == 'B')
                    && (s[1] == 'y' || s[1] == 'Y')
                    && s[2] == ' ';
            }
        }

        private string MatchParamTemplates(string canonical)
        {
            if (canonical.Length == 0) return null;

            List<ParamTemplate> direct;
            _paramByFirstChar.TryGetValue(canonical[0], out direct);
            List<ParamTemplate> headless = IsAsciiDigit(canonical[0]) ? _paramHeadless : null;
            int nd = direct != null ? direct.Count : 0;
            int nh = headless != null ? headless.Count : 0;
            if (nd == 0 && nh == 0) return null;

            int i = 0, j = 0;
            while (i < nd || j < nh)
            {
                ParamTemplate pt;
                if (j >= nh || (i < nd && direct[i].Order < headless[j].Order))
                    pt = direct[i++];
                else
                    pt = headless[j++];
                if (canonical.Length < pt.MinLength) continue;
                string expanded = pt.Match(canonical);
                if (expanded != null) return expanded;
            }
            return null;
        }

        private static bool IsAsciiDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        private static int Occurrences(string s, string marker)
        {
            int n = 0, at = 0;
            while ((at = s.IndexOf(marker, at, StringComparison.Ordinal)) >= 0)
            {
                n++;
                at += marker.Length;
            }
            return n;
        }

        /// <summary>参数化模板：固定段 + 数字位。见 <see cref="AddParamTemplate"/>。</summary>
        private sealed class ParamTemplate
        {
            /// <summary><c>{#}</c> 之间的固定段。段数 = 数字位数 + 1；首尾段可能为空串。</summary>
            internal readonly string[] Segments;
            internal readonly string Value;
            internal readonly int MinLength;
            /// <summary>注册序号；分桶后按它与无首段桶归并，保持旧版「首个命中」顺序。</summary>
            internal readonly int Order;

            internal ParamTemplate(string[] segments, string value, int minLength, int order)
            {
                Segments = segments;
                Value = value;
                MinLength = minLength;
                Order = order;
            }

            /// <summary>
            /// 整串匹配：<c>{#}</c> 至少吃一位数字（贪婪），固定段逐字符对齐，
            /// 末尾要求**整串消耗完**（防前缀撞车）。命中返回把数字回填后的译文。
            /// </summary>
            internal string Match(string canonical)
            {
                // 第一遍只验证、不分配：绝大多数候选在首段/数字处就失败，
                // 旧实现每次候选都 new 一个 List<string> 与一份数字数组。
                int pos = 0;
                int n = Segments.Length;
                for (int s = 0; s < n; s++)
                {
                    if (s > 0)
                    {
                        int start = pos;
                        while (pos < canonical.Length && IsAsciiDigit(canonical[pos])) pos++;
                        if (pos == start) return null;       // {#} 至少一位数字
                    }

                    string seg = Segments[s];
                    if (seg.Length == 0) continue;
                    if (pos + seg.Length > canonical.Length
                        || string.CompareOrdinal(canonical, pos, seg, 0, seg.Length) != 0)
                    {
                        return null;
                    }
                    pos += seg.Length;
                }

                if (pos != canonical.Length) return null;    // 只匹配了前缀 ⇒ 不算

                string value = Value;
                if (value.IndexOf(ParamMarker, StringComparison.Ordinal) < 0) return value;

                // 已确认整串命中：再走一遍取数字（仅命中时分配数字列表）。
                var numbers = new List<string>(n - 1);
                pos = 0;
                for (int s = 0; s < n; s++)
                {
                    if (s > 0)
                    {
                        int start = pos;
                        while (pos < canonical.Length && IsAsciiDigit(canonical[pos])) pos++;
                        numbers.Add(canonical.Substring(start, pos - start));
                    }
                    pos += Segments[s].Length;
                }

                // 回填：译文里的 {#} 按顺序替换成捕获的数字。
                var sb = new System.Text.StringBuilder(value.Length + 8);
                int from = 0, idx = 0;
                int at;
                while ((at = value.IndexOf(ParamMarker, from, StringComparison.Ordinal)) >= 0)
                {
                    sb.Append(value, from, at - from);
                    sb.Append(idx < numbers.Count ? numbers[idx] : string.Empty);
                    idx++;
                    from = at + ParamMarker.Length;
                }
                sb.Append(value, from, value.Length - from);
                return sb.ToString();
            }
        }

        /// <summary>指纹回落实际命中次数（诊断用；仅在回落时累加）。</summary>
        internal int TemplateFingerprintHits;

        /// <summary>禁用翻译时用：把已显示的中文反查回原文。</summary>
        internal bool TryReverse(string plainChinese, out string original)
        {
            return _reverse.TryGetValue(plainChinese, out original);
        }

        private static class JsonFile
        {
            /// <summary>
            /// 读取并反序列化一个 JSON 文件。文件缺失 / 内容为空 / 解析失败时返回 null（并告警），
            /// 调用方据此判定「这份数据没载入」。
            /// </summary>
            internal static T Read<T>(string path) where T : class
            {
                try
                {
                    if (!File.Exists(path)) return null;
                    string json = File.ReadAllText(path);
                    if (string.IsNullOrWhiteSpace(json)) return null;
                    return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(json);
                }
                catch (Exception ex)
                {
                    Diagnostics.Log.Warn("词表文件读取失败 " + Path.GetFileName(path) + "：" + ex.Message);
                    return null;
                }
            }
        }
    }
}
