using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using Panuon.WPF.UI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Media;
using static VPet_Simulator.Core.GraphHelper;
using static VPet_Simulator.Core.GraphHelper.Work;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 日程表功能
/// </summary>
public class ScheduleTask : IDisposable
{
    public ObservableCollection<ScheduleItemBase> ScheduleItems { get; set; } = [];
    private IMainWindow mw;
    public int NowIndex { get; set; } = 0;
    private bool isOn;
    public bool IsOn
    {
        get => isOn;
        set
        {
            if (isOn == value) return;
            isOn = value;
            mw.Buff.IsScheduleOn = value;
        }
    }

    // 套餐变化时更新效果；日程开关和到期由 Buff 的活动范围及 EndTime 处理。
    private void RefreshCommissions()
    {
        var work = PackageWork?.IsActive() == true ? PackageWork : null;
        var study = PackageStudy?.IsActive() == true ? PackageStudy : null;

        var effects = new List<Buff.Effect>();
        if (work != null && work.Commissions != 0)
            effects.Add(new Buff.Effect
            {
                SourceKey = "schedule.commissions",
                Activity = PetActivity.ScheduleWork,
                Reward = 1 - work.Commissions,
                EndTime = work.EndTime,
                IsDebuff = work.Commissions > 0,
                Icon= "\uF2AC",
                Source = work.NameTrans,
                Name = "工作中介抽成".Translate(),
                Description = work.DescribeTrans
            });
        if (study != null && study.Commissions != 0)
            effects.Add(new Buff.Effect
            {
                SourceKey = "schedule.commissions",
                Activity = PetActivity.ScheduleStudy,
                Reward = 1 - study.Commissions,
                EndTime = study.EndTime,
                IsDebuff = study.Commissions > 0,
                Icon= "\uED3D",
                Source = study.NameTrans,
                Name = "培训机构学习效率".Translate(),
                Description = study.DescribeTrans
            });
        if (effects.Count == 0)
            mw.Buff.Remove("schedule.commissions");
        else
            mw.Buff.Update(effects);
    }
    /// <summary>
    /// 根据设置获取日程表
    /// </summary>
    public ScheduleTask(IMainWindow imw)
    {
        this.mw = imw;
        if (mw.GameSavesData.Data.ContainsLine("schedule"))
        {
            int i = 0;
            var schedule = mw.GameSavesData.Data["schedule"];
            while (schedule.Contains(i.ToString()))
            {
                var raw = schedule[(gstr)i.ToString()];
                i++;
                if (string.IsNullOrEmpty(raw))
                    continue;
                int sep = raw.LastIndexOf(',');
                if (sep <= 0 || !int.TryParse(raw.AsSpan(sep + 1), out int value))
                    continue;
                string name = raw.Substring(0, sep);
                if (name == "rest")
                {
                    ScheduleItems.Add(new RestScheduleItem(this, value));
                }
                else
                {
                    Work? work = mw.Core.Graph!.GraphConfig.Works.Find(w => w.Name == name);
                    if (work != null)
                    {
                        switch (work.Type)
                        {
                            case WorkType.Work:
                                ScheduleItems.Add(new WorkScheduleItem(this, work, value));
                                break;
                            case WorkType.Study:
                                ScheduleItems.Add(new StudyScheduleItem(this, work, value));
                                break;
                            case WorkType.Play:
                                ScheduleItems.Add(new PlayScheduleItem(this, work, value));
                                break;
                        }
                    }
                }
            }
            if (mw.GameSavesData.Data.ContainsLine("schedule_work"))
            {
                packageWork = LPSConvert.DeserializeObject<Package>(mw.GameSavesData.Data["schedule_work"]);
            }
            if (mw.GameSavesData.Data.ContainsLine("schedule_study"))
            {
                packageStudy = LPSConvert.DeserializeObject<Package>(mw.GameSavesData.Data["schedule_study"]);
            }
            NowIndex = schedule[(gint)"now"];
            isOn = schedule[(gbol)"ison"];
        }

        imw.Main.WorkTimer!.E_FinishWork += WorkTimer_E_FinishWork;
        imw.Buff.IsScheduleOn = IsOn;
        RefreshCommissions();
        RestTimer.Elapsed += RestTimer_Elapsed;
        if (IsOn)
            RestTimer.Start();
    }
    public void Save()
    {
        mw.GameSavesData.Data["schedule"].Clear();
        mw.GameSavesData.Data["schedule"][(gint)"now"] = NowIndex;
        mw.GameSavesData.Data["schedule"][(gbol)"ison"] = IsOn;
        for (int i = 0; i < ScheduleItems.Count; i++)
        {
            if (ScheduleItems[i] is RestScheduleItem rsi)
            {
                mw.GameSavesData.Data["schedule"][(gstr)i.ToString()] = $"rest,{rsi.RestTime}";
            }
            else if (ScheduleItems[i] is WorkScheduleItem wsi)
            {
                mw.GameSavesData.Data["schedule"][(gstr)i.ToString()] = $"{wsi.Work.Name},{wsi.DBL}";
            }
        }
        if (PackageWork == null)
        {
            mw.GameSavesData.Data.Remove("schedule_work");
        }
        else
        {
            mw.GameSavesData.Data["schedule_work"] = LPSConvert.SerializeObject(PackageWork, "schedule_work");
        }
        if (PackageStudy == null)
        {
            mw.GameSavesData.Data.Remove("schedule_study");
        }
        else
        {
            mw.GameSavesData.Data["schedule_study"] = LPSConvert.SerializeObject(PackageStudy, "schedule_study");
        }
    }

    /// <summary>
    /// 套餐签约或自动续签扣款成功后触发（传入类型与本次实付金额）。
    /// </summary>
    public event Action<WorkType, double>? PackageSigned;

    public bool AutoRenew()
    {
        bool isrenew = false;
        if (PackageWork != null && PackageWork.AutoRenew && !PackageWork.IsActive())
        {
            var pw = mw.SchedulePackage.Find(x => x.WorkType == Work.WorkType.Work && x.Name == PackageWork.Name);
            if (pw != null)
            {
                var np = new Package(pw, Math.Max(1, (int)Math.Ceiling(PackageWork.Level * pw.LevelInNeed)))
                    { Level = PackageWork.Level, AutoRenew = true };
                if (np.Price <= mw.GameSavesData.GameSave.Money)
                {
                    PackageWork = np;
                    mw.GameSavesData.GameSave.Money -= np.Price;
                    PackageSigned?.Invoke(WorkType.Work, np.Price);
                    isrenew = true;
                }
            }
        }
        if (PackageStudy != null && PackageStudy.AutoRenew && !PackageStudy.IsActive())
        {
            var ps = mw.SchedulePackage.Find(x => x.WorkType == Work.WorkType.Study && x.Name == PackageStudy.Name);
            if (ps != null)
            {
                var np = new Package(ps, Math.Max(1, (int)Math.Ceiling(PackageStudy.Level * ps.LevelInNeed)))
                    { Level = PackageStudy.Level, AutoRenew = true };
                if (np.Price <= mw.GameSavesData.GameSave.Money)
                {
                    PackageStudy = np;
                    mw.GameSavesData.GameSave.Money -= np.Price;
                    PackageSigned?.Invoke(WorkType.Study, np.Price);
                    isrenew = true;
                }
            }
        }
        return isrenew;
    }

    /// <summary>
    /// 签约或改签，按当前套餐期限折算退款后结算差价。
    /// </summary>
    public bool TrySignPackage(PackageFull template, int level, out double refund)
    {
        var package = new Package(template, level);
        var previous = template.WorkType == WorkType.Work ? PackageWork : PackageStudy;
        refund = 0;
        if (previous?.IsActive() == true)
        {
            var previousTemplate = mw.SchedulePackage.Find(x => x.WorkType == template.WorkType && x.Name == previous.Name);
            if (previousTemplate != null)
                refund = previous.Price * Math.Clamp((previous.EndTime - DateTime.Now).TotalDays / previousTemplate.Duration, 0, 1);
        }
        if (package.Price > mw.GameSavesData.GameSave.Money + refund)
            return false;

        mw.GameSavesData.GameSave.Money += refund - package.Price;
        if (template.WorkType == WorkType.Work)
            PackageWork = package;
        else
            PackageStudy = package;
        PackageSigned?.Invoke(template.WorkType, Math.Max(0, package.Price - refund));
        return true;
    }

    private void RestTimer_Elapsed(object? sender, ElapsedEventArgs? e)
    {
        if (RestTime-- < 0)
            return;
        if (RestTime == 0)
        {
            StartWork();
        }
        else
        {
            RestTimer.Start();
        }
    }
    /// <summary>
    /// 开始工作
    /// </summary>
    public void StartWork()
    {
        RestTime = -100;
        if (!IsOn)
            return;
        if (ScheduleItems.Count > 0)
        {
            if (NowIndex >= ScheduleItems.Count)
            {
                NowIndex = 0;
            }

            //自动续费工作
            AutoRenew();

            if (ScheduleItems[NowIndex] is WorkScheduleItem wsi)
            {
                mw.Dispatcher.Invoke(() =>
                {
                    int maximum = wsi.Work.GetMaxMultiplier(mw.Core);
                    if (maximum == 0)
                    {
                        Stop();
                        return;
                    }
                    if (wsi.Work.Type is WorkType.Work or WorkType.Study)
                    {
                        bool isWork = wsi.Work.Type == WorkType.Work;
                        var package = isWork ? PackageWork : PackageStudy;
                        if (package?.IsActive() != true)
                        {
                            var message = isWork ? "工作套餐未激活,请前往日程表签署工作中介套餐" : "学习套餐未激活,请前往日程表签署培训机构套餐";
                            MessageBoxX.Show(message.Translate(), "套餐未激活".Translate());
                            IsOn = false;
                            return;
                        }
                        if (package.Level < wsi.Work.LevelLimit)
                        {
                            var message = isWork ? "工作套餐等级不足({0}/{1}),\n请选择更低等级要求/倍率的工作或前往日程表签署新的工作中介套餐"
                                : "学习套餐等级不足({0}/{1}),\n请选择更低等级要求/倍率的学习或前往日程表签署新的培训机构套餐";
                            MessageBoxX.Show(message.Translate(package.Level, wsi.Work.LevelLimit), "套餐等级不足".Translate());
                            IsOn = false;
                            return;
                        }
                    }
                    int multiplier = Math.Clamp(wsi.DBL, 1, maximum);
                    mw.Main.StartWork(wsi.Work.Double(multiplier));
                    NowIndex++;
                });
            }
            else if (ScheduleItems[NowIndex] is RestScheduleItem rsi)
            {
                NowIndex++;
                RestTime = rsi.RestTime * 2;
                RestTimer.Start();
            }
        }
    }
    /// <summary>
    /// 开始日程表
    /// </summary>
    public void Start()
    {
        IsOn = true;
        NowIndex = 0;
        StartWork();
    }
    /// <summary>
    /// 停止日程表
    /// </summary>
    public void Stop()
    {
        IsOn = false;
        RestTime = -100;
        RestTimer.Stop();
    }

    public void Dispose()
    {
        Stop();
        mw.Main.WorkTimer.E_FinishWork -= WorkTimer_E_FinishWork;
        RestTimer.Elapsed -= RestTimer_Elapsed;
        RestTimer.Dispose();
    }
    private int RestTime = 2;
    private Timer RestTimer = new Timer()
    {
        Interval = 30000,
        AutoReset = false
    };

    private void WorkTimer_E_FinishWork(Core.WorkTimer.FinishWorkInfo obj)
    {
        if (!IsOn) return;
        if (obj.spendtime < obj.work.Time / 2)
            Stop();
        else
        {
            RestTime = 1;
            RestTimer.Start();
        }
    }

    private Package? packageWork;
    public Package? PackageWork
    {
        get => packageWork;
        set { packageWork = value; RefreshCommissions(); }
    }
    private Package? packageStudy;
    public Package? PackageStudy
    {
        get => packageStudy;
        set { packageStudy = value; RefreshCommissions(); }
    }
    /// <summary>
    /// 添加工作到日程表
    /// </summary>
    /// <param name="work">工作</param>
    /// <param name="dbl">倍率</param>
    public void AddWork(Work work, int dbl)
    {
        ScheduleItems.Add(new WorkScheduleItem(this, work, dbl));
    }
    /// <summary>
    /// 添加学习到日程表
    /// </summary>
    /// <param name="work">工作</param>
    /// <param name="dbl">倍率</param>
    public void AddStudy(Work work, int dbl)
    {
        ScheduleItems.Add(new StudyScheduleItem(this, work, dbl));
    }
    /// <summary>
    /// 添加游玩到日程表
    /// </summary>
    /// <param name="work">工作</param>
    /// <param name="dbl">倍率</param>
    public void AddPlay(Work work, int dbl)
    {
        ScheduleItems.Add(new PlayScheduleItem(this, work, dbl));
    }
    /// <summary>
    /// 添加休息到日程表
    /// </summary>
    /// <param name="restTime">休息时间</param>
    public void AddRest(int restTime)
    {
        ScheduleItems.Add(new RestScheduleItem(this, restTime));
    }
    /// <summary>
    /// 日程表日程
    /// </summary>
    public class ScheduleItemBase : NotifyPropertyChangedBase
    {
        public ScheduleItemBase(ScheduleTask task)
        {
            Task = task;
        }
        public ScheduleTask Task;
        /// <summary>
        /// 休息时间
        /// </summary>
        public virtual int RestTime { get; set; } = 0;
        /// <summary>
        /// 工作时间
        /// </summary>
        public virtual int WorkTime { get; set; } = 0;
        /// <summary>
        /// 是否是当前正在进行的日程
        /// </summary>
        public bool IsNow
        {
            get
            {
                if (Task.ScheduleItems.Count < Task.NowIndex)
                {
                    return false;
                }
                return Task.ScheduleItems[Task.NowIndex] == this;
            }
        }
        public Visibility IsNowVisibility
        {
            get => IsNow ? Visibility.Visible : Visibility.Collapsed;
            set { }
        }
    }
    /// <summary>
    /// 工作日程表日程
    /// </summary>
    public class WorkScheduleItem
        : ScheduleItemBase
    {
        /// <summary>
        /// 翻倍倍率
        /// </summary>
        public int DBL { get; set; }
        /// <summary>
        /// 当前绑定工作
        /// </summary>
        public Work Work { get; set; }
        public WorkScheduleItem(ScheduleTask task, Work work, int dbl) : base(task)
        {
            this.DBL = dbl;
            this.Work = work;
            string? source = task.mw.ImageSources.FindSource("work_" + task.mw.Set.PetGraph + "_" + work.Graph) ?? task.mw.ImageSources.FindSource("work_" + task.mw.Set.PetGraph + "_" + work.Name);

            if (source == null)
            {
                //尝试显示默认图像
                Image = task.mw.ImageSources.FindImage("work_" + task.mw.Set.PetGraph + "_t_" + work.Type.ToString(), "work_" + work.Type.ToString());
            }
            else
            {
                Image = ImageResources.NewSafeBitmapImage(source);
            }
            // 启动读档在后台线程创建日程，冻结图片后才能由 UI 模板跨线程绑定。
            Image.Freeze();
        }

        public ImageSource Image { get; set; }

        public string WorkName
        {
            get => Work.NameTrans;
            set { }
        }

        public string WorkLevel
        {
            get => $"Lv {(DBL == 0 ? Work.LevelLimit : (Work.LevelLimit + 10) * DBL)}";
            set { }
        }

        public override int WorkTime
        {
            get => Work.Time;
            set { }
        }

        public Visibility IsOKVisibility
        {
            get => (Task.PackageWork?.IsActive() != true || Task.PackageWork.Level < Work.LevelLimit) ? Visibility.Visible : Visibility.Collapsed;
            set { }
        }

        public bool IsPreviousIsRest { get => _isPreviousIsRest; set => Set(ref _isPreviousIsRest, value); }
        private bool _isPreviousIsRest;
    }
    /// <summary>
    /// 学习日程表日程
    /// </summary>
    public class StudyScheduleItem : WorkScheduleItem
    {
        public StudyScheduleItem(ScheduleTask task, Work work, int dbl) : base(task, work, dbl)
        {
        }
        public new Visibility IsOKVisibility => (Task.PackageStudy?.IsActive() != true || Task.PackageStudy.Level < Work.LevelLimit) ? Visibility.Visible : Visibility.Collapsed;

    }
    /// <summary>
    /// 工作日程表日程
    /// </summary>
    public class PlayScheduleItem : WorkScheduleItem
    {
        public PlayScheduleItem(ScheduleTask task, Work work, int dbl) : base(task, work, dbl)
        {
        }
        public override int WorkTime
        {
            get => Work.Time / 2;
            set { }
        }
        public override int RestTime
        {
            get => Work.Time / 2;
            set { }
        }

        public new Visibility IsOKVisibility => Visibility.Collapsed;
    }
    /// <summary>
    /// 休息日程表日程
    /// </summary>
    public class RestScheduleItem
        : ScheduleItemBase
    {
        public RestScheduleItem(ScheduleTask task, int restTime) : base(task)
        {
            RestTime = restTime;
        }
        /// <summary>
        /// 休息时间
        /// </summary>
        public override int RestTime { get => _restTime; set => Set(ref _restTime, value); }
        private int _restTime;
    }
    /// <summary>
    /// 套餐信息
    /// </summary>
    public class Package
    {
        public Package()
        {
        }
        /// <summary>
        /// 套餐名称
        /// </summary>
        [Line] public string Name { get; set; } = string.Empty;
        /// <summary>
        /// 协议名称 (已翻译)
        /// </summary>
        public string NameTrans
        {
            get
            {
                if (string.IsNullOrEmpty(nametrans))
                {
                    nametrans = string.IsNullOrEmpty(Name) ? "" : Name.Translate();
                }
                return nametrans;
            }
            set => nametrans = value;
        }
        private string? nametrans;
        /// <summary>
        /// 描述
        /// </summary>
        [Line] public string Describe { get; set; } = string.Empty;
        /// <summary>
        /// 描述 已翻译
        /// </summary>
        public string DescribeTrans
        {
            get
            {
                if (string.IsNullOrEmpty(describetrans))
                {
                    describetrans = string.IsNullOrEmpty(Describe) ? "" : Describe.Translate();
                }
                return describetrans;
            }
            set => describetrans = value;
        }
        private string? describetrans;
        /// <summary>
        /// 扣除比例，工作金钱和学习经验的实际收益倍率为 1 - Commissions，限制在 10%～1000%。
        /// </summary>
        private double commissions;
        [Line]
        public double Commissions
        {
            get => commissions;
            set => commissions = Math.Clamp(value, -9, 0.9);
        }
        /// <summary>
        /// 办理费用
        /// </summary>
        [Line] public double Price { get; set; }
        /// <summary>
        /// 截止时间
        /// </summary>
        [Line] public DateTime EndTime { get; set; } = DateTime.MinValue;
        /// <summary>
        /// 是否自动续费
        /// </summary>
        [Line] public bool AutoRenew { get; set; } = false;
        /// <summary>
        /// 可用等级
        /// </summary>
        [Line] public int Level { get; set; }
        /// <summary>
        /// 是否生效
        /// </summary>
        /// <returns>判断套餐是否生效</returns>
        public bool IsActive() => DateTime.Now < EndTime;

        public Package(PackageFull packageFull, int level)
        {
            Name = packageFull.Name;
            Describe = packageFull.Describe;
            Commissions = packageFull.Commissions;
            Price = packageFull.Price * (200 * level - 100);
            EndTime = DateTime.Now.AddDays(packageFull.Duration);
            Level = (int)(level / packageFull.LevelInNeed);
        }
    }
    /// <summary>
    /// 套餐详细
    /// </summary>
    public class PackageFull : Package
    {
        public PackageFull()
        {
        }
        /// <summary>
        /// 持续时间 (天)
        /// </summary>
        [Line] public int Duration { get; set; }
        /// <summary>
        /// 等级需求
        /// </summary>
        [Line] public double LevelInNeed { get; set; }

        /// <summary>
        /// 工作类型
        /// </summary>
        [Line] public WorkType WorkType { get; set; }

        public void FixOverLoad()
        {
            if (Duration < 1)
            {
                Duration = 1;
            }
            if (!double.IsFinite(LevelInNeed) || LevelInNeed < 1)
            {
                LevelInNeed = 1.25;
            }
            if (!double.IsFinite(Commissions))
            {
                Commissions = 0.2;
            }

            // 基础周价 0.20；第二周按 85%、之后按 70% 折算收费天数。
            var days = Math.Min(Duration, 7) + 0.85 * Math.Min(Math.Max(Duration - 7, 0), 7)
                + 0.70 * Math.Max(Duration - 14, 0);
            // 保留收益不超过 50% 可以免费；低抽成加价，等级限制最多折价 25%。
            var reward = Math.Pow(Math.Max(0, (1 - Commissions - 0.50) / 0.30), 1.5);
            var level = Math.Clamp(1.25 / LevelInNeed, 0.75, 1.25);
            var referencePrice = 0.20 * (days / 7) * reward * level;
            var minimumPrice = Math.Ceiling(referencePrice * 0.80 * 100 - 1e-9) / 100;

            // 无效价格采用推荐价；超模套餐只补足最低价，保留原有套餐权益。
            if (!double.IsFinite(Price) || Price < 0)
                Price = Math.Ceiling(referencePrice * 100 - 1e-9) / 100;
            else if (Price < minimumPrice)
                Price = minimumPrice;
        }

        public override string ToString() => NameTrans;
    }
}

