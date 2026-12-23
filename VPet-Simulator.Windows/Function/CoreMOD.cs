using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using VPet_Simulator.Unified.Interface;
using System.Security.Cryptography.X509Certificates;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows
{
    internal class CoreMOD : IModInfo
    {
        /// <summary>
        /// 首次发现时自动启用的内置 MOD 名称
        /// </summary>
        public static readonly string[] OnModDefList = ["PCat", "TravelPet"];

        public static HashSet<string> LoadedDLL { get; } = new HashSet<string>()
        {
            "Panuon.WPF.dll","steam_api.dll","Panuon.WPF.UI.dll","steam_api64.dll",
            "LinePutScript.dll","Facepunch.Steamworks.Win32.dll", "Facepunch.Steamworks.Win64.dll",
            "VPet-Simulator.Unified.dll","VPet-Simulator.Core.dll","VPet-Simulator.Windows.Interface.dll","LinePutScript.Localization.WPF.dll",
            "NAudio.Asio.dll", "libSkiaSharp.dll","NAudio.Core.dll","NAudio.dll", "SkiaSharp.dll","NAudio.Midi.dll",
            "NAudio.Wasapi.dll","NAudio.WinForms.dll", "NAudio.WinMM.dll", "WpfAnimatedGif.dll"
        };
        public static Dictionary<string, (Type Type, string Hash)> LoadPlug { get; } = new(StringComparer.OrdinalIgnoreCase);
        public static string? NowLoading = null;
        public string Name { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        /// <summary>
        /// 如果是上传至Steam,则为SteamUserID
        /// </summary>
        public long AuthorID { get; set; } = 0;
        /// <summary>
        /// 上传至Steam的ItemID
        /// </summary>
        public ulong ItemID { get; set; } = 0;
        /// <summary>
        /// Steam 工坊查询返回的作者 ID，仅在当前进程中使用，不写入 MOD 文件。
        /// </summary>
        public long sAuthorID { get; set; }
        /// <summary>
        /// Steam 工坊查询返回的作品 ID，仅在当前进程中使用，不写入 MOD 文件。
        /// </summary>
        public long sItemID { get; set; }
        public string Intro { get; set; } = string.Empty;
        public DirectoryInfo Path { get; set; } = null!;
        public int GameVer { get; set; }
        public int Ver { get; set; }
        public HashSet<string> Tag { get; set; } = new HashSet<string>();
        public bool SuccessLoad = true;
        public WorkshopProbablyCheck.PluginScanResult? PluginScan;
        public DateTime CacheDate;
        public string ErrorMessage = string.Empty;
        public static string INTtoVER(int ver) => ver < 10000 ? $"{ver / 100}.{ver % 100:00}" : $"{ver / 10000}.{ver % 10000 / 100}.{ver % 100:00}";
        public static void LoadImage(MainWindow mw, DirectoryInfo di, string pre = "")
        {
            //加载其他放在文件夹的图片
            foreach (FileInfo fi in di.EnumerateFiles("*.png"))
            {
                mw.ImageSources.AddSource(pre + fi.Name.ToLowerInvariant().Substring(0, fi.Name.Length - 4), fi.FullName);
            }
            //加载其他放在文件夹中文件夹的图片
            foreach (DirectoryInfo fordi in di.EnumerateDirectories())
            {
                LoadImage(mw, fordi, pre + fordi.Name + "_");
            }
            //加载标志好的图片和图片设置
            foreach (FileInfo fi in di.EnumerateFiles("*.lps"))
            {
                var tmp = new LpsDocument(File.ReadAllText(fi.FullName));
                if (fi.Name.ToLowerInvariant().StartsWith("set_"))
                    foreach (var line in tmp)
                        mw.ImageSources.ImageSetting.AddorReplaceLine(line);
                else
                    mw.ImageSources.AddImages(tmp, di.FullName);
            }
        }
        public static void LoadFile(MainWindow mw, DirectoryInfo di, string pre = "")
        {
            //加载其他放在文件夹的文件
            foreach (FileInfo fi in di.EnumerateFiles())
            {
                mw.FileSources.AddSource(pre + fi.Name, fi.FullName);
            }
            //加载其他放在文件夹中文件夹的文件
            foreach (DirectoryInfo fordi in di.EnumerateDirectories())
            {
                LoadFile(mw, fordi, pre + fordi.Name + "_");
            }
        }
        private void CreatePlugin(Type entry, MainWindow mw)
        {
            if (entry.BaseType == typeof(UnifiedPlugin))
                UnifiedPluginHost.Create(mw, this, entry);
            else
                mw.Plugins.Add((MainPlugin)Activator.CreateInstance(entry, mw)!);
        }

        public CoreMOD(DirectoryInfo directory, MainWindow mw, long steamItemId = 0, long steamAuthorId = 0)
        {
#if !DEBUG
            try
            {
#endif
            Path = directory;
            sItemID = steamItemId;
            sAuthorID = steamAuthorId;
            LpsDocument modlps = new LpsDocument(File.ReadAllText(directory.FullName + @"\info.lps"));
            Name = modlps.FindLine("vupmod")!.Info;
            NowLoading = Name;
            Intro = modlps.FindLine("intro")!.Info;
            GameVer = modlps.FindSub("gamever")!.InfoToInt;
            Ver = modlps.FindSub("ver")!.InfoToInt;
            Author = modlps.FindSub("author")!.Info.Split('[').First();
            if (modlps.FindLine("authorid") != null)
                AuthorID = modlps.FindLine("authorid")!.InfoToInt64;
            else
                AuthorID = 0;
            if (modlps.FindLine("itemid") != null)
                ItemID = Convert.ToUInt64(modlps.FindLine("itemid")!.info);
            else
                ItemID = 0;
            CacheDate = modlps.GetDateTime("cachedate", DateTime.MinValue);
            foreach (var skip in modlps["dllskip"])
            {
                LoadedDLL.Add(skip.Name);
            }
            if (CacheDate > DateTime.Now)
            {//去掉不合理的清理缓存日期
                CacheDate = DateTime.MinValue;
            }

            //MOD未加载时支持翻译
            foreach (var line in modlps.FindAllLine("lang"))
            {
                List<ILine> ls = new List<ILine>();
                foreach (var sub in line)
                {
                    ls.Add(new Line(sub.Name, sub.info));
                }
                LocalizeCore.AddCulture(line.info, ls);
            }

            if (mw.CoreMODs.FirstOrDefault(x => x.Name == Name) != null)
            {
                Name += $"({"MOD名称重复".Translate()})";
                ErrorMessage = "MOD名称重复".Translate();
                return;
            }

            if (steamItemId == -2 && OnModDefList.Contains(Name))
            {
                var initialized = mw.Set.FindorAddLine("defaultmodinitialized");
                string key = Name.ToLowerInvariant();
                if (!initialized.Contains(key))
                {
                    mw.Set.OnMod(Name);
                    initialized.Add(new Sub(key));
                }
            }

            if (!IsOnMOD(mw))
            {
                Tag.Add("该模组已停用");
                foreach (DirectoryInfo di in Path.EnumerateDirectories())
                    Tag.Add(di.Name.ToLowerInvariant());
                return;
            }

            List<string>? missingAll = null, missingAny = null;
            bool IsDepLoaded(string dep) => mw.CoreMODs.Any(m =>
                string.Equals(m.Name, dep, StringComparison.OrdinalIgnoreCase) && m.IsOnMOD(mw) && m.SuccessLoad);
            foreach (var line in modlps)
            {
                string key = (line.Name ?? "").Trim().ToLowerInvariant();
                if (key is "require" or "must" or "mustand")
                {
                    foreach (string dep in ReadModLineValues(line))
                        if (!IsDepLoaded(dep))
                            (missingAll ??= []).Add(dep);
                }
                else if (key is "require_any" or "mustor")
                {
                    var group = ReadModLineValues(line).ToList();
                    if (group.Count > 0 && !group.Any(IsDepLoaded))
                        (missingAny ??= []).Add("需要启用以下任一前置模组：{0}".Translate(string.Join(" / ", group)));
                }
            }
            if (missingAll != null || missingAny != null)
            {
                SuccessLoad = false;
                Tag.Add("缺少前置模组");
                if (missingAll != null)
                    (missingAny ??= []).Insert(0, "缺少必需前置模组：{0}".Translate(string.Join(", ", missingAll)));
                ErrorMessage = string.Join("\n", missingAny!);
                foreach (DirectoryInfo di in Path.EnumerateDirectories())
                    Tag.Add(di.Name.ToLowerInvariant());
                return;
            }

            foreach (DirectoryInfo di in Path.EnumerateDirectories())
            {
                switch (di.Name.ToLowerInvariant())
                {
                    case "theme":
                        Tag.Add("theme");
                        if (Directory.Exists(di.FullName + @"\fonts"))
                            foreach (var str in Directory.EnumerateFiles(di.FullName + @"\fonts", "*.ttf"))
                            {
                                mw.Fonts.Add(new IFont(new FileInfo(str)));
                            }

                        foreach (FileInfo fi in di.EnumerateFiles("*.lps"))
                        {
                            var tmp = new Theme(new LpsDocument(File.ReadAllText(fi.FullName)));
                            var oldtheme = mw.Themes.Find(x => x.xName == tmp.xName);
                            if (oldtheme != null)
                                mw.Themes.Remove(oldtheme);
                            mw.Themes.Add(tmp);
                            //加载图片包
                            DirectoryInfo tmpdi = new DirectoryInfo(di.FullName + '\\' + tmp.Image);
                            if (tmpdi.Exists)
                            {
                                foreach (FileInfo tmpfi in tmpdi.EnumerateFiles("*.png"))
                                {
                                    tmp.Images.AddSource(tmpfi.Name.ToLowerInvariant().Substring(0, tmpfi.Name.Length - 4), tmpfi.FullName);
                                }
                                foreach (DirectoryInfo fordi in tmpdi.EnumerateDirectories())
                                {
                                    foreach (FileInfo tmpfi in fordi.EnumerateFiles("*.png"))
                                    {
                                        tmp.Images.AddSource(fordi.Name + '_' + tmpfi.Name.ToLowerInvariant().Substring(0, tmpfi.Name.Length - 4), tmpfi.FullName);
                                    }
                                }
                            }
                        }
                        break;
                    case "pet":
                        //宠物模型                           
                        foreach (FileInfo fi in di.EnumerateFiles("*.lps"))
                        {
                            LpsDocument lps = new LpsDocument(File.ReadAllText(fi.FullName));
                            if (lps.First()!.Name.ToLowerInvariant() == "pet")
                            {
                                var name = lps.First()!.Info;
                                if (name == "默认虚拟桌宠")
                                    name = "vup";//旧版本名称兼容

                                var p = mw.Pets.FirstOrDefault(x => x.Name == name);
                                if (p == null)
                                {
                                    Tag.Add("pet");
                                    p = new PetLoader(lps, di);
                                    if (p.Config.Works.Count > 0)
                                        Tag.Add("work");
                                    mw.Pets.Add(p);
                                }
                                else
                                {
                                    if (lps.FindAllLine("work").Length >= 0)
                                    {
                                        Tag.Add("work");
                                    }
                                    var dis = new DirectoryInfo(di.FullName + "\\" + lps.First()!["path"].Info);
                                    if (dis.Exists && dis.GetDirectories().Length > 0)
                                        Tag.Add("pet");
                                    p.path.Add(di.FullName + "\\" + lps.First()!["path"].Info);
                                    p.Config.Set(lps);
                                }
                            }
                        }
                        break;
                    case "food":
                        Tag.Add("food");
                        foreach (FileInfo fi in di.EnumerateFiles("*.lps"))
                        {
                            var tmp = new LpsDocument(File.ReadAllText(fi.FullName));
                            foreach (ILine li in tmp)
                            {
                                if (li.Name != "food")
                                    continue;
                                string tmps = li.Find("name")!.info;
                                mw.Foods.RemoveAll(x => x.Name == tmps);
                                mw.Foods.Add(LPSConvert.DeserializeObject<Food>(li)!);
                            }
                        }
                        break;
                    case "image":
                        Tag.Add("image");
                        LoadImage(mw, di);
                        break;
                    case "file":
                        Tag.Add("file");
                        LoadFile(mw, di);
                        break;
                    case "photo":
                        Tag.Add("photo");
                        foreach (FileInfo fi in di.EnumerateFiles("*.lps"))
                        {
                            var tmp = new LPS(File.ReadAllText(fi.FullName));
                            foreach (Line li in tmp)
                            {
                                if (li.Name != "photo")
                                    continue;
                                mw.Photos.Add(new Photo(li));
                            }
                        }
                        break;
                    case "text":
                        Tag.Add("text");
                        foreach (FileInfo fi in di.EnumerateFiles("*.lps"))
                        {
                            var tmp = new LpsDocument(File.ReadAllText(fi.FullName));
                            foreach (ILine li in tmp)
                            {
                                switch (li.Name.ToLowerInvariant())
                                {
                                    case "lowfoodtext":
                                        mw.LowFoodText.Add(LPSConvert.DeserializeObject<LowText>(li)!);
                                        Tag.Add("lowtext");
                                        break;
                                    case "lowdrinktext":
                                        mw.LowDrinkText.Add(LPSConvert.DeserializeObject<LowText>(li)!);
                                        Tag.Add("lowtext");
                                        break;
                                    case "clicktext":
                                        mw.ClickTexts.Add(LPSConvert.DeserializeObject<ClickText>(li)!);
                                        Tag.Add("clicktext");
                                        break;
                                    case "selecttext":
                                        mw.SelectTexts.Add(LPSConvert.DeserializeObject<SelectText>(li)!);
                                        Tag.Add("selecttext");
                                        break;
                                    case "schedulepackage":
                                        mw.SchedulePackage.Add(LPSConvert.DeserializeObject<ScheduleTask.PackageFull>(li)!);
                                        break;
                                    case "buff":
                                        mw.BuffEffects.Add(LPSConvert.DeserializeObject<Buff.Effect>(li)!);
                                        break;
                                }
                            }
                        }
                        break;
                    case "lang":
                        Tag.Add("lang");
                        foreach (FileInfo fi in di.EnumerateFiles("*.lps"))
                        {
                            LocalizeCore.AddCulture(fi.Name.Substring(0, fi.Name.Length - fi.Extension.Length), new LPS_D(File.ReadAllText(fi.FullName)));
                        }
                        foreach (DirectoryInfo dis in di.EnumerateDirectories())
                        {
                            foreach (FileInfo fi in dis.EnumerateFiles("*.lps"))
                            {
                                LocalizeCore.AddCulture(dis.Name, new LPS_D(File.ReadAllText(fi.FullName)));
                            }
                        }
                        if (mw.Set.Language == "null")
                        {
                            LocalizeCore.LoadDefaultCulture();
                        }
                        else
                            LocalizeCore.LoadCulture(mw.Set.Language);
                        break;
                    case "plugin":
                        Tag.Add("plugin");
                        PluginScan = WorkshopProbablyCheck.Scan(Path, modPaths: mw.MODPath);
                        if (!WorkshopProbablyCheck.CheckBeforeLoad(Path, PluginScan))
                        {
                            SuccessLoad = false;
                            break;
                        }
                        var loadPath = System.IO.Path.Combine(di.FullName, "load.lps");
                        var loadfile = File.Exists(loadPath) ? new LpsDocument(File.ReadAllText(loadPath)) : new LpsDocument();
                        string authtype = "";
#if X64
                        const string cpu = "x64", otherCpu = "x86";
#else
                        const string cpu = "x86", otherCpu = "x64";
#endif
                        foreach (var scannedFile in PluginScan.Files)
                        {
                            string name = scannedFile.RelativePath;
                            if (name.Contains(System.IO.Path.DirectorySeparatorChar) || name.Contains(otherCpu))
                                continue;
                            var options = loadfile[name];
                            string? dllCpu = options.GetString("cpu", "anycpu")?.ToLowerInvariant();
                            if (options[(gbol)"skip"] || (dllCpu != "anycpu" && dllCpu != cpu))
                                continue;

                            try
                            {
                                bool reuse = LoadPlug.TryGetValue(name, out var loaded);
                                if (!reuse && LoadedDLL.Contains(name))
                                    continue;
                                if (scannedFile.Trusted)
                                {
                                    //LBGame 信任的证书
                                    if (authtype != "FAIL" && authtype != "[V]")
                                        authtype = scannedFile.Official ? "[认证]".Translate() : "[V]";
                                }
                                else
                                {
                                    authtype = "FAIL";
                                    if (!IsPassMOD(mw))
                                    {//不是通过模组,不加载
                                        SuccessLoad = false;
                                        continue;
                                    }
                                }
                                if (reuse)
                                {
                                    CreatePlugin(loaded.Type, mw);
                                    continue;
                                }
                                Assembly dll = Assembly.LoadFrom(scannedFile.Path);
                                var entries = dll.GetExportedTypes().Where(type => type.BaseType == typeof(MainPlugin) || type.BaseType == typeof(UnifiedPlugin));
                                if (!string.Equals(dll.Location, scannedFile.Path, StringComparison.OrdinalIgnoreCase) && entries.Any())
                                {
                                    PluginScan.BlockEntryConflict(scannedFile, dll.Location);
                                    SuccessLoad = false;
                                    break;
                                }
                                LoadedDLL.Add(name);
                                foreach (Type entry in entries)
                                {
                                    string fullName = entry.FullName!;
                                    if (!fullName.Contains("modmaker", StringComparison.OrdinalIgnoreCase)
                                        && !fullName.Contains("dlc", StringComparison.OrdinalIgnoreCase)
                                        && !fullName.StartsWith("VPet.TravelPet.", StringComparison.OrdinalIgnoreCase))
                                        App.MODType.Add(fullName);
                                    LoadPlug.Add(name, (entry, scannedFile.Hash));
                                    CreatePlugin(entry, mw);
                                }
                            }
                            catch (Exception e)
                            {
                                if (options[(gbol)"ignoreError"])
                                    continue;
                                Console.WriteLine($"{Name}:Load DLL {scannedFile.Path} failed: {e.Message}");
                                ErrorMessage = e.ToString();
                                SuccessLoad = false;
                            }
                        }
                        if (authtype != "FAIL")
                            Author += authtype;
                        break;
                }
            }
#if !DEBUG
            }
            catch (Exception e)
            {
                Console.WriteLine("{Name}:Error {e.Message}");
                ErrorMessage = e.Message;
                Tag.Add("该模组已损坏");
                SuccessLoad = false;
            }
#endif
        }
        public bool IsOnMOD(MainWindow mw) => mw.Set.IsOnMod(Name);
#if DEBUG
        public bool IsPassMOD(MainWindow mw) => true;
#else
        public bool IsPassMOD(MainWindow mw) => mw.Set.IsPassMOD(Name);
#endif

        internal Dictionary<string, (string? Title, string? Description)> GetWorkshopTexts(string steamLanguage)
        {
            static string? Translation(ILine line, string key)
            {
                var value = (line.Find(key) ?? line.Find(key.Replace("\n", @"\n").Replace("\r", @"\r")))?.Info;
                return string.IsNullOrWhiteSpace(value) ? null : value.Replace(@"\n", "\n").Replace(@"\r", "\r");
            }

            var texts = new Dictionary<string, (string? Title, string? Description)>();
            var lines = new LpsDocument(File.ReadAllText(System.IO.Path.Combine(Path.FullName, "info.lps"))).FindAllLine("lang");
            foreach (var (culture, language) in new[] { ("en", "english"), ("zh-Hans", "schinese"), ("zh-Hant", "tchinese") })
            {
                if (LocalizeCore.CurrentCulture == culture)
                    steamLanguage = language;

                (string? Title, string? Description) text = default;
                foreach (var line in lines.Where(line => string.Equals(line.Info, culture, StringComparison.OrdinalIgnoreCase)))
                {
                    text.Title = Translation(line, Name) ?? text.Title;
                    text.Description = Translation(line, Intro) ?? text.Description;
                }
                if (text != default)
                    texts[language] = text;
            }
            texts.TryGetValue(steamLanguage, out var original);
            if (texts.Values.All(text => text.Title == null))
                original.Title = Name;
            if (texts.Values.All(text => text.Description == null))
                original.Description = Intro;
            if (original != default)
                texts[steamLanguage] = original;
            return texts;
        }

        public void WriteFile()
        {
            LpsDocument modlps = new LpsDocument(File.ReadAllText(Path.FullName + @"\info.lps"));
            modlps.FindLine("vupmod")!.Info = Name;
            modlps.FindLine("intro")!.Info = Intro;
            modlps.FindSub("gamever")!.InfoToInt = GameVer;
            modlps.FindSub("ver")!.InfoToInt = Ver;
            modlps.FindSub("author")!.Info = Author;
            modlps.FindorAddLine("authorid").InfoToInt64 = AuthorID;
            modlps.FindorAddLine("itemid").info = ItemID.ToString();
            File.WriteAllText(Path.FullName + @"\info.lps", modlps.ToString());
        }

        private static IEnumerable<string> ReadModLineValues(ILine line)
        {
            if (!string.IsNullOrWhiteSpace(line.Info))
                foreach (string part in line.Info.Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    yield return part;
            foreach (var sub in line)
            {
                string name = (sub.Name ?? "").Trim();
                if (name.Length > 0) yield return name;
            }
        }

        /// <summary>
        /// 按 info.lps 中的 after / require(must/mustand) / require_any(mustor) 对 MOD 做稳定拓扑排序，
        /// 保证被依赖的前置 MOD 先于扩展 MOD 加载；无依赖关系或存在循环依赖时保持原顺序。
        /// </summary>
        internal static List<(long ItemId, long AuthorId, DirectoryInfo Directory)> SortModPaths(
            List<(long ItemId, long AuthorId, DirectoryInfo Directory)> paths)
        {
            int count = paths.Count;
            if (count <= 1) return paths;

            var nameToIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var depsByIndex = new List<string>?[count];
            bool hasDeps = false;

            for (int i = 0; i < count; i++)
            {
                string infoPath = System.IO.Path.Combine(paths[i].Directory.FullName, "info.lps");
                if (!File.Exists(infoPath)) continue;
                try
                {
                    var lps = new LpsDocument(File.ReadAllText(infoPath));
                    string modName = (lps.FindLine("vupmod")?.Info ?? "").Trim();
                    if (modName.Length > 0) nameToIndex.TryAdd(modName, i);
                    foreach (var line in lps)
                    {
                        if ((line.Name ?? "").Trim().ToLowerInvariant() is "after" or "require" or "must" or "mustand" or "require_any" or "mustor")
                        {
                            var deps = depsByIndex[i] ??= [];
                            deps.AddRange(ReadModLineValues(line));
                            hasDeps |= deps.Count > 0;
                        }
                    }
                }
                catch
                {
                    // 损坏的 info.lps 保持原位，留给 CoreMOD 构造阶段统一报错。
                }
            }
            if (!hasDeps) return paths;

            var outgoing = new List<int>?[count];
            var inDegree = new int[count];
            for (int i = 0; i < count; i++)
            {
                if (depsByIndex[i] == null) continue;
                foreach (string dep in depsByIndex[i]!)
                {
                    if (!nameToIndex.TryGetValue(dep, out int depIdx) || depIdx == i) continue;
                    var edges = outgoing[depIdx] ??= [];
                    if (edges.Contains(i)) continue;
                    edges.Add(i);
                    inDegree[i]++;
                }
            }

            var ready = new PriorityQueue<int, int>();
            for (int i = 0; i < count; i++)
                if (inDegree[i] == 0) ready.Enqueue(i, i);

            var ordered = new List<(long, long, DirectoryInfo)>(count);
            while (ready.Count > 0)
            {
                int cur = ready.Dequeue();
                ordered.Add(paths[cur]);
                if (outgoing[cur] == null) continue;
                foreach (int next in outgoing[cur]!)
                    if (--inDegree[next] == 0) ready.Enqueue(next, next);
            }

            // 存在循环依赖时按原顺序兜底追加，避免启动死锁或漏加载。
            if (ordered.Count < count)
                for (int i = 0; i < count; i++)
                    if (inDegree[i] > 0) ordered.Add(paths[i]);

            return ordered;
        }

        public static bool IsLBGameCertificate(X509Certificate2 certificate)
        {
            return (certificate.Subject == "CN=\"Shenzhen Lingban Computer Technology Co., Ltd.\", O=\"Shenzhen Lingban Computer Technology Co., Ltd.\", L=Shenzhen, S=Guangdong Province, C=CN, SERIALNUMBER=91440300MA5H8REU3K, OID.2.5.4.15=Private Organization, OID.1.3.6.1.4.1.311.60.2.1.1=Shenzhen, OID.1.3.6.1.4.1.311.60.2.1.2=Guangdong Province, OID.1.3.6.1.4.1.311.60.2.1.3=CN"
                                        && certificate.Issuer == "CN=DigiCert Trusted G4 Code Signing RSA4096 SHA384 2021 CA1, O=\"DigiCert, Inc.\", C=US")
                                        || (certificate.Subject == "CN=\"Shenzhen Zero Edition Computer Technology Co., Ltd.\", O=\"Shenzhen Zero Edition Computer Technology Co., Ltd.\", L=Shenzhen, S=Guangdong, C=CN, SERIALNUMBER=91440300MA5H8REU3K, OID.1.3.6.1.4.1.311.60.2.1.1=Shenzhen, OID.1.3.6.1.4.1.311.60.2.1.2=Guangdong, OID.1.3.6.1.4.1.311.60.2.1.3=CN, OID.2.5.4.15=Private Organization"
                                        && certificate.Issuer == "CN=Certum Extended Validation Code Signing 2021 CA, O=Asseco Data Systems S.A., C=PL");
        }
    }
    public static class ExtensionSetting
    {

        internal static bool IsOnMod(this Setting t, string ModName) =>
            ModName == "Core" || t.FindLine("onmod")?.Contains(ModName.ToLowerInvariant()) == true;
        internal static bool IsPassMOD(this Setting t, string ModName)
        {
            var line = t.FindLine("passmod");
            if (line == null)
                return false;
            return line.Find(ModName.ToLowerInvariant()) != null;
        }
        internal static bool IsMSGMOD(this Setting t, string ModName)
        {
            var line = t.FindorAddLine("msgmod");
            if (line.GetBool(ModName))
                return false;
            line.SetBool(ModName, true);
            return true;
        }
        internal static void OnMod(this Setting t, string ModName)
        {
            if (string.IsNullOrWhiteSpace(ModName))
                return;
            t.FindorAddLine("onmod").AddorReplaceSub(new Sub(ModName.ToLowerInvariant()));
        }
        internal static void OnModRemove(this Setting t, string ModName)
        {
            t.FindorAddLine("onmod").Remove(ModName.ToLowerInvariant());
        }
        internal static void PassMod(this Setting t, string ModName)
        {
            t.FindorAddLine("passmod").AddorReplaceSub(new Sub(ModName.ToLowerInvariant()));
        }
        internal static void PassModRemove(this Setting t, string ModName)
        {
            t.FindorAddLine("passmod").Remove(ModName.ToLowerInvariant());
        }
    }
}
