using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Localization.WPF;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Compression;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Drawing;
using VPet_Simulator.Core;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;


namespace VPet_Simulator.Windows.Interface;

public class Photo
{
    public Photo() { }

    public Photo(Line line)
    {
        Zip = line[(gstr)"zip"]!;
        Path = line[(gstr)"path"]!;
        if (Enum.TryParse<PhotoType>(line[(gstr)"type"], true, out var tp))
            Type = tp;
        Name = line[(gstr)"name"]!;
        Description = line[(gstr)"desc"] ?? string.Empty;
        var tags = line.Find("tags");
        if (tags != null)
            Tags = tags.GetInfos().ToList();

        UnlockAble = new UnlockCondition(line);
    }
    /// <summary>
    /// 图片所在ZIP
    /// </summary>
    public string Zip { get; set; } = string.Empty;
    /// <summary>
    /// 图片所在位置
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// 图片类型
    /// </summary>
    public enum PhotoType
    {
        /// <summary>
        /// 默认类型
        /// </summary>
        ALL,
        /// <summary>
        /// 插图 
        /// </summary>
        Illustration,
        /// <summary>
        /// 小图 (表情包,头像等)
        /// </summary>
        Thumbnail
    }
    /// <summary>
    /// 图片类型
    /// </summary>
    public PhotoType Type { get; set; } = PhotoType.ALL;
    /// <summary>
    /// 图片名字
    /// </summary>
    public string Name { get; set; } = string.Empty;
    private string? transname = null;
    /// <summary>
    /// 图片名字 (翻译)
    /// </summary>
    public string TranslateName
    {
        get
        {
            if (transname == null)
            {
                transname = LocalizeCore.Translate(Name);
            }
            return transname;
        }
    }
    /// <summary>
    /// 标签
    /// </summary>
    public List<string> Tags { get; set; } = new List<string>();
    private List<string>? tagstrans = null;
    /// <summary>
    /// 标签 (翻译)
    /// </summary>
    public List<string> TagsTrans
    {
        get
        {
            if (tagstrans == null)
            {
                tagstrans = Tags.Select(x => LocalizeCore.Translate(x)).ToList();
            }
            return tagstrans;
        }
    }
    /// <summary>
    /// 描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 解锁条件
    /// </summary>
    public class UnlockCondition
    {
        public UnlockCondition() { }

        public UnlockCondition(Line line)
        {
            var sub = line.Find("llockstring");
            if (sub != null)
                LockString = sub.Info;
            sub = line.Find("llock");
            if (sub != null)
                Lock = sub.GetBoolean();
            sub = line.Find("lnone");
            if (sub != null)
                None = sub.GetBoolean();
            sub = line.Find("lsellprice");
            if (sub != null)
                SellPrice = sub.GetInteger();
            sub = line.Find("lsellboth");
            if (sub != null)
                SellBoth = sub.GetBoolean();
            sub = line.Find("llevel");
            if (sub != null)
                Level = sub.GetInteger();
            sub = line.Find("llevelmax");
            if (sub != null)
                LevelMax = sub.GetInteger();
            sub = line.Find("lmoney");
            if (sub != null)
                Money = sub.GetInteger();
            sub = line.Find("llikability");
            if (sub != null)
                Likability = sub.GetInteger();
            sub = line.Find("lfeeling");
            if (sub != null)
                Feeling = sub.GetInteger();
            sub = line.Find("ldate");
            if (sub != null)
            {
                var dt = sub.Info.Split('/', '-');
                try
                {
                    Date = new DateOnly(DateTime.Now.Year, int.Parse(dt[0]), int.Parse(dt[1]));
                }
                catch
                {
                    Date = new DateOnly(DateTime.Now.Year, 1, 1);
                }
            }

            sub = line.Find("ltime");
            if (sub != null)
                Time = TimeOnly.Parse(sub.Info);
            sub = line.Find("ldateoffset");
            if (sub != null)
                DateOffset = sub.GetInteger();
            sub = line.Find("ltimeoffset");
            if (sub != null)
                TimeOffset = sub.GetInteger();
            sub = line.Find("lholiday");
            if (sub != null)
                Holiday = Enum.Parse<HolidayType>(sub.Info);

            foreach (var sub2 in line.Subs.FindAll(x => x.Name.StartsWith("ls_")))
            {
                StatCheck.Add((sub2.Name.Substring(3), sub2.GetInteger()));
            }
        }


        /// <summary>
        /// 解锁条件 (仅程序锁定显示)
        /// </summary>
        public string LockString { get; set; } = "由程序锁定";
        /// <summary>
        /// 是否强制锁定不可解锁, 仅限于程序手动解锁
        /// </summary>
        public bool Lock { get; set; } = false;
        /// <summary>
        /// 是否不需要任何条件直接解锁
        /// </summary>
        public bool None { get; set; } = false;
        /// <summary>
        /// 可花钱解锁
        /// </summary>
        public int SellPrice { get; set; } = -1;
        /// <summary>
        /// 是否要满足条件后才能花钱解锁
        /// </summary>
        public bool SellBoth { get; set; } = false;
        /// <summary>
        /// 判断统计内容条件
        /// </summary>
        public List<(string, int)> StatCheck { get; set; } = new List<(string, int)>();
        /// <summary>
        /// 判断是否满足解锁条件 (不包括花钱)
        /// </summary>
        /// <param name="save">游戏存档</param>
        /// <returns>是否满足解锁条件</returns>
        public bool Check(GameSave_v2 save)
        {
            if (None)
            {
                return true;
            }
            if (Lock)
            {
                return false;
            }

            //先判断基础的           
            if (LevelMax > save.GameSave.LevelMax)
                return false;
            if (save.GameSave.LevelMax != 0 && Level > save.GameSave.Level)
                return false;
            if (Money > save.GameSave.Money)
                return false;
            if (Likability > save.GameSave.Likability)
                return false;
            if (Feeling > save.GameSave.Feeling)
                return false;
            DateTime now = DateTime.Now;
            if (Date != null)
            {
                var date = new DateTime(now.Year, Date.Value.Month, Date.Value.Day);
                if (!CheckDate(date)) return false;
            }
            if (Time != null)
            {
                var time = new DateTime(now.Year, now.Month, now.Day, Time.Value.Hour, Time.Value.Minute, Time.Value.Second);
                if (time > now || time.AddMinutes(TimeOffset) < now)
                {
                    return false;
                }
            }
            if (!GetHolidayCheck(Holiday, DateOffset, save))
            {
                return false;
            }
            //统计数据检查
            foreach (var (stat, value) in StatCheck)
            {
                var statvalue = save.Statistics!.GetInt(stat, -1);
                if (statvalue < value)
                    return false;
            }
            return true;
        }

        public static bool GetHolidayCheck(HolidayType holiday, int dateOffset, GameSave_v2 save)
        {
            DateTime now = DateTime.Now;
            switch (holiday)
            {
                case HolidayType.Mid_Autumn_Festival:
                    if (CheckDate(GetLunarDate(8, 15), dateOffset))
                        return true;
                    break;
                case HolidayType.Dragon_Boat_Festival:
                    if (CheckDate(GetLunarDate(5, 5), dateOffset))
                        return true;
                    break;
                case HolidayType.New_Years_Day:
                    if (CheckDate(new DateTime(now.Year, 1, 1), dateOffset))
                        return true;
                    break;
                case HolidayType.Spring_Festival:
                    if (CheckDate(GetLunarDate(1, 1), dateOffset))
                        return true;
                    break;
                case HolidayType.Christmas:
                    if (CheckDate(new DateTime(now.Year, 12, 25), dateOffset))
                        return true;
                    break;
                case HolidayType.Qixi_Festival:
                    if (CheckDate(GetLunarDate(7, 7), dateOffset))
                        return true;
                    break;
                case HolidayType.Player_Birthday: //玩家生日
                    var bdt = save.GetDateTime("HostBDay");
                    if (now.Month == bdt.Month && now.Day == bdt.Day)
                        return true;
                    break;
                case HolidayType.None:
                    return true;
            }
            return false;
        }

        public string CheckReason(GameSave_v2 gamesave)
        {
            if (None) return string.Empty;
            if (Lock)
            {
                return LocalizeCore.Translate(LockString);
            }
            StringBuilder sb = new StringBuilder();

            //if (SellPrice > 0)
            //    if (SellBoth)
            //        sb.AppendLine("花费${0} 并 满足以下条件:".Translate(SellPrice));
            //    else
            //        sb.AppendLine("花费${0} 或 满足以下条件:".Translate(SellPrice));

            //基础条件

            if (LevelMax > 0)
                if (gamesave.GameSave.LevelMax == 0)//玩家不知道LevelMax, 用通俗易懂的方式解释下
                    sb.AppendLine("等级要求: {0}".Translate(1000 + (LevelMax - 1) * 100));
                else
                {
                    sb.AppendLine("等级突破要求: {0}".Translate(LevelMax));
                    if (Level > 0)
                        sb.AppendLine("等级要求: {0}".Translate(Level));
                }

            else if (Level > 0)
                sb.AppendLine("等级要求: {0}".Translate(Level));
            if (Money > 0)
                sb.AppendLine("金钱要求: ${0}".Translate(Money));
            if (Likability > 0)
                sb.AppendLine("好感度要求: {0}".Translate(Likability));
            if (Feeling > 0)
                sb.AppendLine("心情要求: {0}".Translate(Feeling));
            if (Date != null)
                sb.AppendLine("解锁日期: {0}".Translate(Date.Value.ToString("MM-dd")));
            if (Time != null)
                sb.AppendLine("解锁时间: {0}".Translate(Time.Value.ToString("HH:mm")));
            if (Holiday != HolidayType.None)
                sb.AppendLine("解锁节日: {0}".Translate(Holiday.ToString().Translate()));

            //统计数据
            foreach (var (stat, value) in StatCheck)
            {
                sb.AppendLine("{0}要求: {1}".Translate(
                   (stat.StartsWith("stat_") ? stat.Substring(5) : stat)
                    .Translate(), value));
            }

            return sb.ToString().Trim('\n', '\r');
        }
        /// <summary>
        /// 需求等级
        /// </summary>
        public int Level { get; set; } = 0;
        /// <summary>
        /// 需求突破次数
        /// </summary>
        public int LevelMax { get; set; } = 0;
        /// <summary>
        /// 需求金钱(数量/并非消耗)
        /// </summary>
        public int Money { get; set; } = int.MinValue;
        /// <summary>
        /// 需求好感度
        /// </summary>
        public int Likability { get; set; } = 0;
        /// <summary>
        /// 需求心情
        /// </summary>
        public int Feeling { get; set; } = 0;
        /// <summary>
        /// 解锁需求日期
        /// </summary>
        public DateOnly? Date { get; set; } = null;
        /// <summary>
        /// 解锁需求时间
        /// </summary>
        public TimeOnly? Time { get; set; } = null;
        /// <summary>
        /// 日期偏移容错(天)
        /// </summary>
        public int DateOffset { get; set; } = 2;
        /// <summary>
        /// 时间偏移容错(分钟)
        /// </summary>
        public int TimeOffset { get; set; } = 60;
        /// <summary>
        /// 节假日解锁
        /// </summary>
        public enum HolidayType
        {
            /// <summary>
            /// 不启用
            /// </summary>
            None,
            /// <summary>
            /// 中秋
            /// </summary>
            Mid_Autumn_Festival,
            /// <summary>
            /// 端午
            /// </summary>
            Dragon_Boat_Festival,
            /// <summary>
            /// 新年
            /// </summary>
            New_Years_Day,
            /// <summary>
            /// 春节
            /// </summary>
            Spring_Festival,
            /// <summary>
            /// 圣诞
            /// </summary>
            Christmas,
            /// <summary>
            /// 生日(玩家)
            /// </summary>
            Player_Birthday,
            /// <summary>
            /// 七夕
            /// </summary>
            Qixi_Festival
        }
        /// <summary>
        /// 节假日限定
        /// </summary>
        public HolidayType Holiday { get; set; } = HolidayType.None;

        public bool CheckDate(DateTime date) => CheckDate(date, DateOffset);
        /// <summary>
        /// 检查日期是否符合
        /// </summary>
        public static bool CheckDate(DateTime date, int dateOffset)
        {
            var now = DateTime.Now;
            return date < now && date.AddDays(dateOffset) > now;
        }
        /// <summary>
        /// 检查农历日期偏差
        /// </summary>
        public static DateTime GetLunarDate(int month, int day)
        {
            ChineseLunisolarCalendar lunarCalendar = new ChineseLunisolarCalendar();
            DateTime lunarDate = lunarCalendar.ToDateTime(DateTime.Now.Year, month, day, 0, 0, 0, 0);
            return lunarDate;
        }
    }
    /// <summary>
    /// 解锁条件
    /// </summary>
    public UnlockCondition UnlockAble { get; set; } = new UnlockCondition();

    /// <summary>
    /// 玩家数据
    /// </summary>
    public class Info
    {
        private ISub sub;
        public Info(ISub sub) { this.sub = sub; }
        public DateTime UnlockTime
        {
            get => sub.Infos[(gdat)"time"];
            set => sub.Infos[(gdat)"time"] = value;
        }
        public bool Star
        {
            get => sub.Infos[(gbol)"star"];
            set => sub.Infos[(gbol)"star"] = value;
        }
    }
    /// <summary>
    /// 玩家数据
    /// </summary>
    public Info? PlayerInfo { get; set; } = null;
    /// <summary>
    /// 是否收藏
    /// </summary>
    public bool IsStar
    {
        get => PlayerInfo?.Star ?? false;
        set { if (PlayerInfo != null) PlayerInfo.Star = value; }
    }
    /// <summary>
    /// 是否解锁
    /// </summary>
    public bool IsUnlock => PlayerInfo != null;
    /// <summary>
    /// 解锁这张图片
    /// </summary>
    public void Unlock(IMainWindow imw)
    {
        ISub sub = imw.GameSavesData["photo"][Name];
        PlayerInfo = new Info(sub);
        PlayerInfo.UnlockTime = DateTime.Now;
    }
    public void LoadUserInfo(IMainWindow imw)
    {
        if (imw.GameSavesData["photo"].Contains(Name))
        {
            PlayerInfo = new Info(imw.GameSavesData["photo"][Name]);
        }
        else
            PlayerInfo = null;
    }

    /// <summary>
    /// 创建缩略图 (以最小的为准)
    /// </summary>   
    /// <param name="originalImage">原图</param>
    /// <param name="width">长度</param>
    /// <param name="height">高度</param>
    /// <returns></returns>
    public static BitmapSource ConvertToThumbnail(BitmapImage originalImage, int width, int height)
    {
        // 创建一个 RenderTargetBitmap
        if (originalImage.Width < width && originalImage.Height < height
            || width == 0
            || height == 0)
        {
            return originalImage;
        }
        // 计算缩放比例
        double scaleX = (double)width / originalImage.PixelWidth;
        double scaleY = (double)height / originalImage.PixelHeight;
        double scale = Math.Min(scaleX, scaleY); // 选择较小的比例以保持纵横比

        // 计算缩放后的尺寸
        int scaledWidth = (int)(originalImage.PixelWidth * scale);
        int scaledHeight = (int)(originalImage.PixelHeight * scale);

        RenderTargetBitmap renderBitmap = new RenderTargetBitmap(scaledWidth, scaledHeight, 96d, 96d, PixelFormats.Pbgra32);
        DrawingVisual visual = new DrawingVisual();

        using (DrawingContext drawingContext = visual.RenderOpen())
        {
            // 绘制图像
            drawingContext.DrawImage(originalImage, new Rect(0, 0, scaledWidth, scaledHeight));
        }

        renderBitmap.Render(visual);
        return renderBitmap;
    }
    /// <summary>
    /// 创建灰度图 (未解锁)
    /// </summary>
    /// <param name="originalImage">原图</param>
    /// <returns></returns>
    public static BitmapSource ConvertToGrayScale(BitmapSource originalImage)
    {
        // 创建 WriteableBitmap
        WriteableBitmap writeableBitmap = new WriteableBitmap(originalImage);
        int width = writeableBitmap.PixelWidth;
        int height = writeableBitmap.PixelHeight;

        // 获取像素数据
        int[] pixels = new int[width * height];
        writeableBitmap.CopyPixels(pixels, width * 4, 0);

        // 转换为灰度
        for (int i = 0; i < pixels.Length; i++)
        {
            // 获取 ARGB 颜色
            byte a = (byte)((pixels[i] >> 24) & 0xff); // Alpha
            byte r = (byte)((pixels[i] >> 16) & 0xff); // Red
            byte g = (byte)((pixels[i] >> 8) & 0xff);  // Green
            byte b = (byte)(pixels[i] & 0xff);         // Blue

            // 计算灰度值
            byte gray = (byte)((r + g + b) / 3); // 可以使用其他公式来计算灰度

            // 设置新的灰度像素值
            pixels[i] = (a << 24) | (gray << 16) | (gray << 8) | gray; // ARGB
        }

        // 创建新的 WriteableBitmap
        WriteableBitmap grayBitmap = new WriteableBitmap(width, height, writeableBitmap.DpiX, writeableBitmap.DpiY, PixelFormats.Pbgra32, null);
        grayBitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);

        return grayBitmap;
    }
    /// <summary>
    /// 解析图片所属压缩包路径
    /// </summary>
    public string? ResolveZipPath(IMainWindow imw) =>
        imw.FileSources.FindSource(Zip + ".zlps") ?? imw.FileSources.FindSource(Zip + ".zip");

    /// <summary>
    /// 直接按目标最大宽高解码缩略图（避免整图全分辨率解码与 RenderTargetBitmap 重绘），返回已 Freeze 的跨线程 BitmapSource
    /// </summary>
    public static BitmapSource DecodeThumbnail(byte[] imageBytes, int maxWidth, int maxHeight, bool grayScale = false)
    {
        using var stream = new MemoryStream(imageBytes, writable: false);
        int decodeWidth = 0;
        int decodeHeight = 0;
        try
        {
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            int pw = frame.PixelWidth;
            int ph = frame.PixelHeight;
            if (pw > maxWidth || ph > maxHeight)
            {
                if ((double)maxWidth / pw <= (double)maxHeight / ph)
                    decodeWidth = maxWidth;
                else
                    decodeHeight = maxHeight;
            }
        }
        catch
        {
            decodeWidth = maxWidth;
        }

        stream.Position = 0;
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.StreamSource = stream;
        if (decodeWidth > 0) bitmap.DecodePixelWidth = decodeWidth;
        else if (decodeHeight > 0) bitmap.DecodePixelHeight = decodeHeight;
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        bitmap.EndInit();
        bitmap.Freeze();

        return grayScale ? ConvertToGrayScaleFast(bitmap) : bitmap;
    }

    /// <summary>
    /// 在后台线程安全地将图像转换为灰度图（保留 Alpha 透明通道，返回已 Freeze 的 BitmapSource）
    /// </summary>
    public static BitmapSource ConvertToGrayScaleFast(BitmapSource originalImage)
    {
        BitmapSource source = originalImage.Format == PixelFormats.Bgra32 || originalImage.Format == PixelFormats.Pbgra32
            ? originalImage
            : new FormatConvertedBitmap(originalImage, PixelFormats.Pbgra32, null, 0);
        int width = source.PixelWidth;
        int height = source.PixelHeight;
        int stride = width * 4;
        byte[] pixels = new byte[stride * height];
        source.CopyPixels(pixels, stride, 0);

        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte gray = (byte)((pixels[i] + pixels[i + 1] + pixels[i + 2]) / 3);
            pixels[i] = gray;
            pixels[i + 1] = gray;
            pixels[i + 2] = gray;
        }

        var grayBitmap = BitmapSource.Create(width, height, source.DpiX, source.DpiY, source.Format, null, pixels, stride);
        grayBitmap.Freeze();
        return grayBitmap;
    }

    /// <summary>
    /// 获得当前图片图片
    /// </summary>
    public BitmapImage GetImage(IMainWindow imw) =>
        LoadImage(imw) ?? ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/img/error.png");


    /// <summary>
    /// 获得当前图片图片 若无图片则返回null
    /// </summary>
    public BitmapImage? LoadImage(IMainWindow imw)
    {
        string? zippath = imw.FileSources.FindSource(Zip + ".zlps")
            ?? imw.FileSources.FindSource(Zip + ".zip");
        if (zippath == null) return null;
        using var archive = ZipFile.OpenRead(zippath);
        var entry = archive.GetEntry(Path);
        if (entry == null) return null;
        using var stream = entry.Open();
        using var memoryStream = new MemoryStream();
        stream.CopyTo(memoryStream);
        memoryStream.Position = 0;
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.StreamSource = memoryStream;
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
    /// <summary>
    /// 获取适用于GIF的图片
    /// </summary>
    public BitmapImage GetGifImage(IMainWindow imw)
    {   //不要看 GIF图片和普通图片读取代码差不多, 实际上一旦回收了MemoryStream, GIF图片控件加载就会出问题
        //但是这个方法不回收MemoryStream, 占用内存更多, 为了节省内存, 普通图片用GetImage, GIF图片用这个

        // 解压zip
        string? zippath = imw.FileSources.FindSource(Zip + ".zlps");
        if (zippath == null)
        {
            zippath = imw.FileSources.FindSource(Zip + ".zip");
        }
        if (zippath == null)
        {
            return ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/img/error.png");
        }

        using (ZipArchive archive = ZipFile.OpenRead(zippath))
        {
            // 找到指定的文件
            ZipArchiveEntry? entry = archive.GetEntry(Path);
            if (entry != null)
            {
                using (Stream stream = entry.Open())
                {
                    // 创建一个新的 MemoryStream
                    var memstr = new MemoryStream();
                    stream.CopyTo(memstr); // 将流内容复制到 MemoryStream

                    // 创建 BitmapImage
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad; // 立即加载
                    bitmap.StreamSource = memstr; // 设置流源
                    bitmap.EndInit();
                    bitmap.Freeze(); // 使 BitmapImage 可以在不同线程中使用

                    return bitmap; // 返回 BitmapImage
                }
            }
            else
            {
                return ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/img/error.png");
            }
        }
    }



    /// <summary>
    /// 保存到文件夹时自动转换
    /// </summary>
    /// <param name="savedir">文件夹</param>
    public string FilePath(string savedir) => savedir + '\\' + FilePath();
    /// <summary>
    /// 保存到文件夹时自动转换
    /// </summary>
    public string FilePath()
    {
        var filepath = TranslateName;
        // 不允许的符号列表
        char[] illegalChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
        foreach (char c in illegalChars)
        {
            filepath = filepath.Replace(c.ToString(), "");
        }
        return filepath.Replace(' ', '_') + '.' + Path.Split('.').Last();
    }
    /// <summary>
    /// 图片另存为文件
    /// </summary>
    public void SaveAs(IMainWindow imw, string filepath)
    {
        //解压zip
        string? zippath = imw.FileSources.FindSource(Zip + ".zlps");
        if (zippath == null)
        {
            zippath = imw.FileSources.FindSource(Zip + ".zip");
        }
        if (zippath == null)
        {
            return;
        }
        using (ZipArchive archive = ZipFile.OpenRead(zippath))
        {
            // 找到指定的文件
            ZipArchiveEntry? entry = archive.GetEntry(Path);
            if (entry != null)
            {
                // 打开源文件流
                using (Stream sourceStream = entry.Open())
                {
                    // 创建目标文件流
                    using (FileStream destinationStream = new FileStream(filepath, FileMode.Create, FileAccess.Write))
                    {
                        // 将源文件流复制到目标文件流
                        sourceStream.CopyTo(destinationStream);
                    }
                }
            }
            else
            {
                return;
            }
        }
    }
    /// <summary>
    /// 复制图片到剪贴板
    /// </summary>
    public bool CopyImageToClipboard(IMainWindow imw)
    {
        // 解压zip
        string? zippath = imw.FileSources.FindSource(Zip + ".zlps");
        if (zippath == null)
        {
            zippath = imw.FileSources.FindSource(Zip + ".zip");
        }
        if (zippath == null)
        {
            return false;
        }
        //先看看缓存里面有没有        
        if (!Directory.Exists(System.IO.Path.Combine(GraphCore.CachePath, "photo")))
        {
            Directory.CreateDirectory(System.IO.Path.Combine(GraphCore.CachePath, "photo"));
        }
        string filepath = System.IO.Path.Combine(GraphCore.CachePath, "photo", $"pic_{Zip}_{Sub.GetHashCode(Path):x}.png");
        if (!File.Exists(filepath))
        {
            using (ZipArchive archive = ZipFile.OpenRead(zippath))
            {
                // 找到指定的文件
                ZipArchiveEntry? entry = archive.GetEntry(Path);
                if (entry != null)
                {
                    // 打开源文件流
                    using (Stream sourceStream = entry.Open())
                    {
                        // 创建目标文件流
                        using (FileStream destinationStream = new FileStream(filepath, FileMode.Create, FileAccess.Write))
                        {
                            // 将源文件流复制到目标文件流
                            sourceStream.CopyTo(destinationStream);
                        }
                    }
                }
                else
                {
                    return false;
                }
            }
        }

        // 创建一个 DataObject 并将文件路径添加到 DataObject 中
        DataObject dataObject = new DataObject();
        dataObject.SetFileDropList(new System.Collections.Specialized.StringCollection { filepath });

        // 将 DataObject 设置为剪贴板内容
        Clipboard.SetDataObject(dataObject);

        return true;
    }
}

