using LinePutScript.Localization.WPF;
using Microsoft.Win32;
using NAudio.Gui;
using Panuon.WPF.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using VPet_Simulator.Windows.Interface;
using VPet_Simulator.Windows.WinDesign.Gallery;
using WpfAnimatedGif;

namespace VPet_Simulator.Windows;
/// <summary>
/// winGallery.xaml 的交互逻辑
/// </summary>
public partial class winGallery : WindowX
{
    private const int ThumbDecodeMaxWidth = 360;
    private const int ThumbDecodeMaxHeight = 280;
    private const int MaxThumbCacheEntries = 240;

    private TextBox? _searchTextBox;
    MainWindow mw;
    private int _columns;
    private int _rows;
    private List<Photo> _filteredPhotos = new();
    private readonly Dictionary<(string Zip, string Path, bool Gray), BitmapSource> _thumbCache = new();
    private readonly Queue<(string Zip, string Path, bool Gray)> _thumbCacheOrder = new();
    private CancellationTokenSource? _pageLoadCts;
    private int _detailLoadGen;
    private bool _closed;
    private bool _listInitialized;
    public winGallery(MainWindow mw)
    {
        InitializeComponent();
        this.mw = mw;

        mw.CheckGalleryUnlock();

        ToggleButtonGroupTags.ItemsSource = mw.Photos.SelectMany(p => p.TagsTrans)
            .GroupBy(tag => tag).OrderByDescending(group => group.Count()).Select(group => group.Key);
        Loaded += (_, _) =>
        {
            if (!_listInitialized && _rows > 0 && _columns > 0)
                RefreshList();
        };
    }

    private void Window_Closed(object sender, EventArgs e)
    {
        _closed = true;
        _pageLoadCts?.Cancel();
        _pageLoadCts?.Dispose();
        _pageLoadCts = null;
        _thumbCache.Clear();
        _thumbCacheOrder.Clear();
        AutoUniformGridImages.Children.Clear();
        mw.winGallery = null;
    }

    private void Button_Loaded(object sender, RoutedEventArgs e)
    {
        ((Button)sender).Content = "照片图库".Translate() + mw.PrefixSave;
    }

    private void BtnSearch_Click(object sender, RoutedEventArgs e)
    {
        RefreshList();
    }

    private void TbTitleSearch_Loaded(object? sender, RoutedEventArgs e)
    {
        _searchTextBox = sender as TextBox;
    }

    /// <summary>按解锁日期倒序显示已解锁照片。空字符串显示全部，多个名称用 | 分隔。</summary>
    public void Search(string search)
    {
        process = true;
        // 先暂停刷新，避免首次显示时按默认顺序加载一遍缩略图。
        if (!IsVisible) Show();
        _searchTextBox!.Text = search;
        ToggleButtonIllustration.IsChecked = ToggleButtonThumbnail.IsChecked = true;
        ToggleButtonLocked.IsChecked = false;
        ToggleButtonUnlocked.IsChecked = true;
        CheckBoxFavorite.IsChecked = false;
        ToggleButtonGroupTags.SelectedItems.Clear();
        OrderBox.SelectedIndex = 2;
        pagination.CurrentPage = 1;
        IsMaskVisible = IsOverlayerVisible = false;
        process = false;
        RefreshList();
    }

    private void ToggleButtonGroupTags_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        RefreshList();
    }

    private void ToggleButtonSearchParameters_CheckChanged(object sender, RoutedEventArgs e)
    {
        RefreshList();

    }
    bool process = false;
    public void RefreshList() => RefreshList(rebuildFilter: true);

    private void RefreshList(bool rebuildFilter)
    {
        if (!IsLoaded || _closed || _rows <= 0 || _columns <= 0 || process)
            return;
        process = true;
        try
        {
            _listInitialized = true;
            if (rebuildFilter)
                RebuildFilteredPhotos();

            _pageLoadCts?.Cancel();
            _pageLoadCts?.Dispose();
            _pageLoadCts = new CancellationTokenSource();
            var ct = _pageLoadCts.Token;

            AutoUniformGridImages.Children.Clear();

            var totalCount = _filteredPhotos.Count;
            var pageSize = _rows * _columns;
            pagination.MaxPage = Math.Max(1, (int)Math.Ceiling(totalCount * 1.0 / pageSize));
            var currentPage = Math.Max(0, Math.Min(pagination.MaxPage, pagination.CurrentPage) - 1);
            pagination.CurrentPage = currentPage + 1;

            var start = currentPage * pageSize;
            var count = Math.Max(0, Math.Min(pageSize, totalCount - start));
            var pending = new List<(Photo Photo, bool Gray, Action<BitmapSource> Apply)>(count);

            for (int i = 0; i < count; i++)
            {
                var photo = _filteredPhotos[start + i];
                bool gray = !photo.IsUnlock;
                var cacheKey = (photo.Zip, photo.Path, gray);
                if (photo.IsUnlock)
                {
                    var newItem = new UnLockedGalleryItemUc(photo, mw);
                    if (_thumbCache.TryGetValue(cacheKey, out var cached))
                        newItem.SetThumbnail(cached);
                    else
                        pending.Add((photo, false, newItem.SetThumbnail));
                    AutoUniformGridImages.Children.Add(newItem);
                }
                else
                {
                    var newItem = new LockedGalleryItemUc(photo, mw);
                    if (_thumbCache.TryGetValue(cacheKey, out var cached))
                        newItem.SetThumbnail(cached);
                    else
                        pending.Add((photo, true, newItem.SetThumbnail));
                    AutoUniformGridImages.Children.Add(newItem);
                }
            }

            BorderEmpty.Visibility = AutoUniformGridImages.Children.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            if (pending.Count > 0)
                _ = LoadPageThumbnailsAsync(pending, ct);
        }
        finally
        {
            process = false;
        }
    }

    private void RebuildFilteredPhotos()
    {
        var searchTerms = (_searchTextBox?.Text ?? "").Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        //如果某个分类一个都没选中，那就等于全部选中
        var isIllustrationChecked = ToggleButtonIllustration.IsChecked == true ? true : ToggleButtonThumbnail.IsChecked == false;
        var isThumbnailChecked = ToggleButtonThumbnail.IsChecked == true ? true : ToggleButtonIllustration.IsChecked == false;

        var isLockedChecked = ToggleButtonLocked.IsChecked == true ? true : ToggleButtonUnlocked.IsChecked == false;
        var isUnlockedChecked = ToggleButtonUnlocked.IsChecked == true ? true : ToggleButtonLocked.IsChecked == false;

        var isFavoriteChecked = CheckBoxFavorite.IsChecked == true;
        var selectedTags = ToggleButtonGroupTags.SelectedItems.Cast<string>().ToArray();
        bool hasTags = selectedTags.Length > 0;
        bool hasSearch = searchTerms.Length > 0;

        var lockedPhotos = isLockedChecked ? new List<Photo>() : null;
        var unlockedPhotos = isUnlockedChecked ? new List<Photo>() : null;

        foreach (var p in mw.Photos)
        {
            if (p.IsUnlock ? !isUnlockedChecked : !isLockedChecked) continue;
            if (isFavoriteChecked && !p.IsStar) continue;
            if (!isIllustrationChecked && p.Type == Photo.PhotoType.Illustration) continue;
            if (!isThumbnailChecked && p.Type == Photo.PhotoType.Thumbnail) continue;
            if (hasTags)
            {
                bool allMatched = true;
                var photoTags = p.TagsTrans;
                for (int i = 0; i < selectedTags.Length; i++)
                {
                    if (!photoTags.Contains(selectedTags[i]))
                    {
                        allMatched = false;
                        break;
                    }
                }
                if (!allMatched) continue;
            }
            if (hasSearch)
            {
                bool termMatched = false;
                string? transDesc = null;
                var tags = p.Tags;
                var tagsTrans = p.TagsTrans;
                for (int i = 0; i < searchTerms.Length; i++)
                {
                    var term = searchTerms[i];
                    if (p.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                        || p.Description.Contains(term, StringComparison.OrdinalIgnoreCase)
                        || p.TranslateName.Contains(term, StringComparison.OrdinalIgnoreCase))
                    {
                        termMatched = true;
                        break;
                    }
                    for (int j = 0; j < tags.Count; j++)
                    {
                        if (tags[j].Equals(term, StringComparison.OrdinalIgnoreCase))
                        {
                            termMatched = true;
                            break;
                        }
                    }
                    if (termMatched) break;
                    for (int j = 0; j < tagsTrans.Count; j++)
                    {
                        if (tagsTrans[j].Equals(term, StringComparison.OrdinalIgnoreCase))
                        {
                            termMatched = true;
                            break;
                        }
                    }
                    if (termMatched) break;
                    transDesc ??= p.Description.Translate();
                    if (transDesc.Contains(term, StringComparison.OrdinalIgnoreCase))
                    {
                        termMatched = true;
                        break;
                    }
                }
                if (!termMatched) continue;
            }

            (p.IsUnlock ? unlockedPhotos! : lockedPhotos!).Add(p);
        }

        var photos = new List<Photo>((lockedPhotos?.Count ?? 0) + (unlockedPhotos?.Count ?? 0));
        if (lockedPhotos != null) photos.AddRange(lockedPhotos);
        if (unlockedPhotos != null) photos.AddRange(unlockedPhotos);

        if (OrderBox.SelectedIndex == 1)
            photos.Sort((a, b) => string.Compare(a.TranslateName, b.TranslateName, StringComparison.CurrentCulture));
        else if (OrderBox.SelectedIndex == 2)
            photos.Sort((a, b) => (b.PlayerInfo?.UnlockTime ?? DateTime.MinValue).CompareTo(a.PlayerInfo?.UnlockTime ?? DateTime.MinValue));

        _filteredPhotos = photos;
    }

    internal void LoadSingleThumbnail(Photo photo, UnLockedGalleryItemUc target)
    {
        var cacheKey = (photo.Zip, photo.Path, false);
        if (_thumbCache.TryGetValue(cacheKey, out var cached))
        {
            target.SetThumbnail(cached);
            return;
        }
        _ = LoadPageThumbnailsAsync([(photo, false, target.SetThumbnail)], _pageLoadCts?.Token ?? CancellationToken.None);
    }

    private async Task LoadPageThumbnailsAsync(List<(Photo Photo, bool Gray, Action<BitmapSource> Apply)> pending, CancellationToken ct)
    {
        // 按压缩包分组，每个 ZIP 每页仅打开一次，避免重复解析中央目录
        var grouped = pending.GroupBy(item => item.Photo.ResolveZipPath(mw) ?? string.Empty).ToList();
        try
        {
            await Task.Run(() =>
            {
                var entries = new List<(Photo Photo, bool Gray, Action<BitmapSource> Apply, byte[]? Bytes)>(pending.Count);
                foreach (var group in grouped)
                {
                    if (ct.IsCancellationRequested) return;
                    if (string.IsNullOrEmpty(group.Key))
                    {
                        foreach (var item in group)
                            entries.Add((item.Photo, item.Gray, item.Apply, null));
                        continue;
                    }
                    try
                    {
                        using var archive = ZipFile.OpenRead(group.Key);
                        foreach (var item in group)
                        {
                            if (ct.IsCancellationRequested) return;
                            byte[]? bytes = null;
                            var entry = archive.GetEntry(item.Photo.Path);
                            if (entry != null)
                            {
                                using var s = entry.Open();
                                using var ms = new MemoryStream(entry.Length > 0 && entry.Length < int.MaxValue ? (int)entry.Length : 0);
                                s.CopyTo(ms);
                                bytes = ms.ToArray();
                            }
                            entries.Add((item.Photo, item.Gray, item.Apply, bytes));
                        }
                    }
                    catch
                    {
                        foreach (var item in group)
                            entries.Add((item.Photo, item.Gray, item.Apply, null));
                    }
                }

                if (ct.IsCancellationRequested) return;
                Parallel.ForEach(entries, new ParallelOptions
                {
                    MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount, 2, 4),
                    CancellationToken = ct
                }, item =>
                {
                    if (ct.IsCancellationRequested) return;
                    BitmapSource bmp;
                    try
                    {
                        bmp = item.Bytes != null
                            ? Photo.DecodeThumbnail(item.Bytes, ThumbDecodeMaxWidth, ThumbDecodeMaxHeight, item.Gray)
                            : ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/img/error.png");
                    }
                    catch
                    {
                        bmp = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/img/error.png");
                    }
                    if (ct.IsCancellationRequested) return;

                    var key = (item.Photo.Zip, item.Photo.Path, item.Gray);
                    Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
                    {
                        if (_closed || ct.IsCancellationRequested) return;
                        if (_thumbCache.TryAdd(key, bmp))
                        {
                            _thumbCacheOrder.Enqueue(key);
                            while (_thumbCacheOrder.Count > MaxThumbCacheEntries)
                                _thumbCache.Remove(_thumbCacheOrder.Dequeue());
                        }
                        item.Apply(bmp);
                    });
                });
            }, ct);
        }
        catch (OperationCanceledException) { }
    }

    private Photo? nowphoto;
    public void DisplayDetail(Photo photo)
    {
        nowphoto = photo;
        int gen = ++_detailLoadGen;
        LablePhotoLoading.Visibility = Visibility.Visible;
        TextBlockPhotoDetailTitle.Text = photo.TranslateName;
        TextBlockPhotoDetailDescription.Text = "解锁时间".Translate() + ": " + photo.PlayerInfo!.UnlockTime.ToString() + '\n' + photo.Description.Translate();
        IsMaskVisible = true;
        IsOverlayerVisible = true;
        if (photo.Type == Photo.PhotoType.Illustration)
        {
            DisplayGrid.Margin = new Thickness(50, 40, 50, 40);
        }
        else
        {
            DisplayGrid.Margin = new Thickness(150, 120, 150, 120);
        }
        Task.Run(() =>
        {
            var img = photo.GetGifImage(mw);
            Dispatcher.BeginInvoke(() =>
            {
                if (_closed || gen != _detailLoadGen) return;
                ImageBehavior.SetAnimatedSource(ImagePhotoDetail, img);
                LablePhotoLoading.Visibility = Visibility.Collapsed;
            });
        });
    }

    private void BorderOutDetail_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        IsMaskVisible = false;
        IsOverlayerVisible = false;
    }

    private void ButtonClose_Click(object sender, RoutedEventArgs e)
    {
        IsMaskVisible = false;
        IsOverlayerVisible = false;
    }
    private void ButtonCopy_Click(object sender, RoutedEventArgs e)
    {
        if (nowphoto == null)
            return;
        nowphoto.CopyImageToClipboard(mw);
        Toast(message: "已复制图片！".Translate(),
                     icon: MessageBoxIcon.Info);
    }

    private void ButtonSave_Click(object sender, RoutedEventArgs e)
    {
        if (nowphoto == null)
            return;
        SaveFileDialog dialog = new SaveFileDialog();
        string ext = nowphoto.Path.Split('.').Last();
        dialog.FileName = nowphoto.FilePath();
        dialog.Filter = ext + "|*." + ext;
        if (dialog.ShowDialog() == true)
        {
            Task.Run(() =>
                {
                    nowphoto.SaveAs(mw, dialog.FileName);
                    Dispatcher.Invoke(() =>
                     Toast(
                        message: "已保存图片！".Translate(),
                        icon: MessageBoxIcon.Info
                    ));
                });
        }
    }

    private void ButtonExportAll_Click(object sender, RoutedEventArgs e)
    {
        var selectedPhotos = mw.Photos.FindAll(p =>
                p.IsUnlock == true);
        if (selectedPhotos.Count == 0)
        {
            Toast(
                message: "当前没有解锁任何图片！".Translate(),
                icon: MessageBoxIcon.Error
            );
            return;
        }
        OpenFolderDialog dialog = new OpenFolderDialog();
        if (dialog.ShowDialog() == true)
        {
            Task.Run(() =>
            {
                foreach (var photo in selectedPhotos)
                {
                    photo.SaveAs(mw, photo.FilePath(dialog.FolderName));
                }
                Dispatcher.Invoke(() => Toast(
                          message: "已导出全部解锁的图片！".Translate(),
                          icon: MessageBoxIcon.Info
                      ));
            });
        }
    }

    private void ButtonExportSele_Click(object sender, RoutedEventArgs e)
    {
        var selectedPhotos = new List<Photo>();
        foreach (var item in AutoUniformGridImages.Children)
        {
            if (item is UnLockedGalleryItemUc unlockedItem
                && unlockedItem.IsSelected)
            {
                selectedPhotos.Add(unlockedItem.Photo);
            }
        }
        if (selectedPhotos.Count == 0)
        {
            Toast(
                message: "当前没有选中任何图片！".Translate(),
                icon: MessageBoxIcon.Error
            );
            return;
        }
        else if (selectedPhotos.Count == 1)
        {
            SaveFileDialog dialog = new SaveFileDialog();
            nowphoto = selectedPhotos[0];
            string ext = nowphoto.Path.Split('.').Last();
            dialog.FileName = nowphoto.FilePath();
            dialog.Filter = ext + "|*." + ext;
            if (dialog.ShowDialog() == true)
            {
                Task.Run(() =>
                {
                    nowphoto.SaveAs(mw, dialog.FileName);
                    Dispatcher.Invoke(() =>
                     Toast(
                        message: "已保存图片！".Translate(),
                        icon: MessageBoxIcon.Info
                    ));
                });
            }
        }
        else
        {
            OpenFolderDialog dialog = new OpenFolderDialog();
            if (dialog.ShowDialog() == true)
            {
                foreach (var photo in selectedPhotos)
                {
                    photo.SaveAs(mw, photo.FilePath(dialog.FolderName));
                }
                Toast(
                    message: "已导出选中的图片！".Translate(),
                    icon: MessageBoxIcon.Info
                );
            }
        }
    }


    private void Pagination_CurrentPageChanged(object sender, Panuon.WPF.SelectedValueChangedRoutedEventArgs<int> e)
    {
        RefreshList(rebuildFilter: false);
    }

    private void AutoUniformGridImages_Changed(object sender, RoutedEventArgs e)
    {
        var uniformGrid = e.OriginalSource as AutoUniformGrid;
        var columns = uniformGrid!.Columns;
        var rows = uniformGrid.Rows;

        var isAnyChanged = false;
        if (columns != _columns)
        {
            _columns = columns;
            isAnyChanged = true;
        }
        if (rows != _rows)
        {
            _rows = rows;
            isAnyChanged = true;
        }
        if (isAnyChanged)
        {
            RefreshList(rebuildFilter: !_listInitialized);
        }
    }
    private void CheckBoxALL_Checked(object sender, RoutedEventArgs e)
    {
        bool isc = CheckBoxALL.IsChecked == true;
        foreach (var item in AutoUniformGridImages.Children)
        {
            if (item is UnLockedGalleryItemUc unlockedItem)
            {
                unlockedItem.IsSelected = isc;
            }
        }
    }

}
