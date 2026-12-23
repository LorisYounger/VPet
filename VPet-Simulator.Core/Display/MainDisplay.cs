using LinePutScript.Converter;
using LinePutScript.Localization.WPF;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using static VPet_Simulator.Core.GraphInfo;

namespace VPet_Simulator.Core
{
    public partial class Main
    {
        /// <summary>
        /// 当前动画类型
        /// </summary>
        public GraphInfo DisplayType = new GraphInfo("");
        /// <summary>
        /// 默认循环次数
        /// </summary>
        public int CountNomal = 0;
        /// <summary>
        /// 以标准形式显示当前默认状态
        /// </summary>
        public void DisplayToNomal()
        {
            switch (State)
            {
                default:
                case WorkingState.Nomal:
                    DisplayNomal();
                    return;
                case WorkingState.Sleep:
                    DisplaySleep(true);
                    return;
                case WorkingState.Work:
                    NowWork?.Display(this);
                    return;
                case WorkingState.Travel:
                    if (DisplayTravel != null) DisplayTravel();
                    else DisplayNomal();
                    return;
            }
        }
        /// <summary>
        /// 显示默认情况, 默认为默认动画
        /// </summary>
        public Action DisplayNomal { get; set; }
        /// <summary>
        /// 旅行状态的默认显示。其他动作正常播放，并在结束后通过 DisplayToNomal 返回这里。
        /// </summary>
        public Action? DisplayTravel { get; set; }
        /// <summary>
        /// 当前旅行地点名称（供 Steam Rich Presence 展示）
        /// </summary>
        public string? TravelName { get; set; }
        /// <summary>
        /// 当前旅行道具名称（供 Steam Rich Presence 展示）
        /// </summary>
        public string? TravelItem { get; set; }
        /// <summary>
        /// 当前所在小屋房间名称（供 Steam Rich Presence 展示）
        /// </summary>
        public string? RoomName { get; set; }
        /// <summary>
        /// 当前手动锚定的自定义状态/场景标签（不区分大小写，供 ClickText 与 MOD 匹配）
        /// </summary>
        public HashSet<string> StateTags { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// 尝试触发移动
        /// </summary>
        public Func<bool> DisplayMove { get; set; }
        /// <summary>
        /// 显示待机情况 (只有符合条件的才会显示)
        /// </summary>
        public Func<bool> DisplayIdel { get; set; }
        /// <summary>
        /// 显示待机(模式1)情况
        /// </summary>
        public Action DisplayIdel_StateONE { get; set; }
        /// <summary>
        /// 显示摸头情况
        /// </summary>
        public Action DisplayTouchHead { get; set; }
        /// <summary>
        /// 显示摸身体情况
        /// </summary>
        public Action DisplayTouchBody { get; set; }
        /// <summary>
        /// 显示默认动画
        /// </summary>
        public void DisplayDefault()
        {
            CountNomal++;
            Display(GraphType.Default, AnimatType.Single, DisplayToNomal);
        }
        /// <summary>
        /// 显示结束动画
        /// </summary>
        /// <param name="EndAction">结束后接下来,不结束不运行</param>
        /// <returns>是否成功结束</returns>
        public bool DisplayStop(Action EndAction)
        {
            var graph = Core.Graph!.FindGraph(DisplayType.Name, AnimatType.C_End, Core.Save!.Mode);
            if (graph != null)
            {
                if (State == WorkingState.Sleep)
                    State = WorkingState.Nomal;
                Display(graph, EndAction);
                return true;
            }
            return false;
        }
        /// <summary>
        /// 显示结束动画 无论是否结束,都强制结束
        /// </summary>
        /// <param name="EndAction">结束后接下来,不结束也运行</param>
        public void DisplayStopForce(Action EndAction)
        {
            if (!DisplayStop(EndAction))
                EndAction?.Invoke();
        }

        /// <summary>
        /// 尝试触发移动
        /// </summary>
        /// <returns></returns>
        public bool DisplayToMove()
        {
            var list = Core.Graph!.GraphConfig.Moves.ToList();
            for (int i = Function.Rnd.Next(list.Count); 0 != list.Count; i = Function.Rnd.Next(list.Count))
            {
                var move = list[i];
                if (move.Triggered(this))
                {
                    move.Display(this);
                    return true;
                }
                else
                {
                    list.RemoveAt(i);
                }
            }
            return false;
        }
        /// <summary>
        /// 当发生摸头时触发改方法
        /// </summary>
        public event Action? Event_TouchHead;
        /// <summary>
        /// 显示摸头情况
        /// </summary>
        public void DisplayToTouchHead()
        {
            CountNomal = 0;
            ApplyTouchAttributes();
            if (DisplayType.Type == GraphType.Touch_Head)
            {
                if (DisplayType.Animat == AnimatType.A_Start)
                    return;
                else if (DisplayType.Animat == AnimatType.B_Loop)
                    if (Dispatcher.Invoke(() => PetGrid.Tag) is IGraph ig && ig.GraphInfo.Type == GraphType.Touch_Head && ig.GraphInfo.Animat == AnimatType.B_Loop)
                    {
                        ig.SetContinue();
                        return;
                    }
                    else if (Dispatcher.Invoke(() => PetGrid2.Tag) is IGraph ig2 && ig2.GraphInfo.Type == GraphType.Touch_Head && ig2.GraphInfo.Animat == AnimatType.B_Loop)
                    {
                        ig2.SetContinue();
                        return;
                    }
            }
            Event_TouchHead?.Invoke();
            Display(GraphType.Touch_Head, AnimatType.A_Start, (graphname) =>
               Display(graphname, AnimatType.B_Loop, (graphname) =>
               DisplayCEndtoNomal(graphname)));
        }
        /// <summary>
        /// 当发生摸身体时触发改方法
        /// </summary>
        public event Action? Event_TouchBody;
        /// <summary>
        /// 显示摸身体情况
        /// </summary>
        public void DisplayToTouchBody()
        {
            CountNomal = 0;
            ApplyTouchAttributes();
            if (DisplayType.Type == GraphType.Touch_Body)
            {
                if (DisplayType.Animat == AnimatType.A_Start)
                    return;
                else if (DisplayType.Animat == AnimatType.B_Loop)
                    if (Dispatcher.Invoke(() => PetGrid.Tag) is IGraph ig && ig.GraphInfo.Type == GraphType.Touch_Body && ig.GraphInfo.Animat == AnimatType.B_Loop)
                    {
                        ig.SetContinue();
                        return;
                    }
                    else if (Dispatcher.Invoke(() => PetGrid2.Tag) is IGraph ig2 && ig2.GraphInfo.Type == GraphType.Touch_Body && ig2.GraphInfo.Animat == AnimatType.B_Loop)
                    {
                        ig2.SetContinue();
                        return;
                    }
            }
            Event_TouchBody?.Invoke();
            Display(GraphType.Touch_Body, AnimatType.A_Start, (graphname) =>
             Display(graphname, AnimatType.B_Loop, (graphname) =>
             DisplayCEndtoNomal(graphname)));
        }
        /// <summary>
        /// 显示待机(模式1)情况
        /// </summary>
        public void DisplayToIdel_StateONE()
        {
            looptimes = 0;
            CountNomal = 0;
            var name = Core.Graph!.FindName(GraphType.StateONE);
            if (name == null)
            {
                DisplayIdel();
                return;
            }
            var list = Core.Graph!.FindGraphs(name, AnimatType.A_Start, Core.Save!.Mode)?.FindAll(x => x.GraphInfo.Type == GraphType.StateONE);
            if (list != null && list.Count > 0)
                Display(list[Function.Rnd.Next(list.Count)], () => DisplayIdel_StateONEing(name));
            else
                DisplayIdel();
        }
        /// <summary>
        /// 显示待机(模式1)情况
        /// </summary>
        private void DisplayIdel_StateONEing(string graphname)
        {
            if (Function.Rnd.Next(++looptimes) > Core.Graph!.GraphConfig.GetDuration(graphname))
                switch (Function.Rnd.Next(2 + CountNomal))
                {
                    case 0:
                        DisplayIdel_StateTWO(graphname);
                        break;
                    default:
                        Display(graphname, AnimatType.C_End, GraphType.StateONE, DisplayNomal);
                        break;
                }
            else
            {
                Display(graphname, AnimatType.B_Loop, GraphType.StateONE, DisplayIdel_StateONEing);
            }
        }
        /// <summary>
        /// 显示待机(模式2)情况
        /// </summary>
        public void DisplayIdel_StateTWO(string graphname)
        {
            looptimes = 0;
            CountNomal++;
            Display(graphname, AnimatType.A_Start, GraphType.StateTWO, DisplayIdel_StateTWOing);
        }
        /// <summary>
        /// 显示待机(模式2)情况
        /// </summary>
        private void DisplayIdel_StateTWOing(string graphname)
        {
            if (Function.Rnd.Next(++looptimes) > Core.Graph!.GraphConfig.GetDuration(graphname))
            {
                looptimes = 0;
                Display(graphname, AnimatType.C_End, GraphType.StateTWO, DisplayIdel_StateONEing);
            }
            else
            {
                Display(graphname, AnimatType.B_Loop, GraphType.StateTWO, DisplayIdel_StateTWOing);
            }
        }

        public int looptimes;
        /// <summary>
        /// 显示待机情况 (只有符合条件的才会显示)
        /// </summary>
        public bool DisplayToIdel()
        {
            if (Core.Graph!.GraphsName.TryGetValue(GraphType.Idel, out var gl))
            {
                var list = gl.ToList();
                for (int i = Function.Rnd.Next(list.Count); 0 != list.Count; i = Function.Rnd.Next(list.Count))
                {
                    var idelname = list[i];
                    var ig = Core.Graph!.FindGraphs(idelname, AnimatType.A_Start, Core.Save!.Mode);
                    if (ig != null && ig.Count != 0)
                    {
                        looptimes = 0;
                        CountNomal = 0;
                        Display(ig[Function.Rnd.Next(ig.Count)], () =>
                        DisplayBLoopingToNomal(idelname, Core.Graph!.GraphConfig.GetDuration(idelname)));
                        return true;
                    }
                    else
                    {
                        ig = Core.Graph!.FindGraphs(idelname, AnimatType.Single, Core.Save!.Mode);
                        if (ig != null && ig.Count != 0)
                        {
                            looptimes = 0;
                            CountNomal = 0;
                            Display(ig[Function.Rnd.Next(ig.Count)], DisplayToNomal);
                            return true;
                        }
                        list.RemoveAt(i);
                    }
                }
                return false;
            }
            else
                return false;
        }
        /// <summary>
        /// 显示B循环+C循环+ToNomal
        /// </summary>
        public Action<string?> DisplayBLoopingToNomal(int looplength) => (gn) => DisplayBLoopingToNomal(gn, looplength);
        /// <summary>
        /// 显示B循环+C循环+ToNomal
        /// </summary>
        public void DisplayBLoopingToNomal(string? graphname, int loopLength)
        {
            if (Function.Rnd.Next(++looptimes) > loopLength)
                DisplayCEndtoNomal(graphname);
            else
                Display(graphname, AnimatType.B_Loop, DisplayBLoopingToNomal(loopLength));
        }
        /// <summary>
        /// 显示B循环+C循环+ToNomal
        /// </summary>
        public Action<string?> DisplayBLooping(int looplength, Action<string?>? EndAction) => (gn) => DisplayBLooping(gn, looplength, EndAction);
        /// <summary>
        /// 显示B循环+C循环+ToNomal
        /// </summary>
        public void DisplayBLooping(string? graphname, int loopLength, Action<string?>? EndAction)
        {
            if (Function.Rnd.Next(++looptimes) > loopLength)
                EndAction?.Invoke(graphname);
            else
                Display(graphname, AnimatType.B_Loop, DisplayBLooping(loopLength, EndAction));
        }

        /// <summary>
        /// 显示睡觉情况
        /// </summary>
        public void DisplaySleep(bool force = false)
        {
            looptimes = 0;
            CountNomal = 0;
            if (force)
            {
                State = WorkingState.Sleep;
                Display(GraphType.Sleep, AnimatType.A_Start, DisplayBLoopingForce);
            }
            else
                Display(GraphType.Sleep, AnimatType.A_Start, (x) => DisplayBLoopingToNomal(x, Core.Graph!.GraphConfig.GetDuration(x)));
        }
        /// <summary>
        /// 显示B循环 (强制)
        /// </summary>
        public void DisplayBLoopingForce(string graphname)
        {
            Display(graphname, AnimatType.B_Loop, DisplayBLoopingForce);
        }

        //显示工作现在直接由显示调用,没有DisplayWork, 学习同理

        /// <summary>
        /// 显示拖拽情况
        /// </summary>
        public void DisplayRaised()
        {
            //位置迁移: 254-128           
            MainGrid.MouseMove -= MainGrid_MouseWave;
            MainGrid.MouseMove -= MainGrid_MouseMove;
            MainGrid.MouseMove += MainGrid_MouseMove;

            var mp = Dispatcher.Invoke(() => Mouse.GetPosition(MainGrid));
            var x = mp.X - Core.Graph!.GraphConfig.RaisePoint[(int)Core.Save!.Mode].X;
            var y = mp.Y - Core.Graph!.GraphConfig.RaisePoint[(int)Core.Save!.Mode].Y;
            if (Math.Abs(x) < 1)
                x = 0;
            if (Math.Abs(y) < 1)
                y = 0;
            Core.Controller!.MoveWindows(x, y);
            rasetype = 0;
            DisplayRaising();
        }
        int rasetype = int.MinValue;
        /// <summary>
        /// 显示拖拽中
        /// </summary>
        private void DisplayRaising(string? name = null)
        {
            //Console.WriteLine(rasetype);
            switch (rasetype)
            {
                case int.MinValue:
                    break;
                case -1:
                    rasetype = int.MinValue;
                    Core.Controller!.RePositionActive = !Core.Controller!.CheckPosition();
                    //判断侧边隐藏
                    if (!MoveSideHideCheck())
                    {
                        if (string.IsNullOrEmpty(name))
                            Display(GraphType.Raised_Static, AnimatType.C_End, DisplayToNomal);
                        else
                            Display(name, AnimatType.C_End, GraphType.Raised_Static, DisplayToNomal);
                    }

                    return;
                case 0:
                case 1:
                case 2:
                    rasetype++;
                    if (string.IsNullOrEmpty(name))
                        Display(GraphType.Raised_Dynamic, AnimatType.Single, DisplayRaising);
                    else
                        Display(name, AnimatType.Single, GraphType.Raised_Dynamic, DisplayRaising);
                    return;
                case 3:
                    rasetype++;
                    if (string.IsNullOrEmpty(name))
                        Display(name, AnimatType.A_Start, DisplayRaising);
                    else
                        Display(name, AnimatType.A_Start, GraphType.Raised_Static, DisplayRaising);
                    return;
                default:
                    rasetype = 4;
                    if (string.IsNullOrEmpty(name))
                        Display(name, AnimatType.B_Loop, DisplayRaising);
                    else
                        Display(name, AnimatType.B_Loop, GraphType.Raised_Static, DisplayRaising);
                    return;
            }
        }

        /// <summary>
        /// 显示结束动画到正常动画 (DisplayToNomal)
        /// </summary>
        public void DisplayCEndtoNomal(string? graphname)
        {
            Display(graphname, AnimatType.C_End, DisplayToNomal);
        }




        /// <summary>
        /// 显示动画 (自动查找和匹配)
        /// </summary>
        /// <param name="Type">动画类型</param>
        /// <param name="EndAction">动画结束后操作(附带名字)</param>
        /// <param name="animat">动画的动作 Start Loop End</param>
        public void Display(GraphType Type, AnimatType animat, Action<string>? EndAction = null)
        {
            var name = Core.Graph!.FindName(Type);
            if (name != null)
            {
                Display(name, animat, EndAction);
            }
            else
            {
                EndAction?.Invoke("");
            }
        }
        /// <summary>
        /// 显示动画 根据名字播放
        /// </summary>
        /// <param name="name">动画名称</param>
        /// <param name="EndAction">动画结束后操作(附带名字)</param>
        /// <param name="animat">动画的动作 Start Loop End</param>
        public void Display(string? name, AnimatType animat, Action<string>? EndAction)
        {
            Display(Core.Graph!.FindGraph(name, animat, Core.Save!.Mode), new Action(() => EndAction?.Invoke(name ?? "")));
        }
        /// <summary>
        /// 显示动画 根据名字和类型查找运行,若无则查找类型
        /// </summary>
        /// <param name="Type">动画类型</param>
        /// <param name="name">动画名称</param>
        /// <param name="EndAction">动画结束后操作(附带名字)</param>
        /// <param name="animat">动画的动作 Start Loop End</param>
        public void Display(string name, AnimatType animat, GraphType Type, Action<string>? EndAction = null)
        {
            var list = Core.Graph!.FindGraphs(name, animat, Core.Save!.Mode)?.FindAll(x => x.GraphInfo.Type == Type);
            if ((list?.Count ?? -1) > 0)
                Display(list![Function.Rnd.Next(list.Count)], () => EndAction?.Invoke(name));
            else
                Display(Type, animat, EndAction);
        }
        /// <summary>
        /// 显示动画 根据名字和类型查找运行,若无则查找类型
        /// </summary>
        /// <param name="Type">动画类型</param>
        /// <param name="name">动画名称</param>
        /// <param name="EndAction">动画结束后操作</param>
        /// <param name="animat">动画的动作 Start Loop End</param>
        public void Display(string name, AnimatType animat, GraphType Type, Action? EndAction = null)
        {
            var list = Core.Graph!.FindGraphs(name, animat, Core.Save!.Mode)?.FindAll(x => x.GraphInfo.Type == Type);
            if ((list?.Count ?? -1) > 0)
                Display(list![Function.Rnd.Next(list.Count)], EndAction);
            else
                Display(Type, animat, EndAction);
        }

        /// <summary>
        /// 显示动画 (自动查找和匹配)
        /// </summary>
        /// <param name="Type">动画类型</param>
        /// <param name="EndAction">动画结束后操作</param>
        /// <param name="animat">动画的动作 Start Loop End</param>
        public void Display(GraphType Type, AnimatType animat, Action? EndAction = null)
        {
            var name = Core.Graph!.FindName(Type);
            Display(name, animat, EndAction);
        }
        /// <summary>
        /// 显示动画 根据名字播放
        /// </summary>
        /// <param name="name">动画名称</param>
        /// <param name="EndAction">动画结束后操作</param>
        /// <param name="animat">动画的动作 Start Loop End</param>
        public void Display(string? name, AnimatType animat, Action? EndAction = null)
        {
            Display(Core.Graph!.FindGraph(name, animat, Core.Save!.Mode), EndAction);
        }
        bool petgridcrlf = true;
        int nodisplayLoop = 0;
        /// <summary>
        /// 显示过的动画
        /// </summary>
        public event Action<GraphInfo>? GraphDisplayHandler;
        /// <summary>
        /// 显示动画 (自动多层切换)
        /// </summary>
        /// <param name="graph">动画</param>
        /// <param name="EndAction">结束操作</param>
        public void Display(IGraph? graph, Action? EndAction = null)
        {
            if (disposed) return;
            if (graph == null)
            {
                if (nodisplayLoop++ > 20)
                {//无动画时运行兼容性动画
                    if (nodisplayLoop < 100)
                        Display(GraphType.Default, AnimatType.Single, EndAction);
                    else
                    {//连Nomal都没有, 证明是未完成的动画, 修改设置+退出游戏
                        Dispatcher.Invoke(() =>
                        {
                            LabelDisplayText.Text = "未找到可播放动画, 已停止运行桌宠模块".Translate();
                            LabelDisplay.Visibility = Visibility.Visible;
                            IsEnabled = false;
                        });
                    }
                }
                else
                    EndAction?.Invoke();
                return;
            }
            else
            {
                nodisplayLoop = 0;
            }
#if DEBUG
            Debug.WriteLine(LPSConvert.SerializeObject(graph.GraphInfo, "DISPLAY" + DateTime.Now.Minute, convertNoneLineAttribute: true).ToString());
#endif
            //if(graph.GraphType == GraphType.Climb_Up_Left)
            //{
            //    Dispatcher.Invoke(() => Say(graph.GraphType.ToString()));
            //}
            DisplayType = graph.GraphInfo;
            GraphDisplayHandler?.Invoke(graph.GraphInfo);
            var PetGridTag = Dispatcher.Invoke(() => PetGrid.Tag);
            var PetGrid2Tag = Dispatcher.Invoke(() => PetGrid2.Tag);
            if (graph.Equals(PetGridTag))
            {
                petgridcrlf = true;
                if (PetGrid2Tag is IGraph ig)
                    ig.Stop(true);
                ShowExistingGraph(graph, PetGrid, PetGrid2, EndAction);
                return;
            }
            else if (graph.Equals(PetGrid2Tag))
            {
                petgridcrlf = false;
                if (PetGridTag is IGraph ig)
                    ig.Stop(true);
                ShowExistingGraph(graph, PetGrid2, PetGrid, EndAction);
                return;
            }

            if (petgridcrlf)
            {
                graph.Run(PetGrid2, EndAction);
                (PetGridTag as IGraph)?.Stop(true);
                Dispatcher.Invoke(() =>
                {
                    HidePetLayer(PetGrid);
                    PetGrid2.Visibility = Visibility.Visible;
                });
            }
            else
            {
                graph.Run(PetGrid, EndAction);
                (PetGrid2Tag as IGraph)?.Stop(true);
                Dispatcher.Invoke(() =>
                {
                    HidePetLayer(PetGrid2);
                    PetGrid.Visibility = Visibility.Visible;
                });
            }
            petgridcrlf = !petgridcrlf;
            Task.Run(GC.Collect);
        }

        private void ShowExistingGraph(IGraph graph, Decorator current, Decorator previous, Action? endAction)
        {
            bool prepareFirstFrame = graph is (PNGAnimation or APNGAnimation) && graph.IsReady;
            if (prepareFirstFrame)
                graph.Run(current, endAction);

            Dispatcher.Invoke(() =>
            {
                current.Visibility = Visibility.Visible;
                HidePetLayer(previous);
            });

            if (!prepareFirstFrame)
                graph.Run(current, endAction);
        }

        /// <summary>
        /// 查找可用与显示的Border (自动多层切换)
        /// </summary>
        /// <param name="graph">动画</param>
        public Decorator FindDisplayBorder(IGraph graph)
        {
            DisplayType = graph.GraphInfo;
            GraphDisplayHandler?.Invoke(graph.GraphInfo);
            var PetGridTag = Dispatcher.Invoke(() => PetGrid.Tag);
            var PetGrid2Tag = Dispatcher.Invoke(() => PetGrid2.Tag);
            if (PetGridTag == graph)
            {
                petgridcrlf = true;
                (PetGrid2Tag as IGraph)?.Stop(true);
                Dispatcher.Invoke(() =>
                {
                    PetGrid.Visibility = Visibility.Visible;
                    HidePetLayer(PetGrid2);
                });
                return PetGrid;
            }
            else if (PetGrid2Tag == graph)
            {
                petgridcrlf = false;
                (PetGridTag as IGraph)?.Stop(true);
                Dispatcher.Invoke(() =>
                {
                    PetGrid2.Visibility = Visibility.Visible;
                    HidePetLayer(PetGrid);
                });
                return PetGrid2;
            }

            if (petgridcrlf)
            {
                (PetGridTag as IGraph)?.Stop(true);
                Dispatcher.Invoke(() =>
                {
                    HidePetLayer(PetGrid);
                    PetGrid2.Visibility = Visibility.Visible;
                });
                petgridcrlf = !petgridcrlf;
                Task.Run(GC.Collect);
                return PetGrid2;
            }
            else
            {
                (PetGrid2Tag as IGraph)?.Stop(true);
                Dispatcher.Invoke(() =>
                {
                    HidePetLayer(PetGrid2);
                    PetGrid.Visibility = Visibility.Visible;
                });
                petgridcrlf = !petgridcrlf;
                Task.Run(GC.Collect);
                return PetGrid;
            }

        }

        private static void HidePetLayer(Decorator layer)
        {
            layer.Visibility = Visibility.Hidden;
            if (layer.Tag is not IGraph graph || graph is not (PNGAnimation or APNGAnimation))
                return;

            if (layer.Child is Image image)
                image.Source = null;
            graph.CleanupIdleCache(long.MaxValue);
        }



        /// <summary>
        /// 显示夹层动画
        /// </summary>
        /// <param name="Type">动画类型</param>
        /// <param name="img">夹层内容</param>
        /// <param name="EndAction">动画结束后操作</param>
        public void Display(GraphType Type, ImageSource img, Action EndAction)
        {
            var name = Core.Graph!.FindName(Type);
            var ig = Core.Graph!.FindGraph(name, AnimatType.Single, Core.Save!.Mode);
            if (ig != null)
            {
                var b = FindDisplayBorder(ig);
                ig.Run(b, img, EndAction);
            }
        }
        /// <summary>
        /// 显示夹层动画
        /// </summary>
        /// <param name="name">动画名称</param>
        /// <param name="img">夹层内容</param>
        /// <param name="EndAction">动画结束后操作</param>
        public void Display(string name, ImageSource img, Action EndAction)
        {
            var ig = Core.Graph!.FindGraph(name, AnimatType.Single, Core.Save!.Mode);
            if (ig != null)
            {
                var b = FindDisplayBorder(ig);
                ig.Run(b, img, EndAction);
            }
        }
    }
}
