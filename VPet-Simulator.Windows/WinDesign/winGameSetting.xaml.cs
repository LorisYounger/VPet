using LinePutScript;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using NAudio.Midi;
using NAudio.SoundFont;
using Panuon.WPF.UI;
using Steamworks;
using Steamworks.Ugc;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;
using VPet_Simulator.Unified.Interface;
using static VPet_Simulator.Windows.Win32;

namespace VPet_Simulator.Windows
{
    /// <summary>
    /// winGameSetting.xaml 的交互逻辑
    /// </summary>
    public partial class winGameSetting : WindowX
    {
        MainWindow mw;
        private bool AllowChange = false;

        public winGameSetting(MainWindow mw)
        {
            this.mw = mw;
            //Console.WriteLine(DateTime.Now.ToString("mm:ss.fff"));
            InitializeComponent();
            //Console.WriteLine(DateTime.Now.ToString("mm:ss.fff"));
            //var bit = new BitmapImage(new Uri("pack://application:,,,/Res/TopLogo2019.png"));
            //Console.WriteLine(DateTime.Now.ToString("mm:ss.fff"));
            ////ImageWHY.Source = bit;
            //Console.WriteLine(DateTime.Now.ToString("mm:ss.fff"));

            mod = mw.CoreMODs[0];

            Title = "设置".Translate() + ' ' + mw.PrefixSave;
            SettingMenuWidth.Width = new GridLength(LocalizeCore.GetDouble("SettingMenuWidth", 150));
            TopMostBox.IsChecked = mw.Set.TopMost;
            if (mw.Set.IsBiggerScreen)
            {
                FullScreenBox.IsChecked = true;
                ZoomSlider.Maximum = 8;
            }
            else
            {
                FullScreenBox.IsChecked = false;
                ZoomSlider.Maximum = 3;
            }
            ZoomSlider.Value = mw.Set.ZoomLevel * 2;
            //this.Width = 400 * Math.Sqrt(ZoomSlider.Value);
            //this.Height = 450 * Math.Sqrt(ZoomSlider.Value);

            CalFunctionBox.IsChecked = mw.Set.EnableFunction;
            CalSlider.Value = mw.Set.LogicInterval;
            InteractionSlider.Value = mw.Set.InteractionCycle;
            MoveEventBox.IsChecked = mw.Set.AllowMove;
            SmartMoveEventBox.IsChecked = mw.Set.SmartMove;
            AutoChangeWindowEvent.IsChecked = mw.Set.AutoChangeWindow;
            PressLengthSlider.Value = mw.Set.PressLength / 1000.0;
            SwitchMsgOut.IsChecked = mw.Set.MessageBarOutside;
            SwitchHideFromTaskControl.IsChecked = mw.Set.HideFromTaskControl;
            ConsoleBox.IsChecked = mw.Set.DeBug;

            StartUpBox.IsChecked = mw.Set.StartUPBoot;
            StartUpSteamBox.IsChecked = mw.Set.StartUPBootSteam;
            TextBoxPetName.Text = mw.Core.Save!.Name;
            foreach (PetLoader pl in mw.Pets)
            {
                PetBox.Items.Add(pl.Name.Translate());
            }
            int petboxid = mw.Pets.FindIndex(x => x.Name == mw.Set.PetGraph);
            if (petboxid == -1)
                petboxid = 0;
            PetBox.SelectedIndex = petboxid;
            petboxbef = petboxid;
            PetIntor.Text = mw.Pets[petboxid].Intor.Translate();

            TextBoxStartUpX.Text = mw.Set.StartRecordPoint.X.ToString();
            TextBoxStartUpY.Text = mw.Set.StartRecordPoint.Y.ToString();
            numBackupSaveMaxNum.Value = mw.Set.BackupSaveMaxNum;
            combCalFunState.SelectedIndex = (int)mw.Set.CalFunState;
            combCalFunState.IsEnabled = !mw.Set.EnableFunction;

            TextBoxHostBDay.MaxDateTime = DateTime.Now;
            TextBoxHostBDay.SelectedDateTime = mw.GameSavesData.GetDateTime("HostBDay", mw.GameSavesData[(gdat)"birthday"]);
            TextBoxHostName.Text = mw.GameSavesData.GameSave.HostName;

            CalTimeInteraction();

            swAutoCal.IsChecked = !mw.Set["gameconfig"].GetBool("noAutoCal");

            LoadMutiUI();

            LanguageBox.Items.Add("null");
            foreach (string v in LocalizeCore.AvailableCultures)
            {
                LanguageBox.Items.Add(v);
            }
            LanguageBox.SelectedItem = LocalizeCore.CurrentCulture;

            HitThroughBox.IsChecked = mw.Set.HitThrough;
            PetHelperBox.IsChecked = mw.Set.PetHelper;

            if (mw.Set.StartRecordLast == true)
            {
                StartPlace.IsChecked = true;
                TextBoxStartUpX.IsEnabled = false;
                TextBoxStartUpY.IsEnabled = false;
                BtnStartUpGet.IsEnabled = false;
            }
            else
            {
                StartPlace.IsChecked = false;
                TextBoxStartUpX.IsEnabled = true;
                TextBoxStartUpY.IsEnabled = true;
                BtnStartUpGet.IsEnabled = true;
            }

            if (mw.Set.Diagnosis)
                RBDiagnosisYES.IsChecked = true;
            else
                RBDiagnosisNO.IsChecked = true;

            List<int> cbDiagnosis = new List<int> { 200, 500, 1000, 2000, 5000, 10000, 20000 };
            int ds = cbDiagnosis.IndexOf(mw.Set.DiagnosisInterval);
            if (ds == -1)
                ds = 1;
            CBDiagnosis.SelectedIndex = ds;

            foreach (ComboBoxItem v in CBAutoSave.Items)
            {
                if ((int)v.Tag == mw.Set.AutoSaveInterval)
                {
                    CBAutoSave.SelectedItem = v;
                    break;
                }
            }
            foreach (ComboBoxItem v in CBSmartMove.Items)
            {
                if ((int)v.Tag == mw.Set.SmartMoveInterval)
                {
                    CBSmartMove.SelectedItem = v;
                    break;
                }
            }

            foreach (var v in mw.Fonts)
            {
                FontBox.Items.Add(v.TranslateName);
            }
            FontBox.SelectedIndex = mw.Fonts.FindIndex(x => x.Name == mw.Set.Font);

            foreach (var v in mw.Themes)
            {
                ThemeBox.Items.Add(v.TranslateName);
            }
            if (mw.Theme != null)
                ThemeBox.SelectedItem = mw.Theme.TranslateName;

            VoiceCatchSilder.Value = mw.Set.MusicCatch;
            VoiceMaxSilder.Value = mw.Set.MusicMax;

            builtInHotKeys =
            [
                HotKeyReset, HotKeyTopMost, HotKeyHitThrough, HotKeyHide, HotKeyMove,
                HotKeyWork, HotKeyMute, HotKeyTalk, HotKeyFeed, HotKeyInventory
            ];
            var hkLine = mw.Set.FindLine("hotkey");
            foreach (var box in builtInHotKeys)
            {
                box.Text = hkLine?.GetString((string)box.Tag) ?? "";
                box.RecordingStarted = mw.UnregisterHotKeys;
                box.HotKeyCommitted += BuiltInHotKey_Committed;
            }
            var diyHotKeys = mw.Set.FindLine("diy_hotkey");
            foreach (ISub diy in mw.Set["diy"])
                StackDIY.Children.Add(new DIYViewer(diy, diyHotKeys?.GetString(diy.Name) ?? "", mw.UnregisterHotKeys, DIYHotKey_Committed));

            SliderResolution.Maximum = Math.Min(System.Windows.Forms.Screen.PrimaryScreen!.Bounds.Width,
                System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height);
            SliderResolution.Value = mw.Set.Resolution;

            SwitchOpacityHitThrough.IsChecked = mw.Set.OpacityHitThrough;
            SwitchOpacity.IsChecked = mw.Set.OpacityMain;
            SwitchAutoHitThrough.IsChecked = mw.Set.AutoHitThrough;
            OpacitySlider.Value = mw.Set.Opacity;

#if X64
            GameVerison.Content = "游戏版本".Translate() + $"v{mw.Version} x64";
#else
            GameVerison.Content = "游戏版本".Translate() + $"v{mw.Version} x86";
#endif
            //关于ui
            if (mw.IsSteamUser)
            {
                runUserName.Text = SteamClient.Name;
                runActivate.Text = "已通过Steam[{0}]激活服务注册".Translate(SteamClient.SteamId.Value.ToString("x").Substring(6));
                run_BC.Text = "前往 更好买:贡献兑换".Translate();
                run_TC.Text = "前往 翻译贡献".Translate();
                // run_VV.Text = "前往 生日会投票 页面".Translate();
            }
            else
            {
                runUserName.Text = Environment.UserName;
                runActivate.Text = "尚未激活 您可能需要启动Steam或去Steam上免费领个".Translate();
                btn_fixdata.Visibility = Visibility.Collapsed;
            }
            //CGPT
            cbTalkSendShortcut.SelectedValue = (ModifierKeys)mw.Set["CGPT"].GetInt("sendmodifier", (int)ModifierKeys.Control);
            if (mw.TalkAPI.Count > 0)
            {
                foreach (var v in mw.TalkAPI)
                    cbChatAPISelect.Items.Add(v.APIName.Translate());
                if (mw.TalkAPIIndex != -1)
                    cbChatAPISelect.SelectedIndex = mw.TalkAPIIndex;
            }
            else
            {
                cbChatAPISelect.Items.Add("暂无聊天API, 您可以通过订阅MOD添加".Translate());
                cbChatAPISelect.SelectedIndex = 0;
                cbChatAPISelect.IsEnabled = false;
            }
            switch (mw.Set["CGPT"][(gstr)"type"])
            {
                //case "API":
                //    RBCGPTUseAPI.IsChecked = true;
                //    BtnCGPTReSet.Content = "打开 ChatGPT API 设置".Translate();
                //    break;
                case "DIY":
                    RBCGPTDIY.IsChecked = true;
                    BtnCGPTReSet.Content = "打开 {0} 设置".Translate(mw.TalkBoxCurr?.APIName ?? "Steam Workshop");
                    break;
                case "LB":
                    RBCGPTUseLB.IsChecked = true;
                    BtnCGPTReSet.Content = "初始化桌宠聊天程序".Translate();
                    //if (!mf.IsSteamUser)
                    //    BtnCGPTReSet.IsEnabled = false;
                    break;
                case "OFF":
                default:
                    RBCGPTClose.IsChecked = true;
                    BtnCGPTReSet.Content = "聊天框已关闭".Translate();
                    break;
            }
            runabVer.Text = $"v{mw.Version} ({mw.version})";

            //mod列表
            ShowModList();

            voicetimer = new DispatcherTimer()
            {
                Interval = TimeSpan.FromSeconds(0.2)
            };
            voicetimer.Tick += Voicetimer_Tick;

            //为侧边添加目录           
            ListMenuItems.Add(listmenuswith("置于顶层", 0, TopMostBox));
            ListMenuItems.Add(listmenuswith("开机启动", 0, StartUpBox));
            ListMenuItems.Add(listmenuswith("宠物动画", 0, PetBox));
            ListMenuItems.Add(listmenuswith("隐藏窗口", 0, SwitchHideFromTaskControl));

            ListMenuItems.Add(listmenuswith("自动保存频率", 1, CBAutoSave));
            ListMenuItems.Add(listmenuswith("从备份中还原", 1, numBackupSaveMaxNum));
            ListMenuItems.Add(listmenuswith("聊天设置", 1, RBCGPTUseLB));
            ListMenuItems.Add(listmenuswith("游戏操作", 1, btn_cleancache));
            ListMenuItems.Add(listmenuswith("桌宠多开", 1, btn_mutidel));

            ListMenuItems.Add(listmenuswith("互动设置", 2, CalFunctionBox));
            ListMenuItems.Add(listmenuswith("计算间隔", 2, CalSlider));
            ListMenuItems.Add(listmenuswith("桌宠移动", 2, MoveEventBox));
            ListMenuItems.Add(listmenuswith("操作设置", 2, PressLengthSlider));
            ListMenuItems.Add(listmenuswith("桌宠名字", 2, TextBoxPetName));
            ListMenuItems.Add(listmenuswith("音乐识别设置", 2, VoiceMaxSilder));

            ListMenuItems.Add(listmenuswith("全局快捷键", 3, HotKeyReset));
            ListMenuItems.Add(listmenuswith("自定义链接", 3, btn_DIY));

            ListMenuItems.Add(listmenuswith("自动超模MOD优化", 4, swAutoCal));
            ListMenuItems.Add(listmenuswith("诊断与反馈", 4, RBDiagnosisYES));

            ListMenuItems.Add(listmenuswith("MOD管理", 5, ButtonOpenModFolder));

            ListMenuItems.Add(listmenuswith("关于", 6, ImageWHY));

            foreach (var v in ListMenuItems)
                ListMenu.Items.Add(v);

            AllowChange = true;

            UpdateMoveAreaText();

            ToolTipService.SetInitialShowDelay(runMODGameVerInfo, 0);

        }

        public List<ListBoxItem> ListMenuItems = new List<ListBoxItem>();
        private void tb_seach_menu_textchange(object sender, TextChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            ListMenu.Items.Clear();
            if (string.IsNullOrEmpty(tb_seach_menu.Text))
            {
                foreach (var v in ListMenuItems)
                    ListMenu.Items.Add(v);
                return;
            }
            foreach (var v in ListMenuItems)
            {
                if (((string)v.Content).Contains(tb_seach_menu.Text))
                    ListMenu.Items.Add(v);
            }
        }

        private ListBoxItem listmenuswith(string content, int page, FrameworkElement element)
        {
            var lbi = new ListBoxItem() { Content = content.Translate() };
            lbi.PreviewMouseLeftButtonDown += (_, _) =>
            {
                if (page >= 0 && page <= 6)
                    MainTab.SelectedIndex = page;
                if (page == 2)
                {
                    voicetimer.Start();
                }
                Task.Run(() =>
                {
                    Thread.Sleep(100);
                    Dispatcher.Invoke(element.BringIntoView);
                });

            };
            return lbi;
        }
        private void Voicetimer_Tick(object? sender, EventArgs? e)
        {
            var v = mw.AudioPlayingVolume();
            RVoice.Text = v.ToString("p2");
            if (v > mw.Set.MusicCatch)
            {
                RVoice.Foreground = new SolidColorBrush(Colors.Green);
                if (v > mw.Set.MusicMax)
                {
                    RVoice.FontWeight = FontWeights.Bold;
                }
                else
                    RVoice.FontWeight = FontWeights.Normal;
            }
            else
                RVoice.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
        }

        private class ModInfo
        {
            public CoreMOD? CoreMod { get; }
            public int LoadOrder { get; }
            public string Name { get; }
            public string Author { get; }
            public long AuthorID { get; }
            public ulong ItemID { get; }
            public string Intro { get; }
            public DirectoryInfo Path { get; }
            public int GameVer { get; }
            public int Ver { get; }
            public HashSet<string> Tag { get; }

            public bool IsLoaded => CoreMod != null;
            public bool IsPlugin => Tag.Contains("plugin");

            private ModInfo(CoreMOD? coreMod, int loadOrder, string name, string author, long authorID, ulong itemID, string intro, DirectoryInfo path, int gameVer, int ver, HashSet<string> tag)
            {
                CoreMod = coreMod;
                LoadOrder = loadOrder;
                Name = name;
                Author = author;
                AuthorID = authorID;
                ItemID = itemID;
                Intro = intro;
                Path = path;
                GameVer = gameVer;
                Ver = ver;
                Tag = tag;
            }

            public bool MatchesSearch(string? searchText)
            {
                if (string.IsNullOrWhiteSpace(searchText))
                    return true;

                var terms = searchText.Split(new[] { ' ', '\t', '\\', '/', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (terms.Length == 0)
                    return true;

                var tagTranslateText = string.Join(" ", Tag.Select(x => x.Translate()));
                var searchPool = string.Join("\n", new[]
                {
                    Name,
                    Name.Translate(),
                    Intro,
                    Intro.Translate(),
                    Author,
                    tagTranslateText
                });

                return terms.Any(term => searchPool.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            public static ModInfo FromCoreMod(CoreMOD mod, int loadOrder)
            {
                long authorId = mod.sAuthorID > 0 ? mod.sAuthorID : mod.AuthorID;
                ulong itemId = mod.sItemID > 0 ? checked((ulong)mod.sItemID) : mod.ItemID;
                return new ModInfo(mod, loadOrder, mod.Name, mod.Author, authorId, itemId, mod.Intro,
                    mod.Path, mod.GameVer, mod.Ver, new HashSet<string>(mod.Tag));
            }

            public static ModInfo FromDirectory(
                DirectoryInfo directory,
                long workshopAuthorId = 0,
                ulong workshopItemId = 0)
            {
                string name = directory.Name;
                string author = string.Empty;
                long authorID = 0;
                ulong itemID = 0;
                string intro = string.Empty;
                int gameVer = 0;
                int ver = 0;
                HashSet<string> tag = new HashSet<string>();

                foreach (var di in directory.EnumerateDirectories())
                    tag.Add(di.Name.ToLowerInvariant());

                string infoFile = System.IO.Path.Combine(directory.FullName, "info.lps");
                if (File.Exists(infoFile))
                {
                    try
                    {
                        var modlps = new LpsDocument(File.ReadAllText(infoFile));
                        name = modlps.FindLine("vupmod")?.Info ?? name;
                        intro = modlps.FindLine("intro")?.Info ?? string.Empty;
                        gameVer = modlps.FindSub("gamever")?.InfoToInt ?? 0;
                        ver = modlps.FindSub("ver")?.InfoToInt ?? 0;
                        author = modlps.FindSub("author")?.Info.Split('[').FirstOrDefault() ?? string.Empty;
                        authorID = modlps.FindLine("authorid")?.InfoToInt64 ?? 0;
                        var itemStr = modlps.FindLine("itemid")?.info;
                        if (!string.IsNullOrWhiteSpace(itemStr))
                            ulong.TryParse(itemStr, out itemID);
                    }
                    catch
                    {
                    }
                }

                if (workshopAuthorId > 0)
                    authorID = workshopAuthorId;
                if (workshopItemId > 0)
                    itemID = workshopItemId;

                return new ModInfo(null, int.MaxValue, name, author, authorID, itemID, intro, directory, gameVer, ver, tag);
            }
        }

        private readonly List<ModInfo> modInfos = new List<ModInfo>();
        private readonly Dictionary<string, string?> workshopVerificationErrors = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Task<string?>> workshopVerificationTasks = new(StringComparer.OrdinalIgnoreCase);
        private ModInfo? selectedModInfo;
        private int workshopVerificationRequestId;
        CoreMOD? mod;

        private IEnumerable<DirectoryInfo> GetModDirectories()
        {
            if (Directory.Exists(MainWindow.ModPath))
            {
                foreach (var di in new DirectoryInfo(MainWindow.ModPath).EnumerateDirectories())
                    yield return di;
            }

            foreach (Sub ws in mw.Set["workshop"])
            {
                if (Directory.Exists(ws.Name))
                    yield return new DirectoryInfo(ws.Name);
            }
        }

        private bool isWorkshopRefreshing = false;

        private void RefreshModInfos()
        {
            modInfos.Clear();
            var modInfoByPath = new Dictionary<string, ModInfo>(StringComparer.OrdinalIgnoreCase);
            var workshopIdsByPath = new Dictionary<string, (long AuthorId, ulong ItemId)>(StringComparer.OrdinalIgnoreCase);

            foreach (Sub workshop in mw.Set["workshop"])
            {
                try
                {
                    string[] infos = workshop.GetInfos();
                    if (infos.Length >= 2
                        && ulong.TryParse(infos[0], out ulong itemId)
                        && ulong.TryParse(infos[1], out ulong authorId))
                    {
                        workshopIdsByPath[new DirectoryInfo(workshop.Name).FullName] =
                            (unchecked((long)authorId), itemId);
                    }
                }
                catch
                {
                }
            }

            for (int i = 0; i < mw.CoreMODs.Count; i++)
            {
                CoreMOD core = mw.CoreMODs[i];
                modInfoByPath[core.Path.FullName] = ModInfo.FromCoreMod(core, i);
            }

            foreach (var di in GetModDirectories())
            {
                if (!File.Exists(Path.Combine(di.FullName, "info.lps")))
                    continue;
                if (!modInfoByPath.ContainsKey(di.FullName))
                {
                    workshopIdsByPath.TryGetValue(di.FullName, out var workshopIds);
                    modInfoByPath[di.FullName] = ModInfo.FromDirectory(
                        di, workshopIds.AuthorId, workshopIds.ItemId);
                }
            }

            modInfos.AddRange(modInfoByPath.Values
                .OrderByDescending(x => mw.Set.IsOnMod(x.Name))
                .ThenByDescending(x => mw.Set.IsOnMod(x.Name) && x.IsLoaded)
                .ThenBy(x => mw.Set.IsOnMod(x.Name) && x.IsLoaded ? x.LoadOrder : int.MaxValue)
                .ThenBy(x => !x.Path.FullName.Contains("DLC"))
                .ThenBy(x => !x.Author.Contains("LorisYounger"))
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase));
        }

        private void RenderModList(string? selectedPath, string? searchText)
        {
            RefreshModInfos();
            ListMod.Items.Clear();

            var visibleMods = modInfos.Where(x => x.MatchesSearch(searchText)).ToList();
            foreach (ModInfo info in visibleMods)
            {
                ListBoxItem moditem = (ListBoxItem)ListMod.Items[ListMod.Items.Add(new ListBoxItem())];
                moditem.Padding = new Thickness(5, 0, 5, 0);
                moditem.Content = info.Name;
                moditem.Tag = info;
                bool isOnMod = mw.Set.IsOnMod(info.Name);
                if (!isOnMod)
                {
                    moditem.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                }
                else
                {
                    if (info.GameVer / 1000 == mw.version / 1000)
                    {
                        moditem.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
                    }
                    else if (info.IsPlugin)
                    {
                        moditem.Foreground = new SolidColorBrush(Color.FromRgb(190, 0, 0));
                    }
                }
            }

            if (ListMod.Items.Count == 0)
            {
                selectedModInfo = null;
                mod = null;
                return;
            }

            int selectedIndex = 0;
            if (!string.IsNullOrWhiteSpace(selectedPath))
            {
                for (int i = 0; i < ListMod.Items.Count; i++)
                {
                    if (((ListBoxItem)ListMod.Items[i]).Tag is ModInfo info && info.Path.FullName.Equals(selectedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }
            ListMod.SelectedIndex = selectedIndex;
        }

        private async Task RefreshWorkshopListFromSteamAsync()
        {
            if (!mw.IsSteamUser)
                return;

            var workshop = new Line_D("workshop");
            int i = 1;
            while (true)
            {
                var page = await Steamworks.Ugc.Query.ItemsReadyToUse.GetPageAsync(i++);
                if (!page.HasValue || page.Value.ResultCount == 0)
                    break;

                foreach (Steamworks.Ugc.Item entry in page.Value.Entries)
                {
                    if (entry.Directory != null && !entry.IsBanned)
                    {
                        workshop.Add(new Sub(
                            entry.Directory,
                            entry.Id.Value.ToString(),
                            entry.Owner.Id.Value.ToString()));
                    }
                }
            }

            mw.Set["workshop"] = workshop;
        }

        public async void ShowModList()
        {
            if (isWorkshopRefreshing)
                return;

            var selectedPath = selectedModInfo?.Path.FullName;
            var searchText = tb_seach_mod.Text;
            isWorkshopRefreshing = true;
            TabModManage.IsEnabled = false;
            ButtonReLS.IsEnabled = false;
            try
            {
                await RefreshWorkshopListFromSteamAsync();
            }
            catch
            {
            }
            finally
            {
                RenderModList(selectedPath, searchText);
                ButtonReLS.IsEnabled = true;
                TabModManage.IsEnabled = true;
                isWorkshopRefreshing = false;
            }
        }

        public void ShowMod(string modname)
        {
            var modInfo = modInfos.FirstOrDefault(x => x.Name == modname);
            if (modInfo != null)
                ShowMod(modInfo);
        }

        private async void ShowMod(ModInfo modInfo)
        {
            if (selectedModInfo != modInfo) pluginCheck?.Cancel();
            selectedModInfo = modInfo;
            mod = modInfo.CoreMod;
            ShowWorkshopVerification(modInfo);

            LabelModName.Content = modInfo.Name.Translate();
            runMODAuthor.Text = modInfo.Author;
            runMODGameVer.Text = CoreMOD.INTtoVER(modInfo.GameVer);
            runMODGameVer.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
            if (ImageMOD.Source is BitmapImage bitmapImage)
            {
                bitmapImage.StreamSource?.Dispose();
            }
            if (File.Exists(modInfo.Path.FullName + @"\icon.png"))
            {
                bitmapImage = new();
                bitmapImage.BeginInit();
                try
                {
                    var bytes = File.ReadAllBytes(modInfo.Path.FullName + @"\icon.png");
                    bitmapImage.StreamSource = new MemoryStream(bytes);
                    bitmapImage.DecodePixelWidth = 250;
                }
                finally
                {
                    bitmapImage.EndInit();
                }
                ImageMOD.Source = bitmapImage;
            }
            else
                ImageMOD.Source = ImageResources.NewSafeBitmapImage(@"pack://application:,,,/Res/TopLogo2019.PNG");
            runMODGameVerInfo.Visibility = Visibility.Collapsed;
            if (modInfo.GameVer / 100 != mw.version / 100)
                if (modInfo.GameVer < mw.version)
                {
                    if (modInfo.GameVer / 1000 == mw.version / 1000)
                    {
                        runMODGameVer.Text += " (兼容)".Translate();
                    }
                    else
                    {
                        runMODGameVer.Text += " (版本低)".Translate();
                        runMODGameVerInfo.Visibility = Visibility.Visible;
                        if (modInfo.IsPlugin)
                        {
                            runMODGameVer.Foreground = new SolidColorBrush(Color.FromRgb(190, 0, 0));
                            runMODGameVerInfo.ToolTip = "MOD对应游戏版本比当前游戏版本低, 因为包含代码插件, 可能有严重的兼容性问题.\n请联系MOD作者更新MOD".Translate()
                                + $"\nv{CoreMOD.INTtoVER(modInfo.GameVer)} < v{mw.Version}";
                        }
                        else
                            runMODGameVerInfo.ToolTip = "MOD对应游戏版本比当前游戏版本低, 但是游戏的兼容功能可能会生效, MOD可能可以正常使用.\n为确保最佳体验,请联系MOD作者更新MOD".Translate()
                               + $"\nv{CoreMOD.INTtoVER(modInfo.GameVer)} < v{mw.Version}";
                    }
                }
                else if (modInfo.GameVer > mw.version)
                {
                    if (modInfo.GameVer / 1000 == mw.version / 1000)
                    {
                        runMODGameVer.Text += " (兼容)".Translate();
                        runMODGameVer.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
                    }
                    else
                    {
                        runMODGameVer.Text += " (版本高)".Translate();
                        runMODGameVerInfo.Visibility = Visibility.Visible;
                        runMODGameVer.Foreground = new SolidColorBrush(Color.FromRgb(190, 0, 0));
                        runMODGameVerInfo.ToolTip = "MOD对应游戏版本比当前游戏版本高, 可能会有兼容性问题.\n请更新游戏".Translate()
                            + $"\nv{CoreMOD.INTtoVER(modInfo.GameVer)} > v{mw.Version}";
                    }
                }
            bool isOnMod = mw.Set.IsOnMod(modInfo.Name);
            if (!isOnMod)
            {
                LabelModName.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                ButtonEnable.Foreground = Function.ResourcesBrush(Function.BrushType.DARKPrimaryDarker);
                ButtonDisEnable.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                ButtonEnable.IsEnabled = true;
                ButtonDisEnable.IsEnabled = false;
            }
            else
            {
                LabelModName.Foreground = runMODGameVer.Foreground;
                ButtonDisEnable.Foreground = Function.ResourcesBrush(Function.BrushType.DARKPrimaryDarker);
                ButtonEnable.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                ButtonEnable.IsEnabled = false;
                ButtonDisEnable.IsEnabled = true;
            }
            //发布steam等功能
            if (mw.IsSteamUser && modInfo.IsLoaded)
            {
                if (modInfo.ItemID == 1)
                {
                    ButtonSteam.IsEnabled = false;
                    ButtonPublish.Text = "系统自带".Translate();
                    ButtonSteam.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                }
                else if (modInfo.ItemID == 0)
                {
                    ButtonSteam.IsEnabled = false;
                    ButtonPublish.Text = "上传至Steam".Translate();
                    ButtonSteam.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                }
                else
                {
                    ButtonSteam.IsEnabled = true;
                    ButtonPublish.Text = "更新至Steam".Translate();
                    ButtonSteam.Foreground = Function.ResourcesBrush(Function.BrushType.DARKPrimaryDarker);
                }
                bool isCurrentAuthor = modInfo.AuthorID == unchecked((long)SteamClient.SteamId.Value)
                    || modInfo.AuthorID == SteamClient.SteamId.AccountId;
                if (modInfo.ItemID != 1 && (isCurrentAuthor || modInfo.AuthorID == 0))
                {
                    ButtonPublish.IsEnabled = true;
                    ButtonPublish.Foreground = Function.ResourcesBrush(Function.BrushType.DARKPrimaryDarker);
                }
                else
                {
                    ButtonPublish.IsEnabled = false;
                    ButtonPublish.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                }
            }
            else
            {
                ButtonSteam.IsEnabled = false;
                ButtonPublish.Text = modInfo.IsLoaded ? "未登录".Translate() : "重启进行重新校验".Translate();
                ButtonPublish.IsEnabled = false;
                ButtonPublish.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                ButtonSteam.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
            }
            runMODVer.Text = CoreMOD.INTtoVER(modInfo.Ver);
            GameInfo.Text = modInfo.Intro.Translate();
            string content = "";
            foreach (string tag in modInfo.Tag)
            {
                content += tag.Translate() + "\n";
            }
            GameHave.Text = content;
            ButtonPluginScan.Visibility = modInfo.IsPlugin ? Visibility.Visible : Visibility.Collapsed;
            ButtonSetting.Visibility = mod != null && FindPluginSetting(mod) != null ? Visibility.Visible : Visibility.Collapsed;

            ButtonAllow.Visibility = Visibility.Collapsed;
            if (!modInfo.IsPlugin || mw.Set.IsPassMOD(modInfo.Name)) return;
            bool needsAuthorization = modInfo.CoreMod?.PluginScan?.Files.Exists(f => !f.Trusted) ??
                await Task.Run(() => WorkshopProbablyCheck.HasUnsignedDll(modInfo.Path));
            if (needsAuthorization && selectedModInfo == modInfo && !mw.Set.IsPassMOD(modInfo.Name))
                ButtonAllow.Visibility = Visibility.Visible;
        }

        private bool IsWorkshopMod(DirectoryInfo directory)
        {
            foreach (Sub workshop in mw.Set["workshop"])
            {
                try
                {
                    if (new DirectoryInfo(workshop.Name).FullName.Equals(
                        directory.FullName, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                catch
                {
                }
            }

            return false;
        }

        private async void ShowWorkshopVerification(ModInfo modInfo)
        {
            int requestId = ++workshopVerificationRequestId;
            WorkshopVerificationError.Visibility = Visibility.Collapsed;
            WorkshopVerificationErrorText.Text = string.Empty;

            string path = modInfo.Path.FullName;
            string? error = await GetWorkshopVerificationErrorAsync(modInfo);

            if (requestId != workshopVerificationRequestId ||
                selectedModInfo?.Path.FullName.Equals(path, StringComparison.OrdinalIgnoreCase) != true ||
                string.IsNullOrWhiteSpace(error))
                return;

            WorkshopVerificationErrorText.Text = error;
            WorkshopVerificationError.Visibility = Visibility.Visible;
        }

        private async Task<string?> GetWorkshopVerificationErrorAsync(ModInfo modInfo)
        {
            if (!IsWorkshopMod(modInfo.Path) || !WorkshopVerificationClient.HasCodePlugin(modInfo.Path))
                return null;

            string path = modInfo.Path.FullName;
            if (workshopVerificationErrors.TryGetValue(path, out string? cachedError))
                return cachedError;

            if (!workshopVerificationTasks.TryGetValue(path, out Task<string?>? verificationTask))
            {
                verificationTask = VerifyWorkshopModAsync(modInfo);
                workshopVerificationTasks[path] = verificationTask;
            }

            try
            {
                string? error = await verificationTask;
                workshopVerificationErrors[path] = error;
                return error;
            }
            finally
            {
                if (workshopVerificationTasks.TryGetValue(path, out Task<string?>? currentTask) &&
                    ReferenceEquals(currentTask, verificationTask))
                    workshopVerificationTasks.Remove(path);
            }
        }

        private async Task<string?> VerifyWorkshopModAsync(ModInfo modInfo)
        {
            try
            {
                WorkshopVerifyResponse response = await Task.Run(() =>
                    WorkshopVerificationClient.VerifyAsync(
                        modInfo.Path, checked((long)modInfo.ItemID), modInfo.AuthorID, mw.version));
                string? error = WorkshopVerificationClient.GetVerificationErrorMessage(response);
                return error == null ? null : $"{WorkshopVerificationClient.GetModDisplayName(modInfo.Path)}: {error}";
            }
            catch (Exception ex)
            {
                return $"{WorkshopVerificationClient.GetModDisplayName(modInfo.Path)}: {"无法完成创意工坊校验：{0}".Translate(ex.Message)}";
            }
        }

        private void FullScreenBox_Check(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            if (FullScreenBox.IsChecked == true)
            {
                mw.Set.IsBiggerScreen = true;
                ZoomSlider.Maximum = 8;
            }
            else
            {
                mw.Set.IsBiggerScreen = false;
                ZoomSlider.Maximum = 3;
            }
        }

        private void ThemeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.LoadTheme(mw.Themes[ThemeBox.SelectedIndex].xName);
            mw.Set.Theme = mw.Theme?.xName ?? string.Empty;
        }

        private void FontBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            string str = mw.Fonts[FontBox.SelectedIndex].Name;
            mw.LoadFont(str);
            mw.Set.Font = str;
        }

        private void CBAutoSave_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.SetAutoSaveInterval((int)((ComboBoxItem)CBAutoSave.SelectedItem).Tag);
        }


        private void RBDiagnosisYES_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.Diagnosis = true;
            CBDiagnosis.IsEnabled = true;
        }

        private void RBDiagnosisNO_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.Diagnosis = false;
            CBDiagnosis.IsEnabled = false;
        }

        private void CBDiagnosis_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            List<int> cbDiagnosis = new List<int> { 200, 500, 1000, 2000, 5000, 10000, 20000 };
            mw.Set.DiagnosisInterval = cbDiagnosis[CBDiagnosis.SelectedIndex];
        }

        private void ListMod_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListMod.SelectedItem is ListBoxItem { Tag: ModInfo info })
                ShowMod(info);
        }

        private void ButtonOpenModFolder_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (selectedModInfo == null)
                return;
            if (!Directory.Exists(selectedModInfo.Path.FullName))
            {
                MessageBoxX.Show("MOD 目录不存在，可能已被删除或取消订阅。".Translate(), "打开 MOD 目录失败".Translate());
                return;
            }
            var psi = new ProcessStartInfo
            {
                FileName = selectedModInfo.Path.FullName,
                UseShellExecute = true
            };
            Process.Start(psi);
        }

        private async void ButtonEnable_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ModInfo? modInfo = selectedModInfo;
            if (modInfo == null)
                return;

            if (!await CheckPluginAsync(modInfo))
                return;
            mw.Set.OnMod(modInfo.Name);
            ButtonRestart.Visibility = Visibility.Visible;
            ShowModList();
        }

        private void ButtonDisEnable_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (selectedModInfo == null)
                return;
            if (selectedModInfo.Name == "Core")
            {
                MessageBoxX.Show("模组 Core 为<虚拟桌宠模拟器>核心文件,无法停用".Translate(), "停用失败".Translate());
                return;
            }
            mw.Set.OnModRemove(selectedModInfo.Name);
            ButtonRestart.Visibility = Visibility.Visible;
            ShowModList();
        }
        class ProgressClass : IProgress<float>
        {
            float lastvalue = 0;
            ProgressBar pb;
            public ProgressClass(ProgressBar p) => pb = p;
            public void Report(float value)
            {
                if (lastvalue >= value) return;
                lastvalue = value;
                pb.Dispatcher.Invoke(new Action(() => pb.Value = (int)(lastvalue * 100)));
            }
        }

        private static string GetWorkshopUploadVerificationMessage(WorkshopUploadResponse response)
        {
            string message = response.Message switch
            {
                "NonAuthorMessage" => "该创意工坊作品已绑定其他作者，不能覆盖上传".Translate(),
                "LowPlayTimeForCodePluginMessage" => "Steam 游戏时长不足，暂不能上传包含代码的 MOD".Translate(),
                "Illegal calls" => "Steam 身份验证失败，请稍后重试".Translate(),
                "Steam Server Down" => "Steam 验证服务暂时不可用，请稍后重试".Translate(),
                "Steam Not purchased" => "当前 Steam 账号未通过游戏拥有验证".Translate(),
                "Outdated Appid" => "当前游戏版本过旧，无法完成上传验证".Translate(),
                _ => string.IsNullOrWhiteSpace(response.Message)
                    ? "上传验证未通过".Translate()
                    : response.Message.Translate()
            };

            if (response.Conflicts == null || response.Conflicts.Count == 0)
                return message;

            string conflicts = string.Join("\n", response.Conflicts.Select(x =>
                $"{x.Type}: {x.Value} (Workshop {x.WorkshopId})"));
            return $"{message}\n{conflicts}";
        }

        private static async Task DeleteWorkshopDraftAsync(CoreMOD mods, ulong draftItemId, long originalAuthorId)
        {
            try
            {
                if (!await SteamUGC.DeleteFileAsync(draftItemId) || mods.ItemID != draftItemId)
                    return;

                mods.ItemID = 0;
                mods.AuthorID = originalAuthorId;
                mods.WriteFile();
            }
            catch (Exception ex)
            {
                // 草稿清理不应打断上传流程或向用户显示额外提示；保留 ID 以便下次复用。
                Debug.WriteLine($"Failed to delete workshop draft {draftItemId}: {ex}");
            }
        }

        private async void ButtonPublish_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var mods = mod;
            if (mods == null)
                return;
            if (!mw.IsSteamUser)
            {
                MessageBoxX.Show("请先登录Steam后才能上传文件".Translate(), "上传MOD需要Steam登录".Translate(), MessageBoxIcon.Warning);
                return;
            }
            if (mods.Name is "Core" || CoreMOD.OnModDefList.Contains(mods.Name))
            {
                MessageBoxX.Show("模组 Core 为<虚拟桌宠模拟器>核心文件,无法发布\n如需发布自定义内容,请复制并更改名称".Translate(), "MOD上传失败".Translate(), MessageBoxIcon.Error);
                return;
            }
            if (mods.Path.FullName.Contains("workshop"))
            {
                MessageBoxX.Show("创意工坊物品无法进行上传,请移动到mod文件夹后重试".Translate(), "MOD上传失败".Translate(), MessageBoxIcon.Error);
                return;
            }
            if (!File.Exists(mods.Path.FullName + @"\icon.png") || new FileInfo(mods.Path.FullName + @"\icon.png").Length > 524288)
            {
                MessageBoxX.Show("封面图片(icon.png)大于500kb,请修改后重试".Translate(), "MOD上传失败".Translate(), MessageBoxIcon.Error);
                return;
            }
            mods.GameVer = mw.version;
#if DEMO
            MessageBoxX.Show("经测试,除正式版均无创意工坊权限,此功能仅作为展示".Translate(), "特殊版无法上传创意工坊".Translate());
#endif

            uint currentAuthorId = SteamClient.SteamId.AccountId;
            if (mods.ItemID != 0 && mods.AuthorID != currentAuthorId)
            {
                MessageBoxX.Show("该 MOD 记录的作者与当前 Steam 账号不一致，无法更新".Translate(),
                    "MOD上传失败".Translate(), MessageBoxIcon.Error);
                return;
            }

            ButtonPublish.IsEnabled = false;
            ButtonPublish.Text = "正在验证".Translate();
            ProgressBarUpload.Visibility = Visibility.Visible;
            ProgressBarUpload.Value = 0;
            bool createdPrivateDraft = false;
            bool publishSubmissionStarted = false;
            long originalAuthorId = mods.AuthorID;

            try
            {
                if (mods.ItemID == 0)
                {
                    // Steam 只有创建物品后才会分配 workshopId。先创建不可见草稿，
                    // 完成服务端身份/名称绑定后再公开提交实际内容。
                    ButtonPublish.Text = "正在准备上传".Translate();
                    var texts = mods.GetWorkshopTexts(SteamApps.GameLanguage);
                    // 用带标题的语言创建草稿；其它语言只补充各自的文案。
                    foreach (var (language, text) in texts.OrderByDescending(x => x.Value.Title != null))
                    {
                        var draft = createdPrivateDraft ? new Editor(mods.ItemID) : Editor.NewCommunityFile.WithPrivateVisibility();
                        draft = draft.InLanguage(language);
                        if (text.Title != null)
                            draft = draft.WithTitle(text.Title);
                        if (text.Description != null)
                            draft = draft.WithDescription(text.Description);

                        var draftResult = await draft.SubmitAsync();
                        if (!draftResult.Success)
                        {
                            if (createdPrivateDraft)
                                await DeleteWorkshopDraftAsync(mods, mods.ItemID, originalAuthorId);
                            MessageBoxX.Show("{0} 准备WorkShop上传失败\n请检查网络后重试\n失败原因:{1}"
                                .Translate(mods.Name, draftResult.Result), "MOD上传失败 {0}".Translate(draftResult.Result));
                            return;
                        }
                        if (!createdPrivateDraft)
                        {
                            mods.ItemID = draftResult.FileId.Value;
                            mods.AuthorID = currentAuthorId;
                            createdPrivateDraft = true;
                            mods.WriteFile();
                        }
                    }
                }
                else
                    mods.WriteFile();

                ButtonPublish.Text = "正在验证".Translate();
                string checkKey = await mw.GenerateAuthKey();
                WorkshopUploadResponse verification = await WorkshopVerificationClient.RegisterUploadAsync(
                    mods.Path,
                    mods.ItemID,
                    SteamClient.SteamId.Value,
                    checkKey,
                    mw.version);

                if (!verification.Ok || !verification.CanUpload)
                {
                    if (createdPrivateDraft)
                        await DeleteWorkshopDraftAsync(mods, mods.ItemID, originalAuthorId);
                    MessageBoxX.Show(GetWorkshopUploadVerificationMessage(verification),
                        "MOD上传验证失败".Translate(), MessageBoxIcon.Warning);
                    return;
                }

                ButtonPublish.Text = "正在上传".Translate();
                ProgressBarUpload.Value = 0;
                var result = new Editor(mods.ItemID)
                    .WithPublicVisibility()
                    .WithPreviewFile(mods.Path.FullName + @"\icon.png")
                    .WithContent(mods.Path);

                foreach (string tag in mods.Tag)
                    result = result.WithTag(tag);
                publishSubmissionStarted = true;
                var r = await result.SubmitAsync(new ProgressClass(ProgressBarUpload));
                publishSubmissionStarted = false;
                if (r.Success)
                {
                    bool isNewUpload = createdPrivateDraft;
                    createdPrivateDraft = false;
                    string title = isNewUpload ? "MOD上传成功".Translate() : "MOD更新成功".Translate();
                    string prompt = isNewUpload
                        ? "{0} 成功上传至WorkShop服务器\n是否跳转至创意工坊页面进行编辑详细介绍和图标?".Translate(mods.Name)
                        : "{0} 成功上传至WorkShop服务器\n是否跳转至创意工坊页面进行编辑新内容?".Translate(mods.Name);
                    if (MessageBoxX.Show(prompt, title, MessageBoxButton.YesNo, MessageBoxIcon.Success) == MessageBoxResult.Yes)
                        ExtensionFunction.StartURL("https://steamcommunity.com/sharedfiles/filedetails/?id=" + r.FileId);
                }
                else
                {
                    if (createdPrivateDraft)
                        await DeleteWorkshopDraftAsync(mods, mods.ItemID, originalAuthorId);
                    MessageBoxX.Show("{0} 上传至WorkShop服务器失败\n请检查网络后重试\n请注意:上传和下载工坊物品可能需要良好的网络条件\n失败原因:{1}"
                        .Translate(mods.Name, r.Result), "MOD上传失败 {0}".Translate(r.Result));
                }
            }
            catch (Exception ex)
            {
                // 若公开提交已发出但结果不明，保留物品 ID，避免误删已上传的作品。
                if (createdPrivateDraft && !publishSubmissionStarted)
                    await DeleteWorkshopDraftAsync(mods, mods.ItemID, originalAuthorId);
                MessageBoxX.Show("无法连接创意工坊验证服务，已取消上传。\n{0}"
                    .Translate(ex.Message), "MOD上传验证失败".Translate(), MessageBoxIcon.Error);
            }
            finally
            {
                ButtonPublish.IsEnabled = true;
                ButtonPublish.Text = "任务完成".Translate();
                ProgressBarUpload.Visibility = Visibility.Collapsed;
            }
        }

        private void ButtonSteam_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!AllowChange || selectedModInfo == null)
                return;
            ExtensionFunction.StartURL("https://steamcommunity.com/sharedfiles/filedetails/?id=" + selectedModInfo.ItemID);
        }

        private async void ButtonAllow_Click(object sender, RoutedEventArgs e)
        {
            if (selectedModInfo is ModInfo info && await CheckPluginAsync(info))
            {
                ButtonAllow.Visibility = Visibility.Collapsed;
                ButtonRestart.Visibility = Visibility.Visible;
            }
        }

        private CancellationTokenSource? pluginCheck;

        private async Task<bool> CheckPluginAsync(ModInfo modInfo, bool detailsOnly = false)
        {
            if (pluginCheck != null) return false;
            using var cancellation = pluginCheck = new CancellationTokenSource();
            bool IsStale() => cancellation.IsCancellationRequested || selectedModInfo != modInfo;
            Cursor = Cursors.Wait;
            try
            {
                if (!detailsOnly)
                {
                    string? verificationError = await GetWorkshopVerificationErrorAsync(modInfo);
                    if (IsStale()) return false;
                    if (!string.IsNullOrWhiteSpace(verificationError))
                    {
                        MessageBoxX.Show("该 MOD 未通过创意工坊校验，无法启用：\n{0}".Translate(verificationError),
                            "启用模组失败".Translate(), MessageBoxIcon.Warning);
                        return false;
                    }
                }
                if (!modInfo.IsPlugin) return true;
                var result = (detailsOnly ? modInfo.CoreMod?.PluginScan : null) ??
                    await Task.Run(() => WorkshopProbablyCheck.Scan(modInfo.Path, cancellation.Token, mw.MODPath));
                if (IsStale()) return false;
                if (result.Blocked || detailsOnly)
                {
                    WorkshopProbablyCheck.ShowResult(this, modInfo.Name, result, false);
                    return false;
                }
                if (result.Files.Any(file => !file.Trusted) && !mw.Set.IsPassMOD(modInfo.Name))
                {
                    if (!WorkshopProbablyCheck.ShowResult(this, modInfo.Name, result, true)) return false;
                    // 确认只授权本次选中的 MOD；启动时仍重新检查 DLL。
                    if (IsStale()) return false;
                    mw.Set.PassMod(modInfo.Name);
                }
                return true;
            }
            finally
            {
                Cursor = null;
                pluginCheck = null;
            }
        }

        private async void ButtonPluginScan_Click(object sender, RoutedEventArgs e)
        {
            if (selectedModInfo is ModInfo info) await CheckPluginAsync(info, detailsOnly: true);
        }

        private void ButtonRestart_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBoxX.Show("是否退出游戏<虚拟桌宠模拟器>?\n请注意保存游戏".Translate(), "重启游戏".Translate(), MessageBoxButton.YesNo, MessageBoxIcon.Warning) == MessageBoxResult.Yes)
            {
                mw.Restart();
            }
        }

        public void UpdateMoveAreaText()
        {
            var mwCtrl = mw.Core.Controller as MWController;
            if (mwCtrl!.IsPrimaryScreen && !mwCtrl.AutoChangeWindow)
            {
                textMoveArea.Text = "主屏幕".Translate();
                return;
            }
            else if (mwCtrl.AutoChangeWindow)
            {
                textMoveArea.Text = "自动选择窗口".Translate();
                return;
            }
            var rect = mwCtrl.ScreenBorder;
            textMoveArea.Text = $"X:{rect.X};Y:{rect.Y};W:{rect.Width};H:{rect.Height}";
        }

        private void BtnSetMoveArea_Default_Click(object sender, RoutedEventArgs e)
        {
            var mwCtrl = mw.Core.Controller as MWController;
            mwCtrl!.ResetScreenBorder();
            UpdateMoveAreaText();
        }

        private void BtnSetMoveArea_DetectScreen_Click(object sender, RoutedEventArgs e)
        {
            var mwCtrl = mw.Core.Controller as MWController;
            mwCtrl!.SetNowScreenActivate();
            UpdateMoveAreaText();
        }

        internal static System.Reflection.FieldInfo? leftGetter, topGetter;
        private void BtnSetMoveArea_Window_Click(object sender, RoutedEventArgs e)
        {
            var wma = new winMoveArea(mw);
            var mwCtrl = mw.Core.Controller as MWController;
            if (!mwCtrl!.IsPrimaryScreen)
            {
                var rect = mwCtrl.ScreenBorder;
                wma.Width = rect.Width;
                wma.Height = rect.Height;
                wma.Left = rect.X;
                wma.Top = rect.Y;
            }
            wma.ShowDialog();
        }

        private void hyper_moreInfo(object sender, RoutedEventArgs e)
        {
            ExtensionFunction.StartURL("https://www.exlb.net/Diagnosis");
        }

        private readonly HotKeyTextBox[] builtInHotKeys;

        public new void Show()
        {
            AllowChange = false;
            TopMostBox.IsChecked = mw.Topmost;
            HitThroughBox.IsChecked = mw.HitThrough;
            MoveEventBox.IsChecked = mw.Main.MoveTimerSmartMove;
            RefreshHotKeyConflictUI();
            AllowChange = true;
            if (MainTab.SelectedIndex == 2)
            {
                voicetimer.Start();
            }
            base.Show();
        }

        private void WindowX_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Keyboard.ClearFocus();
            e.Cancel = mw.CloseConfirm;
            pluginCheck?.Cancel();
            voicetimer.Stop();
            Hide();
        }

        private void TopMostBox_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.SetTopMost(true);
            (mw.notifyIcon.ContextMenuStrip!.Items.Find("NotifyIcon_TopMost", false).First() as System.Windows.Forms.ToolStripMenuItem)!.Checked = true;
        }

        private void TopMostBox_Unchecked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.SetTopMost(false);
            (mw.notifyIcon.ContextMenuStrip!.Items.Find("NotifyIcon_TopMost", false).First() as System.Windows.Forms.ToolStripMenuItem)!.Checked = false;
        }

        private void ZoomSlider_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.SetZoomLevel(ZoomSlider.Value / 2);
        }

        private void PressLengthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!AllowChange)
                return;
            mw.Set.PressLength = (int)(PressLengthSlider.Value * 1000);
        }

        private void InteractionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!AllowChange)
                return;
            mw.Set.InteractionCycle = (int)(InteractionSlider.Value);
            CalTimeInteraction();
        }
        private void CalTimeInteraction()
        {
            var interact = (60 / mw.Set.LogicInterval);
            rTimeMinute.Text = interact.ToString("f2");
            RInter.Text = ((0.08 * mw.Set.InteractionCycle - 0.9) / interact * 2).ToString("f2");
        }
        #region Link
        private void Git_Click(object sender, RoutedEventArgs e)
        {
            ExtensionFunction.StartURL("https://github.com/LorisYounger/VPet/graphs/contributors");
        }

        private void Steam_Click(object sender, RoutedEventArgs e)
        {
            ExtensionFunction.StartURL("https://store.steampowered.com/app/1920960/_/");
        }

        private void Github_Click(object sender, RoutedEventArgs e)
        {
            ExtensionFunction.StartURL("https://github.com/LorisYounger/VPet");
        }

        private void LB_Click(object sender, RoutedEventArgs e)
        {
            ExtensionFunction.StartURL("https://space.bilibili.com/609610777");
        }

        private void VPET_Click(object sender, RoutedEventArgs e)
        {
            ExtensionFunction.StartURL("https://www.exlb.net/");
        }
        private void VUP_Click(object sender, RoutedEventArgs e)
        {
            ExtensionFunction.StartURL("https://store.steampowered.com/app/1352140/_/");
        }

        private void Group_Click(object sender, RoutedEventArgs e)
        {
            if (LocalizeCore.CurrentCulture.StartsWith("zh"))
                ExtensionFunction.StartURL("https://space.bilibili.com/690425399");
            else
                ExtensionFunction.StartURL("https://github.com/LorisYounger/VPet");
        }
        #endregion        

        private void CalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!AllowChange)
                return;
            mw.Set.SetLogicInterval(CalSlider.Value);
            CalTimeInteraction();
        }

        private void MoveEventBox_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.SetAllowMove(MoveEventBox.IsChecked == true);
        }

        private void SmartMoveEventBox_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.SetSmartMove(SmartMoveEventBox.IsChecked == true);
        }

        private void CBSmartMove_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.SetSmartMoveInterval((int)((ComboBoxItem)CBSmartMove.SelectedItem).Tag);
        }


        public void GenStartUP()
        {
            mw.Set["v"][(gbol)"newverstartup"] = true;
            var path = Environment.GetFolderPath(Environment.SpecialFolder.Startup) + @"\VPET_Simulator.lnk";
            if (mw.Set.StartUPBoot)
            {
                if (File.Exists(path))
                    File.Delete(path);
                var link = (IShellLink)new ShellLink();
                if (mw.Set.StartUPBootSteam)
                {
                    link.SetPath(ExtensionValue.BaseDirectory + @"\VPet.Solution.exe");
                    link.SetArguments("launchsteam");
                }
                else
                    link.SetPath(System.Reflection.Assembly.GetExecutingAssembly().Location.Replace(".dll", ".exe"));

                link.SetDescription("VPet Simulator");
                link.SetIconLocation(ExtensionValue.BaseDirectory + @"vpeticon.ico", 0);
                try
                {
                    var file = (IPersistFile)link;
                    file.Save(path, false);
                }
                catch
                {
                    MessageBox.Show("创建快捷方式失败,权限不足\n请以管理员身份运行后重试".Translate(), "权限不足".Translate());
                }
            }
            else
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }
        private void StartUpBox_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            if (StartUpBox.IsChecked == true)
                if (MessageBoxX.Show("该游戏随着开机启动该程序\r如需卸载游戏\r请关闭该选项".Translate() + "\n------\n" + "我已确认,并在卸载游戏前会关闭该功能".Translate(), "开机启动重要消息".Translate(),
                    MessageBoxButton.YesNo, MessageBoxIcon.Warning) != MessageBoxResult.Yes)
                {
                    StartUpBox.IsChecked = false;
                    return;
                }
            //else
            //{
            //    mf.Set["SingleTips"][(gint)"open"] = 1;
            //    MessageBoxX.Show("游戏开机启动的实现方式是创建快捷方式,不是注册表,更健康,所以游戏卸了也不知道\n如果游戏打不开,可以去这里手动删除游戏开机启动快捷方式:\n%appdata%\\Microsoft\\Windows\\Start Menu\\Programs\\Startup\\".Translate()
            //        , "关于卸载不掉的问题是因为开启了开机启动".Translate(), MessageBoxIcon.Info);
            //}

            mw.Set.StartUPBoot = StartUpBox.IsChecked == true;
            GenStartUP();
        }

        private void StartUpSteamBox_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.StartUPBootSteam = StartUpSteamBox.IsChecked == true;
            GenStartUP();
        }
        private int petboxbef;
        private void petbox_back()
        {
            AllowChange = false;
            PetBox.SelectedIndex = petboxbef;
            AllowChange = true;
        }
        private void LoadMutiUI()
        {
            LBHave.Items.Clear();
            foreach (var str in App.MutiSaves)
            {
                var rn = str.Translate();
                if (str == "")
                    rn = "默认存档".Translate();
                if (str == mw.PrefixSave.Trim('-'))
                    rn += " (" + "当前存档".Translate() + ')';
                LBHave.Items.Add(rn);
            }
        }
        private void PetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;

            var petloader = mw.Pets.Find(x => x.Name == mw.Set.PetGraph);
            petloader ??= mw.Pets[0];

            if (mw.PrefixSave == "" && petloader.PetName != mw.Pets[PetBox.SelectedIndex].PetName)
            {//多一个名称判断, 如果宠物名称一致,则切换皮肤不提示多开
                switch (MessageBoxX.Show("是否多开一个新的桌宠使用 {0} 皮肤\n各自存档独立保存,互不影响\n支持同时显示多个宠物".Translate(mw.Pets[PetBox.SelectedIndex].Name.Translate()),
                    "是否多开".Translate(), MessageBoxButton.YesNoCancel))
                {
                    case MessageBoxResult.Yes:
                        var savename = mw.Pets[PetBox.SelectedIndex].Name;
                        petbox_back();
                        //如果有这个皮肤的多开,自动多开
                        if (App.MutiSaves.Contains(savename))
                        {
                            if (App.MainWindows.FirstOrDefault(x => x.PrefixSave.Trim('-') == savename) != null)
                            {
                                MessageBoxX.Show("当前多开已经加载".Translate());
                            }
                            else
                                new MainWindow(savename, mw).Show();
                            return;
                        }
                        foreach (var c in @"()#:|/\?*<>-")
                            if (savename.Contains(c))
                            {
                                MessageBoxX.Show("存档名不能包括特殊符号".Translate());
                                return;
                            }
                        var lps = new LPS(mw.Set.ToString());
                        lps.SetInt("savetimes", 0);
                        lps["gameconfig"].SetString("petgraph", savename);
                        File.WriteAllText(ExtensionValue.BaseDirectory + @$"\Setting-{savename}.lps", lps.ToString());
                        App.MutiSaves.Add(savename);
                        new MainWindow(savename, mw).Show();
                        LoadMutiUI();
                        return;
                    case MessageBoxResult.No:
                        break;
                    default:
                        petbox_back();
                        return;
                }
            }


            bool ischangename = mw.Core.Save!.Name == petloader.PetName.Translate();
            petboxbef = PetBox.SelectedIndex;
            mw.Set.PetGraph = mw.Pets[petboxbef].Name;
            PetIntor.Text = mw.Pets[petboxbef].Intor.Translate();
            ButtonRestartGraph.Visibility = Visibility.Visible;

            if (ischangename)
            {
                mw.Core.Save!.Name = mw.Pets[petboxbef].PetName.Translate();
                TextBoxPetName.Text = mw.Core.Save!.Name;
                if (mw.IsSteamUser)
                    SteamFriends.SetRichPresence("username", mw.Core.Save!.Name);
            }
        }

        private void TextBoxPetName_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Core.Save!.Name = TextBoxPetName.Text;
            if (mw.IsSteamUser)
                SteamFriends.SetRichPresence("username", mw.Core.Save!.Name);
        }

        private void RefreshHotKeyConflictUI()
        {
            void Update(HotKeyTextBox box)
            {
                if (mw.IsHotKeyConflicted(box.Text))
                {
                    box.Foreground = Brushes.IndianRed;
                    box.ToolTip = "当前快捷键与其他程序冲突，已自动停用".Translate();
                }
                else
                {
                    box.ClearValue(ForegroundProperty);
                    box.ToolTip = null;
                }
            }

            foreach (var box in builtInHotKeys)
                Update(box);
            foreach (DIYViewer dv in StackDIY.Children)
                Update(dv.TextHotKey);
        }

        private void BuiltInHotKey_Committed(HotKeyTextBox box, bool changed)
        {
            if (changed)
            {
                string key = (string)box.Tag;
                var hk = mw.Set["hotkey"];
                if (string.IsNullOrWhiteSpace(box.Text))
                    hk.Remove(key);
                else
                    hk.SetString(key, box.Text);
            }
            var failed = mw.ReloadHotKeys();
            RefreshHotKeyConflictUI();
            if (changed && !string.IsNullOrWhiteSpace(box.Text) && failed.Count > 0)
                MessageBoxX.Show("以下快捷键已被其他程序占用，暂时无法生效".Translate() + ":\n" + string.Join("\n", failed), "快捷键冲突".Translate());
        }

        private void DIYHotKey_Committed(HotKeyTextBox box, bool changed)
        {
            if (changed)
                SaveDIY(showConflict: !string.IsNullOrWhiteSpace(box.Text));
            else
            {
                mw.ReloadHotKeys();
                RefreshHotKeyConflictUI();
            }
        }

        private void SaveDIY(bool showConflict = true)
        {
            mw.Set["diy"].Clear();
            mw.Set["diy_hotkey"].Clear();
            foreach (DIYViewer dv in StackDIY.Children)
            {
                var sub = dv.ToSub();
                mw.Set["diy"].Add(sub);
                if (!string.IsNullOrWhiteSpace(dv.HotKey))
                    mw.Set["diy_hotkey"].SetString(sub.Name, dv.HotKey);
            }
            mw.LoadDIY();
            var failed = mw.ReloadHotKeys();
            RefreshHotKeyConflictUI();
            if (showConflict && failed.Count > 0)
                MessageBoxX.Show("以下快捷键已被其他程序占用，暂时无法生效".Translate() + ":\n" + string.Join("\n", failed), "快捷键冲突".Translate());
        }

        private void DIY_ADD_Click(object sender, RoutedEventArgs e)
        {
            StackDIY.Children.Add(new DIYViewer(mw.UnregisterHotKeys, DIYHotKey_Committed));
        }

        private void DIY_Save_Click(object sender, RoutedEventArgs e)
        {
            SaveDIY();
        }


        private void ChatGPT_Reset_Click(object sender, RoutedEventArgs e)
        {
            switch (mw.Set["CGPT"][(gstr)"type"])
            {
                //case "API":
                //    new winCGPTSetting(mf).ShowDialog();
                //    break;
                case "DIY":
                    if (mw.TalkBoxCurr != null)
                        mw.TalkBoxCurr.Setting();
                    else
                        ExtensionFunction.StartURL("https://steamcommunity.com/app/1920960/workshop/");
                    break;
                case "LB":
                    //Task.Run(() =>
                    //{
                    //    if (((TalkBox)mf.TalkBox).ChatGPT_Reset())
                    //    {
                    //        ((TalkBox)mf.TalkBox).btn_startup.Visibility = Visibility.Visible;
                    //        MessageBoxX.Show("桌宠重置成功".Translate());
                    //    }
                    //});
                    //((TalkSelect)mf.TalkBox).RelsTime
                    break;
                case "OFF":
                default:
                    break;
            }
        }

        private void CGPType_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            if (RBCGPTUseLB.IsChecked == true)
            {
                mw.Set["CGPT"][(gstr)"type"] = "LB";
            }
            else if (RBCGPTDIY.IsChecked == true)
            {
                mw.Set["CGPT"][(gstr)"type"] = "DIY";
            }
            //else if (RBCGPTUseAPI.IsChecked == true)
            //{
            //    mf.Set["CGPT"][(gstr)"type"] = "API";
            //}
            else
            {
                mw.Set["CGPT"][(gstr)"type"] = "OFF";
            }


            switch (mw.Set["CGPT"][(gstr)"type"])
            {
                //case "API":
                //    BtnCGPTReSet.IsEnabled = true;
                //    BtnCGPTReSet.Content = "打开 ChatGPT API 设置".Translate();
                //    if (mf.TalkBox != null)
                //        mf.Main.ToolBar.MainGrid.Children.Remove(mf.TalkBox);
                //    mf.TalkBox = new TalkBoxAPI(mf);
                //    mf.Main.ToolBar.MainGrid.Children.Add(mf.TalkBox);
                //    break;
                case "DIY":
                    BtnCGPTReSet.IsEnabled = true;
                    mw.RemoveTalkBox();
                    BtnCGPTReSet.Content = "打开 {0} 设置".Translate(mw.TalkBoxCurr?.APIName ?? "Steam Workshop");
                    mw.LoadTalkDIY();
                    break;
                case "LB":
                    mw.RemoveTalkBox();
                    BtnCGPTReSet.IsEnabled = true;
                    BtnCGPTReSet.Content = "初始化桌宠聊天程序".Translate();
                    mw.TalkBox = new TalkSelect(mw);
                    mw.Main.ToolBar!.MainGrid.Children.Add(mw.TalkBox);
                    break;
                case "OFF":
                default:
                    mw.RemoveTalkBox();
                    BtnCGPTReSet.IsEnabled = false;
                    BtnCGPTReSet.Content = "聊天框已关闭".Translate();
                    break;
            }
        }

        private Action? FindPluginSetting(CoreMOD selectedMod)
        {
            foreach (var plugin in mw.Plugins)
                if (plugin.PluginName == selectedMod.Name && plugin.GetType().GetMethod(nameof(MainPlugin.Setting))!.DeclaringType != typeof(MainPlugin)
                    && plugin.GetType().Assembly.Location.Contains(selectedMod.Path.FullName))
                    return plugin.Setting;

            foreach (var host in mw.UnifiedHosts)
                if (host.Plugin.PluginName == selectedMod.Name && host.Plugin.GetType().GetMethod(nameof(UnifiedPlugin.Setting))!.DeclaringType != typeof(UnifiedPlugin)
                    && host.Plugin.GetType().Assembly.Location.Contains(selectedMod.Path.FullName))
                    return host.Plugin.Setting;
            return null;
        }

        private void ButtonSetting_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (mod != null)
                FindPluginSetting(mod)?.Invoke();
        }

        private void StartPlace_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            if (StartPlace.IsChecked == true)
            {
                mw.Set.StartRecordLast = true;
                TextBoxStartUpX.IsEnabled = false;
                TextBoxStartUpY.IsEnabled = false;
                BtnStartUpGet.IsEnabled = false;
            }
            else
            {
                mw.Set.StartRecordLast = false;
                TextBoxStartUpX.IsEnabled = true;
                TextBoxStartUpY.IsEnabled = true;
                BtnStartUpGet.IsEnabled = true;
            }
        }

        private void TextBoxStartUp_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            if (double.TryParse(TextBoxStartUpX.Text, out double x) && double.TryParse(TextBoxStartUpY.Text, out double y))
                mw.Set.StartRecordPoint = new Point(x, y);
        }

        private void BtnStartUpGet_Click(object sender, RoutedEventArgs e)
        {
            AllowChange = false;
            TextBoxStartUpX.Text = mw.Left.ToString();
            TextBoxStartUpY.Text = mw.Top.ToString();
            mw.Set.StartRecordPoint = new Point(mw.Left, mw.Top);
            AllowChange = true;
        }

        private void CalFunctionBox_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            bool enabled = CalFunctionBox.IsChecked == true;
            mw.Set.SetEnableFunction(enabled);
            combCalFunState.IsEnabled = !enabled;
        }

        private void SwitchMsgOut_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.MessageBarOutside = SwitchMsgOut?.IsChecked ?? false;
            if (SwitchMsgOut?.IsChecked ?? false)
                mw.Main.MsgBar?.SetPlaceOUT();
            else
                mw.Main.MsgBar?.SetPlaceIN();
        }

        private void numBackupSaveMaxNum_ValueChanged(object sender, Panuon.WPF.SelectedValueChangedRoutedEventArgs<double?> e)
        {
            if (!AllowChange)
                return;
            mw.Set.BackupSaveMaxNum = (int)(numBackupSaveMaxNum?.Value ?? 0);
        }
        private void BtnOpenSaveManager_Click(object sender, RoutedEventArgs e)
        {
            new winSaveManager(mw).ShowDialog();
        }

        private void Mod_Click(object sender, RoutedEventArgs e)
        {
            List<string> list = new List<string>();
            foreach (CoreMOD mod in mw.CoreMODs)
            {
                foreach (string str in mod.Author.Split(','))
                    list.Add(str.Trim());
            }
            list = list.Distinct().ToList();
            MessageBoxX.Show(string.Join("\n", list), "感谢以下MOD开发人员".Translate());
        }

        private void Using_Click(object sender, RoutedEventArgs e)
        {
            string NormalizeDllName(string dll)
            {
                var fileName = Path.GetFileName(dll);
                if (string.IsNullOrWhiteSpace(fileName))
                    fileName = dll;
                return Path.GetFileNameWithoutExtension(fileName) ?? fileName;
            }

            var rows = CoreMOD.LoadedDLL
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(NormalizeDllName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(name => ExtensionValue.DllReferenceDescriptions.TryGetValue(name, out var description)
                    ? $"> {name}\n{description}"
                    : $"> {name}.dll")
                .ToList();

            MessageBoxX.Show(string.Join("\n", rows), "DLL引用名单".Translate());
        }

        private void combCalFunState_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.CalFunState = (IGameSave.ModeType)combCalFunState.SelectedIndex;
            mw.Main.NoFunctionMOD = (IGameSave.ModeType)combCalFunState.SelectedIndex;
            mw.Main.EventTimer_Elapsed();
        }

        private void HitThroughBox_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set["v"][(gbol)"HitThrough"] = true;
            mw.Set.HitThrough = HitThroughBox.IsChecked ?? false;
            if (HitThroughBox.IsChecked ?? false != mw.HitThrough)
                mw.SetTransparentHitThrough();
            if (HitThroughBox.IsChecked ?? false)
                PetHelperBox.IsChecked = true;
        }

        private void PetHelperBox_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            if (PetHelperBox.IsChecked == true)
            {
                mw.Set.PetHelper = true;
                mw.LoadPetHelper();
            }
            else
            {
                mw.Set.PetHelper = false;
                mw.petHelper?.Close();
                mw.petHelper = null;
            }
        }

        private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.SetLanguage((string)LanguageBox.SelectedItem);
            TextBoxPetName.Text = mw.Core.Save!.Name;
            ButtonRestartGraph.Visibility = Visibility.Visible;

        }

        private void MainTab_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            voicetimer.Stop();
            switch (MainTab.SelectedIndex)
            {
                case 2://启动音量探测
                    voicetimer.Start();
                    break;
                case 4:
                    if (mw.HashCheck)
                    {
                        RHashCheck.Text = "通过".Translate();
                    }
                    else
                    {
                        RHashCheck.Text = "失败".Translate();
                    }
                    break;
            }
        }
        DispatcherTimer voicetimer;

        private void VoiceCatchSilder_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!AllowChange)
                return;
            mw.Set.MusicCatch = VoiceCatchSilder.Value;
            mw.Set.MusicMax = VoiceMaxSilder.Value;
        }

        private void cleancache_click(object sender, RoutedEventArgs e)
        {
            mw.Set.LastCacheDate = DateTime.MinValue;
            MessageBoxX.Show("清理指令已下达,下次启动桌宠时生效".Translate());
        }

        private void SliderResolution_MouseUp(object sender, MouseButtonEventArgs e)
        {
            mw.Set.Resolution = (int)SliderResolution.Value;
            ButtonRestartGraph.Visibility = Visibility.Visible;
        }

        private void save_click(object sender, RoutedEventArgs e)
        {
            mw.Save();
            MessageBoxX.Show("保存成功".Translate());
        }

        private void swAutoCal_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set["gameconfig"].SetBool("noAutoCal", !(swAutoCal.IsChecked ?? false));
        }

        private void restart_click(object sender, RoutedEventArgs e)
        {
            if (MessageBoxX.Show("是否重置游戏数据重新开始?".Translate(), "重新开始".Translate(), MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                var oldsave = mw.GameSavesData;
                mw.GameSavesData = new GameSave_v2(mw.Core.Save!.Name);
                mw.Core.Save = mw.GameSavesData.GameSave;
                mw.GameSavesData.GameSave.Event_LevelUp += mw.LevelUP;

                if (oldsave.HashCheck) // 对于重开无作弊的玩家保留统计
                {
                    mw.GameSavesData.Statistics = oldsave.Statistics;
                    if (oldsave.GameSave.Money > 10000000 || oldsave.GameSave.Money < -1000000000 || oldsave.GameSave.Exp > 100000000 || oldsave.GameSave.Exp < -10000000000)
                    {
                        mw.Core.Save!.Money = 10000;
                        mw.Core.Save!.Exp = 10000;
                    }
                }
                mw.HashCheck = true;
                MessageBoxX.Show("重置成功".Translate());
            }
        }

        private void cbTalkSendShortcut_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AllowChange && cbTalkSendShortcut.SelectedValue is ModifierKeys modifiers)
                mw.Set["CGPT"].SetInt("sendmodifier", (int)modifiers);
        }

        private void cbChatAPISelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.TalkAPIIndex = cbChatAPISelect.SelectedIndex;
            mw.Set["CGPT"][(gstr)"DIY"] = mw.TalkBoxCurr?.APIName ?? "";
            if (RBCGPTDIY.IsChecked == true)
                mw.LoadTalkDIY();
            BtnCGPTReSet.Content = "打开 {0} 设置".Translate(mw.TalkBoxCurr?.APIName ?? "Steam Workshop");

        }

        private void btn_muti_open_click(object sender, RoutedEventArgs e)
        {
            if (LBHave.SelectedIndex == -1)
                return;
            if (LBHave.SelectedIndex >= App.MutiSaves.Count)
            {
                LoadMutiUI();
                return;
            }
            var str = App.MutiSaves[LBHave.SelectedIndex];
            if (str.EndsWith(")") || App.MainWindows.FirstOrDefault(x => x.PrefixSave.Trim('-') == str) != null)
            {
                MessageBoxX.Show("当前多开已经加载".Translate());
                return;
            }
            new MainWindow(str, mw).Show();
        }

        private void btn_mutinew_click(object sender, RoutedEventArgs e)
        {
            var savename = TBNew.Text;
            foreach (var c in @"()#:|/\?*<>-")
                if (savename.Contains(c))
                {
                    MessageBoxX.Show("存档名不能包括特殊符号".Translate());
                    return;
                }
            if (App.MutiSaves.FirstOrDefault(x => x.ToLowerInvariant() == savename.ToLowerInvariant()) != null)
            {
                MessageBoxX.Show("存档名重复".Translate());
                return;
            }

            var lps = new LPS(mw.Set);
            lps.SetInt("savetimes", 0);
            File.WriteAllText(ExtensionValue.BaseDirectory + @$"\Setting-{savename}.lps", lps.ToString());
            App.MutiSaves.Add(savename);
            new MainWindow(savename, mw).Show();
        }

        private void btn_mutidel_Click(object sender, RoutedEventArgs e)
        {
            if (LBHave.SelectedIndex == -1)
                return;
            if (LBHave.SelectedIndex >= App.MutiSaves.Count)
            {
                LoadMutiUI();
                return;
            }
            var str = App.MutiSaves[LBHave.SelectedIndex];
            if (str == "默认存档".Translate())
            {
                MessageBoxX.Show("默认存档无法删除,请使用重新开始功能重新开始游戏".Translate());
                return;
            }
            if (str.EndsWith(")") || App.MainWindows.FirstOrDefault(x => x.PrefixSave.Trim('-') == str) != null)
            {
                MessageBoxX.Show("当前多开已经加载,请先关闭改多开后重试".Translate());
                return;
            }
            if (!App.MutiSaves.Contains(str))
            {
                LoadMutiUI();
                return;
            }
            if (MessageBoxX.Show("是否删除当前选择({0})的多开存档?".Translate(str), "删除前确认".Translate(), MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                File.Delete(ExtensionValue.BaseDirectory + @$"\Setting-{str}.lps");
                App.MutiSaves.Remove(str);
                LoadMutiUI();
            }
        }

        private void btn_muti_master_click(object sender, RoutedEventArgs e)
        {
            if (LBHave.SelectedIndex == -1)
                return;
            if (LBHave.SelectedIndex >= App.MutiSaves.Count)
            {
                LoadMutiUI();
                return;
            }
            var str = App.MutiSaves[LBHave.SelectedIndex];
            foreach (var sp in new DirectoryInfo(ExtensionValue.BaseDirectory).GetFiles("startup_*"))
            {
                sp.Delete();
            }
            if (str != "")
                File.Create(ExtensionValue.BaseDirectory + @"\startup_" + str).Close();
            MessageBoxX.Show("已将当前选择 {0} 设为默认启动存档".Translate(str.Translate()));
        }

        private void btn_fixdata_Click(object sender, RoutedEventArgs e)
        {
            //先拿玩家游戏时间
            int playtime;
            try
            {
                string _url = "https://aiopen.vpet.online/VPet/GetPlayTime?steamid=" + SteamClient.SteamId.Value;
#pragma warning disable SYSLIB0014 // 类型或成员已过时
                var request = (HttpWebRequest)WebRequest.Create(_url);
#pragma warning restore SYSLIB0014 // 类型或成员已过时
                request.Method = "GET";
                string responseString;
                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    responseString = new StreamReader(response.GetResponseStream(), Encoding.UTF8).ReadToEnd();
                    response.Dispose();
                }
                playtime = int.Parse(responseString);
            }
            catch
            {
                MessageBoxX.Show("获取玩家游戏时间失败,请检查网络连接或稍后再试".Translate());
                return;
            }
            if (playtime <= 0) return;
            long playtimeSeconds = (long)playtime * 60;
            int playtimeHours = playtime / 60;
            if (mw.GameSavesData.HashCheck)
            {
                long minutes = mw.GameSavesData.Statistics[(gi64)"stat_total_time"] / 60;
                if (minutes < playtime)
                {
                    mw.GameSavesData.Statistics[(gi64)"stat_total_time"] = playtimeSeconds;
                    MessageBoxX.Show("陪伴时长已更新".Translate() + $"\n{minutes}Min->{playtime}Min", "修复成功".Translate());
                }
                else
                    MessageBoxX.Show("当前游戏时间已经大于Steam服务器记录时间,无需修复".Translate());
                if (mw.GameSavesData.GameSave.LikabilityMax < 100 + playtimeHours)
                    mw.GameSavesData.GameSave.LikabilityMax = 100 + playtimeHours;
            }
            else
            {
                GameSave_v2 ogs = mw.GameSavesData;
                var ngs = new GameSave_v2(ogs.GameSave.Name);
                ngs.GameSave.HostName = ogs.GameSave.HostName;
                ngs.Data = ogs.Data;
                ngs.Data.Remove("hash");
                ngs.GameSave.Event_LevelUp += mw.LevelUP;

                //同步等级（按2小时=1级计算上限）
                int newlevel = playtime / 120;
                int newmaxlevel = 0;
                if (newlevel > 0)
                {
                    while (newlevel > newmaxlevel * 100 + 1000)
                    {
                        newlevel -= newmaxlevel * 100 + 1000;
                        newmaxlevel++;
                    }
                    int oldLevelMax = Math.Max(0, ogs.GameSave.LevelMax);
                    int oldLevel = Math.Max(1, ogs.GameSave.Level);
                    if (oldLevelMax > newmaxlevel)
                    {
                        ngs.GameSave.LevelMax = newmaxlevel;
                        ngs.GameSave.Level = newlevel;
                    }
                    else if (oldLevelMax == newmaxlevel)
                    {
                        ngs.GameSave.LevelMax = newmaxlevel;
                        ngs.GameSave.Level = Math.Min(newlevel, oldLevel);
                    }
                    else
                    {
                        ngs.GameSave.LevelMax = oldLevelMax;
                        ngs.GameSave.Level = Math.Min(oldLevel, oldLevelMax * 100 + 1000);
                    }
                }
                //同步金钱（根据当前等级计算上限）
                double newmoney = (200.0 * ngs.GameSave.Level - 100.0) * (ngs.GameSave.LevelMax + 1);
                ngs.GameSave.Money = double.IsFinite(ogs.GameSave.Money)
                    ? Math.Clamp(ogs.GameSave.Money, 0, newmoney)
                    : 0;
                if (ngs.Data.FindLine("travelpet_save") != null)
                    ngs.Data[(gdbe)"travelpet_fixdata_money_cap"] = newmoney;
                //好感度最大值(1h=+1)
                ngs.GameSave.LikabilityMax += playtimeHours;
                if (double.IsFinite(ogs.GameSave.Likability))
                    ngs.GameSave.Likability = ogs.GameSave.Likability;

                //保留全部正常统计项，丢弃脏键、负值、非有限数、超总时长子时长及越界值
                foreach (var (key, value) in ogs.Statistics.Data)
                {
                    if (string.IsNullOrWhiteSpace(key) || value?.Value == null)
                        continue;
                    if (key is "autofeel" or "stat_time" or "stat_total_time" or "stat_money" or "stat_level" or "stat_likability")
                        continue;
                    double num;
                    if (value.Value is string s)
                    {
                        if (!double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out num))
                            continue;
                    }
                    else
                        num = value.GetDouble();
                    if (!double.IsFinite(num) || num < 0)
                        continue;
                    if (key is "stat_work_time" or "stat_study_time" or "stat_sleep_time"
                        or "eval_longest_session_seconds" or "eval_recent_7_days_seconds" or "eval_recent_30_days_seconds"
                        || key.StartsWith("eval_day_", StringComparison.Ordinal)
                        || key.StartsWith("eval_month_", StringComparison.Ordinal))
                    {
                        if (num > playtimeSeconds)
                            continue;
                    }
                    else if (key is "eval_work_completion_rate" or "eval_study_completion_rate")
                    {
                        if (num > 1)
                            continue;
                    }
                    else if (key != "stat_move_length" && (key.StartsWith("stat_", StringComparison.Ordinal) || key.StartsWith("buy_", StringComparison.Ordinal)))
                    {
                        if (num > int.MaxValue)
                            continue;
                    }
                    ngs.Statistics.Data[key] = value;
                }
                ngs.Statistics[(gi64)"stat_total_time"] = playtimeSeconds;
                ngs.Statistics["stat_money"] = (SetObject)ngs.GameSave.Money;
                ngs.Statistics["stat_level"] = ngs.GameSave.Level;
                ngs.Statistics["stat_likability"] = ngs.GameSave.Likability;

                mw.GameSavesData = ngs;
                mw.Core.Save = ngs.GameSave;
                mw.HashCheck = true;
                if (mw.IsSteamUser)
                    SteamFriends.SetRichPresence("lv", $" (lv{ngs.GameSave.Level})");

                MessageBoxX.Show("数据修复成功".Translate());
            }
        }

        private void ConsoleBox_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.DeBug = ConsoleBox.IsChecked ?? false;
        }

        private void TextBoxHostName_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.GameSavesData.GameSave.HostName = TextBoxHostName.Text;
        }

        private void TextBoxHostBDay_SelectedDateTimeChanged(object sender, Panuon.WPF.SelectedValueChangedRoutedEventArgs<DateTime?> e)
        {
            if (!AllowChange || TextBoxHostBDay.SelectedDateTime == null)
                return;
            mw.GameSavesData.SetDateTime("HostBDay", TextBoxHostBDay.SelectedDateTime.Value);
        }

        private void SwitchOpacityHitThrough_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.OpacityHitThrough = SwitchOpacityHitThrough.IsChecked == true;
        }

        private void SwitchAutoHitThrough_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.AutoHitThrough = SwitchAutoHitThrough.IsChecked == true;
            mw.ApplyAutoHitThroughSetting();
        }

        private void SwitchOpacity_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            if (SwitchOpacity.IsChecked == true)
            {
                mw.Set.OpacityHitThrough = true;
                mw.Set.OpacityMain = true;
                SwitchOpacityHitThrough.IsChecked = true;
                mw.Opacity = mw.Set.Opacity;
            }
            else
            {
                mw.Set.OpacityMain = false;
                mw.Opacity = 1;
            }
        }

        private void OpacitySlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            mw.Set.Opacity = OpacitySlider.Value;
            if (mw.Set.OpacityMain)
                mw.Opacity = mw.Set.Opacity;
        }

        private void AutoChangeWindowEvent_Checked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            if (AutoChangeWindowEvent.IsChecked == true)
            {
                mw.Set.AutoChangeWindow = true;
            }
            else
            {
                mw.Set.AutoChangeWindow = false;
            }
            UpdateMoveAreaText();
        }

        private async void BC_Click(object sender, RoutedEventArgs e)
        {
            string checkKey = await mw.GenerateAuthKey();
            ExtensionFunction.StartURL($"https://bettercontribution.exlb.net/shop#steamid={mw.SteamID}&checkkey={Uri.EscapeDataString(checkKey)}&lang={LocalizeCore.CurrentCulture}");
        }

        private async void TC_Click(object sender, RoutedEventArgs e)
        {
            string checkKey = await mw.GenerateAuthKey();
            ExtensionFunction.StartURL($"https://TransContribution.exlb.net/#steamid={mw.SteamID}&checkkey={Uri.EscapeDataString(checkKey)}&lang={LocalizeCore.CurrentCulture}");
        }

        private async void VV_Click(object sender, RoutedEventArgs e)
        {
            string checkKey = await mw.GenerateAuthKey();
            ExtensionFunction.StartURL($"https://vpetvote.exlb.net/#steamid={mw.SteamID}&checkkey={Uri.EscapeDataString(checkKey)}&lang={LocalizeCore.CurrentCulture}");
        }

        private void ButtonReLS_Click(object sender, RoutedEventArgs e)
        {
            workshopVerificationErrors.Clear();
            ShowModList();
        }

        private void tb_seach_mod_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!AllowChange)
                return;
            RenderModList(selectedModInfo?.Path.FullName, tb_seach_mod.Text);
        }

        private void SwitchHideFromTaskControl_OnChecked(object sender, RoutedEventArgs e)
        {
            if (!AllowChange)
                return;
            mw.Set.HideFromTaskControl = SwitchHideFromTaskControl.IsChecked == true;
            ButtonRestartGraph.Visibility = Visibility.Visible;
        }


    }
}
