using LinePutScript;
using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;
using Steamworks;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows
{
    /// <summary>
    /// winSaveManager.xaml 的交互逻辑
    /// </summary>
    public partial class winSaveManager : WindowX
    {
        private readonly MainWindow mw;
        private List<SaveEntry> allEntries = new List<SaveEntry>();
        private CancellationTokenSource? loadCts;

        public winSaveManager(MainWindow mw)
        {
            InitializeComponent();
            this.mw = mw;
            Owner = mw;
            Title = "存档管理器".Translate() + ' ' + mw.PrefixSave;
            DPStart.SelectedDateTime = DateTime.Now.AddYears(-1);
            Loaded += (_, _) => RefreshSaveListAsync();
            Closed += (_, _) =>
            {
                loadCts?.Cancel();
                loadCts = null;
            };
        }

        private sealed class SaveEntry
        {
            public enum SourceType
            {
                Local,
                Backup,
                Steam
            }
            public SourceType Source { get; init; }
            public string SourceText => Source switch
            {
                SourceType.Local => "本地".Translate(),
                SourceType.Backup => "备份".Translate(),
                SourceType.Steam => "Steam云".Translate(),
                _ => string.Empty
            };
            public string SourceToolTip => Source switch
            {
                SourceType.Local => "本地存档, 会被Steam自动同步".Translate(),
                SourceType.Backup => "本地备份文件, 不会被steam云存档同步".Translate(),
                SourceType.Steam => "Steam云备份存档, 跟随Steam账号保存".Translate(),
                _ => string.Empty
            };
            public string PetName { get; init; } = string.Empty;
            public DateTime SaveTime { get; init; } = DateTime.MinValue;
            public string SaveTimeText => SaveTime == DateTime.MinValue ? "-" : SaveTime.ToString("yyyy-MM-dd HH:mm:ss");
            public string LevelText { get; init; } = string.Empty;
            public string MoneyText { get; init; } = string.Empty;
            public string FullPath { get; init; } = string.Empty;
            public string SteamPath { get; init; } = string.Empty;
            public bool HashCheck { get; init; }
            public string HashCheckText => HashCheck ? "Pass" : "Fail";
        }

        private async void RefreshSaveListAsync()
        {
            loadCts?.Cancel();
            var cts = new CancellationTokenSource();
            loadCts = cts;
            var token = cts.Token;
            Cursor = Cursors.Wait;

            try
            {
                var list = await Task.Run(() =>
                {
                    var entries = new List<SaveEntry>();
                    AddLocalSaveEntries(entries, token);
                    AddSteamSaveEntries(entries, token);
                    entries.Sort((a, b) => b.SaveTime.CompareTo(a.SaveTime));
                    return entries;
                }, token);

                if (token.IsCancellationRequested || loadCts != cts)
                    return;

                allEntries = list;
                ApplyFilters();
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (loadCts == cts)
                {
                    loadCts = null;
                    Cursor = null;
                }
                cts.Dispose();
            }
        }

        private void ApplyFilters()
        {
            IEnumerable<SaveEntry> filtered = allEntries;

            if (CBTypeFilter.SelectedItem is ComboBoxItem cbi)
            {
                switch (cbi.Tag?.ToString())
                {
                    case "local":
                        filtered = filtered.Where(x => x.Source == SaveEntry.SourceType.Local);
                        break;
                    case "localbackup":
                        filtered = filtered.Where(x => x.Source == SaveEntry.SourceType.Backup);
                        break;
                    case "steam":
                        filtered = filtered.Where(x => x.Source == SaveEntry.SourceType.Steam);
                        break;
                }
            }

            if (DPStart.SelectedDateTime.HasValue)
            {
                var start = DPStart.SelectedDateTime.Value.Date;
                filtered = filtered.Where(x => x.SaveTime >= start);
            }

            if (DPEnd.SelectedDateTime.HasValue)
            {
                var endExclusive = DPEnd.SelectedDateTime.Value.Date.AddDays(1);
                filtered = filtered.Where(x => x.SaveTime < endExclusive);
            }

            DataGridSaves.ItemsSource = filtered.ToList();

            foreach (var c in DataGridSaves.Columns)
                c.SortDirection = null;
            var saveTimeColumn = DataGridSaves.Columns.FirstOrDefault(c => c.SortMemberPath == nameof(SaveEntry.SaveTime));
            if (saveTimeColumn != null)
                saveTimeColumn.SortDirection = ListSortDirection.Descending;

            if (DataGridSaves.Items.Count > 0)
                DataGridSaves.SelectedIndex = 0;
        }

        private void AddLocalSaveEntries(List<SaveEntry> entries, CancellationToken ct)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pattern = $"Save{mw.PrefixSave}_*.lps";

            void ScanDir(string dir, SaveEntry.SourceType source)
            {
                if (!Directory.Exists(dir))
                    return;
                foreach (var file in new DirectoryInfo(dir).GetFiles(pattern))
                {
                    ct.ThrowIfCancellationRequested();
                    if (!seen.Add(file.FullName))
                        continue;
                    try
                    {
                        var gs = new GameSave_v2(new LPS(File.ReadAllText(file.FullName)));
                        entries.Add(new SaveEntry()
                        {
                            Source = source,
                            PetName = gs.GameSave.Name,
                            SaveTime = file.LastWriteTime,
                            LevelText = $"{gs.GameSave.Level} (x{gs.GameSave.LevelMax})",
                            MoneyText = gs.GameSave.Money.ToString("f2"),
                            FullPath = file.FullName,
                            HashCheck = gs.HashCheck,
                        });
                    }
                    catch
                    {
                    }
                }
            }

            ScanDir(mw.SaveDirectory, SaveEntry.SourceType.Local);
            ScanDir(Path.Combine(ExtensionValue.BaseDirectory, "Saves"), SaveEntry.SourceType.Local);
            ScanDir(mw.BackupDirectory, SaveEntry.SourceType.Backup);
            ScanDir(Path.Combine(ExtensionValue.BaseDirectory, "Saves_BKP"), SaveEntry.SourceType.Backup);
        }

        private void AddSteamSaveEntries(List<SaveEntry> entries, CancellationToken ct)
        {
            if (!mw.IsSteamUser)
                return;

            var cloudPrefix = $"VPetCloud/Save{mw.PrefixSave}_";
            List<string> steamFiles;
            try
            {
                steamFiles = SteamRemoteStorage.Files
                    .Where(x =>
                        x.StartsWith(cloudPrefix, StringComparison.OrdinalIgnoreCase)
                        && x.EndsWith(".lps", StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
            catch
            {
                return;
            }

            foreach (var file in steamFiles)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var data = SteamRemoteStorage.FileRead(file);
                    if (data == null || data.Length == 0)
                        continue;
                    var gs = new GameSave_v2(new LPS(Encoding.UTF8.GetString(data)));
                    entries.Add(new SaveEntry()
                    {
                        Source = SaveEntry.SourceType.Steam,
                        PetName = gs.GameSave.Name,
                        SaveTime = MainWindow.ParseSteamSaveTime(file),
                        LevelText = $"{gs.GameSave.Level} (x{gs.GameSave.LevelMax})",
                        MoneyText = gs.GameSave.Money.ToString("f2"),
                        SteamPath = file,
                        HashCheck = gs.HashCheck,
                    });
                }
                catch
                {
                }
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            RefreshSaveListAsync();
        }

        private void BtnLoad_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridSaves.SelectedItem is not SaveEntry selected)
                return;

            string lpsText;
            if (!string.IsNullOrEmpty(selected.SteamPath))
            {
                try
                {
                    var data = SteamRemoteStorage.FileRead(selected.SteamPath);
                    if (data == null || data.Length == 0)
                    {
                        MessageBoxX.Show("Steam云存档文件不存在,请刷新后重试".Translate(), "加载失败".Translate(), MessageBoxIcon.Warning);
                        return;
                    }
                    lpsText = Encoding.UTF8.GetString(data);
                }
                catch
                {
                    MessageBoxX.Show("读取Steam云存档失败,请稍后重试".Translate(), "加载失败".Translate(), MessageBoxIcon.Warning);
                    return;
                }
            }
            else
            {
                if (!File.Exists(selected.FullPath))
                {
                    MessageBoxX.Show("存档文件不存在,请刷新后重试".Translate(), "加载失败".Translate(), MessageBoxIcon.Warning);
                    return;
                }
                lpsText = File.ReadAllText(selected.FullPath);
            }

            var message = "存档名称:{0}\n保存时间:{1}\n存档等级:{2}\n存档金钱:{3}\nHashCheck:{4}\n是否加载该备份存档? 当前游戏数据会丢失"
                .Translate(selected.PetName, selected.SaveTimeText, selected.LevelText, selected.MoneyText, selected.HashCheck);
            if (MessageBoxX.Show(message, "是否加载该备份存档? 当前游戏数据会丢失".Translate(), MessageBoxButton.YesNo, MessageBoxIcon.Info) != MessageBoxResult.Yes)
                return;

            try
            {
                if (!mw.SavesLoad(new LPS(lpsText)))
                    MessageBoxX.Show("存档损毁,无法加载该存档\n可能是上次储存出错或Steam云同步导致的\n请在设置中加载备份还原存档".Translate(), "存档损毁".Translate());
                else
                {
                    mw.Save();
                    MessageBoxX.Show("加载成功".Translate());
                }
            }
            catch (Exception ex)
            {
                MessageBoxX.Show("存档损毁,无法加载该存档\n可能是数据溢出/超模导致的".Translate() + '\n' + ex.Message, "存档损毁".Translate());
            }
        }

        private void Filter_Changed(object sender, Panuon.WPF.SelectedValueChangedRoutedEventArgs<DateTime?> e)
        {
            if (!IsLoaded) return; ApplyFilters();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return; ApplyFilters();
        }
    }
}
