using LinePutScript.Dictionary;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using VPet_Simulator.Core;
using static VPet_Simulator.Windows.Interface.ScheduleTask;

namespace VPet_Simulator.Windows.Interface
{
    /// <summary>
    /// 游戏主窗体
    /// </summary>
    public interface IMainWindow
    {

        /// <summary>
        /// 存档前缀, 用于多开游戏, 为空时使用默认存档, 不为空时前缀的前缀一般为'-'
        /// </summary>
        string PrefixSave { get; }
        /// <summary>
        /// 启动参数
        /// </summary>
        LPS_D Args { get; }
        /// <summary>
        /// 是否为Steam用户
        /// </summary>
        bool IsSteamUser { get; }
        /// <summary>
        /// SteamID
        /// </summary>
        public ulong SteamID { get; }
        /// <summary>
        /// SteamAccountId
        /// </summary>
        public uint SteamAuthorID { get; }
        /// <summary>
        /// 当前 Steam AppId（正式版 1920960，Demo 2293870，未连接 Steam 为 0）
        /// </summary>
        public uint SteamAppId { get; }
        /// <summary>
        /// 游戏设置
        /// </summary>
        ISetting Set { get; }
        /// <summary>
        /// 宠物加载器列表
        /// </summary>
        List<PetLoader> Pets { get; }
        /// <summary>
        /// 所有可用聊天API
        /// </summary>
        List<ITalkAPI> TalkAPI { get; }
        /// <summary>
        /// 当前正在使用的TalkBox
        /// </summary>
        ITalkAPI? TalkBoxCurr { get; }
        /// <summary>
        /// 桌宠数据核心
        /// </summary>
        GameCore Core { get; }
        /// <summary>
        /// 桌宠主要部件
        /// </summary>
        Main Main { get; }
        /// <summary>
        /// 效果管理器。
        /// </summary>
        Buff Buff { get; }
        /// <summary>
        /// 版本号
        /// </summary>
        int version { get; }
        /// <summary>
        /// 版本号
        /// </summary>
        string Version { get; }
        /// <summary>
        /// 上次点击时间 (Tick)
        /// </summary>
        long lastclicktime { get; set; }
        /// <summary>
        /// 所有三方插件
        /// </summary>
        List<MainPlugin> Plugins { get; }
        /// <summary>
        /// 所有食物
        /// </summary>
        List<Food> Foods { get; }
        /// <summary>
        /// 预设的Buff效果. 方便其他事件/物品拉取
        /// </summary>
        List<Buff.Effect> BuffEffects { get; }
        /// <summary>
        /// 需要食物时会说的话
        /// </summary>
        List<LowText> LowFoodText { get; }
        /// <summary>
        /// 需要饮料时会说的话
        /// </summary>
        List<LowText> LowDrinkText { get; }
        /// <summary>
        /// 点击时会说的话
        /// </summary>
        List<ClickText> ClickTexts { get; }
        /// <summary>
        /// 选择说的话
        /// </summary>
        List<SelectText> SelectTexts { get; }
        /// <summary>
        /// 获得自动点击的文本
        /// </summary>
        /// <returns>说话内容</returns>
        ClickText? GetClickText();
        /// <summary>
        /// 按用途分组获取符合当前状态的说话文本
        /// </summary>
        /// <param name="group">用途: null 表示默认点击池；"*" 表示任意分组；</param>
        ClickText? GetClickText(string? group);
        /// <summary>
        /// 说出指定的 ClickText 并结算其数值与统计效果
        /// </summary>
        void SayClickText(ClickText text, bool useTalkBox = false);
        /// <summary>
        /// 所有照片
        /// </summary>
        List<Photo> Photos { get; }
        /// <summary>
        /// 图片资源
        /// </summary>
        ImageResources ImageSources { get; }
        /// <summary>
        /// 文件资源, 储存的为文件路径 : 可以给代码插件MOD用
        /// </summary>
        Resources FileSources { get; }
        /// <summary>
        /// 设置游戏缩放倍率
        /// </summary>
        /// <param name="zl">缩放倍率 范围0.1-10</param>
        void SetZoomLevel(double zl);
        /// <summary>
        /// 保存设置
        /// </summary>
        void Save();
        /// <summary>
        /// 加载DIY内容
        /// </summary>
        void LoadDIY();
        /// <summary>
        /// 显示设置页面
        /// </summary>
        /// <param name="page">设置页</param>
        void ShowSetting(int page = -1);
        /// <summary>
        /// 显示更好买页面
        /// </summary>
        /// <param name="type">食物类型</param>
        void ShowBetterBuy(Food.FoodType type);
        /// <summary>
        /// 显示照片图库
        /// </summary>
        void ShowGallery(string? search = null);
        /// <summary>
        /// 关闭桌宠
        /// </summary>
        void Close();
        /// <summary>
        /// 重启桌宠
        /// </summary>
        void Restart();
        /// <summary>
        /// 鼠标穿透
        /// </summary>
        bool MouseHitThrough { get; set; }

        /// <summary>
        /// 存档 Hash检查 是否通过
        /// </summary>
        bool HashCheck { get; }

        /// <summary>
        /// 获得当前系统音乐播放音量
        /// </summary>
        float AudioPlayingVolume();
        /// <summary>
        /// 关闭指示器,默认为true
        /// </summary>
        bool CloseConfirm { get; }
        /// <summary>
        /// 关闭该玩家的HashCheck检查
        /// 如果你的mod属于作弊mod/有作弊内容,请在作弊前调用这个方法
        /// </summary>
        void HashCheckOff();
        /// <summary>
        /// 游戏打开过的窗口, 会在退出时统一调用退出
        /// </summary>
        List<Window> Windows { get; set; }
        /// <summary>
        /// 游戏存档数据
        /// </summary>
        GameSave_v2 GameSavesData { get; }
        /// <summary>
        /// 主窗体 Grid
        /// </summary>
        Grid MGHost { get; }
        /// <summary>
        /// 主窗体 Pet Grid
        /// </summary>
        Grid PetGrid { get; }
        /// <summary>
        /// 当创建/加入新的多人联机窗口(访客表)时触发
        /// 如果你想写联机功能,请监听这个事件
        /// </summary>
        event Action<IMPWindows> MutiPlayerHandle;
        /// <summary>
        /// 当创建/加入新的多人联机窗口(访客表)时触发
        /// 用于给MOD定义自己的联机窗口时准备的, 一般联机功能不需要调用这个
        /// </summary>
        /// <param name="mp"></param>
        void MutiPlayerStart(IMPWindows mp);

        /// <summary>
        /// 显示吃东西(夹层)动画
        /// </summary>
        /// <param name="graphName">夹层动画名</param>
        /// <param name="imageSource">被夹在中间的图片</param>
        void DisplayFoodAnimation(string graphName, ImageSource imageSource);
        /// <summary>
        /// 使用/食用物品 (更新:不扣钱) (不包括显示动画)
        /// </summary>
        /// <param name="item">物品</param>
        void TakeItem(Food item);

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
        void ShowInputBox(string title, string text, string defaulttext, Action<string> ENDAction, bool AllowMutiLine = false, bool TextCenter = true, bool CanHide = false);
        /// <summary>
        /// UI线程调用位置
        /// </summary>
        Dispatcher Dispatcher { get; }
        /// <summary>
        /// 获取当前所有MOD信息
        /// </summary>
        IEnumerable<IModInfo> ModInfo { get; }
        /// <summary>
        /// 获取当前所有已启用的MOD信息
        /// </summary>
        IEnumerable<IModInfo> OnModInfo { get; }

        /// <summary>
        /// 所有MOD文件位置
        /// </summary>
        List<DirectoryInfo> MODPath { get; }
        /// <summary>
        /// 刷新工作收藏菜单并返回当前收藏列表。请在 UI 线程调用。
        /// </summary>
        List<GraphHelper.Work> RefreshWorkStarMenus();
        /// <summary>
        /// 日程表
        /// </summary>
        ScheduleTask ScheduleTask { get; }
        /// <summary>
        /// 所有可用套餐
        /// </summary>
        List<PackageFull> SchedulePackage { get; }
        /// <summary>
        /// 事件:吃东西
        /// </summary>
        event Action<Food> Event_TakeItem;

        /// <summary>
        /// 事件:新的一天
        /// </summary>
        event Action Event_NewDay;

        /// <summary>
        /// 动态资源, 用于给插件MOD存储共享的数据
        /// </summary>
        Dictionary<string, object> DynamicResources { get; }

        /// <summary>
        /// 获取当前 Steam 会话的十六进制 Web API 票证(仅用于LB相关服务验证)
        /// </summary>
        /// <param name="forceRefresh">为 true 时释放并重新申请票证</param>
        /// <returns>Web API 票证；失败或非 Steam 用户返回空字符串。</returns>
        Task<string> GenerateAuthKey(bool forceRefresh = false);

        /// <summary>
        /// 获取当前 Steam 账号的好友 SteamID64 列表；非 Steam 用户返回空集合
        /// </summary>
        IReadOnlyList<ulong> GetSteamFriendIds();

        /// <summary>
        /// 获取当前 Steam 好友的基本信息（SteamID64、昵称、是否正在运行本游戏）；非 Steam 用户返回空集合
        /// </summary>
        IReadOnlyList<(ulong SteamId, string Name, bool IsPlayingThisGame)> GetSteamFriends();

        /// <summary>
        /// 事件:购买或使用物品
        /// </summary>
        event Action<Food, int, string>? Event_TakeItemHandle;

        /// <summary>
        /// 呼叫事件 Event_TakeItemHandle
        /// </summary>
        /// <param name="item">物品</param>
        /// <param name="count">个数</param>
        /// <param name="from">来源</param>
        public void TakeItemHandle(Food item, int count, string from);

        /// <summary>
        /// 活动日志 不会保存
        /// </summary>
        public ObservableCollection<ActivityLog> ActivityLogs { get; }

        /// <summary>
        /// 物品栏 桌宠有的物品
        /// </summary>
        public List<Item> Items { get; }

        /// <summary>
        /// 添加物品到物品栏 (自动合并)
        /// </summary>
        /// <param name="item">物品</param>
        public void ItemsAdd(Item item);

        /// <summary>在物品栏选择物品及其数量。关闭窗口返回 null，确认后返回所选库存条目与对应数量。</summary>
        Dictionary<Item, int>? SelectInventoryItems(Window owner, string? category, bool multiple, Predicate<Item>? filter = null);
        /// <summary>
        /// 上次吃食物的时间
        /// </summary>
        public DateTime LastTakeItemTime { get; }
        /// <summary>
        /// 宠物当前活动
        /// </summary>
        public PetActivity Activity { get; }
        /// <summary>
        /// 添加效果
        /// </summary>
        /// <param name="sourcekey">效果来源的稳定标识,使用逗号添加多个效果</param>
        /// <param name="time">持续时间 (小时)</param>
        /// <param name="source">效果来源描述</param>
        public void AddEffect(string sourcekey, int time, string? source);
    }

    /// <summary>
    /// 场景句柄；UI 线程设置边距及释放，具体布局由本体实现。
    /// </summary>
    public interface IPetSceneAttachment : IDisposable
    {
        Thickness OriginalMargin { get; }
        void SetPadding(double value);
    }

}
