using LinePutScript;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;
using Steamworks;
using Steamworks.Data;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography.Xml;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;
using static VPet_Simulator.Core.GraphInfo;
using static VPet_Simulator.Core.Main;
using static VPet_Simulator.Windows.PerformanceDesktopTransparentWindow;
using Line = LinePutScript.Line;

namespace VPet_Simulator.Windows
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : WindowX
    {
        internal System.Windows.Forms.NotifyIcon notifyIcon = null!;
        public PetHelper? petHelper;
        public System.Timers.Timer AutoSaveTimer = new System.Timers.Timer();

        public MainWindow()
        {
            //处理ARGS
            Args = new LPS_D();
            foreach (var str in App.Args)
            {
                Args.Add(new Line(str));
            }

            //存档前缀
            if (Args.ContainsLine("prefix"))
            {
                PrefixSave = '-' + Args["prefix"].Info;
            }
            if (Args.ContainsLine("linux"))
            {
                AllowsTransparency = true;
                WindowStyle = WindowStyle.None;
            }

            PNGAnimation.MaxLoadMemory = (int)Function.MemoryAvailable() / 2;
#if !X64
            if(PNGAnimation.MaxLoadMemory > 3000)
                PNGAnimation.MaxLoadMemory = 3000;
#endif
            if (PNGAnimation.MaxLoadMemory < 512)
                PNGAnimation.MaxLoadMemory = 512;

            PNGAnimation.MaxLoadMemory += (int)Function.MemoryUsage();

            ExtensionValue.BaseDirectory = new FileInfo(System.Reflection.Assembly.GetExecutingAssembly()!.Location)!.DirectoryName!;


            LocalizeCore.StoreTranslation = true;
            LocalizeCore.TranslateFunc = (str) =>
            {
                var destr = Sub.TextDeReplace(str);
                if (destr != str && LocalizeCore.CurrentLPS != null && LocalizeCore.CurrentLPS.Assemblage.TryGetValue(destr, out ILine? line))
                {
                    return line.GetString();
                }
                if (str.Contains('_') && double.TryParse(str.Split('_').Last(), out double d))
                    return d.ToString();
                return null;
            };

            CultureInfo.CurrentCulture = new CultureInfo(CultureInfo.CurrentCulture.Name);
            CultureInfo.CurrentCulture.NumberFormat = new CultureInfo("en-US").NumberFormat;


            //判断是不是Steam用户,因为本软件会发布到Steam
            //在 https://store.steampowered.com/app/1920960/VPet
            try
            {
#if DEMO
                SteamClient.Init(2293870, true);
#else
                SteamClient.Init(1920960, true);
#endif
                SteamClient.RunCallbacks();
                IsSteamUser = SteamClient.IsValid;
                ////同时看看有没有买dlc,如果有就添加dlc按钮
                //if (Steamworks.SteamApps.IsDlcInstalled(1386450))
                //  dlcToolStripMenuItem.Visible = true;
            }
            catch
            {
                IsSteamUser = false;
            }

            _dwmEnabled = Win32.Dwmapi.DwmIsCompositionEnabled();
            _hwnd = new WindowInteropHelper(this).EnsureHandle();

            GameInitialization();

            Task.Run(async () =>
            {
                try
                {
                //加载所有MOD
                List<(long, long, DirectoryInfo)> Path = new();
                Path.AddRange(new DirectoryInfo(ModPath).EnumerateDirectories()
                    .Select(directory => (-2L, -2L, directory)));

                bool NOCancel = true;
                CancellationTokenSource source = new CancellationTokenSource();
                var tsk = Task.Run(async () =>
                {
                    if (IsSteamUser)//如果是steam用户,尝试加载workshop
                    {
                        var workshop = new Line_D("workshop");
                        await Dispatcher.InvokeAsync(new Action(() =>
                        {
                            LoadingText.Content = "Loading Steam Workshop\nDouble Click To Skip";
                            LoadingText.MouseDoubleClick += (_, _) =>
                            {
                                if ((string)LoadingText.Content == "Loading Steam Workshop\nDouble Click To Skip")
                                {
                                    NOCancel = false;
                                }
                            };
                        }));
                        int i = 1;
                        while (true)
                        {
                            var page = await Steamworks.Ugc.Query.ItemsReadyToUse.GetPageAsync(i++);
                            if (page.HasValue && page.Value.ResultCount != 0)
                            {
                                foreach (Steamworks.Ugc.Item entry in page.Value.Entries)
                                {
                                    if (!NOCancel)
                                    {
                                        return;
                                    }
                                    if (entry.Directory != null && entry.IsBanned == false)
                                    {
                                        Path.Add((
                                            unchecked((long)entry.Id.Value),
                                            unchecked((long)entry.Owner.Id.Value),
                                            new DirectoryInfo(entry.Directory)));
                                        workshop.Add(new Sub(entry.Directory, entry.Id.Value.ToString(), entry.Owner.Id.Value.ToString()));
                                    }
                                }
                            }
                            else
                            {
                                break;
                            }
                        }
                        if (workshop.Count != 0)
                            Set["workshop"] = workshop;
                    }
                    else
                    {
                        var workshop = Set["workshop"];
                        foreach (Sub ws in workshop)
                        {
                            Path.Add(GetWorkshopModPath(ws));
                        }
                    }
                }, source.Token);

                while (NOCancel && !tsk.IsCompleted)
                {
                    Thread.Sleep(500);
                }
                if (!NOCancel)
                {
                    source.Cancel();
                    var workshop = Set["workshop"];
                    foreach (Sub ws in workshop)
                    {
                        Path.Add(GetWorkshopModPath(ws));
                    }
                }


                Dispatcher.InvokeAsync(new Action(() => LoadingText.Content = "Loading Translate")).Wait();
                //加载语言
                LocalizeCore.StoreTranslation = true;
                if (Set.Language == "null")
                {
                    LocalizeCore.LoadDefaultCulture();
                    if (LocalizeCore.CurrentCulture == "null")
                        LocalizeCore.CurrentCulture = "en";
                    Set.Language = LocalizeCore.CurrentCulture;
                }
                else
                    LocalizeCore.LoadCulture(Set.Language);

                //旧版本设置兼容
                var cgpte = Set.FindLine("CGPT");
                if (cgpte != null)
                {
                    var cgpteb = cgpte.Find("enable");
                    if (cgpteb != null)
                    {
                        if (Set["CGPT"][(gbol)"enable"])
                        {
                            Set["CGPT"][(gstr)"type"] = "API";
                        }
                        else
                        {
                            Set["CGPT"][(gstr)"type"] = "LB";
                        }
                        Set["CGPT"].Remove(cgpteb);
                    }
                }
                else if (Set["CGPT"][(gstr)"type"] == "OFF")
                {//为老玩家开启选项聊天功能
                    Set["CGPT"][(gstr)"type"] = "LB";
                }
                else//新玩家,默认设置为
                    Set["CGPT"][(gstr)"type"] = "LB";

                await GameLoad(Path);
                if (IsSteamUser)
                {
                    //COD Check
                    if (!Set["v"][(gbol)"CODC"])
                    {
                        var di = new DirectoryInfo(ExtensionValue.BaseDirectory!).Parent!;
                        if (di.Exists && di.GetDirectories("*Call of Duty*").Length != 0)
                        {
                            Dispatcher.Invoke(() => NoticeBox.Show("检测到游戏库中包含使命召唤,建议不要在运行COD时运行桌宠\n根据社区反馈, COD可能会误报桌宠为作弊软件".Translate(),
                                "Call of Duty Check"));
                        }
                        Set["v"][(gbol)"CODC"] = true;
                    }
                    Set.SteamID = (long)SteamID;
                    Dispatcher.Invoke(() =>
                    {
                        var menuItem = new MenuItem()
                        {
                            Header = "访客表".Translate(),
                            HorizontalContentAlignment = HorizontalAlignment.Center
                        };
                        Main.ToolBar!.MenuInteract.Items.Add(menuItem);

                        var menuCreate = new MenuItem()
                        {
                            Header = "创建".Translate(),
                            HorizontalContentAlignment = HorizontalAlignment.Center
                        };
                        menuCreate.Click += (_, _) =>
                        {
                            if (winMutiPlayer == null)
                            {
                                winMutiPlayer = new winMutiPlayer(this);
                                winMutiPlayer.Show();
                            }
                            else
                            {
                                MessageBoxX.Show("已经有加入了一个访客表,无法再创建更多".Translate());
                                winMutiPlayer.Focus();
                            }
                        };
                        menuItem.Items.Add(menuCreate);

                        var menuJoin = new MenuItem()
                        {
                            Header = "加入".Translate(),
                            HorizontalContentAlignment = HorizontalAlignment.Center
                        };
                        menuJoin.Click += (_, _) =>
                        {
                            if (winMutiPlayer == null)
                            {
                                winInputBox.Show(this, "请输入访客表ID/固定ID".Translate(), "加入访客表".Translate(), "1860000", async (id) =>
                                {
                                    if (ulong.TryParse(id, NumberStyles.HexNumber, null, out ulong lid))
                                    {
                                        winMutiPlayer = new winMutiPlayer(this, lid);
                                        winMutiPlayer.Show();
                                    }
                                    else if ((id.StartsWith('V') || id.StartsWith('v')) && int.TryParse(id[1..], out int fixedid))
                                    {
                                        if (ulong.TryParse(await GetVPetRoom("SteamRoomGetLobbyID", fixID: fixedid), out lid) && lid > 1860000)
                                        {
                                            winMutiPlayer = new winMutiPlayer(this, lid);
                                            winMutiPlayer.Show();
                                        }
                                        else
                                        {
                                            MessageBoxX.Show("未找到该固定ID,请检查输入".Translate());
                                        }
                                    }
                                });
                            }
                            else
                            {
                                MessageBoxX.Show("已经有加入了一个访客表,无法再创建更多".Translate());
                                winMutiPlayer.Focus();
                            }
                        };
                        menuItem.Items.Add(menuJoin);

                        int clid = Array.IndexOf(App.Args, "+connect_lobby");
                        if (clid != -1)
                        {
                            if (ulong.TryParse(App.Args[clid + 1], out ulong lid))
                            {
                                winMutiPlayer = new winMutiPlayer(this, lid);
                                winMutiPlayer.Show();
                            }
                        }
                    });
                    SteamMatchmaking.OnLobbyInvite += SteamMatchmaking_OnLobbyInvite;
                    SteamFriends.OnGameLobbyJoinRequested += SteamFriends_OnGameLobbyJoinRequested;
                }


                //这里写的都是限定第一个MW使用的功能, 如果写共通, 请前往

                //物品初始使用方法
                Item.UseAction.Add("Food", [(imw,Item) =>
                  {//食物: 默认直接吃掉
                      if(Item is Food food)
                      {
                          imw.TakeItem(food);
                          imw.TakeItemHandle(food, 1, "item");
                          imw.DisplayFoodAnimation(food.GetGraph(), food.ImageSource);
                          Item.Consume(imw);
                          return true;
                      }
                      return false;
                  }]);
                Item.UseAction.Add("Toy", [(imw,Item) =>
                  {//玩具: 默认播放玩耍动画
                       var graph = imw.Core.Graph!.FindGraph(Item.Data, AnimatType.A_Start, imw.GameSavesData.GameSave.Mode);
                       imw.ActivityLogs.Add(new ActivityLog("take_item", Item.TranslateName));
                      if (graph == null)
                          {
                             graph = imw.Core.Graph!.FindGraph(Item.Data, AnimatType.Single, imw.GameSavesData.GameSave.Mode);
                              if(graph != null)
                                {
                                    imw.Main.Display(graph, Main.DisplayToNomal);
                                }
                                else
                                {
                                    imw.Main.SayRnd("这个玩具好像不能玩耍呢".Translate());
                                }
                          return true;
                          }

                        imw.Main.Display(Item.Data, AnimatType.A_Start, imw.Main.DisplayBLoopingToNomal(imw.Core.Graph!.GraphConfig.GetDuration(graph.GraphInfo.Name)));
                        return true;
                  }]);
                Item.UseAction.Add("Mail", [
                //排在前面的方法优先级更高
                (imw,Item) => {
                      switch (Item.Name)
                      {
                          case "每日礼包": //每日随机礼盒: 打开后获得随机3个物品 每天获得一个
                              var moneylimit = Math.Min(20000, (50 * (imw.GameSavesData.GameSave.LevelMax + 1) + imw.GameSavesData.GameSave.Level +1) * 50);
                              var chosenfood = imw.Foods.FindAll(x=>x.Price > 10 && x.Price < moneylimit);
                              if(chosenfood.Count == 0)
                                    return false;
                              imw.ItemsAdd(chosenfood[Function.Rnd.Next(chosenfood.Count)].Clone());
                              imw.ItemsAdd(chosenfood[Function.Rnd.Next(chosenfood.Count)].Clone());
                              imw.ItemsAdd(chosenfood[Function.Rnd.Next(chosenfood.Count)].Clone());
                              Item.Consume(imw);
                              return true;
                      }
                      return false;
                  },
                   (imw,Item) =>
                  {//邮件: 打开后获得物品
                     var lps = new LpsDocument(Item.Data);
                      List<string> itemnames = new List<string>();
                      foreach(var line in lps)
                      {
                          var itm = Item.CreateItem(imw,line);
                          if(itm == null)
                              continue;
                          itm.LoadSource(this);
                          imw.ItemsAdd(itm);
                          itemnames.Add(itm.TranslateName);
                      }
                      if(itemnames.Count != 0)
                      {
                          Main.SayRnd("你打开了{0},获得了物品".Translate(Item.Name) +"\n" + string.Join(',',itemnames));
                      }
                      Item.Consume(this);
                     return true;
                  }]);
                Item.UseAction.Add("Tool", [(imw,Item) =>
                  {//工具: 每个工具有自己的使用方法
                     switch (Item.Name)
                      {
                          case "指南针":
                               imw.Main.DisplayMove();
                              return true;
                      }
                      return false;
                  }]);
                // 内置处理器先执行，随后才轮到提前注册的插件处理器。
                UnifiedItemRegistry.UseActionsReady();
                }
                catch (Exception e)
                {
                    HandleStartupException(e);
                }
            });
        }

        internal void HandleStartupException(Exception e)
        {
            Console.WriteLine(e);
            Dispatcher.Invoke(() =>
            {
                string errstr = "游戏发生错误,可能是".Translate() + (string.IsNullOrWhiteSpace(CoreMOD.NowLoading) ?
                    "游戏或者MOD".Translate() : $"MOD({CoreMOD.NowLoading})") +
                    "导致的\n如有可能请发送 错误信息截图和引发错误之前的操作 给开发者:service@exlb.net\n感谢您对游戏开发的支持\n".Translate()
                    + e.ToString();
                MessageBoxX.Show(errstr, "游戏致命性错误".Translate() + ' ' + "启动错误".Translate(), Panuon.WPF.UI.MessageBoxIcon.Error);
                Close();
            });
        }

        private void SteamFriends_OnGameLobbyJoinRequested(Lobby lobby, SteamId id)
        {
            Dispatcher.Invoke(() =>
            {
                if (winMutiPlayer == null)
                {
                    winMutiPlayer = new winMutiPlayer(this, lobby.Id.Value);
                    winMutiPlayer.Show();
                }
                else
                {
                    MessageBoxX.Show("已经有加入了一个访客表,无法再创建更多".Translate());
                    winMutiPlayer.Focus();
                }
            });
        }

        private void SteamMatchmaking_OnLobbyInvite(Friend friend, Lobby lobby)
        {
            if (!friend.IsFriend || Set["banuser"][(gbol)friend.Id.Value.ToString()])
                return;
            if (!friend.IsPlayingThisGame)
            {
                ActivityLogs.Add(new ActivityLog("stream_invite_other", friend.Name));
                Dispatcher.Invoke(() =>
                {
                    var tb = new TextBlock() { Text = "SID:" + friend.Id.Value, FontSize = 18, ToolTip = "SID:" + friend.Id.Value };
                    Button btn = new Button();
                    btn.Content = "屏蔽该用户".Translate();
                    btn.Style = FindResource("ThemedButtonStyle") as Style;
                    btn.FontSize = 18;
                    btn.Padding = new Thickness(2, 0, 2, 0);
                    btn.Margin = new Thickness(3, 0, 0, 0);
                    btn.Click += (_, _) =>
                    {
                        Set["banuser"][(gbol)friend.Id.Value.ToString()] = true;
                        Main.MsgBar?.ForceClose();
                    };
                    var stackpanal = new StackPanel() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                    stackpanal.Children.Add(tb);
                    stackpanal.Children.Add(btn);
                    Main.Say("你的好友{0}邀请你玩游戏,快去回应ta吧".Translate(friend.Name), msgcontent: stackpanal);
                });               
                return;
            }

            Dispatcher.Invoke(() =>
            {
                Button btn = new Button();
                btn.Content = "加入访客表".Translate();
                btn.Style = FindResource("ThemedButtonStyle") as Style;
                btn.Click += (_, _) =>
                {
                    if (winMutiPlayer == null)
                    {
                        winMutiPlayer = new winMutiPlayer(this, lobby.Id);
                        winMutiPlayer.Show();
                        Main.MsgBar?.ForceClose();
                    }
                    else
                    {
                        MessageBoxX.Show("已经有加入了一个访客表,无法再创建更多".Translate());
                        winMutiPlayer.Focus();
                    }
                };
                ActivityLogs.Add(new ActivityLog("stream_invite_vpet", friend.Name));
                Main.Say("收到来自{0}的访客邀请,是否加入?".Translate(friend.Name), msgcontent: btn);
            });
        }


        internal winMutiPlayer? winMutiPlayer;

        public new void Close()
        {
            if (Main == null)
            {
                base.Close();
            }
            else
            {
                Main.Display(GraphType.Shutdown, AnimatType.Single, () => Dispatcher.Invoke(base.Close));
            }
        }
        public void Restart()
        {
            this.Closed -= Window_Closed;
            this.Closed += Restart_Closed;
            base.Close();
        }

        private void Restart_Closed(object? sender, EventArgs? e)
        {
            CloseConfirm = false;
            AutoSaveTimer?.Stop();
            try
            {
                //关闭所有插件
                foreach (MainPlugin mp in Plugins)
                    mp.EndGame();
            }
            catch { }
            // 单个插件退出失败时，继续清理其余插件。
            foreach (var uh in UnifiedHosts)
                try
                {
                    uh.OnEndGame();
                }
                catch { }
            Save();
            if (App.MainWindows.Count == 1)
            {
                var psi = new ProcessStartInfo
                {
                    FileName = System.IO.Path.ChangeExtension(System.Reflection.Assembly.GetExecutingAssembly().Location, "exe"),
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            else
            {
                new MainWindow(PrefixSave, this).Show();
            }
            Exit();
        }
        private void Exit()
        {
            if (App.MainWindows.Count <= 1)
            {
                Task.Run(() =>
                {
                    Thread.Sleep(10000);//等待10秒不退出强退
                    Environment.Exit(0);
                });
                try
                {
                    while (Windows.Count != 0)
                    {
                        var w = Windows[0];
                        w.Close();
                        Windows.Remove(w);
                    }
                    buffViewer?.Dispose();
                    ScheduleTask?.Dispose();
                    Buff?.Dispose();
                    Main?.Dispose();
                    Core?.Graph?.Dispose();
                    AutoSaveTimer?.Dispose();
                    MusicTimer?.Dispose();
                    petHelper?.Close();
                    winSetting?.Close();
                    winBetterBuy?.Close();
                    winWorkMenu?.Close();
                    winGallery?.Close();
                    winInventory?.Close();
                    if (winMutiPlayer != null)
                    {
                        winMutiPlayer.lb.Leave();
                        winMutiPlayer.lb = default;
                        winMutiPlayer.Close();
                    }

                    if (IsSteamUser)
                    {
                        authKeyTicket?.Cancel();
                        authKeyTicket = null;
                        SteamClient.Shutdown();//关掉和Steam的连线
                    }
                    if (notifyIcon != null)
                    {
                        notifyIcon.Visible = false;
                        notifyIcon.Dispose();
                    }
                    notifyIcon?.Dispose();
                }
                finally
                {
                    Environment.Exit(0);
                }
                while (true)
                    Environment.Exit(0);
            }
            else
            {
                while (Windows.Count != 0)
                {
                    Windows[0].Close();
                }
                buffViewer?.Dispose();
                ScheduleTask?.Dispose();
                Buff?.Dispose();
                Main?.Dispose();
                Core?.Graph?.Dispose();
                AutoSaveTimer?.Dispose();
                MusicTimer?.Dispose();
                petHelper?.Close();
                winSetting?.Close();
                winBetterBuy?.Close();
                winWorkMenu?.Close();
                winGallery?.Close();
                winInventory?.Close();
                if (winMutiPlayer != null)
                {
                    winMutiPlayer.lb.Leave();
                    winMutiPlayer.lb = default;
                    winMutiPlayer.Close();
                }
                App.MainWindows.Remove(this);
                SyncRawInputRegistration();
                if (notifyIcon != null)
                {
                    notifyIcon.Visible = false;
                    notifyIcon.Dispose();
                }
                notifyIcon?.Dispose();
            }
        }


        public long lastclicktime { get; set; }

        public void LoadLatestSave(string petname)
        {
            int hashLookback = Set["gameconfig"].GetBool("noAutoCal") ? 2 : 10;

            if (TryLoadFromDirectory(SaveDirectory, hashLookback))
                return;

            var legacySaveDir = Path.Combine(ExtensionValue.BaseDirectory, "Saves");
            if (CanInheritLegacySave && TryLoadFromDirectory(legacySaveDir, hashLookback))
                return;

            if (TryRecoverFromBackups(hashLookback))
                return;

            var newSave = new GameSave_v2(petname.Translate());
            // 新建存档与读取已有存档共用 Buff、日程和物品的加载流程。
            SavesLoad(newSave.ToLPS());
        }

        private bool TryLoadFromDirectory(string saveDir, int hashLookback)
        {
            if (!Directory.Exists(saveDir))
                return false;

            var ds = Directory.GetFiles(saveDir, $@"Save{PrefixSave}_*.lps")
                .OrderBy(ParseSaveNumber).ToList();
            if (ds.Count == 0)
                return false;

            int lastid = ParseSaveNumber(ds[^1]);
            if (Set.SaveTimes < lastid)
                Set.SaveTimes = lastid;

            bool Commit(string content, GameSave_v2 gs, string name, bool checkBackup)
            {
#if !DEBUG
                try
                {
#endif
                if (checkBackup)
                    CheckBackupConsistency(gs, name);
                return SavesLoad(new LPS(content));
#if !DEBUG
                }
                catch (Exception ex)
                {
                    MessageBoxX.Show("存档损毁,无法加载该存档\n可能是数据溢出/超模导致的".Translate() + '\n' + ex.Message, "存档损毁".Translate());
                    return false;
                }
#endif
            }

            (string Name, string Content, GameSave_v2 Save)? fallback = null;
            int lookbackRemaining = hashLookback;

            for (int i = ds.Count - 1; i >= 0; i--)
            {
                var path = ds[i];
                if (!TryReadSaveFile(path, out var content, out var gs))
                    continue;

                if (gs.HashCheck)
                {
                    if (Commit(content, gs, Path.GetFileName(path), checkBackup: fallback == null))
                        return true;
                    continue;
                }

                if (fallback == null)
                {
                    fallback = (Path.GetFileName(path), content, gs);
                }
                else if (--lookbackRemaining <= 0)
                {
                    if (Commit(fallback.Value.Content, fallback.Value.Save, fallback.Value.Name, checkBackup: true))
                        return true;
                    // 最新非 Hash 档加载失败时，继续用当前更早的有效档兜底
                    fallback = null;
                    if (Commit(content, gs, Path.GetFileName(path), checkBackup: false))
                        return true;
                }
            }

            return fallback.HasValue && Commit(fallback.Value.Content, fallback.Value.Save, fallback.Value.Name, checkBackup: true);
        }

        private static bool TryParseSaveText(string? content, out GameSave_v2 gs)
        {
            gs = null!;
            if (string.IsNullOrWhiteSpace(content))
                return false;
            try
            {
                var lps = new LPS(content);
                bool hasHash = lps.FindLine("hash") != null || lps.FindLine("vpet")?.Find("hash") != null;
                gs = new GameSave_v2(lps);
                if (!hasHash)
                    gs.HashCheckOff();
                if (gs.GameSave == null)
                    return false;
                return !(gs.GameSave.Money == 0 && gs.GameSave.Likability == 0 && gs.GameSave.Exp == 0
                    && gs.GameSave.StrengthDrink == 0 && gs.GameSave.StrengthFood == 0);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return false;
            }
        }

        private static bool TryReadSaveFile(string path, out string content, out GameSave_v2 gs)
        {
            content = string.Empty;
            gs = null!;
            try
            {
                content = File.ReadAllText(path);
                return TryParseSaveText(content, out gs);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return false;
            }
        }

        private bool TryRecoverFromBackups(int hashLookback)
        {
            (string Source, DateTime Time, string Content, GameSave_v2 Save)? best = null;

            void ConsiderCandidate(string source, DateTime time, string content, GameSave_v2 gs)
            {
                if (!best.HasValue
                    || (gs.HashCheck && !best.Value.Save.HashCheck)
                    || (gs.HashCheck == best.Value.Save.HashCheck && time > best.Value.Time))
                    best = (source, time, content, gs);
            }

            void ScanLocalBackup(string dir)
            {
                if (!Directory.Exists(dir))
                    return;
                var files = new DirectoryInfo(dir).GetFiles($"Save{PrefixSave}_*.lps")
                    .OrderByDescending(x => x.LastWriteTime);
                (DateTime Time, string Content, GameSave_v2 Save)? fallback = null;
                int lookbackRemaining = hashLookback;
                foreach (var file in files)
                {
                    if (!TryReadSaveFile(file.FullName, out var content, out var gs))
                        continue;
                    if (gs.HashCheck)
                    {
                        ConsiderCandidate("备份".Translate(), file.LastWriteTime, content, gs);
                        return;
                    }
                    if (fallback == null)
                        fallback = (file.LastWriteTime, content, gs);
                    else if (--lookbackRemaining <= 0)
                        break;
                }
                if (fallback.HasValue)
                    ConsiderCandidate("备份".Translate(), fallback.Value.Time, fallback.Value.Content, fallback.Value.Save);
            }

            ScanLocalBackup(BackupDirectory);
            if (!best.HasValue && CanInheritLegacySave)
                ScanLocalBackup(Path.Combine(ExtensionValue.BaseDirectory, "Saves_BKP"));

            if (IsSteamUser)
            {
                try
                {
                    var cloudPrefix = $"VPetCloud/Save{PrefixSave}_";
                    var steamFiles = SteamRemoteStorage.Files
                        .Where(x => x.StartsWith(cloudPrefix, StringComparison.OrdinalIgnoreCase)
                            && x.EndsWith(".lps", StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(ParseSteamSaveTime);
                    (DateTime Time, string Content, GameSave_v2 Save)? fallback = null;
                    int lookbackRemaining = hashLookback;
                    foreach (var file in steamFiles)
                    {
                        try
                        {
                            var data = SteamRemoteStorage.FileRead(file);
                            if (data == null || data.Length == 0)
                                continue;
                            var content = System.Text.Encoding.UTF8.GetString(data);
                            if (!TryParseSaveText(content, out var gs))
                                continue;
                            var time = ParseSteamSaveTime(file);
                            if (gs.HashCheck)
                            {
                                ConsiderCandidate("Steam云".Translate(), time, content, gs);
                                fallback = null;
                                break;
                            }
                            if (fallback == null)
                                fallback = (time, content, gs);
                            else if (--lookbackRemaining <= 0)
                                break;
                        }
                        catch (Exception ex) { Console.WriteLine(ex); }
                    }
                    if (fallback.HasValue)
                        ConsiderCandidate("Steam云".Translate(), fallback.Value.Time, fallback.Value.Content, fallback.Value.Save);
                }
                catch (Exception ex) { Console.WriteLine(ex); }
            }

            if (!best.HasValue)
                return false;

            var timeText = best.Value.Time == DateTime.MinValue ? "-" : best.Value.Time.ToString("yyyy-MM-dd HH:mm:ss");
            var levelText = $"{best.Value.Save.GameSave.Level} (x{best.Value.Save.GameSave.LevelMax})";
            var prompt = "未找到可用的本地存档,检测到最新备份存档\n来源:{0}\n存档名称:{1}\n保存时间:{2}\n存档等级:{3}\n存档金钱:{4:f2}\nHashCheck:{5}\n是否恢复该备份存档? 选择否将新建存档"
                .Translate(best.Value.Source, best.Value.Save.GameSave.Name, timeText, levelText, best.Value.Save.GameSave.Money, best.Value.Save.HashCheck ? "Pass" : "Fail");
            var answer = Dispatcher.Invoke(() => MessageBoxX.Show(prompt, "检测到备份存档".Translate(), MessageBoxButton.YesNo, Panuon.WPF.UI.MessageBoxIcon.Info));
            if (answer != MessageBoxResult.Yes)
                return false;

            try
            {
                if (SavesLoad(new LPS(best.Value.Content)))
                {
                    Directory.CreateDirectory(SaveDirectory);
                    WriteFileAtomic(Path.Combine(SaveDirectory, $"Save{PrefixSave}_{Set.SaveTimesPP}.lps"), best.Value.Content);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
            return false;
        }

        /// <summary>
        /// 与最新备份对比并提示用户
        /// </summary>
        private void CheckBackupConsistency(GameSave_v2 gs, string currentName)
        {
            var backupDir = BackupDirectory;
            FileInfo? bks = null;
            try
            {
                if (Directory.Exists(backupDir))
                    bks = new DirectoryInfo(backupDir).GetFiles($"Save{PrefixSave}_*.lps").OrderByDescending(x => x.LastWriteTime).FirstOrDefault();
                if (bks == null && CanInheritLegacySave)
                {
                    var legacyBackupDir = Path.Combine(ExtensionValue.BaseDirectory, "Saves_BKP");
                    if (Directory.Exists(legacyBackupDir))
                        bks = new DirectoryInfo(legacyBackupDir).GetFiles($"Save{PrefixSave}_*.lps").OrderByDescending(x => x.LastWriteTime).FirstOrDefault();
                }
                if (bks != null)
                {
                    try
                    {
                        var gs2 = new GameSave_v2(new LPS(File.ReadAllText(bks.FullName)));
                        if (!(gs2.GameSave.Level == gs.GameSave.Level &&
                            gs2.GameSave.Exp == gs.GameSave.Exp &&
                            gs2.GameSave.Money == gs.GameSave.Money))
                        {
                            //和备份不一样,说明可能有问题, 提示用户
                            MessageBox.Show("检测到存档和备份不一致\n当前存档:{0} Lv{1} ${4:f0}\n备份存档:{2} Lv{3} ${5:f0}\n如需还原请在设置中加载备份还原存档"
                                .Translate(currentName, gs.GameSave.Level, bks.Name, gs2.GameSave.Level, gs.GameSave.Money, gs2.GameSave.Money)
                                , "存档不一致提示".Translate());

                        }
                    }
                    catch
                    {
                        //备份损坏了,那就不管了
                    }
                }
            }
            catch
            {

            }
        }

        private void WorkTimer_E_FinishWork(WorkTimer.FinishWorkInfo obj)
        {
            if (obj.work.Type == GraphHelper.Work.WorkType.Work)
            {
                GameSavesData.Statistics![(gint)"stat_single_profit_money"] = (int)obj.count;
            }
            else
            {
                GameSavesData.Statistics![(gint)"stat_single_profit_exp"] = (int)obj.count;
            }
        }

        private void Main_Event_TouchBody()
        {
            GameSavesData.Statistics![(gint)"stat_touch_body"]++;
        }

        private void Main_Event_TouchHead()
        {
            GameSavesData.Statistics![(gint)"stat_touch_head"]++;
        }

        private void Main_OnSay(SayInfo obj)
        {
            GameSavesData.Statistics![(gint)"stat_say_times"]++;
        }

        private void MoveTimer_Elapsed(object? sender, ElapsedEventArgs? e)
        {
            GameSavesData.Statistics![(gint)"stat_move_length"] += (int)(Math.Abs(Main.MoveTimerPoint.X) + Math.Abs(Main.MoveTimerPoint.Y));
        }

        private void AutoSaveTimer_Elapsed(object? sender, ElapsedEventArgs? e)
        {
            try
            {
                CheckGalleryUnlock();
                Save();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }


        private void Window_Closed(object? sender, EventArgs? e)
        {
            CloseConfirm = false;
            AutoSaveTimer?.Stop();
            try
            {
                //关闭所有插件
                foreach (MainPlugin mp in Plugins)
                    mp.EndGame();
            }
            catch { }
            // 单个插件退出失败时，继续清理其余插件。
            foreach (var uh in UnifiedHosts)
                try
                {
                    uh.OnEndGame();
                }
                catch { }
            Save();
            Exit();
        }

        [DllImport("user32", EntryPoint = "SetWindowLong")]
        private static extern uint SetWindowLong(IntPtr hwnd, int nIndex, uint dwNewLong);

        [DllImport("user32", EntryPoint = "GetWindowLong")]
        private static extern uint GetWindowLong(IntPtr hwnd, int nIndex);
        private void Window_SourceInitialized(object sender, EventArgs e)
        {
            //const int WS_EX_TRANSPARENT = 0x20;
            //const int GWL_EXSTYLE = -20;
            //IntPtr hwnd = new WindowInteropHelper(this).Handle;
            //uint extendedStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            //SetWindowLong(hwnd, GWL_EXSTYLE, extendedStyle | WS_EX_TRANSPARENT);
            ((HwndSource)PresentationSource.FromVisual(this)).AddHook((IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
            {
                //想要让窗口透明穿透鼠标和触摸等，需要同时设置 WS_EX_LAYERED 和 WS_EX_TRANSPARENT 样式，
                //确保窗口始终有 WS_EX_LAYERED 这个样式，并在开启穿透时设置 WS_EX_TRANSPARENT 样式
                //但是WPF窗口在未设置 AllowsTransparency = true 时，会自动去掉 WS_EX_LAYERED 样式（在 HwndTarget 类中)，
                //如果设置了 AllowsTransparency = true 将使用WPF内置的低性能的透明实现，
                //所以这里通过 Hook 的方式，在不使用WPF内置的透明实现的情况下，强行保证这个样式存在。
                if (msg == (int)Win32.WM.STYLECHANGING && (long)wParam == (long)Win32.GetWindowLongFields.GWL_EXSTYLE)
                {
#pragma warning disable CS8605 // 取消装箱可能为 null 的值。
                    var styleStruct = (STYLESTRUCT)Marshal.PtrToStructure(lParam, typeof(STYLESTRUCT));
#pragma warning restore CS8605 // 取消装箱可能为 null 的值。
                    styleStruct.styleNew |= (int)Win32.ExtendedWindowStyles.WS_EX_LAYERED;

                    // Hide windows from alt+tab: https://stackoverflow.com/questions/357076/best-way-to-hide-a-window-from-the-alt-tab-program-switcher
                    if (Set.HideFromTaskControl)
                    {
                        styleStruct.styleNew |= (int)Win32.ExtendedWindowStyles.WS_EX_TOOLWINDOW;
                    }

                    Marshal.StructureToPtr(styleStruct, lParam, false);
                    handled = true;
                }
                else if (msg == (int)Win32.WM.INPUT)
                {
                    long now = Environment.TickCount64;
                    if (now - _lastRawInputTick >= 16)
                    {
                        _lastRawInputTick = now;
                        for (int i = 0; i < App.MainWindows.Count; i++)
                            App.MainWindows[i].UpdateAutoHitThrough();
                    }
                }
                return IntPtr.Zero;
            });
            ApplyAutoHitThroughSetting();
        }
        private readonly bool _dwmEnabled;
        private readonly IntPtr _hwnd;
        private static long _lastRawInputTick;
        private static IntPtr _rawInputHwnd;
        private bool _exTransparent;
        private bool _layeredAlphaInitialized;
        private readonly byte[] _pixelBuffer = new byte[4];
        public bool HitThrough { get; private set; } = false;
        public bool MouseHitThrough
        {
            get => HitThrough;
            set
            {
                if (value != HitThrough)
                    SetTransparentHitThrough();
            }
        }
        /// <summary>
        /// 应用“透明区域自动鼠标穿透”开关
        /// </summary>
        public void ApplyAutoHitThroughSetting()
        {
            SyncRawInputRegistration();
            if (!_dwmEnabled || AllowsTransparency || HitThrough)
                return;
            if (Set.AutoHitThrough)
                UpdateAutoHitThrough();
            else
                SetWindowTransparentExStyle(false);
        }

        private static void SyncRawInputRegistration()
        {
            IntPtr target = IntPtr.Zero;
            for (int i = 0; i < App.MainWindows.Count; i++)
            {
                var mw = App.MainWindows[i];
                if (mw._dwmEnabled && !mw.AllowsTransparency && mw.Set.AutoHitThrough)
                {
                    target = mw._hwnd;
                    break;
                }
            }
            if (target == _rawInputHwnd)
                return;

            var device = new Win32.User32.RAWINPUTDEVICE
            {
                usUsagePage = Win32.User32.HID_USAGE_PAGE_GENERIC,
                usUsage = Win32.User32.HID_USAGE_GENERIC_MOUSE,
                dwFlags = target == IntPtr.Zero ? Win32.User32.RIDEV_REMOVE : Win32.User32.RIDEV_INPUTSINK,
                hwndTarget = target
            };
            if (Win32.User32.RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf<Win32.User32.RAWINPUTDEVICE>()))
                _rawInputHwnd = target;
        }

        private void SetWindowTransparentExStyle(bool enable)
        {
            if (_exTransparent == enable)
                return;
            _exTransparent = enable;
            long ex = (long)Win32.User32.GetWindowLongPtr(_hwnd, Win32.GetWindowLongFields.GWL_EXSTYLE);
            long next = enable
                ? (ex | (long)Win32.ExtendedWindowStyles.WS_EX_LAYERED | (long)Win32.ExtendedWindowStyles.WS_EX_TRANSPARENT)
                : ((ex | (long)Win32.ExtendedWindowStyles.WS_EX_LAYERED) & ~(long)Win32.ExtendedWindowStyles.WS_EX_TRANSPARENT);
            Win32.User32.SetWindowLongPtr(_hwnd, Win32.GetWindowLongFields.GWL_EXSTYLE, (IntPtr)(int)next);
            if (!_layeredAlphaInitialized)
            {
                // 首次为窗口附加 WS_EX_LAYERED 时必须初始化 LWA_ALPHA，否则系统默认 alpha=0 会导致整窗不可见
                Win32.User32.SetLayeredWindowAttributes(_hwnd, 0, 255, Win32.User32.LWA_ALPHA);
                _layeredAlphaInitialized = true;
            }
        }

        private void UpdateAutoHitThrough()
        {
            if (!_dwmEnabled || AllowsTransparency || HitThrough || !Set.AutoHitThrough)
                return;
            if (!IsVisible || WindowState == WindowState.Minimized || PresentationSource.FromVisual(this) == null)
                return;

            bool leftPressed = (Win32.User32.GetAsyncKeyState(Win32.User32.VK_LBUTTON) & 0x8000) != 0;
            // 提起拖拽或长按捏脸期间锁死不穿透，防止丢失捕获或松手事件
            if (Mouse.Captured != null || (Main?.isPress == true && leftPressed))
            {
                SetWindowTransparentExStyle(false);
                return;
            }

            if (!Win32.User32.GetCursorPos(out var pt) || !Win32.User32.GetWindowRect(_hwnd, out var rc))
                return;

            if (pt.X < rc.Left || pt.X >= rc.Right || pt.Y < rc.Top || pt.Y >= rc.Bottom)
            {
                SetWindowTransparentExStyle(true);
                return;
            }

            Point hostPt = MGHost.PointFromScreen(new Point(pt.X, pt.Y));
            bool opaque = false;
            VisualTreeHelper.HitTest(
                MGHost,
                d => d is UIElement uie && (!uie.IsVisible || !uie.IsHitTestVisible || uie.Opacity <= 0.01)
                    ? HitTestFilterBehavior.ContinueSkipSelfAndChildren
                    : HitTestFilterBehavior.Continue,
                res =>
                {
                    if (res.VisualHit is System.Windows.Controls.Image img)
                    {
                        if (IsImagePixelOpaque(img, MGHost.TransformToDescendant(img).Transform(hostPt)))
                        {
                            opaque = true;
                            return HitTestResultBehavior.Stop;
                        }
                        // 上层图片该点透明时继续穿透查下层（如 FoodAnimatGrid / PetGrid2 / 旅行场景层）
                        return HitTestResultBehavior.Continue;
                    }
                    opaque = true;
                    return HitTestResultBehavior.Stop;
                },
                new PointHitTestParameters(hostPt));

            SetWindowTransparentExStyle(!opaque);

            // 点击穿透时仍支持头顶透明区域滑动摸头（左键未按下时）
            if (!opaque && !leftPressed && Main?.MainGrid is { IsVisible: true } mainGrid)
            {
                Point gridPt = MGHost.TransformToDescendant(mainGrid).Transform(hostPt);
                if (gridPt.X >= 0 && gridPt.X <= mainGrid.ActualWidth && gridPt.Y >= 0 && gridPt.Y < 200)
                    Main.UpdateMouseWave(gridPt);
            }
        }

        private bool IsImagePixelOpaque(System.Windows.Controls.Image img, Point ptImg)
        {
            if (img.Source is not BitmapSource bmp)
                return false;

            double iw = img.ActualWidth, ih = img.ActualHeight;
            double bw = bmp.PixelWidth, bh = bmp.PixelHeight;
            if (iw <= 0 || ih <= 0 || bw <= 0 || bh <= 0)
                return false;

            double rx = ptImg.X, ry = ptImg.Y, rw = iw, rh = ih;
            if (img.Stretch == Stretch.Uniform)
            {
                double scale = Math.Min(iw / bw, ih / bh);
                rw = bw * scale;
                rh = bh * scale;
                rx -= (iw - rw) * 0.5;
                ry -= (ih - rh) * 0.5;
            }
            else if (img.Stretch == Stretch.UniformToFill)
            {
                double scale = Math.Max(iw / bw, ih / bh);
                rw = bw * scale;
                rh = bh * scale;
                rx -= (iw - rw) * 0.5;
                ry -= (ih - rh) * 0.5;
            }
            else if (img.Stretch == Stretch.None)
            {
                rw = bmp.Width;
                rh = bmp.Height;
                rx -= (iw - rw) * 0.5;
                ry -= (ih - rh) * 0.5;
            }

            if (rx < 0 || ry < 0 || rx >= rw || ry >= rh)
                return false;

            int px = Math.Clamp((int)(rx * bw / rw), 0, bmp.PixelWidth - 1);
            int py = Math.Clamp((int)(ry * bh / rh), 0, bmp.PixelHeight - 1);

            if (bmp.Format == PixelFormats.Bgra32 || bmp.Format == PixelFormats.Pbgra32)
            {
                bmp.CopyPixels(new Int32Rect(px, py, 1, 1), _pixelBuffer, 4, 0);
                return _pixelBuffer[3] > 10;
            }
            if (bmp.Format == PixelFormats.Bgr32 || bmp.Format == PixelFormats.Bgr24 || bmp.Format == PixelFormats.Rgb24)
                return true;

            var single = new CroppedBitmap(bmp, new Int32Rect(px, py, 1, 1));
            new FormatConvertedBitmap(single, PixelFormats.Bgra32, null, 0).CopyPixels(_pixelBuffer, 4, 0);
            return _pixelBuffer[3] > 10;
        }
        /// <summary>
        /// 设置点击穿透到后面透明的窗口
        /// </summary>
        public void SetTransparentHitThrough()
        {
            if (_dwmEnabled)
            {
                HitThrough = !HitThrough;
                (notifyIcon.ContextMenuStrip!.Items.Find("NotifyIcon_HitThrough", false)!.First() as System.Windows.Forms.ToolStripMenuItem)!.Checked = HitThrough;
                if (HitThrough)
                {
                    SetWindowTransparentExStyle(true);
                    petHelper?.SetOpacity(false);
                    if (Set.OpacityHitThrough)
                        Opacity = Set.Opacity;
                }
                else
                {
                    petHelper?.SetOpacity(true);
                    Opacity = Set.OpacityMain ? Set.Opacity : 1;
                    if (Set.AutoHitThrough)
                        UpdateAutoHitThrough();
                    else
                        SetWindowTransparentExStyle(false);
                }
            }
        }
        private void WindowX_LocationChanged(object sender, EventArgs e)
        {
            petHelper?.SetLocation();
        }
        /// <summary>
        /// 显示输入框
        /// </summary>
        /// <param name="title">标题</param>
        /// <param name="text">文本</param>
        /// <param name="defaulttext">默认文本</param>
        /// <param name="ENDAction">结束事件</param>
        /// <param name="AllowMutiLine">是否允许多行输入</param>
        /// <param name="TextCenter">文本居中</param>
        /// <param name="CanHide">能否隐藏</param>
        public void ShowInputBox(string title, string text, string defaulttext, Action<string> ENDAction, bool AllowMutiLine = false, bool TextCenter = true, bool CanHide = false)
        {
            winInputBox.Show(this, title, text, defaulttext, ENDAction, AllowMutiLine, TextCenter, CanHide);
        }
        /// <summary>
        /// 从VPET服务器获取访客表相关信息的接口
        /// </summary>
        public async Task<string> GetVPetRoom(string action, int fixID = 0, ulong lobbyid = 0)
        {
            var checkkey = await GenerateAuthKey();
            string RequestURL = $"https://report.vpet.online/VPET/{action}?hoststeamid={SteamID}&fixid={fixID}&lobbyid={lobbyid}&checkkey={Uri.EscapeDataString(checkkey)}";
            using System.Net.Http.HttpClient client = new System.Net.Http.HttpClient();
            try
            {
                return await client.GetStringAsync(RequestURL);
            }
            catch (Exception e)
            {
                return e.Message;
            }
        }
    }
}
