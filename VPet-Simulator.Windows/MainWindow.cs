using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using NAudio.CoreAudioApi;
using Panuon.WPF.UI;
using Steamworks;
using Steamworks.Data;
using Steamworks.ServerList;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Web;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;
using static VPet_Simulator.Core.GraphHelper;
using static VPet_Simulator.Core.GraphInfo;
using static VPet_Simulator.Windows.Interface.Food;
using static VPet_Simulator.Windows.Interface.Photo.UnlockCondition;
using Application = System.Windows.Application;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;
using ContextMenu = System.Windows.Forms.ContextMenuStrip;
using Image = System.Windows.Controls.Image;
using Line = LinePutScript.Line;
using MenuItem = System.Windows.Forms.ToolStripMenuItem;
using MessageBox = System.Windows.MessageBox;
using Timer = System.Timers.Timer;
using ToolBar = VPet_Simulator.Core.ToolBar;
using WpfMenuItem = System.Windows.Controls.MenuItem;

namespace VPet_Simulator.Windows
{
    public partial class MainWindow : IMainWindow
    {

        /// <summary>
        /// 加载主题
        /// </summary>
        /// <param name="themename">主题名称</param>
        public void LoadTheme(string themename)
        {
            Theme? ctheme = Themes.Find(x => x.xName == themename);
            if (ctheme == null)
            {
                return;
            }
            Theme = ctheme;

            //加载图片包
            ImageSources.AddSources(ctheme.Images);

            //阴影颜色
            Application.Current.Resources["ShadowColor"] = Function.HEXToColor('#' + ctheme.ThemeColor[(gstr)"ShadowColor"]);

            foreach (ILine lin in ctheme.ThemeColor.Assemblage.FindAll(x => !x.Name.Contains("Color")))
                Application.Current.Resources[lin.Name] = new SolidColorBrush(Function.HEXToColor('#' + lin.info));

            //系统生成部分颜色
            Color c = Function.HEXToColor('#' + ctheme.ThemeColor["Primary"].info);
            c.A = 204;
            Application.Current.Resources["PrimaryTrans"] = new SolidColorBrush(c);
            c.A = 44;
            Application.Current.Resources["PrimaryTrans4"] = new SolidColorBrush(c);
            c.A = 170;
            Application.Current.Resources["PrimaryTransA"] = new SolidColorBrush(c);
            c.A = 238;
            Application.Current.Resources["PrimaryTransE"] = new SolidColorBrush(c);

            c = Function.HEXToColor('#' + ctheme.ThemeColor["Secondary"].info);
            c.A = 204;
            Application.Current.Resources["SecondaryTrans"] = new SolidColorBrush(c);
            c.A = 44;
            Application.Current.Resources["SecondaryTrans4"] = new SolidColorBrush(c);
            c.A = 170;
            Application.Current.Resources["SecondaryTransA"] = new SolidColorBrush(c);
            c.A = 238;
            Application.Current.Resources["SecondaryTransE"] = new SolidColorBrush(c);


            c = Function.HEXToColor('#' + ctheme.ThemeColor["DARKPrimary"].info);
            c.A = 204;
            Application.Current.Resources["DARKPrimaryTrans"] = new SolidColorBrush(c);
            c.A = 44;
            Application.Current.Resources["DARKPrimaryTrans4"] = new SolidColorBrush(c);
            c.A = 170;
            Application.Current.Resources["DARKPrimaryTransA"] = new SolidColorBrush(c);
            c.A = 238;
            Application.Current.Resources["DARKPrimaryTransE"] = new SolidColorBrush(c);
        }

        public void LoadFont(string fontname)
        {
            IFont? cfont = Fonts.Find(x => x.Name == fontname);
            if (cfont == null)
            {
                return;
            }
            var font = cfont.Font;
            Application.Current.Resources["MainFont"] = font;
            Panuon.WPF.UI.GlobalSettings.Setting.FontFamily = font;
        }


        /// <summary>
        /// 获得自动点击的文本
        /// </summary>
        /// <returns>说话内容</returns>
        public ClickText? GetClickText() => GetClickText(null);

        /// <summary>
        /// 按用途分组获取符合当前状态的说话文本
        /// </summary>
        public ClickText? GetClickText(string? group)
        {
            ClickText.DayTime dt;
            var now = DateTime.Now.Hour;
            if (now < 6)
                dt = ClickText.DayTime.Midnight;
            else if (now < 12)
                dt = ClickText.DayTime.Morning;
            else if (now < 18)
                dt = ClickText.DayTime.Afternoon;
            else
                dt = ClickText.DayTime.Night;

            ClickText.ModeType mt;
            switch (Core.Save!.Mode)
            {
                case IGameSave.ModeType.PoorCondition:
                    mt = ClickText.ModeType.PoorCondition;
                    break;
                default:
                case IGameSave.ModeType.Nomal:
                    mt = ClickText.ModeType.Nomal;
                    break;
                case IGameSave.ModeType.Happy:
                    mt = ClickText.ModeType.Happy;
                    break;
                case IGameSave.ModeType.Ill:
                    mt = ClickText.ModeType.Ill;
                    break;
            }
            var list = ClickTexts.FindAll(x => x.MatchGroup(group) && x.DaiTime.HasFlag(dt) && x.Mode.HasFlag(mt) && x.CheckState(Main));
            if (list.Count == 0)
                return null;
            return list[Function.Rnd.Next(list.Count)];
        }

        /// <summary>
        /// 说出指定的 ClickText 并结算其数值与统计效果
        /// </summary>
        public void SayClickText(ClickText rt, bool useTalkBox = false)
        {
            ApplyClickTextEffects(rt);
            var clickText = rt.TranslateTextConvert(Main);
            var clickDesc = rt.FoodToDescription();
            if (!useTalkBox || TalkBoxCurr?.TrySayClick(clickText, clickDesc) != true)
                Main.SayRnd(clickText, desc: clickDesc);
        }

        private void ApplyClickTextEffects(ClickText rt)
        {
            if (rt.Exp != 0)
            {
                if (rt.Exp > 0)
                    GameSavesData.Statistics[(gint)"stat_say_exp_p"]++;
                else
                    GameSavesData.Statistics[(gint)"stat_say_exp_d"]++;
            }
            if (rt.Likability != 0)
            {
                if (rt.Likability > 0)
                    GameSavesData.Statistics[(gint)"stat_say_like_p"]++;
                else
                    GameSavesData.Statistics[(gint)"stat_say_like_d"]++;
            }
            if (rt.Money != 0)
            {
                if (rt.Money > 0)
                    GameSavesData.Statistics[(gint)"stat_say_money_p"]++;
                else
                    GameSavesData.Statistics[(gint)"stat_say_money_d"]++;
            }
            Main.Core.Save!.EatFood(rt);
            Main.Core.Save!.Money += rt.Money;
        }
        private Image? hashcheckimg;
        private BuffViewer? buffViewer;

        /// <summary>
        /// 关闭该玩家的HashCheck检查
        /// 如果你的mod属于作弊mod/有作弊内容,请在作弊前调用这个方法
        /// </summary>
        public void HashCheckOff()
        {
            HashCheck = false;
        }
        /// <summary>
        /// 存档 Hash检查 是否通过
        /// </summary>
        public bool HashCheck
        {
            get => GameSavesData.HashCheck;
            set
            {
                if (!value)
                {
                    GameSavesData.HashCheckOff();
                }
                Main?.Dispatcher.Invoke(() =>
                {
                    if (Main.ToolBar != null && buffViewer == null)
                    {
                        buffViewer = new BuffViewer(this);
                        Main.ToolBar.gdPanel.Children.Add(buffViewer.Entry);
                    }
                    // HashCheck 图标隐藏后，增减益移到面板最右侧。
                    if (buffViewer != null)
                        buffViewer.Entry.Margin = new Thickness(0, 0, GameSavesData.HashCheck ? 70 : 0, 0);
                    if (GameSavesData.HashCheck)
                    {
                        if (hashcheckimg == null)
                        {
                            hashcheckimg = new Image();
                            int hours = GameSavesData.Statistics[(gint)"stat_total_time"] / 3600;

                            if (hours < 10)
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash.png");
                            else if (hours < 50)
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash0.png");
                            else if (hours < 100)
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash1.png");
                            else if (hours < 200)
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash2.png");
                            else if (hours < 500)
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash3.png");
                            else if (hours < 1000)
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash4.png");
                            else if (hours < 2000)
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash5.png");
                            else if (hours < 5000)
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash6.png");
                            else if (hours < 10000)
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash7.png");
                            else
                                hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash8.png");


                            hashcheckimg.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
                            hashcheckimg.ToolTip = "是没有修改过存档/使用超模MOD的玩家专属标志".Translate() + ' ' + ((int)(Math.Sqrt(hours))).ToString("X");
                            hashcheckimg.Width = 64;
                            hashcheckimg.Height = 64;
                            Grid.SetColumn(hashcheckimg, 4);
                            Grid.SetRowSpan(hashcheckimg, 2);
                            if (Main.ToolBar != null)
                                Main.ToolBar.gdPanel.Children.Add(hashcheckimg);
                        }
                    }
                    else
                    {
                        if (hashcheckimg != null)
                        {
                            if (Main.ToolBar != null)
                                Main.ToolBar.gdPanel.Children.Remove(hashcheckimg);
                            hashcheckimg = null;
                        }
                    }
                });

            }
        }
        public void SetZoomLevel(double zl)
        {
            Set.ZoomLevel = zl;
            //this.Height = 500 * zl;
            MGrid.Width = 500 * zl;
            if (petHelper != null)
            {
                petHelper.Width = 50 * zl;
                petHelper.Height = 50 * zl;
                petHelper.ReloadLocation();
            }
        }



        internal static DateTime ParseSteamSaveTime(string steamFilePath)
        {
            var suffix = Path.GetFileNameWithoutExtension(steamFilePath).Split('_').Last();
            if (long.TryParse(suffix, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var timestamp)
                && timestamp >= 0 && timestamp <= DateTime.MaxValue.Ticks / 60000)
                return new DateTime(timestamp * 60000);
            return DateTime.MinValue;
        }

        internal static int ParseSaveNumber(string path)
            => int.TryParse(Path.GetFileNameWithoutExtension(path).Split('_').Last(), out int i) ? i : 0;

        internal static void WriteFileAtomic(string path, string content)
        {
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, content);
            File.Move(tmp, path, true);
        }

        private ulong SaveSteamID
        {
            get
            {
                if (IsSteamUser && SteamID > 0)
                    return SteamID;
                if (Set != null && Set.SteamID > 0)
                    return (ulong)Set.SteamID;
                var root = Path.Combine(ExtensionValue.BaseDirectory, "Saves");
                if (Directory.Exists(root))
                {
                    ulong singleId = 0;
                    foreach (var dir in Directory.EnumerateDirectories(root))
                    {
                        if (!ulong.TryParse(Path.GetFileName(dir), out ulong id) || id == 0)
                            continue;
                        if (singleId != 0)
                            return 0;
                        singleId = id;
                    }
                    return singleId;
                }
                return 0;
            }
        }

        internal string SaveDirectory => SaveSteamID > 0
            ? Path.Combine(ExtensionValue.BaseDirectory, "Saves", SaveSteamID.ToString())
            : Path.Combine(ExtensionValue.BaseDirectory, "Saves");

        internal string BackupDirectory => SaveSteamID > 0
            ? Path.Combine(ExtensionValue.BaseDirectory, "Saves_BKP", SaveSteamID.ToString())
            : Path.Combine(ExtensionValue.BaseDirectory, "Saves_BKP");

        internal bool CanInheritLegacySave => SaveSteamID > 0
            && (Set == null || Set.SteamID == 0 || (ulong)Set.SteamID == SaveSteamID);

        private readonly object saveLock = new();
        //private DateTime timecount = DateTime.Now;
        /// <summary>
        /// 保存设置
        /// </summary>
        public void Save()
        {
            if (Core?.Save == null || Set == null)
                return;

            Point? lastPoint = null;
            double? voiceVolume = null;
            bool onUiThread = Dispatcher.CheckAccess();
            if (onUiThread)
            {
                lastPoint = new Point(Left, Top);
                if (Main != null)
                    voiceVolume = _unmutedVolume > 0 && Main.PlayVoiceVolume == 0 ? _unmutedVolume : Main.PlayVoiceVolume;
            }
            else if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
            {
                try
                {
                    Dispatcher.Invoke(() =>
                    {
                        lastPoint = new Point(Left, Top);
                        if (Main != null)
                            voiceVolume = _unmutedVolume > 0 && Main.PlayVoiceVolume == 0 ? _unmutedVolume : Main.PlayVoiceVolume;
                    });
                }
                catch (TaskCanceledException) { }
            }

            void SavePlugin(Action save)
            {
                try { save(); }
                catch (Exception e)
                {
                    if (onUiThread)
                        MessageBox.Show(e.ToString(), "由于插件引起的保存错误".Translate());
                    else
                        Console.WriteLine(e);
                }
            }

            foreach (MainPlugin mp in Plugins)
                SavePlugin(mp.Save);
            foreach (var uh in UnifiedHosts)
                SavePlugin(uh.Plugin.Save);

            string savesdata;
            int backupMax;
            lock (saveLock)
            {
                //保存日程表
                ScheduleTask?.Save();
                //保存Buff
                Buff?.Save();
                //保存仓库
                foreach (var v in GameSavesData.Data.Assemblage.Keys.Where(x => x.StartsWith("item")).ToArray())
                    GameSavesData.Data.Remove(v);
                var items = Items.ToArray();
                for (int i = 0; i < items.Length; i++)
                    GameSavesData.Data.Add(LPSConvert.SerializeObjectToLine<Line>(items[i], "item" + i.ToString()));

                //先序列化存档，确保成功后再递增编号并落盘
                var saveslps = GameSavesData.ToLPS();
                savesdata = saveslps.ToString() ?? string.Empty;
                if (string.IsNullOrEmpty(savesdata))
                    return;

                var st = Set.SaveTimesPP;
                backupMax = Set.BackupSaveMaxNum;
                if (voiceVolume.HasValue)
                    Set.VoiceVolume = voiceVolume.Value;
                if (Main != null)
                {
                    List<string> list = new List<string>();
                    Foods.FindAll(x => x.Star).ForEach(x => list.Add(x.Name));
                    Set["betterbuy"]["star"].info = string.Join(",", list);
                }
                if (lastPoint.HasValue)
                    Set.StartRecordLastPoint = lastPoint.Value;

                var settingPath = Path.Combine(ExtensionValue.BaseDirectory, $"Setting{PrefixSave}.lps");
                var settingTmp = settingPath + ".tmp";
                File.WriteAllText(settingTmp, Set.ToString());
                if (PrefixSave == "" && File.Exists(settingPath) && new FileInfo(settingPath).Length >= 10)
                    File.Move(settingPath, Path.Combine(ExtensionValue.BaseDirectory, "Setting.bkp"), true);
                File.Move(settingTmp, settingPath, true);

                var saveDir = SaveDirectory;
                var backupDir = BackupDirectory;
                Directory.CreateDirectory(saveDir);
                Directory.CreateDirectory(backupDir);

                WriteFileAtomic(Path.Combine(saveDir, $"Save{PrefixSave}_{st}.lps"), savesdata);
                int hash = Math.Abs(saveslps.GetHashCode() % 255);
                WriteFileAtomic(Path.Combine(backupDir, $"Save{PrefixSave}_{hash:X}.lps"), savesdata);

                //新档落盘成功后再清理超出上限的旧存档
                var ds = Directory.GetFiles(saveDir, $"Save{PrefixSave}_*.lps")
                    .OrderBy(ParseSaveNumber).ToList();
                while (ds.Count > backupMax)
                {
                    File.Delete(ds[0]);
                    ds.RemoveAt(0);
                }
            }

            //Steam云存档与统计放在锁外执行，避免阻塞本地落盘和退出流程
            if (IsSteamUser)
            {
                try
                {
                    SteamUserStats.StoreStats();
                    var cloudPrefix = $"VPetCloud/Save{PrefixSave}_";
                    if (SteamRemoteStorage.FileWrite($"{cloudPrefix}{(DateTime.Now.Ticks / 60000):X}.lps", Encoding.UTF8.GetBytes(savesdata)))
                    {
                        var steamsave = SteamRemoteStorage.Files
                            .Where(x => x.StartsWith(cloudPrefix, StringComparison.OrdinalIgnoreCase) && x.EndsWith(".lps", StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        if (steamsave.Count > backupMax)
                        {
                            steamsave = steamsave.OrderBy(ParseSteamSaveTime).ToList();
                            while (steamsave.Count > backupMax)
                            {
                                SteamRemoteStorage.FileDelete(steamsave[0]);
                                steamsave.RemoveAt(0);
                            }
                        }
                    }
                }
                catch (Exception e) { Console.WriteLine(e); }
            }
        }
        /// <summary>
        /// 重载DIY按钮区域
        /// </summary>
        public void LoadDIY()
        {
            Main.ToolBar!.MenuDIY.Items.Clear();

            if (App.MutiSaves.Count > 1)
            {
                var list = App.MutiSaves.ToList();
                foreach (var win in App.MainWindows)
                {
                    list.Remove(win.PrefixSave);
                }
                list.Remove(PrefixSave);
                if (list.Count > 0)
                {
                    var menuItem = new System.Windows.Controls.MenuItem()
                    {
                        Header = "桌宠多开".Translate(),
                        HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center,
                    };
                    foreach (var win in list)
                    {
                        var mo = new System.Windows.Controls.MenuItem()
                        {
                            Header = win.Translate(),
                            HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center,
                        };
                        mo.Click += (s, e) =>
                        {
                            if (App.MainWindows.FirstOrDefault(x => x.PrefixSave.Trim('-') == win) == null)
                            {
                                new MainWindow(win, this).Show();
                            }
                            menuItem.Items.Remove(s);
                        };
                        menuItem.Items.Add(mo);
                    }
                    Main.ToolBar.MenuDIY.Items.Add(menuItem);
                }
            }

            foreach (ISub sub in Set["diy"])
            {
                if (string.IsNullOrWhiteSpace(sub.Name))
                    continue;
                Main.ToolBar.AddMenuButton(ToolBar.MenuType.DIY, sub.Name, () =>
                {
                    Main.ToolBar.Visibility = Visibility.Collapsed;
                    RunDIY(sub.Info);
                });
            }

            //加载游戏创意工坊插件
            foreach (MainPlugin mp in Plugins)
                try//不要识图用!DEBUG去掉try, 不在主线程导致错误显示不出来的
                {
                    mp.LoadDIY();
                }
                catch (Exception e)
                {
                    MessageBoxX.Show(e.ToString(), "由于插件引起的自定按钮加载错误".Translate() + '-' + mp.PluginName);
                }
            foreach (var uh in UnifiedHosts)
                try
                {
                    uh.Plugin.LoadDIY();
                }
                catch (Exception e)
                {
                    MessageBoxX.Show(e.ToString(), "由于插件引起的自定按钮加载错误".Translate() + '-' + uh.Plugin.PluginName);
                }
            Main.ToolBar.LoadDIY();
        }
        /// <summary>
        /// 加载帮助器
        /// </summary>
        public void LoadPetHelper()
        {
            petHelper = new PetHelper(this);
            petHelper.Show();
        }

        public void RunDIY(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return;

            if (content.Contains("://"))
            {
                try
                {
                    ExtensionFunction.StartURL(content);
                }
                catch (Exception e)
                {
                    MessageBoxX.Show("运行失败:无法运行指定内容".Translate() + '\n' + e.Message);
                }
                return;
            }

            try
            {
                if (!Set["v"][(gbol)"rundiy"])
                {
                    MessageBoxX.Show("由于操作系统的设计，通过我们软件启动的程序可能会在任务管理器中归类为我们软件的子进程，这可能导致CPU/内存占用显示较高".Translate(),
                        "关于CPU/内存占用显示较高的一次性提示".Translate());
                    Set["v"][(gbol)"rundiy"] = true;
                }
                Process.Start(new ProcessStartInfo
                {
                    FileName = content,
                    UseShellExecute = false
                });
            }
            catch
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = content,
                        UseShellExecute = true
                    });
                }
                catch (Exception e)
                {
                    MessageBoxX.Show("运行失败:无法运行指定内容".Translate() + '\n' + e.Message);
                }
            }
        }

        private readonly Dictionary<int, Action> _hotKeyActions = new();
        private readonly HashSet<string> _conflictHotKeys = new(StringComparer.OrdinalIgnoreCase);
        private double _unmutedVolume = -1;

        internal bool IsHotKeyConflicted(string? hotKey) =>
            !string.IsNullOrWhiteSpace(hotKey) && _conflictHotKeys.Contains(hotKey);

        public void UnregisterHotKeys()
        {
            if (_hwnd == IntPtr.Zero || _hotKeyActions.Count == 0)
                return;
            foreach (int id in _hotKeyActions.Keys)
                Win32.User32.UnregisterHotKey(_hwnd, id);
            _hotKeyActions.Clear();
        }

        public List<string> ReloadHotKeys()
        {
            UnregisterHotKeys();
            _conflictHotKeys.Clear();
            var failed = new List<string>();
            if (_hwnd == IntPtr.Zero || Set == null)
                return failed;

            int nextId = 0x5000;
            void Register(string? hotKey, string label, Action action)
            {
                if (string.IsNullOrWhiteSpace(hotKey))
                    return;
                if (!HotKeyTextBox.TryParse(hotKey, out uint mods, out uint vk)
                    || !Win32.User32.RegisterHotKey(_hwnd, nextId, mods, vk))
                {
                    _conflictHotKeys.Add(hotKey);
                    failed.Add($"{label} ({hotKey})");
                    return;
                }
                _hotKeyActions[nextId++] = action;
            }

            var hk = Set.FindLine("hotkey");
            if (hk != null)
            {
                Register(hk.GetString("reset"), "重置位置与状态".Translate(), ResetPositionAndState);
                Register(hk.GetString("topmost"), "置于顶层".Translate(), () =>
                {
                    Topmost = !Topmost;
                    if (notifyIcon?.ContextMenuStrip?.Items.Find("NotifyIcon_TopMost", false).FirstOrDefault() is MenuItem item)
                        item.Checked = Topmost;
                    petHelper?.SetOpacity(Topmost);
                });
                Register(hk.GetString("hitthrough"), "鼠标穿透".Translate(), SetTransparentHitThrough);
                Register(hk.GetString("hide"), "隐藏/显示桌宠".Translate(), () =>
                {
                    Visibility next = Visibility == Visibility.Visible ? Visibility.Hidden : Visibility.Visible;
                    Visibility = next;
                    if (petHelper != null)
                        petHelper.Visibility = next;
                });
                Register(hk.GetString("move"), "开关桌宠移动".Translate(), () =>
                {
                    bool next = !Main.MoveTimerSmartMove;
                    Main.SetMoveMode(next, next && Set.SmartMove, Set.SmartMoveInterval * 1000);
                });
                Register(hk.GetString("work"), "打开工作面板".Translate(), () => ShowWorkMenu(Work.WorkType.Work));
                Register(hk.GetString("mute"), "静音/恢复声音".Translate(), () =>
                {
                    if (Main.PlayVoiceVolume > 0)
                    {
                        _unmutedVolume = Main.PlayVoiceVolume;
                        Main.PlayVoiceVolume = 0;
                    }
                    else
                    {
                        Main.PlayVoiceVolume = _unmutedVolume > 0 ? _unmutedVolume : (Set.VoiceVolume > 0 ? Set.VoiceVolume : 0.5);
                        _unmutedVolume = -1;
                    }
                });
                Register(hk.GetString("talk"), "唤出聊天框".Translate(), SummonTalkBox);
                Register(hk.GetString("feed"), "打开更好买(收藏)".Translate(), () =>
                {
                    ShowBetterBuy(Food.FoodType.Star);
                    winBetterBuy?.Activate();
                });
                Register(hk.GetString("inventory"), "打开仓库".Translate(), ShowInventory);
            }

            var diyHotKeys = Set.FindLine("diy_hotkey");
            var diyLine = Set.FindLine("diy");
            if (diyHotKeys != null && diyLine != null)
            {
                foreach (ISub diy in diyLine)
                {
                    string? keyText = diyHotKeys.GetString(diy.Name);
                    if (string.IsNullOrWhiteSpace(keyText) || string.IsNullOrWhiteSpace(diy.Info))
                        continue;
                    string label = string.IsNullOrWhiteSpace(diy.Name) ? diy.Info : diy.Name;
                    Register(keyText, label, () => RunDIY(diy.Info));
                }
            }

            return failed;
        }

        public void ResetPositionAndState()
        {
            if (Visibility != Visibility.Visible)
            {
                Visibility = Visibility.Visible;
                if (petHelper != null)
                    petHelper.Visibility = Visibility.Visible;
            }
            Main.CleanState();
            Main.DisplayToNomal();
            Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
            Top = (SystemParameters.PrimaryScreenHeight - Height) / 2;
        }

        public void ShowInventory()
        {
            if (winInventory != null && !winInventory.IsClosed)
            {
                if (winInventory.WindowState == WindowState.Minimized)
                    winInventory.WindowState = WindowState.Normal;
                winInventory.Show();
                winInventory.Activate();
            }
            else
            {
                winInventory = new winInventory(this);
                winInventory.Show();
            }
        }

        public void SummonTalkBox()
        {
            if (Visibility != Visibility.Visible)
            {
                Visibility = Visibility.Visible;
                if (petHelper != null)
                    petHelper.Visibility = Visibility.Visible;
            }

            Main.ToolBar!.Show();
            UpdateLayout();

            static FrameworkElement? FindTalkInput(DependencyObject? root)
            {
                if (root == null)
                    return null;
                int count = VisualTreeHelper.GetChildrenCount(root);
                for (int i = 0; i < count; i++)
                {
                    var child = VisualTreeHelper.GetChild(root, i);
                    if (child is FrameworkElement fe && fe.IsVisible
                        && (fe is System.Windows.Controls.TextBox or System.Windows.Controls.ComboBox))
                        return fe;
                    var found = FindTalkInput(child);
                    if (found != null)
                        return found;
                }
                return null;
            }

            UIElement? activeDiyTalk = TalkBoxCurr?.This is { } diyTalk && Main.ToolBar.MainGrid.Children.Contains(diyTalk)
                ? diyTalk
                : null;
            FrameworkElement? input = TalkBox is TalkSelect ts
                ? ts.tbTalk
                : activeDiyTalk is TalkBox tb
                    ? tb.tbTalk
                    : FindTalkInput(activeDiyTalk);

            var cursor = System.Windows.Forms.Cursor.Position;
            var source = PresentationSource.FromVisual(this);
            double dpiX = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
            double dpiY = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;

            Point offset;
            if (input != null && input.ActualWidth > 0 && input.ActualHeight > 0
                && PresentationSource.FromVisual(input) != null)
            {
                offset = input.TransformToAncestor(this)
                    .Transform(new Point(input.ActualWidth / 2, input.ActualHeight / 2));
            }
            else
            {
                offset = new Point(ActualWidth / 2, ActualHeight * 0.12);
            }

            var workArea = Screen.FromPoint(cursor).WorkingArea;
            double targetLeft = cursor.X * dpiX - offset.X;
            double targetTop = cursor.Y * dpiY - offset.Y;
            double minLeft = workArea.Left * dpiX;
            double maxLeft = workArea.Right * dpiX - ActualWidth;
            double minTop = workArea.Top * dpiY;
            double maxTop = workArea.Bottom * dpiY - ActualHeight;

            Left = maxLeft >= minLeft ? Math.Clamp(targetLeft, minLeft, maxLeft) : targetLeft;
            Top = maxTop >= minTop ? Math.Clamp(targetTop, minTop, maxTop) : targetTop;

            UpdateAutoHitThrough();

            Activate();
            if (input != null)
            {
                input.Focus();
                System.Windows.Input.Keyboard.Focus(input);
                if (input is System.Windows.Controls.TextBox textBox)
                    textBox.CaretIndex = textBox.Text.Length;
            }
        }

        public void ShowSetting(int page = -1)
        {
            if (page >= 0 && page <= 6)
                winSetting!.MainTab.SelectedIndex = page;
            winSetting!.Show();
        }
        public void ShowWorkMenu(Work.WorkType type)
        {
            Main.ToolBar!.Visibility = Visibility.Collapsed;
            if (winWorkMenu == null)
            {
                winWorkMenu = new winWorkMenu(this, type);
                winWorkMenu.Show();
            }
            else
            {
                winWorkMenu.LsbCategory.SelectedIndex = (int)type;
                if (winWorkMenu.WindowState == WindowState.Minimized)
                    winWorkMenu.WindowState = WindowState.Normal;
                winWorkMenu.Activate();
                winWorkMenu.Topmost = true;
            }
        }
        public void ShowBetterBuy(Food.FoodType type)
        {
            winBetterBuy!.Show(type);
        }
        public void ShowGallery(string? search = null)
        {
            winGallery ??= new winGallery(this);
            if (winGallery.WindowState == WindowState.Minimized)
                winGallery.WindowState = WindowState.Normal;
            if (search != null) winGallery.Search(search);
            else if (winGallery.IsVisible) winGallery.RefreshList();
            else winGallery.Show();
            winGallery.Activate();
        }
        int lowstrengthAskCountFood = 20;
        int lowstrengthAskCountDrink = 20;
        internal double MaxPurchaseQuantity => Math.Max(2, Core.Save!.StrengthMax / 100);

        private void lowStrength()
        {
            var strengthMax = Core.Save!.StrengthMax;

            bool NeedsItem(FoodType type) => type switch
            {
                FoodType.Meal => Core.Save.StrengthFood + Core.Save.StoreStrengthFood < Core.Save.StrengthMax * 0.70,
                FoodType.Drink => Core.Save.StrengthDrink + Core.Save.StoreStrengthDrink < Core.Save.StrengthMax * 0.70,
                _ => Core.Save.Feeling < Core.Save.FeelingMax * 0.50
            };

            if ((Set.AutoEatInventory || Set.AutoGiftInventory) && Main.State != Main.WorkingState.Travel)
            {
                FoodType? needType = Set.AutoEatInventory && NeedsItem(FoodType.Meal) ? FoodType.Meal
                    : Set.AutoEatInventory && NeedsItem(FoodType.Drink) ? FoodType.Drink
                    : NeedsItem(FoodType.Gift) ? FoodType.Gift
                    : null;

                if (needType != null)
                {
                    var minHealth = needType == FoodType.Drink ? -3 : -5;
                    var candidates = new List<Food>();
                    double minimum = 0;

                    void CollectCandidates(Func<Food, bool> predicate)
                    {
                        for (int i = 0; i < Items.Count; i++)
                        {
                            if (Items[i] is Food food && food.CanUse && food.Visibility && food.Count > 0
                                && food.Health >= minHealth && food.Exp >= -10 && food.Likability >= 0
                                && !food.IsDebuff
                                && predicate(food))
                                candidates.Add(food);
                        }
                    }

                    if (needType == FoodType.Meal)
                    {
                        minimum = Math.Min(strengthMax * 0.20, 100);
                        CollectCandidates(f => f.Type is FoodType.Meal or FoodType.Snack or FoodType.Functional or FoodType.Food && f.StrengthFood > 0);
                    }
                    else if (needType == FoodType.Drink)
                    {
                        minimum = Math.Min(strengthMax * 0.20, 50);
                        CollectCandidates(f => f.Type is FoodType.Drink or FoodType.Functional or FoodType.Food && f.StrengthDrink > 0);
                    }
                    else
                    {
                        if (Set.AutoGiftInventory)
                        {
                            minimum = Math.Min(Core.Save.FeelingMax * 0.10, 50);
                            CollectCandidates(f => f.Type == FoodType.Gift && f.Feeling > 0);
                        }
                        if (candidates.Count == 0 && Set.AutoEatInventory)
                        {
                            minimum = Math.Min(Core.Save.FeelingMax * 0.10, 40);
                            CollectCandidates(f => f.Type == FoodType.Snack && f.Feeling > 0);
                        }
                    }

                    if (candidates.Count > 0)
                    {
                        var item = candidates[Function.Rnd.Next(candidates.Count)];
                        var recovery = needType.Value switch
                        {
                            FoodType.Meal => item.StrengthFood,
                            FoodType.Drink => item.StrengthDrink,
                            _ => item.Feeling
                        };
                        int plannedCount = (int)Math.Min(
                            item.IsSingle ? 1 : item.Count,
                            Math.Min(MaxPurchaseQuantity, Math.Floor(minimum / recovery) + 1));

                        int used = 0;
                        do
                        {
                            TakeItem(item);
                            if (!item.IsSingle)
                                item.Consume(this);
                            used++;
                        } while (used < plannedCount && (item.IsSingle || item.Count > 0) && NeedsItem(needType.Value));

                        TakeItemHandle(item, used, "autoitem");
                        GameSavesData.Statistics![(gint)(item.Type is FoodType.Gift or FoodType.Snack ? "stat_autogift" : "stat_autobuy")] += used;
                        if (winInventory != null && !winInventory.IsClosed)
                            Dispatcher.BeginInvoke(() => { if (winInventory is { IsVisible: true }) winInventory.UpdateList(); });
                        Main.Display(item.GetGraph(), item.ImageSource, Main.DisplayToNomal);
                        return;
                    }
                }
            }

            if (Set.AutoBuy && Core.Save!.Money >= 100 && Main.State != Main.WorkingState.Travel)
            {

                FoodType type;
                double minimum;
                string source;
                if (NeedsItem(FoodType.Meal))
                {
                    type = FoodType.Meal;
                    minimum = Math.Min(strengthMax * 0.20, 100);
                    source = "autofood";
                }
                else if (NeedsItem(FoodType.Drink))
                {
                    type = FoodType.Drink;
                    minimum = Math.Min(strengthMax * 0.20, 50);
                    source = "autodrink";
                }
                else if (NeedsItem(FoodType.Gift))
                {
                    type = Set.AutoGift ? FoodType.Gift : FoodType.Snack;
                    minimum = Math.Min(Core.Save.FeelingMax * 0.10, type == FoodType.Gift ? 50 : 40);
                    source = "autofeel";
                }
                else return;

                var maxCount = MaxPurchaseQuantity;
                var minHealth = type == FoodType.Drink ? -3 : -5;
                var budget = Core.Save.Money * 0.8;
                var candidates = new List<(Food item, int count)>();
                foreach (var food in Foods)
                {
                    if (food.Type != type || food.Price < 2 || food.Health < minHealth || food.Exp < -10 || food.Likability < 0
                        || food.IsDebuff)
                        continue;
                    var recovery = type switch
                    {
                        FoodType.Meal => food.StrengthFood,
                        FoodType.Drink => food.StrengthDrink,
                        _ => food.Feeling
                    };
                    if (recovery <= 0) continue;
                    // 合计恢复量须严格超过原门槛，只买够用的份数。
                    var count = Math.Floor(minimum / recovery) + 1;
                    if (count <= maxCount && food.Price * count < budget && !food.IsOverLoad())
                        candidates.Add((food, (int)count));
                }
                if (candidates.Count == 0) return;

                var (item, plannedCount) = candidates[Function.Rnd.Next(candidates.Count)];
                int bought = 0;
                do
                {
                    Core.Save.Money -= item.Price * 1.2;
                    TakeItem(item);
                    bought++;
                } while (bought < plannedCount && NeedsItem(type));
                TakeItemHandle(item, bought, source);
                GameSavesData.Statistics![(gint)(type is FoodType.Gift or FoodType.Snack ? "stat_autogift" : "stat_autobuy")] += bought;
                Main.Display(item.GetGraph(), item.ImageSource, Main.DisplayToNomal);
            }
            else if (Core.Save!.Mode == IGameSave.ModeType.Happy || Core.Save!.Mode == IGameSave.ModeType.Nomal)
            {
                if (Core.Save!.StrengthFood < strengthMax * 0.70 && Function.Rnd.Next(lowstrengthAskCountFood--) == 0)
                {
                    lowstrengthAskCountFood = Set.InteractionCycle;
                    var like = Core.Save!.Likability < 40 ? 0 : (Core.Save!.Likability < 70 ? 1 : (Core.Save!.Likability < 100 ? 2 : 3));
                    var txt = LowFoodText.FindAll(x => x.Mode == LowText.ModeType.H && (int)x.Like <= like);
                    if (txt.Count != 0)
                        if (Core.Save!.StrengthFood > strengthMax * 0.60)
                        {
                            txt = txt.FindAll(x => x.Strength == LowText.StrengthType.L);
                            if (txt.Count != 0)
                                Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                        }
                        else if (Core.Save!.StrengthFood > strengthMax * 0.40)
                        {
                            txt = txt.FindAll(x => x.Strength == LowText.StrengthType.M);
                            if (txt.Count != 0)
                                Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                        }
                        else
                        {
                            txt = txt.FindAll(x => x.Strength == LowText.StrengthType.S);
                            if (txt.Count != 0)
                                Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                        }
                    Main.DisplayStopForce(() => Main.Display(GraphType.Switch_Hunger, AnimatType.Single, Main.DisplayToNomal));
                    return;
                }
                if (Core.Save!.StrengthDrink < strengthMax * 0.70 && Function.Rnd.Next(lowstrengthAskCountDrink--) == 0)
                {
                    lowstrengthAskCountDrink = Set.InteractionCycle;
                    var like = Core.Save!.Likability < 40 ? 0 : (Core.Save!.Likability < 70 ? 1 : (Core.Save!.Likability < 100 ? 2 : 3));
                    var txt = LowDrinkText.FindAll(x => x.Mode == LowText.ModeType.H && (int)x.Like <= like);
                    if (txt.Count != 0)
                        if (Core.Save!.StrengthDrink > strengthMax * 0.60)
                        {
                            txt = txt.FindAll(x => x.Strength == LowText.StrengthType.L);
                            if (txt.Count != 0)
                                Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                        }
                        else if (Core.Save!.StrengthDrink > strengthMax * 0.40)
                        {
                            txt = txt.FindAll(x => x.Strength == LowText.StrengthType.M);
                            if (txt.Count != 0)
                                Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                        }
                        else
                        {
                            txt = txt.FindAll(x => x.Strength == LowText.StrengthType.S);
                            if (txt.Count != 0)
                                Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                        }
                    Main.DisplayStopForce(() => Main.Display(GraphType.Switch_Thirsty, AnimatType.Single, Main.DisplayToNomal));
                    return;
                }
            }
            else
            {

                if (Core.Save!.StrengthFood < strengthMax * 0.60 && Function.Rnd.Next(lowstrengthAskCountFood--) == 0)
                {
                    lowstrengthAskCountFood = Set.InteractionCycle;
                    var like = Core.Save!.Likability < 40 ? 0 : (Core.Save!.Likability < 70 ? 1 : (Core.Save!.Likability < 100 ? 2 : 3));
                    var txt = LowFoodText.FindAll(x => x.Mode == LowText.ModeType.L && (int)x.Like < like);
                    if (Core.Save!.StrengthFood > strengthMax * 0.40)
                    {
                        txt = txt.FindAll(x => x.Strength == LowText.StrengthType.L);
                        if (txt.Count != 0)
                            Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                    }
                    else if (Core.Save!.StrengthFood > strengthMax * 0.20)
                    {
                        txt = txt.FindAll(x => x.Strength == LowText.StrengthType.M);
                        if (txt.Count != 0)
                            Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                    }
                    else
                    {
                        txt = txt.FindAll(x => x.Strength == LowText.StrengthType.S);
                        if (txt.Count != 0)
                            Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                    }
                    Main.DisplayStopForce(() => Main.Display(GraphType.Switch_Hunger, AnimatType.Single, Main.DisplayToNomal));
                    return;
                }
                if (Core.Save!.StrengthDrink < strengthMax * 0.60 && Function.Rnd.Next(lowstrengthAskCountDrink--) == 0)
                {
                    lowstrengthAskCountDrink = Set.InteractionCycle;
                    var like = Core.Save!.Likability < 40 ? 0 : (Core.Save!.Likability < 70 ? 1 : (Core.Save!.Likability < 100 ? 2 : 3));
                    var txt = LowDrinkText.FindAll(x => x.Mode == LowText.ModeType.L && (int)x.Like < like);
                    if (Core.Save!.StrengthDrink > strengthMax * 0.40)
                    {
                        txt = txt.FindAll(x => x.Strength == LowText.StrengthType.L);
                        if (txt.Count != 0)
                            Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                    }
                    else if (Core.Save!.StrengthDrink > strengthMax * 0.20)
                    {
                        txt = txt.FindAll(x => x.Strength == LowText.StrengthType.M);
                        if (txt.Count != 0)
                            Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                    }
                    else
                    {
                        txt = txt.FindAll(x => x.Strength == LowText.StrengthType.S);
                        if (txt.Count != 0)
                            Main.Say(txt[Function.Rnd.Next(txt.Count)].TranslateTextConvert(Main));
                    }
                    Main.DisplayStopForce(() => Main.Display(GraphType.Switch_Thirsty, AnimatType.Single, Main.DisplayToNomal));
                    return;
                }
            }


        }
        /// <summary>
        /// 事件:使用东西 (所有使用东西都会触发)
        /// </summary>
        public event Action<Food>? Event_TakeItem;
        /// <summary>
        /// 事件:使用东西 (仅 自动购买/更好买 调用) int: 个数 string: 来源
        /// betterbuy: 更好买手动购买
        /// auto*: 自动购买 (autofood/autodrink/autofeel) 因为饿了/渴了/心情不好
        /// friend: 朋友赠送 (访客表)
        /// *: 其他MOD调用
        /// </summary>
        public event Action<Food, int, string>? Event_TakeItemHandle;
        /// <summary>
        /// 呼叫事件 Event_TakeItemHandle
        /// </summary>
        /// <param name="item">物品</param>
        /// <param name="count">个数</param>
        /// <param name="from">来源</param>
        public void TakeItemHandle(Food item, int count, string from)
        {
            Event_TakeItemHandle?.Invoke(item, count, from);
        }
        /// <summary>
        /// 使用/食用物品 (不包括显示动画)
        /// </summary>
        /// <param name="item">物品</param>
        public void TakeItem(Food item)
        {
            //获取吃腻时间
            Main.LastInteractionTime = DateTime.Now;
            DateTime now = DateTime.Now;
            DateTime eattime = GameSavesData["buytime"].GetDateTime(item.Name, now);
            double eattimes = 0;
            if (eattime > now)
            {
                eattimes = (eattime - now).TotalHours;
            }
            var (survival, growth) = item.GetEatRates(eattimes);
            //结算Buff（持续时间按成长喜好度衰减）
            AddEffect(item.Buff, (int)Math.Round(item.BuffTime * growth), item.Type.ToString().Translate() + ' ' + item.TranslateName);
            //开始加点：正属性按生存/成长两档喜好度与 Buff 倍率结算，负属性保留原值；延迟补充部分只在这里计算一次倍率。
            var multipliers = Buff.GetAttributeMultipliers(PetActivity.TakeItem);
            var save = Core.Save!;
            // 开启 HashCheck 时免费商品不增加经验值（保留负数经验）。
            var exp = HashCheck && item.Price <= 0 && item.Exp > 0 ? 0 : item.Exp;
            save.Exp += exp * (exp > 0 ? growth * multipliers.Experience : 1);
            var strength = item.Strength / 2 * (item.Strength > 0 ? survival * multipliers.Strength : 1);
            save.StrengthChange(strength);
            save.StoreStrength += strength;
            var food = item.StrengthFood / 2 * (item.StrengthFood > 0 ? survival * multipliers.Food : 1);
            save.StrengthChangeFood(food);
            save.StoreStrengthFood += food;
            var drink = item.StrengthDrink / 2 * (item.StrengthDrink > 0 ? survival * multipliers.Drink : 1);
            save.StrengthChangeDrink(drink);
            save.StoreStrengthDrink += drink;
            save.FeelingChange(item.Feeling * (item.Feeling > 0 ? growth * multipliers.Feeling : 1));
            save.Health += item.Health * (item.Health > 0 ? survival * multipliers.Health : 1);
            save.Likability += item.Likability * (item.Likability > 0 ? growth * multipliers.Likability : 1);
            //吃腻了
            GameSavesData["buytime"].SetDateTime(item.Name, now.AddHours(eattimes + item.EatCooldownStep));
            //通知
            item.LoadEatTimeSource(this);
            item.NotifyOfPropertyChange("Description");

            ////吃完东西记得计算下状态
            //Core.Save!.Mode = Core.Save!.CalMode();
            //统计
            if (GameSavesData.Statistics == null)
                return;
            GameSavesData.Statistics[(gint)"stat_buytimes"]++;
            GameSavesData.Statistics[(gint)("buy_" + item.Name)]++;
            GameSavesData.Statistics[(gdbe)"stat_betterbuy"] += item.Price;
            switch (item.Type)
            {
                case Food.FoodType.Food:
                    GameSavesData.Statistics[(gdbe)"stat_bb_food"] += item.Price;
                    break;
                case Food.FoodType.Drink:
                    GameSavesData.Statistics[(gdbe)"stat_bb_drink"] += item.Price;
                    break;
                case Food.FoodType.Drug:
                    GameSavesData.Statistics[(gdbe)"stat_bb_drug"] += item.Price;
                    GameSavesData.Statistics[(gdbe)"stat_bb_drug_exp"] += exp;
                    break;
                case Food.FoodType.Snack:
                    GameSavesData.Statistics[(gdbe)"stat_bb_snack"] += item.Price;
                    break;
                case Food.FoodType.Functional:
                    GameSavesData.Statistics[(gdbe)"stat_bb_functional"] += item.Price;
                    break;
                case Food.FoodType.Meal:
                    GameSavesData.Statistics[(gdbe)"stat_bb_meal"] += item.Price;
                    break;
                case Food.FoodType.Gift:
                    GameSavesData.Statistics[(gdbe)"stat_bb_gift"] += item.Price;
                    GameSavesData.Statistics[(gdbe)"stat_bb_gift_like"] += item.Likability;
                    break;
            }

            Event_TakeItem?.Invoke(item);
        }

        public void RunAction(string action)
        {
            switch (action)
            {
                case "DisplayNomal":
                    Main.DisplayNomal();
                    break;
                case "DisplayToNomal":
                    Main.DisplayToNomal();
                    break;
                case "DisplayTouchHead":
                    Main.DisplayTouchHead();
                    break;
                case "DisplayTouchBody":
                    Main.DisplayTouchBody();
                    break;
                case "DisplayIdel":
                    Main.DisplayIdel();
                    break;
                case "DisplayIdel_StateONE":
                    Main.DisplayIdel_StateONE();
                    break;
                case "DisplaySleep":
                    Main.DisplaySleep();
                    break;
                case "DisplayRaised":
                    Main.DisplayRaised();
                    break;
                case "DisplayMove":
                    Main.DisplayMove();
                    break;
            }
        }
        /// <summary>
        /// Steam统计相关变化
        /// </summary>
        private void Statistics_StatisticChanged(Statistics sender, string name, SetObject? value)
        {
            if (name.StartsWith("stat_") && value != null)
            {
                double number = value.GetDouble();
                if (double.IsNaN(number) || double.IsInfinity(number))
                    return;
                if (number < int.MinValue || number > int.MaxValue)
                    return;
                SteamUserStats.SetStat(name, (int)number);
            }
        }
        /// <summary>
        /// 计算统计数据
        /// </summary>
        private void StatisticsCalHandle()
        {
            var stat = GameSavesData.Statistics;
            if (stat == null) return;
            var save = (IGameSave)Core.Save!;
            stat["stat_money"] = (SetObject)save.Money;
            stat["stat_level"] = save.Level;
            stat["stat_likability"] = save.Likability;

            stat[(gi64)"stat_total_time"] += (int)Set.LogicInterval;
            switch (Main.State)//TODO: 使用
            {
                case Main.WorkingState.Work:
                    if (Main.NowWork?.Type == Work.WorkType.Work)
                        stat[(gi64)"stat_work_time"] += (int)Set.LogicInterval;
                    else
                        stat[(gi64)"stat_study_time"] += (int)Set.LogicInterval;
                    break;
                case Main.WorkingState.Sleep:
                    stat[(gi64)"stat_sleep_time"] += (int)Set.LogicInterval;
                    break;
            }
            if (save.Mode == IGameSave.ModeType.Ill)
            {
                if (save.Money < 100)
                    stat["stat_ill_nomoney"] = 1;
            }
            if (save.Money < save.Level)
            {
                stat["stat_level_g_money"] = 1;
            }
            if (save.Feeling < 1)
            {
                stat["stat_0_feel"] = 1;
                if (save.StrengthDrink < 1)
                    stat["stat_0_f_sd"] = 1;
            }
            if (save.Strength < 1 && save.Feeling < 1 && save.StrengthFood < 1 && save.StrengthDrink < 1)
                stat["stat_0_all"] = 1;
            if (save.StrengthFood < 1)
                stat["stat_0_strengthfood"] = 1;
            if (save.StrengthDrink < 1)
            {
                stat["stat_0_strengthdrink"] = 1;
                if (save.StrengthFood < 1)
                    stat["stat_0_sd_sf"] = 1;
            }
            var smm = save.StrengthMax - 1;
            if (save.Strength > smm && save.Feeling > save.FeelingMax - 1 && save.StrengthFood > save.StrengthMax - 1 && save.StrengthDrink > save.StrengthMax - 1)
                stat[(gint)"stat_100_all"]++;
        }
        /// <summary>
        /// 加载游戏存档
        /// </summary>
        public bool SavesLoad(ILPS lps)
        {
            if (lps == null)
                return false;
            if (string.IsNullOrWhiteSpace(lps.ToString()))
                return false;
            var tmp = new GameSave_v2(lps);
            if (tmp.GameSave == null)
                return false;
            if (tmp.GameSave.Money == 0 && tmp.GameSave.Likability == 0 && tmp.GameSave.Exp == 0
                && tmp.GameSave.StrengthDrink == 0 && tmp.GameSave.StrengthFood == 0)//数据全是0,可能是bug
                return false;
            if (tmp.GameSave.Exp < -1000000000)
            {
                tmp.GameSave.Exp = 1000000;
                tmp.Data[(gbol)"round"] = true;
                Dispatcher.Invoke(() => NoticeBox.Show("检测到经验值超过 9,223,372,036 导致算数溢出\n已经自动回正".Translate(), "数据溢出警告".Translate()));

            }
            if (tmp.GameSave.Money < -1000000000)
            {
                tmp.GameSave.Money = 100000;
                Dispatcher.Invoke(() => NoticeBox.Show("检测到金钱超过 9,223,372,036 导致算数溢出\n已经自动回正".Translate(), "数据溢出警告".Translate()));
            }

            if (tmp.Data[(gbol)"round"])
            {//根据游玩时间补偿数据溢出
                Dispatcher.Invoke(() => NoticeBox.Show("您以前遭遇过数据溢出, 已根据游戏时长自动添加进当前数值".Translate(), "数据溢出恢复".Translate()));
                var totalhour = (int)(tmp.Statistics![(gint)"stat_total_time"] / 3600);//总计游玩时间/小时
                if (totalhour < 500)
                {
                    tmp.GameSave.Exp += totalhour * 200;
                }
                else
                {
                    double lm = Math.Sqrt(totalhour / 500);
                    tmp.GameSave.LevelMax += (int)lm;
                    tmp.GameSave.Exp += (totalhour % 500 + (lm - (int)lm) * 500) * 200;

                }
                tmp.GameSave.LikabilityMax += totalhour / 10;
                tmp.Data[(gbol)"round"] = false;
            }
            if (Main.State != Main.WorkingState.Nomal)
            {
                Main.WorkTimer.Dispatcher.Invoke(() => Main.WorkTimer.Visibility = Visibility.Collapsed);
                Main.State = Main.WorkingState.Nomal;
            }
            if (winWorkMenu != null)
            {
                Dispatcher.Invoke(() => winWorkMenu.Close());
                winWorkMenu = null;
            }
            ScheduleTask?.Dispose();
            Buff?.Dispose();
            GameSavesData = tmp;
            if (evaluationStatisticsInitialized)
                ResetEvaluationSessionStatistics();
            Core.Save = tmp.GameSave;
            Buff = new Buff(this);
            ScheduleTask = new ScheduleTask(this);
            Items.Clear();
            foreach (var line in GameSavesData.Data.Assemblage.Where(x => x.Key.StartsWith("item")))
            {
                try
                {
                    var itm = Item.CreateItem(this, line.Value);
                    if (itm != null && !string.IsNullOrEmpty(itm.Name))
                    {
                        Dispatcher.Invoke(() => itm.LoadSource(this));
                        ItemsAdd(itm);
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                }
            }
            //临时修复下生日更新
            if (DateTime.Now.Month == 8 || DateTime.Now.Month == 9)
                foreach (var item in Items)
                {
                    if (item.Name == "每日礼包")
                    {
                        if (item.Count > 400)
                            item.Count = 365;
                    }
                    else if (item.Count > 32)
                        item.Count = 32;
                    else if (item.Count <= 0)
                        item.Count = 1;
                }

            HashCheck = HashCheck;
            GameSavesData.GameSave.Event_LevelUp += LevelUP;
            return true;
        }



        private void Handle_Steam(Main obj)
        {
            string jointab = " ";
            if (winMutiPlayer != null)
            {
                if (winMutiPlayer.Joinable)
                    jointab += "可加入".Translate();
                SteamFriends.SetRichPresence("steam_player_group", winMutiPlayer.LobbyID.ToString("x"));
                SteamFriends.SetRichPresence("steam_player_group_size", winMutiPlayer.lb.MemberCount.ToString());
            }
            else
            {
                SteamFriends.SetRichPresence("steam_player_group_size", "0");
            }
            if (App.MainWindows.Count > 1)
            {
                if (App.MainWindows.FirstOrDefault() != this)
                {
                    return;
                }
                string str = "";
                int lv = 0;
                int workcount = 0;
                int sleepcount = 0;
                int travelcount = 0;
                int musiccount = 0;
                int allcount = App.MainWindows.Count * 2 / 3;
                foreach (var item in App.MainWindows)
                {
                    if (item.GameSavesData == null || item.Main == null)
                        continue;
                    str += item.GameSavesData.GameSave.Name + ",";
                    if (item.HashCheck)
                    {
                        lv += item.GameSavesData.GameSave.Level;
                    }
                    else
                        lv = int.MinValue;
                    switch (item.Main.State)
                    {
                        case Main.WorkingState.Work:
                            workcount++;
                            break;
                        case Main.WorkingState.Sleep:
                            sleepcount++;
                            break;
                        case Main.WorkingState.Travel:
                            travelcount++;
                            break;
                        case Main.WorkingState.Nomal:
                            if (item.Main.DisplayType.Name == "music")
                                musiccount++;
                            break;
                    }
                }
                SteamFriends.SetRichPresence("usernames", str.Trim(','));
                if (lv > 0)
                {
                    SteamFriends.SetRichPresence("lv", $" (lv{lv}/{App.MainWindows.Count})" + jointab);
                }
                else
                {
                    SteamFriends.SetRichPresence("lv", " " + jointab);
                }
                if (workcount > allcount)
                {
                    SteamFriends.SetRichPresence("steam_display", "#Status_MUTI_Work");
                }
                else if (sleepcount > allcount)
                {
                    SteamFriends.SetRichPresence("steam_display", "#Status_MUTI_Sleep");
                }
                else if (travelcount > allcount)
                {
                    SteamFriends.SetRichPresence("steam_display", "#Status_MUTI_Travel");
                }
                else if (musiccount > allcount)
                {
                    SteamFriends.SetRichPresence("steam_display", "#Status_MUTI_Music");
                }
                else
                {
                    SteamFriends.SetRichPresence("steam_display", "#Status_MUTI_Play");
                }
            }
            else
            {
                if (HashCheck)
                {
                    SteamFriends.SetRichPresence("lv", $" (lv{GameSavesData.GameSave.Level})" + jointab);
                }
                else
                {
                    SteamFriends.SetRichPresence("lv", " " + jointab);
                }
                if (Core.Save!.Mode == IGameSave.ModeType.Ill)
                {
                    SteamFriends.SetRichPresence("steam_display", "#Status_Ill");
                }
                else
                {
                    SteamFriends.SetRichPresence("mode", (Core.Save!.Mode.ToString() + "ly").Translate());
                    switch (obj.State)
                    {
                        case Main.WorkingState.Work:
                            if (obj.NowWork == null) break;
                            SteamFriends.SetRichPresence("work", obj.NowWork.NameTrans);
                            SteamFriends.SetRichPresence("steam_display", "#Status_Work");
                            break;
                        case Main.WorkingState.Sleep:
                            SteamFriends.SetRichPresence("steam_display", "#Status_Sleep");
                            break;
                        case Main.WorkingState.Travel:
                            if (!string.IsNullOrWhiteSpace(obj.TravelName) && !string.IsNullOrWhiteSpace(obj.TravelItem))
                            {
                                SteamFriends.SetRichPresence("travel", obj.TravelName);
                                SteamFriends.SetRichPresence("travelitem", obj.TravelItem);
                                SteamFriends.SetRichPresence("steam_display", "#Status_Travel_Place");
                            }
                            else
                            {
                                SteamFriends.SetRichPresence("steam_display", "#Status_Travel");
                            }
                            break;
                        default:
                            if (obj.DisplayType.Name == "music")
                                SteamFriends.SetRichPresence("steam_display", "#Status_Music");
                            else
                            {
                                switch (obj.DisplayType.Type)
                                {
                                    case GraphType.Move:
                                        SteamFriends.SetRichPresence("idel", "乱爬".Translate());
                                        break;
                                    case GraphType.Idel:
                                    case GraphType.StateONE:
                                    case GraphType.StateTWO:
                                        SteamFriends.SetRichPresence("idel", "发呆".Translate());
                                        break;
                                    default:
                                        SteamFriends.SetRichPresence("idel", "闲逛".Translate());
                                        break;
                                }
                                if (!string.IsNullOrWhiteSpace(obj.RoomName))
                                {
                                    SteamFriends.SetRichPresence("roomname", obj.RoomName);
                                    SteamFriends.SetRichPresence("steam_display", "#Status_Room_IDLE");
                                }
                                else
                                {
                                    SteamFriends.SetRichPresence("steam_display", "#Status_IDLE");
                                }
                            }
                            break;
                    }
                }
            }
        }
        private bool? AudioPlayingVolumeOK = null;
        /// <summary>
        /// 获得当前系统音乐播放音量
        /// </summary>
        public float AudioPlayingVolume()
        {
            if (AudioPlayingVolumeOK == null)
            {//第一调用检查是否支持
                try
                {//后续容错可能是偶发性
                    using (var enumerator = new MMDeviceEnumerator())
                    {
                        if (enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Console))
                        {
                            var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
                            AudioPlayingVolumeOK = true;
                            return device.AudioMeterInformation.MasterPeakValue;
                        }
                        else
                        {
                            AudioPlayingVolumeOK = false;
                            return -1;
                        }
                    }
                }
                catch
                {
                    AudioPlayingVolumeOK = false;
                    return -1;
                }
            }
            else if (AudioPlayingVolumeOK == false)
            {
                return -1;
            }
            try
            {//后续容错可能是偶发性
                using (var enumerator = new MMDeviceEnumerator())
                {
                    if (enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Console))
                    {
                        var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
                        return device.AudioMeterInformation.MasterPeakValue;
                    }
                    else
                    {
                        return -1;
                    }
                }
            }
            catch
            {
                return -1;
            }
        }
        /// <summary>
        /// 音乐检测器
        /// </summary>
        private void Handle_Music(Main obj)
        {
            if (MusicTimer.Enabled == false && Core.Graph!.FindGraphs("music", AnimatType.B_Loop, Core.Save!.Mode) != null &&
                Main.IsIdel && AudioPlayingVolume() > Set.MusicCatch)
            {
                catch_MusicVolSum = 0;
                catch_MusicVolCount = 0;
                CurrMusicType = null;
                MusicTimer.Start();
                Task.Run(() =>
                {//等3秒看看识别结果
                    Thread.Sleep(3000);

                    if (CurrMusicType != null && Main.IsIdel)
                    {//识别通过,开始跑跳舞动画
                        //先统计下
                        GameSavesData.Statistics![(gint)"stat_music"]++;
                        Main.Display(Core.Graph!.FindGraph("music", AnimatType.A_Start, Core.Save!.Mode), Display_Music);
                    }
                    else
                    { //失败或有东西阻塞,停止检测
                        MusicTimer.Stop();
                    }
                });
            }
        }
        private void Display_Music()
        {
            if (CurrMusicType.HasValue)
            {
                if (CurrMusicType.Value)
                {//播放更刺激的
                    var mg = Core.Graph!.FindGraph("music", AnimatType.Single, Core.Save!.Mode);
                    mg ??= Core.Graph!.FindGraph("music", AnimatType.B_Loop, Core.Save!.Mode);
                    Main.Display(mg, Display_Music);
                }
                else
                {
                    Main.Display(Core.Graph!.FindGraph("music", AnimatType.B_Loop, Core.Save!.Mode), Display_Music);
                }
            }
            else
            {
                Main.Display("music", AnimatType.C_End, Main.DisplayToNomal);
            }
        }
        private void MusicTimer_Elapsed(object? sender, ElapsedEventArgs? e)
        {
            if (!(Main.IsIdel || Main.DisplayType.Name == "music"))//不是音乐,被掐断
                return;
            catch_MusicVolSum += AudioPlayingVolume();
            catch_MusicVolCount++;
            if (catch_MusicVolCount >= 10)
            {
                double ans = catch_MusicVolSum / catch_MusicVolCount;
                catch_MusicVolSum /= 4;
                catch_MusicVolCount /= 4;
                if (ans > Set.MusicCatch)
                {
                    var bef = CurrMusicType;
                    CurrMusicType = ans > Set.MusicMax;
                    if (bef != null && bef != CurrMusicType)
                        Display_Music();
                    MusicTimer.Start();
                }
                else
                {
                    CurrMusicType = null;
                    if (Main.DisplayType.Name == "music")
                        Main.Display("music", AnimatType.C_End, Main.DisplayToNomal);
                }
            }
            else
            {
                MusicTimer.Start();
            }
        }

        public Timer MusicTimer = null!;
        private double catch_MusicVolSum;
        private int catch_MusicVolCount;
        /// <summary>
        /// 当前音乐播放状态
        /// </summary>
        public bool? CurrMusicType { get; private set; }

        int LastDiagnosisTime = 0;

        /// <summary>
        /// 上传遥测文件
        /// </summary>
        public void DiagnosisUPLoad()
        {
            if (!IsSteamUser)
                return;//不遥测非Steam用户
            if (!Set.DiagnosisDayEnable)
                return;//不遥测不参加遥测的用户
            if (!Set.Diagnosis)
                return;//不遥测不参加遥测的用户
            if (!HashCheck)
                return;//不遥测数据修改过的用户
            if (LastDiagnosisTime++ < Set.DiagnosisInterval)
                return;//等待间隔
            LastDiagnosisTime = 0;
            string _url = "https://report.vpet.online/VPET/Report";
            //参数
            StringBuilder sb = new StringBuilder();
            sb.Append("action=data");
            sb.Append($"&steamid={SteamClient.SteamId.Value}");
            sb.Append($"&ver={version}");
            sb.Append("&save=");
            sb.AppendLine(HttpUtility.UrlEncode(Core.Save!.ToLine().ToString() + Set.ToString()));
            //游戏设置比存档更重要,桌宠大部分内容存设置里了,所以一起上传
#pragma warning disable SYSLIB0014 // 类型或成员已过时
            var request = (HttpWebRequest)WebRequest.Create(_url);
#pragma warning restore SYSLIB0014 // 类型或成员已过时
            request.Method = "POST";
            request.ContentType = "application/x-www-form-urlencoded";//ContentType
            byte[] byteData = Encoding.UTF8.GetBytes(sb.ToString());
            int length = byteData.Length;
            request.ContentLength = length;
            using (Stream writer = request.GetRequestStream())
            {
                writer.Write(byteData, 0, length);
                writer.Close();
                writer.Dispose();
            }
            string responseString;
            using (var response = (HttpWebResponse)request.GetResponse())
            {
                responseString = new StreamReader(response.GetResponseStream(), Encoding.UTF8).ReadToEnd();
                response.Dispose();
            }
            if (responseString == "IP times Max")
            {
                Set.DiagnosisDayEnable = false;
            }
#if DEBUG
            else
            {
                throw new Exception("诊断上传失败");
            }
#endif

        }
        /// <summary>
        /// 关闭指示器,默认为true
        /// </summary>
        public bool CloseConfirm { get; private set; } = true;

        public List<ITalkAPI> TalkAPI { get; } = new List<ITalkAPI>();
        /// <summary>
        /// 当前选择的对话框index
        /// </summary>
        public int TalkAPIIndex = -1;
        /// <summary>
        /// 当前对话框
        /// </summary>
        public ITalkAPI? TalkBoxCurr
        {
            get
            {
                if (TalkAPIIndex == -1)
                    return null;
                return TalkAPI[TalkAPIIndex];
            }
        }

        Grid IMainWindow.MGHost => MGHost;

        Grid IMainWindow.PetGrid => MGrid;
        internal MWController MWController { get; set; } = null!;
        /// <summary>
        /// 移除所有聊天对话框
        /// </summary>
        public void RemoveTalkBox()
        {
            if (TalkBox != null)
            {
                Main.ToolBar!.MainGrid.Children.Remove(TalkBox);
                TalkBox = null;
            }
            if (TalkAPIIndex == -1)
                return;
            Main.ToolBar!.MainGrid.Children.Remove(TalkAPI[TalkAPIIndex].This);
        }
        /// <summary>
        /// 加载自定义对话框
        /// </summary>
        public void LoadTalkDIY()
        {
            RemoveTalkBox();
            if (TalkAPIIndex == -1)
                return;
            Main.ToolBar!.MainGrid.Children.Add(TalkAPI[TalkAPIIndex].This);
        }
        /// <summary>
        /// 超模工作检查
        /// </summary>
        public bool WorkCheck(Work work)
        {
            //看看是否超模
            if (HashCheck && work.IsOverLoad())
            {
                if (Set["gameconfig"].GetBool("noAutoCal"))
                {
                    if (MessageBoxX.Show("当前工作数据属性超模,是否继续工作?\n超模工作可能会导致游戏发生不可预料的错误\n超模工作不影响大部分成就解锁\n可以在设置中开启自动计算自动为工作设置合理数值"
                        .Translate(), "超模工作提醒".Translate(), MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                    {
                        return false;
                    }
                    HashCheck = false;
                }
                else
                {
                    MessageBoxX.Show("当前工作数据属性超模,已自动取消".Translate(), "超模工作提醒".Translate());
                    return false;
                }
            }
            return true;
        }
        /// <summary>
        /// 游戏加载
        /// </summary>
        public void GameInitialization()
        {
            Console.SetOut(new ConsoleRedirectWriter(ActivityLogs));

            Console.WriteLine($"VPet Simulator {version}");

            App.MainWindows.Add(this);
            try
            {
                //加载游戏设置
                if (new FileInfo(ExtensionValue.BaseDirectory + @$"\Setting{PrefixSave}.lps").Exists)
                {
                    Set = new Setting(this, File.ReadAllText(ExtensionValue.BaseDirectory + @$"\Setting{PrefixSave}.lps"));
                }
                if (PrefixSave == "" && (Set == null || (Set != null && !Set["SingleTips"].GetBool("helloworld"))) && File.Exists(ExtensionValue.BaseDirectory + @"\Setting.bkp"))
                {//如果设置是损坏的, 读取备份设置
                    Set = new Setting(this, File.ReadAllText(ExtensionValue.BaseDirectory + @"\Setting.bkp"));
                }

                Set ??= new Setting(this, "Setting#VPET:|\n");
                WorkshopVerificationClient.Initialize(this);

                var visualTree = new FrameworkElementFactory(typeof(Border));
                visualTree.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
                var childVisualTree = new FrameworkElementFactory(typeof(ContentPresenter));
                childVisualTree.SetValue(ClipToBoundsProperty, true);
                visualTree.AppendChild(childVisualTree);

                Template = new ControlTemplate
                {
                    TargetType = typeof(Window),
                    VisualTree = visualTree,
                };

                InitializeComponent();

                //MGrid.Height = 500 * Set.ZoomLevel;
                MGrid.Width = 500 * Set.ZoomLevel;
                if (Set.OpacityMain)
                    this.Opacity = Set.Opacity;

                double L = 0, T = 0;
                if (Set.StartRecordLast)
                {
                    var point = Set.StartRecordLastPoint;
                    if (point.X != 0 || point.Y != 0)
                    {
                        L = point.X;
                        T = point.Y;
                    }
                }
                else
                {
                    var point = Set.StartRecordPoint;
                    L = point.X; T = point.Y;
                }

                Left = L;
                Top = T;

                // control position inside bounds
                MWController = new MWController(this);
                Core.Controller = MWController;
                Task.Run(() =>
                {
                    double dist;
                    if ((dist = Core.Controller!.GetWindowsDistanceLeft()) < 0)
                    {
                        Thread.Sleep(100);
                        Dispatcher.Invoke(() => Left -= dist);
                    }
                    if ((dist = Core.Controller!.GetWindowsDistanceRight()) < 0)
                    {
                        Thread.Sleep(100);
                        Dispatcher.Invoke(() => Left += dist);
                    }
                    if ((dist = Core.Controller!.GetWindowsDistanceUp()) < 0)
                    {
                        Thread.Sleep(100);
                        Dispatcher.Invoke(() => Top -= dist);
                    }
                    if ((dist = Core.Controller!.GetWindowsDistanceDown()) < 0)
                    {
                        Thread.Sleep(100);
                        Dispatcher.Invoke(() => Top += dist);
                    }
                });
                if (Set.TopMost)
                {
                    Topmost = true;
                }

                //不存在就关掉
                var modpath = new DirectoryInfo(ModPath + @"\0000_core\pet\vup");
                if (!modpath.Exists)
                {
                    MessageBoxX.Show("缺少模组Core,无法启动桌宠\nMissing module Core, can't start up", "启动错误 boot error", Panuon.WPF.UI.MessageBoxIcon.Error);
                    Close();
                    return;
                }

            }
            catch (Exception e)
            {
                string errstr = "游戏发生错误,可能是".Translate() + (string.IsNullOrWhiteSpace(CoreMOD.NowLoading) ?
              "游戏或者MOD".Translate() : $"MOD({CoreMOD.NowLoading})") +
              "导致的\n如有可能请发送 错误信息截图和引发错误之前的操作 给开发者:service@exlb.net\n感谢您对游戏开发的支持\n".Translate()
              + e.ToString();
                MessageBoxX.Show(errstr, "游戏致命性错误".Translate() + ' ' + "启动错误".Translate(), Panuon.WPF.UI.MessageBoxIcon.Error);
                Close();
            }
        }

        /// <summary>
        /// 支持多开的启动方式
        /// </summary>
        /// <param name="prefixsave">存档前缀</param>
        /// <param name="basemw">基础窗口</param>
        public MainWindow(string? prefixsave, MainWindow? basemw = null)
        {
            PrefixSave = prefixsave ?? "";
            if (prefixsave != string.Empty && !PrefixSave.StartsWith("-"))
                PrefixSave = '-' + prefixsave;

            IsSteamUser = App.MainWindows[0].IsSteamUser;

            //处理ARGS
            Args = new LPS_D();
            foreach (var str in App.Args)
            {
                Args.Add(new Line(str));
            }
            _dwmEnabled = Win32.Dwmapi.DwmIsCompositionEnabled();
            _hwnd = new WindowInteropHelper(this).EnsureHandle();

            GameInitialization();

            if (basemw != null)
            {
                Set["workshop"] = basemw.Set["workshop"];
                Set.Resolution = basemw.Set.Resolution;
            }


            //加载所有MOD
            List<(long, long, DirectoryInfo)> Path = new();
            Path.AddRange(new DirectoryInfo(ModPath).EnumerateDirectories()
                .Select(directory => (-2L, -2L, directory)));

            var workshop = Set["workshop"];
            foreach (ISub ws in workshop)
            {
                Path.Add(GetWorkshopModPath(ws));
            }


            Task.Run(async () =>
            {
                try
                {
                    await GameLoad(Path);
                }
                catch (Exception e)
                {
                    HandleStartupException(e);
                }
            });
        }
        /// <summary>
        /// MOD地址
        /// </summary>
        public List<DirectoryInfo> MODPath { get; private set; } = new List<DirectoryInfo>();

        public IEnumerable<IModInfo> ModInfo => CoreMODs;

        public IEnumerable<IModInfo> OnModInfo => CoreMODs.FindAll(x => x.IsOnMOD(this));

        /// <summary>
        /// 加载游戏
        /// </summary>
        /// <param name="Path">MOD地址</param>
        public async Task GameLoad(List<(long, long, DirectoryInfo)> Path)
        {
            Path = Path.GroupBy(x => x.Item3.FullName, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First()).ToList();
            Path = CoreMOD.SortModPaths(Path);
            MODPath = Path.Select(x => x.Item3).ToList();
            await Dispatcher.InvokeAsync(new Action(() => LoadingText.Content = "Loading MOD"));
            var blockedWorkshopMods = new List<string>();
            bool workshopVerificationAvailable = true;
            //加载mod
            foreach (var modPath in Path)
            {
                long sItemID = modPath.Item1;
                long sAuthorID = modPath.Item2;
                DirectoryInfo di = modPath.Item3;
                if (!File.Exists(di.FullName + @"\info.lps"))
                    continue;
                await Dispatcher.InvokeAsync(new Action(() => LoadingText.Content = $"Loading MOD: {di.Name}"));

                // 本地 MOD(-2)、旧版工坊缓存(0)、未登录 Steam 或验证服务不可用时跳过校验。
                if (sItemID > 0 && sAuthorID > 0 && IsSteamUser && workshopVerificationAvailable
                    && SteamClient.IsValid && SteamClient.IsLoggedOn
                    && WorkshopVerificationClient.HasCodePlugin(di))
                {
                    string modName = WorkshopVerificationClient.GetModDisplayName(di);
                    try
                    {
                        WorkshopVerifyResponse verification = await WorkshopVerificationClient.VerifyAsync(
                            di, sItemID, sAuthorID, version);
                        string? reason = WorkshopVerificationClient.GetVerificationErrorMessage(verification);
                        if (reason != null)
                        {
                            blockedWorkshopMods.Add($"{modName}: {reason}");
                            continue;
                        }
                    }
                    catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidDataException)
                    {
                        // 服务异常不代表 MOD 校验失败；当前及后续 MOD 继续正常加载。
                        workshopVerificationAvailable = false;
                        Trace.TraceWarning($"Workshop verification unavailable; skipping verification for this load: {ex.Message}");
                    }
                    catch (Exception ex)
                    {
                        blockedWorkshopMods.Add($"{modName}: {"无法完成创意工坊校验：{0}".Translate(ex.Message)}");
                        continue;
                    }
                }

                CoreMODs.Add(new CoreMOD(di, this, sItemID, sAuthorID));
            }

            CoreMOD.NowLoading = null;

            if (blockedWorkshopMods.Count > 0)
            {
                await Dispatcher.InvokeAsync(() => MessageBoxX.Show(
                    "以下创意工坊 MOD 未通过完整性或风险验证，已阻止加载：\n{0}"
                        .Translate(string.Join("\n", blockedWorkshopMods)),
                    "创意工坊 MOD 验证失败".Translate(),
                    MessageBoxButton.OK,
                    Panuon.WPF.UI.MessageBoxIcon.Warning));
            }

            //判断是否需要清空缓存
            if (App.MainWindows.Count == 1 && Set.LastCacheDate < CoreMODs.Max(x => x.CacheDate))
            {//需要清理缓存
                Set.LastCacheDate = DateTime.Now;
                if (Directory.Exists(GraphCore.CachePath))
                {
                    Directory.Delete(GraphCore.CachePath, true);
                    Directory.CreateDirectory(GraphCore.CachePath);
                }
            }



            await Dispatcher.InvokeAsync(() =>
            {
                MessageBoxXSettings.Setting.OKButtonContent = "好的".Translate();
                MessageBoxXSettings.Setting.CancelButtonContent = "取消".Translate();
                MessageBoxXSettings.Setting.YesButtonContent = "是".Translate();
                MessageBoxXSettings.Setting.NoButtonContent = "否".Translate();
                PendingBoxSettings.Setting.CancelButtonContent = "取消".Translate();
                LoadingText.Content = "尝试加载游戏MOD".Translate();
            });

            //旧版本设置兼容
            if (Set.PetGraph == "默认虚拟桌宠")
                Set.PetGraph = "vup";

            //当前桌宠动画
            var petloader = Pets.Find(x => x.Name == Set.PetGraph);
            petloader ??= Pets[0];
            //去除其他语言内容
            var tag = petloader!.Config.Data.GetString("tag", "all")!.Split(',');
            LowDrinkText.RemoveAll(x => !x.FindTag(tag));
            LowFoodText.RemoveAll(x => !x.FindTag(tag));
            ClickTexts.RemoveAll(x => !x.FindTag(tag));
            SelectTexts.RemoveAll(x => !x.FindTag(tag));

            // 读取存档需要动画中的工作配置与 WorkTimer，但此时还不启动游戏时钟。
            await Dispatcher.InvokeAsync(() => LoadingText.Content = "尝试加载动画和生成缓存\n该步骤可能会耗时比较长\n请耐心等待".Translate());
            Core.Graph = petloader.Graph(Set.Resolution, Dispatcher);
            if (!Core.Graph.GraphsName.ContainsKey(GraphType.Default) && Set["gameconfig"].Remove("petgraph"))
                File.WriteAllText(ExtensionValue.BaseDirectory + @$"\Setting{PrefixSave}.lps", Set.ToString());
            Main = await Dispatcher.InvokeAsync(() => new Main(Core));
            Main.Load_0_BaseConsole();
            Main.Load_2_TouchEvent();
            Main.Load_2_WaitGraph(c => Dispatcher.Invoke(() => LoadingText.Content =
                "尝试加载动画和生成缓存\n该步骤可能会耗时比较长\n请耐心等待".Translate()
                + $"\n  {c} / {petloader.GraphCount}")).Wait();

            await Dispatcher.InvokeAsync(new Action(() => LoadingText.Content = "尝试加载游戏存档".Translate()));
            LoadLatestSave(petloader.PetName);

            //加载数据合理化:文本
            if (!Set["gameconfig"].GetBool("noAutoCal"))
            {
                foreach (var selet in SelectTexts)
                {
                    selet.Exp = Math.Max(Math.Min(selet.Exp, 1000), -1000);
                    selet.Feeling = Math.Max(Math.Min(selet.Feeling, 100), -100);
                    selet.Health = Math.Max(Math.Min(selet.Health, 100), -100);
                    selet.Likability = Math.Max(Math.Min(selet.Likability, 50), -50);
                    selet.Money = Math.Max(Math.Min(selet.Money, 1000), -1000);
                    selet.Strength = Math.Max(Math.Min(selet.Strength, 1000), -1000);
                    selet.StrengthDrink = Math.Max(Math.Min(selet.StrengthDrink, 1000), -1000);
                    selet.StrengthFood = Math.Max(Math.Min(selet.StrengthFood, 1000), -1000);
                }
                foreach (var selet in ClickTexts)
                {
                    selet.Exp = Math.Max(Math.Min(selet.Exp, 1000), -1000);
                    selet.Feeling = Math.Max(Math.Min(selet.Feeling, 1000), -1000);
                    selet.Health = Math.Max(Math.Min(selet.Health, 100), -100);
                    selet.Likability = Math.Max(Math.Min(selet.Likability, 50), -50);
                    selet.Money = Math.Max(Math.Min(selet.Money, 1000), -1000);
                    selet.Strength = Math.Max(Math.Min(selet.Strength, 1000), -1000);
                    selet.StrengthDrink = Math.Max(Math.Min(selet.StrengthDrink, 1000), -1000);
                    selet.StrengthFood = Math.Max(Math.Min(selet.StrengthFood, 1000), -1000);
                }
            }


            //第一次启动日期
            if (GameSavesData.Data.FindLine("birthday") == null)
            {
                var sf = new FileInfo(ExtensionValue.BaseDirectory + @$"\Setting{PrefixSave}.lps");
                if (sf.Exists)
                {
                    GameSavesData[(gdat)"birthday"] = sf.CreationTime.Date;
                }
                else
                    GameSavesData[(gdat)"birthday"] = DateTime.Now.Date;
            }

            //补充数据信息
            if (string.IsNullOrEmpty(GameSavesData.GameSave.HostName))
            {
                if (IsSteamUser)
                    GameSavesData.GameSave.HostName = SteamClient.Name;
                else
                    GameSavesData.GameSave.HostName = Environment.UserName;
            }

            //if (GameSavesData.Data.FindLine("HostBDay") == null)
            //{
            //    GameSavesData[(gdat)"HostBDay"] = GameSavesData[(gdat)"birthday"];
            //}


            AutoSaveTimer.Elapsed += AutoSaveTimer_Elapsed;
            if (GameSavesData.Statistics![(gdbe)"stat_bb_food"] < 0 || GameSavesData.Statistics[(gdbe)"stat_bb_drink"] < 0 || GameSavesData.Statistics[(gdbe)"stat_bb_drug"] < 0
                || GameSavesData.Statistics[(gdbe)"stat_bb_snack"] < 0 || GameSavesData.Statistics[(gdbe)"stat_bb_functional"] < 0 || GameSavesData.Statistics[(gdbe)"stat_bb_meal"] < 0
                || GameSavesData.Statistics[(gdbe)"stat_bb_gift"] < 0)
            {
                HashCheck = false;
            }

            if (Set.AutoSaveInterval > 0)
            {
                AutoSaveTimer.Interval = Set.AutoSaveInterval * 60000;
                AutoSaveTimer.Start();
            }
            ClickTexts.Add(new ClickText("你知道吗? 鼠标右键可以打开菜单栏"));
            ClickTexts.Add(new ClickText("你知道吗? 你可以在设置里面修改游戏的缩放比例"));
            ClickTexts.Add(new ClickText("想要宠物不乱动? 设置里可以设置智能移动或者关闭移动"));
            ClickTexts.Add(new ClickText("这游戏开发这么慢,都怪画师太咕了"));
            //ClickTexts.Add(new ClickText("有建议/游玩反馈? 来 菜单-系统-反馈中心 反馈吧"));
            ClickTexts.Add(new ClickText("长按脑袋拖动桌宠到你喜欢的任意位置"));

            ////临时聊天内容
            //ClickTexts.Add(new ClickText("主人，sbema秋季促销开始了哦，还有游戏大奖赛，快去给{name}去投一票吧。"));
            //ClickTexts.Add(new ClickText("主人主人，{name}参加了sbeam大奖赛哦，给人家投一票喵"));
            //ClickTexts.Add(new ClickText("那个。。主人。。\n人家参加了sbeam大奖赛哦。能不能。。给{name}投一票呢～"));
            //ClickTexts.Add(new ClickText("电脑里有一款《虚拟桌宠模拟器》的游戏正在参加2023的sbeam大奖赛，快来给桌宠投一票吧"));
            //"如果你觉得目前功能太少,那就多挂会机. 宠物会自己动的".Translate(),
            //"你知道吗? 你可以在设置里面修改游戏的缩放比例".Translate(),
            //"你现在乱点说话是说话系统的一部分,不过还没做,在做了在做了ing".Translate(),
            //"你添加了虚拟主播模拟器和虚拟桌宠模拟器到愿望单了吗? 快去加吧".Translate(),
            //"这游戏开发这么慢,都怪画师太咕了".Translate(),
            //"欢迎加入 虚拟主播模拟器群 430081239".Translate()

            await Dispatcher.InvokeAsync(new Action(() => LoadingText.Content = "尝试加载Steam内容".Translate()));
            //给正在玩这个游戏的主播/游戏up主做个小功能
            if (IsSteamUser)
            {
                ClickTexts.Add(new ClickText("关注 {0} 谢谢喵")
                {
                    TranslateText = "关注 {0} 谢谢喵".Translate(SteamClient.Name)
                });
                //Steam成就
                GameSavesData.Statistics!.StatisticChanged -= Statistics_StatisticChanged;
                GameSavesData.Statistics!.StatisticChanged += Statistics_StatisticChanged;
                //Steam通知
                SteamFriends.SetRichPresence("username", Core.Save!.Name);
                SteamFriends.SetRichPresence("mode", (Core.Save!.Mode.ToString() + "ly").Translate());
                SteamFriends.SetRichPresence("steam_display", "#Status_IDLE");
                SteamFriends.SetRichPresence("idel", "闲逛".Translate());
                if (HashCheck)
                {
                    SteamFriends.SetRichPresence("lv", $" (lv{GameSavesData.GameSave.Level})");
                }
                else
                {
                    SteamFriends.SetRichPresence("lv", " ");
                }
            }
            else
            {
                ClickTexts.Add(new ClickText("关注 {0} 谢谢喵")
                {
                    TranslateText = "关注 {0} 谢谢喵".Translate(Environment.UserName)
                });
            }

            //音乐识别timer加载
            MusicTimer = new System.Timers.Timer(200)
            {
                AutoReset = false
            };
            MusicTimer.Elapsed += MusicTimer_Elapsed;


            await Dispatcher.InvokeAsync(() => LoadingText.Content = "尝试启动桌宠".Translate());
            Main.NoFunctionMOD = Set.CalFunState;
            if (!Set.EnableFunction && Core.Save != null)
                Core.Save.Mode = Set.CalFunState;
            Main.Load_3_BindingTimer();
            Main.Load_4_Start();
            await Dispatcher.InvokeAsync(() =>
              {
                  //清空资源
                  Main.Resources = Application.Current.Resources;
                  if (Main.MsgBar != null)
                      Main.MsgBar.This.Resources = Application.Current.Resources;
                  if (Main.ToolBar != null)
                      Main.ToolBar.Resources = Application.Current.Resources;
                  Main.ToolBar?.LoadClean();
                  Main.WorkList(out List<Work> ws, out List<Work> ss, out List<Work> ps);

                  void BindWorkCategory(WpfMenuItem menu, Work.WorkType type, int count)
                  {
                      if (count == 0)
                      {
                          menu.Visibility = Visibility.Collapsed;
                          return;
                      }
                      menu.Click += (s, e) =>
                      {
                          if (e.OriginalSource == menu) ShowWorkMenu(type);
                      };
                      // 有快捷项时，分类是子菜单标题，WPF 不触发 Click。
                      menu.PreviewMouseLeftButtonDown += (s, e) =>
                      {
                          if (menu.HasItems && e.OriginalSource is Visual source && (source == menu || menu.IsAncestorOf(source)))
                          {
                              e.Handled = true;
                              ShowWorkMenu(type);
                          }
                      };
                      menu.PreviewKeyDown += (s, e) =>
                      {
                          if (menu.HasItems && menu.IsKeyboardFocused && e.Key == System.Windows.Input.Key.Enter)
                          {
                              e.Handled = true;
                              ShowWorkMenu(type);
                          }
                      };
                  }
                  BindWorkCategory(Main.ToolBar!.MenuWork, Work.WorkType.Work, ws.Count);
                  BindWorkCategory(Main.ToolBar.MenuStudy, Work.WorkType.Study, ss.Count);
                  BindWorkCategory(Main.ToolBar.MenuPlay, Work.WorkType.Play, ps.Count);
                  WorkStarMenu = new WpfMenuItem()
                  {
                      Header = "收藏".Translate(),
                      HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center,
                  };
                  RefreshWorkStarMenus();
                  Main.ToolBar.MenuInteract.Items.Add(WorkStarMenu);

                  //加载主题:
                  LoadTheme(Set.Theme);
                  //加载字体
                  LoadFont(Set.Font);

                  LoadingText.Content = "正在加载游戏\n该步骤可能会耗时比较长\n请耐心等待".Translate();


                  //加载数据合理化:工作
                  if (!Set["gameconfig"].GetBool("noAutoCal"))
                  {
                      foreach (var work in Core.Graph!.GraphConfig.Works)
                      {
                          if (work.LevelLimit > 200)//导入的最大合理工作不能超过200级
                              work.LevelLimit = 200;
                          work.FixOverLoad();//导入的工作默认1.2倍
                      }
                  }
                  //加载数据合理化:自动工作
                  foreach (var stp in SchedulePackage)
                      stp.FixOverLoad();


                  var m = new System.Windows.Controls.MenuItem()
                  {
                      Header = "MOD管理".Translate(),
                      HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center,
                  };
                  m.Click += (x, y) =>
                  {
                      Main.ToolBar.Visibility = Visibility.Collapsed;
                      winSetting!.MainTab.SelectedIndex = 5;
                      winSetting.Show();
                  };
                  Main.FunctionSpendHandle += lowStrength;
                  if (Main.WorkTimer != null)
                      Main.WorkTimer.E_FinishWork += WorkTimer_E_FinishWork;
                  Main.ToolBar.MenuMODConfig.Items.Add(m);

                  //加载游戏创意工坊插件
                  foreach (MainPlugin mp in Plugins)
                      try //不要识图用!DEBUG去掉try, 在主线程也会导致错误显示不出来的
                      {
                          mp.LoadPlugin();
                      }
                      catch (Exception e)
                      {
                          NoticeBox.Show("由于插件引起的游戏启动错误".Translate() + "\n" + e.ToString(), "由于插件引起的游戏启动错误".Translate() + '-' + mp.PluginName);
                      }
                  foreach (var uh in UnifiedHosts)
                      try
                      {
                          uh.OnLoadPlugin();
                      }
                      catch (Exception e)
                      {
                          NoticeBox.Show("由于插件引起的游戏启动错误".Translate() + "\n" + e.ToString(), "由于插件引起的游戏启动错误".Translate() + '-' + uh.Plugin.PluginName);
                      }
                  Foods.ForEach(item => item.LoadImageSource(this));
                  //加载数据合理化:食物
                  if (!Set["gameconfig"].GetBool("noAutoCal"))
                  {
                      foreach (Food f in Foods)
                      {
                          if (f.IsOverLoad())
                          {
                              f.Price = Math.Max((int)f.RealPrice, 1);
                              f.isoverload = false;
                          }
                      }
                  }
                  if (HashCheck)
                      foreach (Food f in Foods)
                          if (f.Price <= 0 && f.Exp > 0)
                          {
                              f.Exp = 0;
                              f.CalRealPrice(this);
                          }
                  Photos.ForEach(item => item.LoadUserInfo(this));


                  //添加基本物品项目 (根据名称添加)
                  if (Set.PetGraph == "vup")
                  {
                      if (!Items.Any(x => x.Name == "L徽章"))
                      {
                          var itm = new Item()
                          {
                              Name = "L徽章",
                              Desc = "我有异议! 证物档案 - L徽章 - 出示!\n请勿在法庭当证据出示".Translate(),
                              ItemType = "Item",
                              Price = 100,
                              IsSingle = true,
                              CanUse = false,
                          };
                          itm.LoadSource(this);
                          ItemsAdd(itm);
                      }
                      if (!Items.Any(x => x.Name == "逗猫棒"))
                      {
                          var itm = new Item()
                          {
                              Name = "逗猫棒",
                              Desc = "钓竿式逗猫棒. 一般挂的是鼠鼠,毛球,W等。这款挂的是珠颈斑鸠呢。\n谁说逗猫棒就不能逗人?".Translate(),
                              ItemType = "Toy",
                              Price = 100,
                              IsSingle = true,
                              Data = "meow",
                          };
                          itm.LoadSource(this);
                          ItemsAdd(itm);
                      }
                      if (!Items.Any(x => x.Name == "泡泡枪"))
                      {
                          var itm = new Item()
                          {
                              Name = "泡泡枪",
                              Desc = "粉白色带蝴蝶结装饰的泡泡枪, 没见到加肥皂水的地方, 莫非是高科技?\n对小朋友来说有点幼稚，但是对萝莉丝来说刚刚好".Translate(),
                              ItemType = "Toy",
                              Price = 100,
                              IsSingle = true,
                              Data = "bubbles",
                          };
                          itm.LoadSource(this);
                          ItemsAdd(itm);
                      }
                      if (!Items.Any(x => x.Name == "球拍"))
                      {
                          var itm = new Item()
                          {
                              Name = "球拍",
                              Desc = "老板牌的最新款碳纤维球拍. 内置辅助动力, 让您可以轻松用出\"零式发球\"\"天衣无缝\"等球技\n你刚刚说了，网球?".Translate(),
                              ItemType = "Toy",
                              Price = 100,
                              IsSingle = true,
                              Data = "tennis",
                          };
                          itm.LoadSource(this);
                          ItemsAdd(itm);
                      }
                      if (!Items.Any(x => x.Name == "指南针"))
                      {
                          var itm = new Item()
                          {
                              Name = "指南针",
                              Desc = "指?针, 指针已经扭曲了, 实在看不懂在指哪边, 而且时不时还会乱晃, 有点吓人\n我亲爱的达瓦里氏,这玩意怎么在乱晃啊".Translate(),
                              ItemType = "Tool",
                              Price = 100,
                              IsSingle = true,
                          };
                          itm.LoadSource(this);
                          ItemsAdd(itm);
                      }
                  }
                  //每日礼盒
                  everydaygift();
                  //旅行桌宠动画
                  _ = TravelShowAsync(DateTime.Now.Hour > 22 ? 360000 : 3600000);


                  Main.TimeHandle += Handle_Music;
                  if (IsSteamUser)
                      Main.TimeHandle += Handle_Steam;
                  Main.TimeHandle += (x) => DiagnosisUPLoad();


                  var tlv = Main.ToolBar.Tlv;
                  Main.ToolBar.gdPanel.Children.Remove(tlv);
                  var sp = new StackPanel();
                  Grid.SetColumnSpan(sp, 3);
                  sp.Orientation = System.Windows.Controls.Orientation.Horizontal;
                  sp.Children.Add(tlv);
                  tlvplus = new TextBlock();
                  tlvplus.Margin = new Thickness(1);
                  tlvplus.VerticalAlignment = VerticalAlignment.Bottom;
                  tlvplus.FontSize = 18;
                  tlvplus.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
                  sp.Children.Add(tlvplus);
                  Main.ToolBar.gdPanel.Children.Add(sp);
                  Main.TimeUIHandle += MWUIHandle;
                  Main.ToolBar.EventMenuPanelShow += () => MWUIHandle(Main);


                  switch (Set["CGPT"][(gstr)"type"])
                  {
                      case "DIY":
                          TalkAPIIndex = TalkAPI.FindIndex(x => x.APIName == Set["CGPT"][(gstr)"DIY"]);
                          LoadTalkDIY();
                          break;
                      //case "API":
                      //    TalkBox = new TalkBoxAPI(this);
                      //    Main.ToolBar.MainGrid.Children.Add(TalkBox);
                      //    break;
                      case "LB":
                          //if (IsSteamUser)
                          //{
                          //    TalkBox = new TalkSelect(this);
                          //    Main.ToolBar.MainGrid.Children.Add(TalkBox);
                          //}
                          TalkBox = new TalkSelect(this);
                          Main.ToolBar.MainGrid.Children.Add(TalkBox);
                          break;
                  }

                  //首次初始化默认全局快捷键（冲突时静默失效，不抢占其他软件）
                  if (!Set["v"][(gbol)"hotkey_init"])
                  {
                      var hk = Set["hotkey"];
                      hk.SetString("reset", "Alt+Win+V");
                      hk.SetString("topmost", "Alt+Win+A");
                      hk.SetString("hitthrough", "Alt+Win+X");
                      hk.SetString("talk", "Alt+Win+C");
                      hk.SetString("feed", "Alt+Win+B");
                      Set["v"][(gbol)"hotkey_init"] = true;
                  }

                  //窗口部件
                  winSetting = new winGameSetting(this);
                  winBetterBuy = new winBetterBuy(this);

                  Main.DefaultClickAction = () =>
                  {
                      if (new TimeSpan(DateTime.Now.Ticks - lastclicktime).TotalSeconds > 20)
                      {
                          lastclicktime = DateTime.Now.Ticks;
                          var rt = GetClickText();
                          if (rt != null)
                              SayClickText(rt, useTalkBox: true);
                      }
                  };
                  Main.PlayVoiceVolume = Set.VoiceVolume;
                  Main.FunctionSpendHandle += StatisticsCalHandle;
                  InitializeEvaluationStatistics();
                  DisplayGrid.Child = Main;
                  Task.Run(async () =>
                  {
                      while (!Main.IsWorking)
                      {
                          Thread.Sleep(100);
                      }
                      await Dispatcher.InvokeAsync(async () =>
                      {
                          while (LoadingText.Visibility != Visibility.Collapsed)
                          {
                              LoadingText.Visibility = Visibility.Collapsed;
                              await Task.Delay(1000);
                          }
                      });
                  });

                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Setting, "退出桌宠".Translate(), () => { Main.ToolBar.Visibility = Visibility.Collapsed; Close(); });
                  if (Set.DeBug)
                      Main.ToolBar.AddMenuButton(ToolBar.MenuType.Setting, "开发控制台".Translate(), () => { Main.ToolBar.Visibility = Visibility.Collapsed; new winConsole(this).Show(); });
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Setting, "照片图库".Translate(), () => ShowGallery());
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Setting, "操作教程".Translate(), () =>
                  {
                      if (LocalizeCore.CurrentCulture == "zh-Hans")
                          ExtensionFunction.StartURL("https://wiki.exlb.net/vpet/tutorial");
                      else if (LocalizeCore.CurrentCulture == "zh-Hant")
                          ExtensionFunction.StartURL("https://wiki.exlb.net/zh-hant/vpet/tutorial");
                      else
                          ExtensionFunction.StartURL("https://wiki.exlb.net/en/vpet/tutorial");
                  });
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Setting, "反馈中心".Translate(), () => { Main.ToolBar.Visibility = Visibility.Collapsed; new winReport(this).Show(); });
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Setting, "设置面板".Translate(), () =>
                  {
                      Main.ToolBar.Visibility = Visibility.Collapsed;
                      winSetting.Show();
                      winSetting.Activate();
                  });

                  //this.Background = new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/Res/TopLogo2019.PNG")));

                  //Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "喂食测试", () =>
                  //    {
                  //        Main.ToolBar.Visibility = Visibility.Collapsed;
                  //        IRunImage eat = (IRunImage)Core.Graph!.FindGraph(GraphType.Eat, GameSave.ModeType.Nomal);
                  //        var b = Main.FindDisplayBorder(eat);
                  //        eat.Run(b, new BitmapImage(new Uri("pack://application:,,,/Res/汉堡.png")), Main.DisplayToNomal);
                  //    }
                  //);
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Feed, "吃饭".Translate(), () =>
                  {
                      winBetterBuy.Show(Food.FoodType.Meal);
                  });
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Feed, "喝水".Translate(), () =>
                  {
                      winBetterBuy.Show(Food.FoodType.Drink);
                  });
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Feed, "收藏".Translate(), () =>
                  {
                      winBetterBuy.Show(Food.FoodType.Star);
                  });
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Feed, "药品".Translate(), () =>
                  {
                      winBetterBuy.Show(Food.FoodType.Drug);
                  });
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Feed, "礼品".Translate(), () =>
                  {
                      winBetterBuy.Show(Food.FoodType.Gift);
                  });
                  Main.ToolBar.AddMenuButton(ToolBar.MenuType.Feed, "仓库".Translate(), ShowInventory);
                  Main.SetMoveMode(Set.AllowMove, Set.SmartMove, Set.SmartMoveInterval * 1000);
                  Main.SetLogicInterval((int)(Set.LogicInterval * 1000));
                  if (Set.MessageBarOutside)
                      Main.MsgBar?.SetPlaceOUT();

                  Main.WorkCheck = WorkCheck;

                  //加载图标
                  notifyIcon = new NotifyIcon();
                  notifyIcon.Text = "虚拟桌宠模拟器".Translate() + PrefixSave;
                  ContextMenu m_menu;

                  if (Set.PetHelper)
                      LoadPetHelper();



                  m_menu = new ContextMenu();
                  m_menu.Opening += (x, y) => { if (GameSavesData.Statistics != null) GameSavesData.Statistics[(gint)"stat_menu_pop"]++; };
                  var hitThrough = new MenuItem("鼠标穿透".Translate(), null, (x, y) => { SetTransparentHitThrough(); })
                  {
                      Name = "NotifyIcon_HitThrough",
                      Checked = HitThrough
                  };
                  m_menu.Items.Add(hitThrough);
                  var topmost = new MenuItem("置于顶层".Translate(), null, (x, y) =>
                  {
                      Topmost = ((MenuItem)x!).Checked;
                  })
                  {
                      Name = "NotifyIcon_TopMost",
                      CheckOnClick = true,
                      Checked = Topmost
                  };
                  m_menu.Items.Add(topmost);
                  m_menu.Items.Add(new MenuItem("操作教程".Translate(), null, (x, y) =>
                  {
                      if (LocalizeCore.CurrentCulture == "zh-Hans")
                          ExtensionFunction.StartURL("https://wiki.exlb.net/vpet/tutorial");
                      else if (LocalizeCore.CurrentCulture == "zh-Hant")
                          ExtensionFunction.StartURL("https://wiki.exlb.net/zh-hant/vpet/tutorial");
                      else
                          ExtensionFunction.StartURL("https://wiki.exlb.net/en/vpet/tutorial");
                  }));
                  m_menu.Items.Add(new MenuItem("重置位置与状态".Translate(), null, (x, y) => ResetPositionAndState()));
                  m_menu.Items.Add(new MenuItem("反馈中心".Translate(), null, (x, y) => { new winReport(this).Show(); }));
                  if (Set.DeBug)
                      m_menu.Items.Add(new MenuItem("开发控制台".Translate(), null, (x, y) => { new winConsole(this).Show(); }));

                  m_menu.Items.Add(new MenuItem("设置面板".Translate(), null, (x, y) =>
                  {
                      winSetting.Show();
                  }));
                  m_menu.Items.Add(new MenuItem("重启桌宠".Translate(), null, (x, y) => Restart()));
                  m_menu.Items.Add(new MenuItem("退出桌宠".Translate(), null, (x, y) => Close()));

                  LoadDIY();
                  ReloadHotKeys();

                  notifyIcon.ContextMenuStrip = m_menu;

                  notifyIcon.Icon = new System.Drawing.Icon(Application.GetResourceStream(new Uri("pack://application:,,,/vpeticon.ico")).Stream);

                  notifyIcon.Visible = true;
                  notifyIcon.BalloonTipClicked += (a, b) =>
                  {
                      winSetting.Show();
                  };
                  if (Set.StartUPBoot == true && !Set["v"][(gbol)"newverstartup"])
                  {//更新到最新版开机启动方式
                      try
                      {
                          winSetting.GenStartUP();
                          Set["v"][(gbol)"newverstartup"] = true;
                      }
                      catch
                      {

                      }
                  }


                  //成就和统计 
                  GameSavesData.Statistics![(gint)"stat_open_times"]++;
                  Main.MoveTimer.Elapsed += MoveTimer_Elapsed;
                  Main.SayProcess.Add(Main_OnSay);
                  Main.Event_TouchHead += Main_Event_TouchHead;
                  Main.Event_TouchHead += () => ActivityLogs.Add(new ActivityLog("touch_head"));
                  Main.Event_TouchBody += Main_Event_TouchBody;
                  Main.Event_TouchBody += () => ActivityLogs.Add(new ActivityLog("touch_body"));

                  HashCheck = HashCheck;

                  //添加捏脸动画(若有)
                  if (Core.Graph!.GraphConfig.Data.ContainsLine("pinch"))
                  {
                      var pin = Core.Graph!.GraphConfig.Data["pinch"];
                      Main.Core.TouchEvent.Insert(0, new TouchArea(
                          new Point(pin[(gdbe)"px"], pin[(gdbe)"py"]), new Size(pin[(gdbe)"sw"], pin[(gdbe)"sh"])
                          , DisplayPinch, true));
                  }


                  if (Set.HitThrough)
                  {
                      if (!Set["v"][(gbol)"HitThrough"])
                      {
                          Set["v"][(gbol)"HitThrough"] = true;
                          Set.HitThrough = false;
                      }
                      else
                          SetTransparentHitThrough();
                  }

                  if (Set["SingleTips"].GetDateTime("tutorial") <= new DateTime(2023, 10, 20) && App.MainWindows.Count == 1)
                  {
                      Set["SingleTips"].SetDateTime("tutorial", DateTime.Now);
                      if (LocalizeCore.CurrentCulture == "zh-Hans")
                          ExtensionFunction.StartURL("https://wiki.exlb.net/vpet/tutorial");
                      else if (LocalizeCore.CurrentCulture == "zh-Hant")
                          ExtensionFunction.StartURL("https://wiki.exlb.net/zh-hant/vpet/tutorial");
                      else
                          ExtensionFunction.StartURL("https://wiki.exlb.net/en/vpet/tutorial");
                  }
                  if (!Set["SingleTips"].GetBool("helloworld"))
                  {
                      Task.Run(() =>
                      {
                          Thread.Sleep(2000);
                          Set["SingleTips"].SetBool("helloworld", true);
                          NoticeBox.Show("欢迎使用虚拟桌宠模拟器!\n如果遇到桌宠爬不见了,可以在我这里设置居中或退出桌宠".Translate(),
                             "你好".Translate() + (IsSteamUser ? SteamClient.Name : Environment.UserName), Panuon.WPF.UI.MessageBoxIcon.Info, true, 5000);
                          //Thread.Sleep(2000);
                          //Main.SayRnd("欢迎使用虚拟桌宠模拟器\n这是个中期的测试版,若有bug请多多包涵\n欢迎加群虚拟主播模拟器430081239或在菜单栏-管理-反馈中提交bug或建议".Translate());
                      });
                  }
                  if (Set["v"][(gint)"rank"] != DateTime.Now.Year && GameSavesData.Statistics?[(gint)"stat_total_time"] > 3600)
                  {//年度报告提醒
                      Task.Run(() =>
                      {
                          Thread.Sleep(Function.Rnd.Next(200000, 400000));
                          Set["v"][(gint)"rank"] = DateTime.Now.Year;
                          var btn = Dispatcher.Invoke(() =>
                          {
                              var button = new System.Windows.Controls.Button()
                              {
                                  Content = "点击前往查看".Translate(),
                                  FontSize = 20,
                                  HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                                  Background = Function.ResourcesBrush(Function.BrushType.PrimaryDark),
                                  Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText),
                              };
                              button.Click += (x, y) =>
                              {
                                  var panelWindow = new winCharacterPanel(this);
                                  panelWindow.MainTab.SelectedIndex = 1;
                                  panelWindow.Show();
                                  Main.MsgBar?.ForceClose();
                              };
                              return button;
                          });
                          Main.Say("哼哼~主人，我的考试成绩出炉了哦，快来和我一起看我的成绩单喵".Translate(), btn, "shining");
                      });
                  }
                  //生日设置提醒
                  if (GameSavesData.Data.FindLine("HostBDay") == null)
                  {
                      Task.Run(() =>
                      {
                          Thread.Sleep(Function.Rnd.Next(100000, 200000));
                          var btn = Dispatcher.Invoke(() =>
                          {
                              var button = new System.Windows.Controls.Button()
                              {
                                  Content = "设置".Translate(),
                                  FontSize = 20,
                                  HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                                  Background = Function.ResourcesBrush(Function.BrushType.PrimaryDark),
                                  Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText),
                              };
                              button.Click += (x, y) =>
                              {
                                  ShowSetting(2);
                              };
                              return button;
                          });
                          Main.Say("不要忘记设置生日时间哦 {0}，我会偷偷给你准备礼物的。".Translate(GameSavesData.GameSave.HostName), btn, "shining");
                      });
                  }
                  else
                  {
                      var bdt = GameSavesData.GetDateTime("HostBDay");
                      if (DateTime.Now.Month == bdt.Month && DateTime.Now.Day == bdt.Day)
                      {
                          Task.Run(() =>
                          {
                              Thread.Sleep(Function.Rnd.Next(100000, 200000));
                              HostBDay();
                          });
                      }
                  }
                  //生日蛋糕默认为加满的
                  var food = new Food()
                  {
                      Name = "生日蛋糕",
                      Likability = 5,
                      Exp = 1000,
                      Feeling = 100,
                      StrengthDrink = Core.Save!.StrengthMax,
                      StrengthFood = Core.Save!.StrengthMax,
                      Type = FoodType.Food,
                      Desc = "萝莉丝的专属生日蛋糕，由3桶牛奶+2份糖+1个鸡蛋+3份小麦合。制作而成。营养丰富，可使所有状态回满。只有在萝莉丝生日才能吃的到哦。"
                  };
                  food.LoadImageSource(this);
#if BDAY
                  food.Star = true;
#endif
                  food.Price = (int)Math.Max(0, food.RealPrice * .6);
                  food.isoverload = false;
                  Foods.Add(food);
                  //SR2
                  food = new Food()
                  {
                      Name = "生日蛋糕2",//2nd 惊喜生日蛋糕
                      Likability = Core.Save!.Level / 10,
                      Exp = Core.Save!.Level,
                      Feeling = Core.Save!.FeelingMax / 20,
                      StrengthDrink = Core.Save!.StrengthMax / 20,
                      StrengthFood = Core.Save!.StrengthMax / 20,
                      Type = FoodType.Food,
                      Desc = "主人给萝莉丝制作的惊喜蛋糕，每次品尝都会随机回满一个状态或者获得一次收益，还有神秘惊喜奖励!\n具体配方是：取出 香草 草中的 香草籽 并立刻将 香草荚 研磨投入 热牛奶 中， 香草籽 需要在含有 糖分 的瞬间投入 蛋糊，且需添加 柠檬 的 皮 之气息。 巧克力甘纳许 需要使用 秋 季后的 可可豆 并在 温热 的状态下使用 鲜奶油 进行混合。添加 天然 鲸油（澄清黄油）， 香草荚 需要在不切割的情况下萃取出 风味 并 避免 接触 金属，黏度维持在 绸缎状 以上。需要制备后时长不超过 4小时 的 香缇奶油，在将其粉碎（打发）前使其维持 冷藏 状态并在 冰水浴 之下 打发。"
                  };
                  food.LoadImageSource(this);
#if BDAY
                  food.Star = true;
#endif
                  food.Price = food.RealPrice;
                  food.isoverload = false;
                  Foods.Add(food);
                  //SR3
                  food = new Food()
                  {
                      Name = "生日蛋糕3",//3rd 互动生日蛋糕
                      Exp = Core.Save!.Level,
                      Feeling = Core.Save!.FeelingMax / 20,
                      StrengthDrink = Core.Save!.StrengthMax / 20,
                      StrengthFood = Core.Save!.StrengthMax / 20,
                      Type = FoodType.Food,
                      Desc = "为了报答主人去年生日制作的惊喜蛋糕，今年萝莉丝打算扳回一局，制作了带考验的生日蛋糕，每个蛋糕都有一个关于桌宠的问题，只有回答正确才能好好享用生日蛋糕，回答错误虽然也可以享用惊喜蛋糕但是会被调皮萝莉丝恶作剧，真是记仇呢。"
                  };
                  food.LoadImageSource(this);
#if BDAY
                  food.Star = true;
#endif
                  food.Price = food.RealPrice;
                  food.isoverload = false;
                  Foods.Add(food);

#if BDAY
                  if (DateTime.Now < new DateTime(2026, 8, 22) && DateTime.Now >= new DateTime(2026, 8, 14))
                  {

                      Task.Run(() =>
                      {
                          Thread.Sleep(10000);
                          var btn = Dispatcher.Invoke(() =>
                          {
                              var button = new System.Windows.Controls.Button()
                              {
                                  Content = "查看生日公告/视频".Translate(),
                                  FontSize = 20,
                                  HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                                  Background = Function.ResourcesBrush(Function.BrushType.PrimaryDark),
                                  Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText),
                              };
                              button.Click += (x, y) =>
                              {
                                  if (LocalizeCore.CurrentCulture.StartsWith("zh"))
                                      ExtensionFunction.StartURL("https://www.bilibili.com/opus/1236088065966997511");
                                  else
                                      ExtensionFunction.StartURL("https://store.steampowered.com/news/app/1920960/view/705528385946780595");
                              };
                              return button;
                          });
                          string bdt;
                          switch (DateTime.Now.Day)
                          {
                              case 14:
                                  bdt = "祝我生日快乐~祝我生日快乐~♪急急急，怎么晚上才能过生日喵！别藏了喵！{hostname}生日会的准备和生日礼物早就被聪明的{name}看透了喵！谢谢{hostname}！最喜欢你了喵！";
                                  break;
                              case 15:
                                  bdt = "昨天真开心喵，好想再过一次生日会喵，要不{hostname}陪我再看一遍生日会二创视频回放，然后在做好吃的给我！";
                                  break;
                              case 16:
                                  bdt = "三。三。。三。。。啊，已经是第三天了，我见到三就想起了三周年的事喵";
                                  break;
                              case 17:
                                  bdt = "四周年生日快乐{hostname}！什么？是第四天不是第四年喵？";
                                  break;
                              case 18:
                                  bdt = "啊！{hostname}！我在看前几天生日会拍的照片和视频！真开心呀！";
                                  break;
                              case 19:
                                  bdt = "嗯哼哼~怎么啦{hostname}？人家在想象明年{hostname}会怎么给{name}过生日喵~";
                                  break;
                              default:
                                  bdt = "生日已经过去了一个星期吗？和{hostname}在一起的时间真是过得很快喵~今年请继续和{name}在一起喵！";
                                  break;
                          }
                          Main.Say(IText.ConverText(bdt.Translate(), Main), btn, "self");
                          //Main.Say(bdt.Translate(), "self");
                      });
                  }
#endif
                  newday = DateTime.Now.Day;
                  Main.TimeHandle += NewDayHandle;
                  Event_NewDay += () =>
                  {
                      var bdt = GameSavesData.GetDateTime("HostBDay");
                      if (DateTime.Now.Month == bdt.Month && DateTime.Now.Day == bdt.Day)
                      {
                          HostBDay();
                      }
                  };
                  Event_NewDay += everydaygift;
                  Event_NewDay += () => _ = TravelShowAsync(86400000);
                  //生日蛋糕的特殊功能
                  Event_TakeItem += MainWindow_Event_TakeItem;
                  //添加购买事件
                  Event_TakeItemHandle += (item, count, from) => ActivityLogs.Add(new ActivityLog("take_" + from, item.TranslateName, count.ToString()));
                  //添加工作事件
                  Main.Event_WorkStart += (work) => ActivityLogs.Add(new ActivityLog("work_start", work.NameTrans));
                  Main.Event_WorkEnd += (workinfo) => ActivityLogs.Add(new ActivityLog("work_end", workinfo.work.NameTrans, workinfo.Reason.ToString(), workinfo.spendtime.ToString("f0"), workinfo.count.ToString("f0")));
                  Main.SayProcess.Add((sayinfo) =>
                  {
                      Task.Run(async () =>
                      {
                          ActivityLogs.Add(new ActivityLog("petsay", await sayinfo.GetSayText()));
                      });
                  });
                  void SayNewYear()
                  {
                      if (DateTime.Now.DayOfYear == 1 || (DateTime.Now.DayOfYear <= 7 && Set["v"][(gint)"newyearsay"] != DateTime.Now.Year))
                      {
                          Set["v"][(gint)"newyearsay"] = DateTime.Now.Year;
                          Main.SayRnd("哇哦，又活一年，这一年咱也很努力了！多亏了有{0}陪咱！2027快乐！今年也要陪咱一起过哟！".Translate(GameSavesData.GameSave.HostName));
                      }
                  }
                  Event_NewDay += SayNewYear;
                  if (DateTime.Now.DayOfYear == 1 || (DateTime.Now.DayOfYear <= 7 && Set["v"][(gint)"newyearsay"] != DateTime.Now.Year))
                  {
                      Task.Run(() =>
                      {
                          Thread.Sleep(5000);
                          SayNewYear();
                      });
                  }
                  //修复因为26年元旦bug导致HashCheck失效的问题
                  //简单来讲就是给所有有 2026跨年 这个照片的用户恢复一次HashCheck, 就当福利了(, 因为有这个照片的基本上都在bug周期里
                  //请看到这个代码的人不要外传, 避免滥用
                  //var photo25 = Photos.Find(x => x.Name == "2026跨年");
                  //if (photo25?.IsUnlock == true && GameSavesData.HashCheck == false && GameSavesData.Data["debug"][(gbol)"fix26"] == false)
                  //{
                  //    GameSave_v2 ogs = GameSavesData;
                  //    GameSavesData = new GameSave_v2(ogs.GameSave.Name);
                  //    GameSavesData.Data = ogs.Data;
                  //    GameSavesData.GameSave = ogs.GameSave;
                  //    GameSavesData.Statistics = ogs.Statistics;
                  //    HashCheck = true;
                  //}
                  //GameSavesData.Data["debug"][(gbol)"fix26"] = true;
                  if (GameSavesData.HashCheck == false && GameSavesData["debug"].Find("losthash") == null)
                  {
                      GameSavesData["debug"][(gdat)"losthash"] = DateTime.Now;
                  }
#if NewYear
                  //仅新年功能
                  if (DateTime.Now < new DateTime(2026, 2, 25))
                  {
                      Event_NewDay += NewYearSay;
                      Task.Run(() =>
                      {
                          Thread.Sleep(5000);
                          NewYearSay();
                      });
                  }
#endif
                  //MOD报错
                  var scanBlocked = CoreMODs.Where(cm => cm.PluginScan?.Blocked == true).ToList();
                  if (scanBlocked.Count != 0)
                      MessageBoxX.Show("以下 MOD 的代码未加载。普通资源仍可用；原因可在 MOD 管理中查看。".Translate()
                          + "\n" + string.Join("\n", scanBlocked.Select(cm => cm.Name)), "代码插件检测".Translate());
                  foreach (CoreMOD cm in CoreMODs)
                      if (!cm.SuccessLoad && cm.PluginScan?.Blocked != true)
                          if (cm.Tag.Contains("该模组已损坏"))
                              MessageBoxX.Show("模组 {0} 插件损坏\n虚拟桌宠模拟器未能成功加载该插件\n请联系MOD作者修复该问题".Translate(cm.Name) + '\n' + cm.ErrorMessage, "该模组已损坏".Translate());
                          else if (cm.Tag.Contains("缺少前置模组"))
                              MessageBoxX.Show("模组 {0} 未加载\n{1}".Translate(cm.Name, cm.ErrorMessage), "缺少前置模组".Translate());
                          else if (Set.IsPassMOD(cm.Name) || !string.IsNullOrEmpty(cm.ErrorMessage))
                              MessageBoxX.Show("模组 {0} 的代码插件损坏\n虚拟桌宠模拟器未能成功加载该插件\n请联系MOD作者修复该问题".Translate(cm.Name) + '\n' + cm.ErrorMessage, "{0} 未加载代码插件".Translate(cm.Name));
                          else if (Set.IsMSGMOD(cm.Name))
                              MessageBoxX.Show("由于 {0} 包含代码插件\n虚拟桌宠模拟器已自动停止加载该插件\n请手动前往设置允许启用该mod 代码插件".Translate(cm.Name), "{0} 未加载代码插件".Translate(cm.Name));
                  //动画错误
                  if (Main.ErrorMessage.Count != 0)
                  {
                      var errstr = string.Join("\n------\n", Main.ErrorMessage);
                      if (errstr.Contains("0000_core"))
                      {
                          MessageBoxX.Show("动画加载错误,请尝试以下解决方法修复问题:\n\t1. 删除游戏根目录`Cache`文件夹\n\t2. 删除游戏根目录`mod\\0000_core\\pet`文件夹,并在Steam验证游戏完整性".Translate(), "动画加载错误".Translate());
                          var winrep = new winReport(this, errstr);
                          winrep.tDescription.Text = "动画加载错误".Translate();
                          winrep.Show();
                      }
                      else
                          MessageBoxX.Show("动画加载错误\n虚拟桌宠模拟器未能成功加载该动画\n请联系MOD作者修复该问题".Translate() + '\n' + errstr, "动画加载错误".Translate());

                      Main.ErrorMessage.Clear();
                  }
                  //加载游戏创意工坊插件
                  foreach (MainPlugin mp in Plugins)
                      try //不要识图用!DEBUG去掉try, 在主线程也会导致错误显示不出来的
                      {
                          mp.GameLoaded();
                      }
                      catch (Exception e)
                      {
                          NoticeBox.Show("由于插件引起的游戏启动错误".Translate() + "\n" + e.ToString(), "由于插件引起的游戏启动错误".Translate() + '-' + mp.PluginName);
                      }
                  foreach (var uh in UnifiedHosts)
                      try
                      {
                          uh.Plugin.GameLoaded();
                      }
                      catch (Exception e)
                      {
                          NoticeBox.Show("由于插件引起的游戏启动错误".Translate() + "\n" + e.ToString(), "由于插件引起的游戏启动错误".Translate() + '-' + uh.Plugin.PluginName);
                      }

                  //这里写的都是共通的功能, 如果限定第一个MW使用的功能, 请前往

                  if (GameSavesData.GameSave.Likability < 520)
                      Core.Graph!.GraphsName[GraphType.Idel].Remove("like520");
                  else if (Core.Graph!.FindGraph("like520", AnimatType.Single, IGameSave.ModeType.Happy) != null)
                  {
                      Event_NewDay += like520;
                      like520();
                  }
                  if (IsSteamUser && SteamApps.IsSubscribedToApp(2607340) && Photos.Find(x => x.Name == "旅行启程") is { IsUnlock: false } travelDlcPhoto)
                  {
                      travelDlcPhoto.Unlock(this);
                  }
                  ActivityLogs.CollectionChanged += ActivityLogs_CollectionChanged;
              });


            ////游戏提示
            //if (Set["SingleTips"][(gint)"open"] == 0 && Set.StartUPBoot == true && Set.StartUPBootSteam == true)
            //{
            //    await Dispatcher.InvokeAsync(new Action(() =>
            //    {
            //        MessageBoxX.Show("检测到您开启了开机启动, 以下是开机启动相关提示信息: (仅显示一次)".Translate() + "\n------\n" +
            //             "游戏开机启动的实现方式是创建快捷方式,不是注册表,更健康,所以游戏卸了也不知道\n如果游戏打不开,可以去这里手动删除游戏开机启动快捷方式:\n%appdata%\\Microsoft\\Windows\\Start Menu\\Programs\\Startup\\".Translate()
            //          , "关于卸载不掉的问题是因为开启了开机启动".Translate(), Panuon.WPF.UI.MessageBoxIcon.Info);
            //        Set["SingleTips"][(gint)"open"] = 1;
            //    }));
            //}

        }
        internal event Action<string>? ActivityLogText;
        private bool logPending;

        private void ActivityLogs_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            // InsertItem 已串行通知。只在调试或查看日志时合并一批，空闲时不轮询。
            if (logPending || e.NewStartingIndex < 0 || (!Set.DeBug && ActivityLogText == null)) return;
            logPending = true;
            _ = FlushActivityLogsAsync(e.NewStartingIndex);
        }

        public static object LogsLock = new object();
        private async Task FlushActivityLogsAsync(int start)
        {
            var display = ActivityLogText;
            await Task.Delay(200).ConfigureAwait(false);
            ActivityLog[] logs;
            lock (ActivityLogs)
            {
                logPending = false;
                logs = ActivityLogs.Skip(start).ToArray();
            }
            bool debug = Set.DeBug;
            // 重新打开的面板已加载历史，不能再追加上一次打开时的批次。
            if (!ReferenceEquals(display, ActivityLogText)) display = null;
            if (!debug && display == null) return;
            string text = FormatActivityLogs(logs, debug);
            if (text.Length == 0) return;
            display?.Invoke(text);
            if (!debug) return;
            try
            {
                string logPath = ExtensionValue.BaseDirectory + $"\\Logs{PrefixSave}.txt";
                lock (LogsLock)
                {
                    if (File.Exists(logPath) && new FileInfo(logPath).Length > 1024 * 1024)
                    {
                        var allLines = File.ReadAllLines(logPath);
                        if (allLines.Length > 2000)
                            File.WriteAllLines(logPath, allLines.Skip(allLines.Length - 2000));
                    }
                    File.AppendAllText(logPath, text + Environment.NewLine);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 调试日志被占用或不可写时跳过，不影响游戏和存档。
            }
        }

        internal string FormatActivityLogs(ActivityLog[] logs, bool debug) =>
            string.Join(Environment.NewLine, logs.Where(log => debug || !log.IsDebug).Select(log => log.ToString(Main)));

        private void everydaygift()
        {
            if (Set["dailydata"][(gint)"everydaygift"] == DateTime.Now.DayOfYear)
            {
                return;
            }
            Set["dailydata"][(gint)"everydaygift"] = DateTime.Now.DayOfYear;
            var itm = new Item
            {
                Name = "每日礼包",
                Desc = "物品系统附赠的每日礼包, 打开后会获得3个随机物品. 教程还送礼物, 萝莉丝真大方.".Translate(),
                ItemType = "Mail",
                Price = 15,
            };
            Dispatcher.Invoke(() => itm.LoadSource(this));
            ItemsAdd(itm);
        }


        private void like520()
        {
            var date = DateTime.Now.Day + DateTime.Now.Month * 100;
            var thisy77 = GetLunarDate(7, 7);
            if (date == 520 || date == 521 || date == 214 || date == (thisy77.Day + thisy77.Month * 100))
            {
                Task.Run(() =>
                {
                    Thread.Sleep(52000);
                    Main.Display("like520", AnimatType.Single, Main.DisplayNomal);
                });
            }
        }
        /// <summary>
        /// 旅行桌宠想要旅行内容
        /// </summary>
        private async Task TravelShowAsync(int maxDelayMilliseconds)
        {            
            if (Set["dailydata"][(gint)"everytravel"] == DateTime.Now.DayOfYear)
            {
                return;
            }
            Set["dailydata"][(gint)"everytravel"] = DateTime.Now.DayOfYear;
            await Task.Delay(Function.Rnd.Next(10000, maxDelayMilliseconds)).ConfigureAwait(false);
            while (CloseConfirm && !Main.IsIdel)
            {
                await Task.Delay(Function.Rnd.Next(5000, 60000)).ConfigureAwait(false);
            }            
            if (!CloseConfirm)
            {
                return;
            }
            if (Core?.Save?.Level < 15) return;
            var rt = GetClickText("wanttravel");
            if (rt == null)
            {
                return;
            }
            Main.looptimes = 0;
            //开始播放动画
            Main.Display("wanttravel", AnimatType.A_Start, Main.DisplayBLooping(5, (_) =>
            {
                ApplyClickTextEffects(rt);
                var text = rt.TranslateTextConvert(Main);
                if ((IsSteamUser && !SteamApps.IsSubscribedToApp(2607340)) || (!IsSteamUser && CoreMODs.Find(x => x.Name == "TravelPet") == null))
                {
                    Dispatcher.Invoke(() =>
                    {
                        Button btn = new Button();
                        btn.Content = "购买车票".Translate();
                        btn.ToolTip = "前往购买 旅行桌宠DLC".Translate();
                        btn.Margin = new Thickness(10, 2, 10, 0);
                        btn.Style = FindResource("ThemedButtonStyle") as Style;
                        btn.Click += (_, _) => ExtensionFunction.StartURL("https://store.steampowered.com/app/2607340/VPet_Travel_Pet/");
                        Main.Say(text, btn, "travelsay", true);
                    });
                }
                else
                {
                    Main.Say(text, "travelsay", true, desc: rt.FoodToDescription());
                }
                //动画播放完毕后解锁图片
                var photo = Photos.Find(x => x.Name == "现在是,幻想时间");
                if (photo != null && !photo.IsUnlock)
                    photo.Unlock(this);
            }));
        }

        private static (long, long, DirectoryInfo) GetWorkshopModPath(ISub workshop)
        {
            string[] infos = workshop.GetInfos();
            if (infos.Length >= 2
                && ulong.TryParse(infos[0], out ulong itemId)
                && ulong.TryParse(infos[1], out ulong authorId))
            {
                return (unchecked((long)itemId), unchecked((long)authorId), new DirectoryInfo(workshop.Name));
            }

            // 旧版本保存的 workshop 项只有目录信息。
            return (0L, 0L, new DirectoryInfo(workshop.Name));
        }


        TextBlock tlvplus = null!;

        public event Action<IMPWindows>? MutiPlayerHandle;
        public void MutiPlayerStart(IMPWindows mp)
        {
            MutiPlayerHandle?.Invoke(mp);
            UnifiedPluginHost.MutiPlayerStart(UnifiedHosts, mp);
        }

        private void MWUIHandle(Main main)
        {
            if (Main.ToolBar!.BdrPanel.Visibility == Visibility.Visible)
            {
                int levelMax = GameSavesData.GameSave.LevelMax;
                if (tlvplus.Tag is int previous && previous == levelMax) return;
                tlvplus.Tag = levelMax;
                tlvplus.Text = levelMax == 0 ? "" : $" / {1000 + levelMax * 100} x{levelMax}";
            }
        }

        /// <summary>
        /// 是否显示吃东西动画
        /// </summary>
        bool showeatanm = true;
        /// <summary>
        /// 显示吃东西(夹层)动画
        /// </summary>
        /// <param name="graphName">夹层动画名</param>
        /// <param name="imageSource">被夹在中间的图片</param>
        public void DisplayFoodAnimation(string graphName, ImageSource imageSource)
        {
            if (showeatanm)
            {//显示动画
                showeatanm = false;
                Main.Display(graphName, imageSource, () =>
                {
                    showeatanm = true;
                    if (Core.Controller!.EnableFunction)
                    {
                        var newmod = Core.Save!.CalMode();
                        if (Core.Save!.Mode != newmod)
                        {
                            //魔改下参数以免不播放切换动画
                            Main.DisplayType.Type = GraphType.Default;
                            //切换显示动画
                            Main.PlaySwitchAnimat(Core.Save!.Mode, newmod);
                            Core.Save!.Mode = newmod;
                        }
                        else
                            Main.DisplayToNomal();
                    }
                    else
                        Main.DisplayToNomal();
                });
            }
            else
            {//如果不显示动画, 则看看是不是有覆盖
                if (Main.DisplayType.Animat != AnimatType.Single && Main.DisplayType.Name != graphName)
                {
                    showeatanm = true;
                }
            }
        }

        public void HostBDay()
        {
            var petloader = Pets.Find(x => x.Name == Set.PetGraph);
            petloader ??= Pets[0];

            string sbv = "Special_Birthday_Voice_" + petloader.Name;
            string sbv_trans = sbv.Translate(GameSavesData.GameSave.HostName);
            if (sbv == sbv_trans)
            {
                Main.Say("今天是{0}的生日！祝{0}生日快乐！".Translate(GameSavesData.GameSave.HostName), "bday", true);
            }
            else
            {
                Main.Say(sbv_trans, "bday");
                Dispatcher.Invoke(() =>
                {
                    var panelWindow = new winCharacterPanel(this);
                    panelWindow.MainTab.SelectedIndex = 2;
                    panelWindow.Show();
                });
            }
        }



        int newday = 0;
        private void NewDayHandle(Main main)
        {
            if (DateTime.Now.Hour == 0 && newday != DateTime.Now.Day)
            {//跨时间
                newday = DateTime.Now.Day;
                Event_NewDay?.Invoke();
            }
        }
        /// <summary>
        /// 事件:新的一天
        /// </summary>
        public event Action? Event_NewDay;
#if NewYear
        /// <summary>
        /// 新年说
        /// </summary>
        private void NewYearSay()
        {
            string sayny;
            switch (newday)
            {

                case 16:
                    sayny = "白龙马，蹄朝西~马儿你跑快点啊~神马都是浮云~\n小马萝莉斯祝主人马年顺利，万事顺利，前途无阻，万马奔腾不停歇！".Translate();
                    break;
                case 17:
                    sayny = "马什么梅？什么冬梅？马冬什么？\n演员萝莉斯祝主人马年大智，学业进步，智商增加，考试满分！".Translate();
                    break;
                case 18:
                    sayny = "老马啊！！！哎！老马啊——！\n主播萝莉斯祝主人马年快乐，心情轻松快乐，烦恼统统飞走！".Translate();
                    break;
                case 19:
                    sayny = "我大意了啊没有闪，小主人你不讲武德！吃我闪电五连鞭！\n马掌门人萝莉斯祝主人马年安康，功夫有长进，技术有进步，能力会出众！".Translate();
                    break;
                case 20:
                    sayny = "哈基米曼波~马儿跳马儿跳~\n六星萝莉斯祝主人马年大运，抽卡出金一发入魂，装备掉落出红满仓！".Translate();
                    break;
                case 21:
                    sayny = "哎致命空枪，哎打腿没死，哎又空枪。我柜子动了我不玩了。\n游戏萝莉斯祝主人马年变强，枪枪爆头好运连连，把把第一永不马枪！".Translate();
                    break;
                case 22:
                    sayny = "待我高头大马，许你十里桃花！\n马猴烧酒萝莉斯祝主人马年马上有对象！千里姻缘一马牵，万水千山有马子！".Translate();
                    break;
                default:
                case 23:
                    sayny = "马喽的命也是命！\n打工人萝莉斯祝主人马年发财，返工赚大钱，今年一定发！马到成功！".Translate();
                    break;
            }
            Main.SayRnd(sayny);
        }
#endif
        /// <summary>
        /// 显示捏脸情况
        /// </summary>
        public bool DisplayPinch()
        {
            if (Core.Graph!.FindGraphs("pinch", AnimatType.A_Start, Core.Save!.Mode) == null)
            {
                return false;
            }
            Main.CountNomal = 0;

            Main.ApplyTouchAttributes();
            if (Main.DisplayType.Name == "pinch")
            {
                if (Main.DisplayType.Animat == AnimatType.A_Start)
                    return false;
                else if (Main.DisplayType.Animat == AnimatType.B_Loop)
                    if (Dispatcher.Invoke(() => Main.PetGrid.Tag) is IGraph ig && ig.GraphInfo.Name == "pinch" && ig.GraphInfo.Animat == AnimatType.B_Loop)
                    {
                        ig.SetContinue();
                        return true;
                    }
                    else if (Dispatcher.Invoke(() => Main.PetGrid2.Tag) is IGraph ig2 && ig2.GraphInfo.Name == "pinch" && ig2.GraphInfo.Animat == AnimatType.B_Loop)
                    {
                        ig2.SetContinue();
                        return true;
                    }
            }
            Main_Event_TouchHead();
            Main_Event_TouchBody();
            ActivityLogs.Add(new ActivityLog("pinch"));
            Main.Display("pinch", AnimatType.A_Start, () =>
               Main.Display("pinch", AnimatType.B_Loop, DisplayPinch_loop));
            return true;
        }
        private void DisplayPinch_loop()
        {
            if (Main.isPress && Main.DisplayType.Name == "pinch" && Main.DisplayType.Animat == AnimatType.B_Loop)
            {
                Main.ApplyTouchAttributes();
                Main.Display("pinch", AnimatType.B_Loop, DisplayPinch_loop);
            }
            else
            {
                Main.DisplayCEndtoNomal("pinch");
            }
        }
        /// <summary>
        /// 获取收藏的工作
        /// </summary>
        public List<Work> WorkStar()
        {
            var stars = Set["work_star"];
            return Core.Graph!.GraphConfig.Works.FindAll(work => stars.GetBool(work.Name));
        }
        public WpfMenuItem WorkStarMenu = null!;

        internal int GetWorkMultiplier(Work work, out int maximum)
        {
            maximum = work.GetMaxMultiplier(Core);
            if (maximum == 0) return 0;
            return Math.Clamp(Set["workmenu"].GetInt("double_" + work.Name, 1), 1, maximum);
        }

        public List<Work> RefreshWorkStarMenus()
        {
            var favorites = WorkStar();
            var toolbar = Main.ToolBar!;
            WorkStarMenu.Items.Clear();
            foreach (var menu in new[] { toolbar.MenuWork, toolbar.MenuStudy, toolbar.MenuPlay })
            {
                for (int i = menu.Items.Count - 1; i >= 0; i--)
                    if (menu.Items[i] is WpfMenuItem item && item.Tag == WorkStarMenu)
                        menu.Items.RemoveAt(i);
            }

            foreach (var work in favorites)
            {
                var category = work.Type switch
                {
                    Work.WorkType.Work => toolbar.MenuWork,
                    Work.WorkType.Study => toolbar.MenuStudy,
                    Work.WorkType.Play => toolbar.MenuPlay,
                    _ => null
                };
                var item = new WpfMenuItem { Header = work.NameTrans };
                void Start(object sender, RoutedEventArgs e)
                {
                    int multiplier = GetWorkMultiplier(work, out _);
                    if (multiplier > 0)
                        toolbar.StartWork(work.Double(multiplier));
                }
                item.Click += Start;
                WorkStarMenu.Items.Add(item);
                if (category != null)
                {
                    var shortcut = new WpfMenuItem { Header = work.NameTrans, Tag = WorkStarMenu };
                    shortcut.Click += Start;
                    category.Items.Add(shortcut);
                }
            }
            return favorites;
        }

        public async void LevelUP(GameSave_VPet.LevelUpEventArgs args)
        {
            if (Main.DisplayType.Name != "levelup")
            {
                var gf = Core.Graph!.FindGraph("levelup", GraphInfo.AnimatType.Single, GameSavesData.GameSave.Mode);
                if (gf != null)
                {
                    Main.Display(gf, Main.DisplayToNomal);
                    Main.Say("邦邦咔邦,{0}等级突破了!".Translate(GameSavesData.GameSave.Name));
                }
            }
            if (args.IsLevelMaxUp)
            {//告知用户上限等级上升
                await Task.Delay(5000).ConfigureAwait(false);
                int levelMax = GameSavesData.GameSave.LevelMax;
                string message = "系统提示\n您的桌宠等级已经突破\nLv{0}→LV{1} x{2}\n已突破为尊贵的x{3}阶".Translate(
                    1000 + args.BeforeLevelMax * 100, 100 * levelMax, levelMax, levelMax);
                await Task.Delay(5000).ConfigureAwait(false);
                await Dispatcher.InvokeAsync(() =>
                {
                    MessageBoxX.Show(message, "桌宠等级突破".Translate());
                });
            }
        }
    }
}
