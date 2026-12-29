using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;
using static VPet_Simulator.Windows.Interface.ScheduleTask;

namespace VPet_Simulator.Windows;

public partial class MainWindow
{//主窗口部分数据


    /// <summary>
    /// 版本号
    /// </summary>
    public int version { get; } = 11088;
    /// <summary>
    /// 版本号
    /// </summary>
    public string Version => $"{version / 10000}.{version % 10000 / 100}.{version % 100:00}";
    /// <summary>
    /// SteamID
    /// </summary>
    public ulong SteamID => IsSteamUser ? SteamClient.SteamId.Value : 0;
    /// <summary>
    /// SteamIDAccountId
    /// </summary>
    public uint SteamAuthorID => IsSteamUser ? SteamClient.SteamId.AccountId : 0;
    /// <summary>
    /// 当前 Steam AppId（正式版 1920960，Demo 2293870，未连接 Steam 为 0）
    /// </summary>
    public uint SteamAppId => IsSteamUser ? SteamClient.AppId.Value : 0;
    public List<LowText> LowFoodText { get; set; } = new List<LowText>();

    public List<LowText> LowDrinkText { get; set; } = new List<LowText>();

    public List<SelectText> SelectTexts { get; set; } = new List<SelectText>();

    public List<ClickText> ClickTexts { get; set; } = new List<ClickText>();
    /// <summary>
    /// 所有食物
    /// </summary>
    public List<Food> Foods { get; } = new List<Food>();
    public List<Photo> Photos { get; } = new List<Photo>();

    private GameSave_v2 gameSavesData = new GameSave_v2("VPET");
    public GameSave_v2 GameSavesData
    {
        get => gameSavesData;
        set
        {
            var previous = gameSavesData.Statistics;
            if (IsSteamUser)
                previous.StatisticChanged -= Statistics_StatisticChanged;
            gameSavesData = value;
            if (IsSteamUser)
            {
                gameSavesData.Statistics.StatisticChanged -= Statistics_StatisticChanged;
                gameSavesData.Statistics.StatisticChanged += Statistics_StatisticChanged;
            }
            foreach (var host in UnifiedHosts)
                host.OnSaveChanged(previous);
        }
    }

    // 每个窗口单独保存物品和照片视图，使用物品或解锁照片时作用于该窗口。
    internal readonly System.Runtime.CompilerServices.ConditionalWeakTable<Item, VPet_Simulator.Unified.Interface.IItemInfo> UnifiedItems = new();
    internal readonly System.Runtime.CompilerServices.ConditionalWeakTable<Photo, VPet_Simulator.Unified.Interface.IPhotoInfo> UnifiedPhotos = new();
    public List<Buff.Effect> BuffEffects { get; set; } = new List<Buff.Effect>();
    public static readonly string ModPath = ExtensionValue.BaseDirectory + @"\mod";
    public bool IsSteamUser { get; }
    public LPS_D Args { get; }
    public string PrefixSave { get; } = "";
    private string? prefixsavetrans = null;
    public string PrefixSaveTrans
    {
        get
        {
            if (prefixsavetrans == null)
            {
                if (PrefixSave == "")
                    prefixsavetrans = "";
                else
                    prefixsavetrans = '-' + PrefixSave.TrimStart('-').Translate();
            }
            return prefixsavetrans;
        }
    }
    internal Setting Set { get; set; } = null!;
    ISetting IMainWindow.Set => Set;

    public List<PetLoader> Pets { get; set; } = new List<PetLoader>();
    internal List<CoreMOD> CoreMODs = new List<CoreMOD>();
    public GameCore Core { get; set; } = new GameCore();
    public List<Window> Windows { get; set; } = new List<Window>();
    public Main Main { get; set; } = null!;
    public Buff Buff { get; set; } = null!;
    public UIElement? TalkBox;
    public winGameSetting? winSetting { get; set; }
    public winBetterBuy? winBetterBuy { get; set; }
    public winGallery? winGallery { get; set; }
    public winInventory? winInventory { get; set; }

    public winWorkMenu? winWorkMenu { get; set; }
    //public ChatGPTClient CGPTClient;
    public ImageResources ImageSources { get; set; } = new ImageResources();
    public Resources FileSources { get; set; } = new Resources();
    /// <summary>
    /// 动态资源, 用于给插件MOD存储共享的数据
    /// </summary>
    public Dictionary<string, object> DynamicResources { get; set; } = new Dictionary<string, object>();

    /// <summary>
    /// 所有三方插件
    /// </summary>
    public List<MainPlugin> Plugins { get; } = new List<MainPlugin>();
    internal List<UnifiedPluginHost> UnifiedHosts { get; } = new();
    /// <summary>
    /// 所有字体(位置)
    /// </summary>
    public List<IFont> Fonts { get; } = new List<IFont>();
    /// <summary>
    /// 所有主题
    /// </summary>
    public List<Theme> Themes = new List<Theme>();
    /// <summary>
    /// 当前启用主题
    /// </summary>
    public Theme? Theme = null;

    /// <summary>
    /// 日程表
    /// </summary>
    public ScheduleTask ScheduleTask { get; set; } = null!;

    /// <summary>
    /// 物品栏 桌宠有的物品
    /// </summary>
    public List<Item> Items { get; set; } = new List<Item>();



    /// <summary>
    /// 所有可用套餐
    /// </summary>
    public List<PackageFull> SchedulePackage { get; set; } = new List<PackageFull>();

    /// <summary>
    /// 活动日志 不会保存
    /// </summary>
    public ObservableCollection<ActivityLog> ActivityLogs { get; set; } = new ActivityLogCollection();

    private sealed class ActivityLogCollection : ObservableCollection<ActivityLog>
    {
        protected override void InsertItem(int index, ActivityLog item)
        {
            // 日志允许丢失。并发写入或通知重入时跳过，不让游戏操作等待订阅者。
            if (Monitor.IsEntered(this) || !Monitor.TryEnter(this)) return;
            try
            {
                base.InsertItem(index, item);
            }
            finally
            {
                Monitor.Exit(this);
            }
        }
    }
}
