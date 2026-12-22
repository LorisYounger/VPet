//跨平台: 原文复制自 VPet-Simulator.Windows.Interface/Mod/Item.cs; BitmapImage 换成 Avalonia 的 Bitmap,
//MessageBoxX 换成 Shell 里的同名类, NotifyPropertyChangedBase 换成本程序集里的同名类
using Avalonia.Media.Imaging;
using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Localization;
using System;
using System.Collections.Generic;
using VPet_Simulator.Core;
using VPet_Simulator.Core.MutiPlatform.Display.Shell;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 物品的跨平台半
/// </summary>
/// 基类子句只能写在这一半: 共享的那半不知道基类是谁.
///
/// 留在这里的还有创建器与使用处理器(签名里有 IMainWindow)和位图相关的东西.
public partial class Item : NotifyPropertyChangedBase
{
    /// <summary>
    /// 获取物品类型的顶层主分类 (如 Food_Meal -> Food, TravelPet_Furniture -> TravelPet)
    /// </summary>
    public static string GetMainType(string itemType)
    {
        int idx = itemType.IndexOf('_');
        return idx > 0 ? itemType[..idx] : itemType;
    }

    /// <summary>
    /// 判断物品是否属于指定分类
    /// </summary>
    public bool IsType(string category)
        => ItemType == category || (category.IndexOf('_') < 0 && GetMainType(ItemType) == category);

    /// <summary>
    /// 创建物品方法
    /// </summary>
    /// <param name="data">物品数据</param>
    /// <returns>物品</returns>
    public static Item? CreateItem(IMainWindow imw, ILine data)
    {
        string itemType = data[(gstr)"itemtype"] ?? "";
        if (Creators.TryGetValue(itemType, out var creator)
            || (itemType.IndexOf('_') > 0 && Creators.TryGetValue(GetMainType(itemType), out creator)))
        {
            return creator(imw, data);
        }
        return LPSConvert.DeserializeObject<Item>(data);
    }

    /// <summary>
    /// 创建物品方法集合, 在这里添加自定义物品类型的创建方法 在LoadPlugin之后,GameLoaded之前. 请不要添加阻塞内容
    /// </summary>
    public static Dictionary<string, Func<IMainWindow, ILine, Item?>> Creators = new()
    {
        { "Food", (_,line) => { return LPSConvert.DeserializeObject<Food>(line); } },
    };

    /// <summary>
    /// 对应类型物品的使用方法 (物品/是否使用完成)
    /// </summary>
    public static Dictionary<string, List<Func<IMainWindow, Item, bool>>> UseAction = new();

    /// <summary>
    /// 使用该物品
    /// </summary>
    public virtual void Use(IMainWindow imw)
    {
        bool hasHandler = false;
        if (UseAction.TryGetValue(ItemType, out var actions))
        {
            hasHandler = true;
            foreach (var action in actions)
            {
                if (action(imw, this))
                    return;
            }
        }
        string mainType = GetMainType(ItemType);
        if (mainType != ItemType && UseAction.TryGetValue(mainType, out var mainActions))
        {
            hasHandler = true;
            foreach (var action in mainActions)
            {
                if (action(imw, this))
                    return;
            }
        }
        if (hasHandler)
            return;
        MessageBoxX.Show("物品 {0} 使用失败".Translate(TranslateName), "该物品无法使用".Translate());
    }

    /// <summary>
    /// 消耗该物品, 如果物品数量小于等于0时则销毁物品(从背包中移除) (不会主动调用)
    /// </summary>
    /// <param name="count">消耗数量</param>
    public virtual void Consume(IMainWindow imw, int count = 1)
    {
        Count -= count;
        if (Count <= 0)
        {
            //销毁物品
            imw.Items.Remove(this);
        }
    }

    /// <summary>
    /// 显示的图片 (图片默认在 {itemtypes}/{itemname}.png )
    /// </summary>
    public virtual Bitmap ImageSource { get; set; } = null!;

    /// <summary>
    /// 图片名: 存档里的 "/null" 视作未指定
    /// </summary>
    protected string ImageName
        => string.Equals(Image, "/null", StringComparison.Ordinal) ? Name : (Image ?? Name);

    /// <summary>
    /// 图片的文件路径
    /// </summary>
    /// 跨平台: WPF 的 BitmapImage 自带 UriSource, Avalonia 的 Bitmap 没有, 统一契约要给 MOD 图片路径, 所以单独记一份
    public string? ImagePath { get; protected set; }

    /// <summary>
    /// 加载物品图片
    /// </summary>
    public virtual void LoadSource(IMainWindow imw)
    {
        string name = ImageName;
        string key = ItemType + "_" + name;
        if (imw.ImageSources.FindSource(key) == null)
        {
            string mainType = GetMainType(ItemType);
            if (mainType != ItemType)
                key = mainType + "_" + name;
        }
        ImageSource = imw.ImageSources.FindImage(key, "food");
        ImagePath = imw.ImageSources.FindSource(key) ?? imw.ImageSources.FindSource("food");
    }

}
