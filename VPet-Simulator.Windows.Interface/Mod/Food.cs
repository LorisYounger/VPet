using LinePutScript.Converter;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Imaging;
using VPet_Simulator.Core;
using static LinePutScript.Converter.LPSConvert;
using static VPet_Simulator.Windows.Interface.Photo.UnlockCondition;

namespace VPet_Simulator.Windows.Interface
{
    public class Food : Item, IFood
    {
        public override string ItemType => Type switch
        {
            FoodType.Meal => "Food_Meal",
            FoodType.Snack => "Food_Snack",
            FoodType.Drink => "Food_Drink",
            FoodType.Functional => "Food_Functional",
            FoodType.Drug => "Food_Drug",
            FoodType.Gift => "Food_Gift",
            _ => "Food_Other",
        };
        /// <summary>
        /// 食物类型
        /// </summary>
        public enum FoodType
        {
            /// <summary>
            /// 食物 (默认)
            /// </summary>
            Food,
            /// <summary>
            /// 收藏 (自定义)
            /// </summary>
            Star,
            /// <summary>
            /// 正餐
            /// </summary>
            Meal,
            /// <summary>
            /// 零食
            /// </summary>
            Snack,
            /// <summary>
            /// 饮料
            /// </summary>
            Drink,
            /// <summary>
            /// 功能性
            /// </summary>
            Functional,
            /// <summary>
            /// 药品
            /// </summary>
            Drug,
            /// <summary>
            /// 礼品
            /// </summary>
            Gift,
        }
        /// <summary>
        /// 食物类型
        /// </summary>
        [Line(type: ConvertType.ToEnum, ignoreCase: true)]
        public FoodType Type { get; set; } = FoodType.Food;

        [Line(ignoreCase: true)]
        public int Exp { get; set; }
        [Line(ignoreCase: true)]
        public double Strength { get; set; }
        [Line(ignoreCase: true)]
        public double StrengthFood { get; set; }
        [Line(ignoreCase: true)]
        public double StrengthDrink { get; set; }
        [Line(ignoreCase: true)]
        public double Feeling { get; set; }
        [Line(ignoreCase: true)]
        public double Health { get; set; }
        [Line(ignoreCase: true)]
        public double Likability { get; set; }

        [Line(ignoreCase: true, name: "lholiday")]
        public HolidayType Holiday { get; set; } = HolidayType.None;

        [Line(ignoreCase: true)]
        public string Buff { get; set; } = string.Empty;
        /// <summary>
        /// Buff 生效时间（现实小时）
        /// </summary>
        [Line(ignoreCase: true)]
        public int BuffTime { get; set; } = 0;
        /// <summary>
        /// 描述(ToBetterBuy)
        /// </summary>

        public override string Description
        {
            get
            {
                return outputdata + '\n' + Desc.Translate();
            }
        }

        public IDictionary<string, string> DescriptionValues
        {
            get
            {
                var dic = new Dictionary<string, double>()
                {
                    { LocalizeCore.Translate("经验值"), (double)Exp },
                    { LocalizeCore.Translate("饱腹度"), StrengthFood },
                    { LocalizeCore.Translate("口渴度"), StrengthDrink },
                    { LocalizeCore.Translate("体力"), Strength },
                    { LocalizeCore.Translate("心情"), Feeling },
                    { LocalizeCore.Translate("健康"), Health },
                    { LocalizeCore.Translate("好感度"), Likability },
                };
                var values = dic.Where(kv => kv.Value != 0)
                    .ToDictionary(kv => kv.Key, kv => $"{(kv.Value > 0 ? "+" : "")}{kv.Value.ToString("f2")}");
                if (!string.IsNullOrWhiteSpace(outputbuff))
                {
                    values.Add(LocalizeCore.Translate("效果"), outputbuff);
                    values.Add(LocalizeCore.Translate("持续"), BuffTime.ToString("f1") + 'h');
                }
                return values;
            }
        }


        /// <summary>
        /// 是否已收藏
        /// </summary>
        public override bool Star { get; set; }

        public bool? isoverload = null;
        /// <summary>
        /// 当前物品推荐价格
        /// </summary>
        public double RealPrice { get; private set; }
        /// <summary>
        /// 该食物是否超模
        /// </summary>
        public bool IsOverLoad()
        {
            if (isoverload == null)
            {
                isoverload = Price < (RealPrice - 10) * 0.7;// Price > (relp + 10) * 1.3;// || Price < (relp - 10) * 0.7;//30%容错
            }
            return isoverload.Value;
        }
        public void CalRealPrice(IMainWindow imw)
        {
            RealPrice = (Exp / 3 + Strength / 5 + StrengthDrink / 3 + StrengthFood / 2 + Feeling / 6) / 3 + Health + Likability * 10;
            List<string> bufflist = new List<string>();
            if (BuffTime > 0)
            {
                foreach (var key in Buff.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct())
                {
                    Buff.Effect? bf = imw.BuffEffects.Find(effect => effect.SourceKey == key);
                    if (bf != null)
                    {
                        RealPrice += bf.RealPrice * BuffTime;
                        bufflist.Add(bf.Name.Translate());
                    }
                }
            }
            outputbuff = string.Join(", ", bufflist);
            isoverload = Price < (RealPrice - 10) * 0.7;
        }
        /// <summary>
        /// 加载物品图片
        /// </summary>
        public void LoadImageSource(IMainWindow imw)
        {
            ImageSource = imw.ImageSources.FindImage("food_" + (Image ?? Name), "food");
            Star = imw.Set["betterbuy"]["star"].GetInfos().Contains(Name);
            LoadEatTimeSource(imw);
            CalRealPrice(imw);
        }
        public void LoadEatTimeSource(IMainWindow imw)
        {
            DateTime now = DateTime.Now;
            DateTime eattime = imw.GameSavesData["buytime"].GetDateTime(Name, now);
            if (eattime <= now)
            {
                if (Type == FoodType.Meal || Type == FoodType.Snack || Type == FoodType.Drink || Type == FoodType.Gift)// || Type == FoodType.Limit)
                    outputdata = "喜好度".Translate();
                else
                    outputdata = "有效度".Translate();
                outputdata += ":\t100%";
            }
            else
            {
                if (Type == FoodType.Meal || Type == FoodType.Snack || Type == FoodType.Drink || Type == FoodType.Gift)// || Type == FoodType.Limit)
                    outputdata = "喜好度".Translate();
                else
                    outputdata = "有效度".Translate();
                if (Type == FoodType.Gift)
                    outputdata += ":\t" + Math.Max(0.5, 1 - Math.Pow((eattime - now).TotalHours, 2) * 0.01).ToString("p0");
                else
                    outputdata += ":\t" + Math.Max(0.5, 1 - Math.Pow((eattime - now).TotalHours, 2) * 0.02).ToString("p0");
                outputdata += "\t\t" + "恢复".Translate() + ":\t" + (eattime).ToString("MM/dd HH");
            }
        }
        private string outputdata = "";
        private string outputbuff = "";
        /// <summary>
        /// 食用时显示的动画
        /// </summary>
        [Line(ignoreCase: true)]
        public string? Graph { get; set; } = null;
        /// <summary>
        /// 获取食用时显示的动画
        /// </summary>
        public string GetGraph()
        {
            if (string.IsNullOrEmpty(Graph))
                switch (Type)
                {
                    default:
                        return "eat";
                    case Food.FoodType.Drink:
                        return "drink";
                    case Food.FoodType.Gift:
                        return "gift";
                }
            else
                return Graph;
        }
        /// <summary>
        /// 克隆食物对象
        /// </summary>
        public Food Clone()
        {
            return (Food)MemberwiseClone();
        }
    }
}
