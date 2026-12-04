using LinePutScript.Converter;
using System;
using System.Collections.Generic;
using VPet_Simulator.Core;
using static VPet_Simulator.Core.Main;

namespace VPet_Simulator.Windows.Interface
{
    /// <summary>
    /// 点击桌宠或按用途触发说话的文本
    /// </summary>
    public class ClickText : ICheckText, IFood
    {
        public ClickText()
        {

        }
        public ClickText(string text)
        {
            Text = text;
        }

        /// <summary>
        /// 指定干活时说, 空为任意, sleep 为睡觉时
        /// </summary>
        [Line(ignoreCase: true)]
        public string? Working { get; set; } = null;

        /// <summary>
        /// 说话用途分组（逗号分隔）。为空时仅用于默认点击说话；
        /// 填写后（如 wanttravel）不会进入默认点击池，也不会被其他分组主动说话抽到
        /// </summary>
        [Line(IgnoreCase = true)]
        public string? Group { get; set; } = null;

        /// <summary>
        /// 要求 Main.StateTags 锚定的自定义状态标签（逗号分隔，命中任一即通过；为空则不限制）
        /// </summary>
        [Line(IgnoreCase = true)]
        public string? StateTag { get; set; } = null;

        /// <summary>
        /// 日期区间
        /// </summary>
        [Flags]
        public enum DayTime
        {
            Morning = 1,
            Afternoon = 2,
            Night = 4,
            Midnight = 8,
        }
        /// <summary>
        /// 当前时间
        /// </summary>
        [Line(ignoreCase: true)]
        public int dayTime { get; set; } = 15;
        /// <summary>
        /// 日期区间
        /// </summary>      
        public DayTime DaiTime
        {
            get => (DayTime)dayTime;
            set => dayTime = (int)value;
        }

        /// <summary>
        /// 工作状态；为 null 时忽略工作状态限制
        /// </summary>
        [Line(IgnoreCase = true)]
        public WorkingState? State { get; set; } = WorkingState.Nomal;

        /// <summary>
        /// 判断当前文本是否匹配指定的用途分组
        /// </summary>
        /// <param name="group">null 表示默认点击说话（匹配空 Group 或含 click）；"*" 表示任意分组；其他值按逗号分隔忽略大小写匹配</param>
        public bool MatchGroup(string? group)
        {
            if (group == "*")
                return true;
            if (string.IsNullOrWhiteSpace(group))
            {
                if (string.IsNullOrWhiteSpace(Group))
                    return true;
                group = "click";
            }
            if (string.IsNullOrWhiteSpace(Group))
                return false;
            if (!Group.Contains(','))
                return string.Equals(Group.Trim(), group, StringComparison.OrdinalIgnoreCase);
            foreach (var item in Group.Split(','))
            {
                if (string.Equals(item.Trim(), group, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// 检查部分状态是否满足需求
        /// </summary>之所以不是全部的,是因为挨个取效率太差了      
        public override bool CheckState(Main m)
        {
            if (!base.CheckState(m))
                return false;

            if (string.IsNullOrWhiteSpace(Working))
            {
                if (State.HasValue && State.Value != m.State)
                    return false;
            }
            else
            {
                if (m.State != WorkingState.Work)
                    return false;
                if (m.NowWork?.Name != Working)
                    return false;
            }
            if (!string.IsNullOrWhiteSpace(StateTag))
            {
                if (!StateTag.Contains(','))
                {
                    if (!m.StateTags.Contains(StateTag.Trim()))
                        return false;
                }
                else
                {
                    bool matched = false;
                    foreach (var item in StateTag.Split(','))
                    {
                        var tag = item.Trim();
                        if (tag.Length > 0 && m.StateTags.Contains(tag))
                        {
                            matched = true;
                            break;
                        }
                    }
                    if (!matched)
                        return false;
                }
            }
            return true;
        }
        [Line(ignoreCase: true)]
        public double Money { get; set; }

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
    }
}
