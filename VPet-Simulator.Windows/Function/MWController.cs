using Panuon.WPF.UI;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows
{
    /// <summary>
    /// 窗体控制器实现
    /// </summary>
    public class MWController : IController
    {
        readonly MainWindow mw;
        public MWController(MainWindow mw)
        {
            this.mw = mw;
            _isPrimaryScreen = mw.Set.MoveAreaDefault;
            _screenBorder = mw.Set.MoveArea;
        }

        private Rectangle _screenBorder;
        private bool _isPrimaryScreen = true;
        public bool IsPrimaryScreen
        {
            get
            {
                return _isPrimaryScreen;
            }
            private set
            {
                _isPrimaryScreen = value;
                mw.Set.MoveAreaDefault = value;
            }
        }
        public Rectangle ScreenBorder
        {
            get
            {
                return _screenBorder;
            }
            set
            {
                _screenBorder = value;
                mw.Set.MoveArea = value;
                IsPrimaryScreen = false;
            }
        }

        public void ResetScreenBorder()
        {
            IsPrimaryScreen = true;
        }

        // 旅行/家园等场景展开时会扩大窗口并给 MGrid 加边距, 边缘距离按桌宠本体(MGrid)计算
        // MGHost 位于窗口原点, MGrid 相对它的布局偏移即为桌宠在窗口内的偏移

        public double GetWindowsDistanceLeft()
        {
            return mw.Dispatcher.Invoke(() =>
            {
                double left = mw.Left + System.Windows.Media.VisualTreeHelper.GetOffset(mw.MGrid).X;
                return IsPrimaryScreen ? left : left - ScreenBorder.X;
            });
        }

        public double GetWindowsDistanceUp()
        {
            return mw.Dispatcher.Invoke(() =>
            {
                double top = mw.Top + System.Windows.Media.VisualTreeHelper.GetOffset(mw.MGrid).Y;
                return IsPrimaryScreen ? top : top - ScreenBorder.Y;
            });
        }

        public double GetWindowsDistanceRight()
        {
            return mw.Dispatcher.Invoke(() =>
            {
                double right = mw.Left + System.Windows.Media.VisualTreeHelper.GetOffset(mw.MGrid).X + mw.MGrid.ActualWidth;
                return (IsPrimaryScreen ? System.Windows.SystemParameters.PrimaryScreenWidth : ScreenBorder.Width + ScreenBorder.X) - right;
            });
        }

        public double GetWindowsDistanceDown()
        {
            return mw.Dispatcher.Invoke(() =>
            {
                double bottom = mw.Top + System.Windows.Media.VisualTreeHelper.GetOffset(mw.MGrid).Y + mw.MGrid.ActualHeight;
                return (IsPrimaryScreen ? System.Windows.SystemParameters.PrimaryScreenHeight : ScreenBorder.Height + ScreenBorder.Y) - bottom;
            });
        }

        public void MoveWindows(double X, double Y)
        {
            mw.Dispatcher.Invoke(() =>
            {
                mw.Left += X * ZoomRatio;
                mw.Top += Y * ZoomRatio;
            });
        }

        public bool IfInActivateScreen()
        {
            try
            {
                if (mw.Dispatcher.HasShutdownStarted || mw.Dispatcher.HasShutdownFinished) return false;
                if (mw.winSetting != null && mw.winSetting.Visibility == Visibility.Visible) return false;
                if (mw.winBetterBuy != null && mw.winBetterBuy.Visibility == Visibility.Visible) return false;
                if (mw.winWorkMenu != null && mw.winWorkMenu.Visibility == Visibility.Visible) return false;
                if (mw.winMutiPlayer != null && mw.winMutiPlayer.Visibility == Visibility.Visible) return false;
                for (int i = 0; i < mw.Windows.Count; i++)
                {
                    if (mw.Windows[i] != null && mw.Windows[i].Visibility == Visibility.Visible) return false;
                }
            }
            catch { }
            return mw.Dispatcher.Invoke(() =>
            {
                try
                {
                    var screen = Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(mw).Handle);
                    var screens = Screen.AllScreens;
                    for (int i = 0; i < screens.Length; i++)
                    {
                        if (screens[i].DeviceName == screen.DeviceName)
                        {
                            if(i == mw.Set.GameScreenIndex)
                            {
                                return true;
                            }
                        }
                    }
                    return false;
                }
                catch(Exception)
                {
                    return true;
                }
            });
        }

        public void SetNowScreenActivate()
        {
            mw.Dispatcher.Invoke(() =>
            {
                if (!mw.IsLoaded) return;
                if (mw.winSetting != null && mw.winSetting.Visibility == Visibility.Visible) return;
                if (mw.winBetterBuy != null && mw.winBetterBuy.Visibility == Visibility.Visible) return;
                if (mw.winWorkMenu != null && mw.winWorkMenu.Visibility == Visibility.Visible) return;
                if (mw.winMutiPlayer != null && mw.winMutiPlayer.Visibility == Visibility.Visible) return;
                var helper = new WindowInteropHelper(mw);
                var currentScreen = Screen.FromHandle(helper.Handle);
                var hwndSource = HwndSource.FromHwnd(helper.Handle);

                Rectangle logicalBounds;

                if (hwndSource?.CompositionTarget != null)
                {
                    var dpi = hwndSource.CompositionTarget.TransformToDevice;

                    logicalBounds = new Rectangle(
                        (int)(currentScreen.Bounds.X / dpi.M11),
                        (int)(currentScreen.Bounds.Y / dpi.M22),
                        (int)(currentScreen.Bounds.Width / dpi.M11),
                        (int)(currentScreen.Bounds.Height / dpi.M22)
                    );
                }
                else
                {
                    logicalBounds = new Rectangle(
                        currentScreen.Bounds.X,
                        currentScreen.Bounds.Y,
                        currentScreen.Bounds.Width,
                        currentScreen.Bounds.Height
                    );
                }

                ScreenBorder = logicalBounds;

                var screens = Screen.AllScreens;
                for (int i = 0; i < screens.Length; i++)
                {
                    if (screens[i].DeviceName == currentScreen.DeviceName)
                    {
                        mw.Set.GameScreenIndex = i;
                        break;
                    }
                }
            });
        }

        public void ShowSetting()
        {
            mw.Topmost = false;
            mw.ShowSetting();
        }

        public void ShowPanel()
        {
            var panelWindow = new winCharacterPanel(mw);
            panelWindow.Show();
        }

        public void ResetPosition()
        {
            mw.Dispatcher.Invoke(() =>
            {
                if (GetWindowsDistanceUp() < -0.25 * mw.MGrid.ActualHeight && GetWindowsDistanceDown() < System.Windows.SystemParameters.PrimaryScreenHeight)
                {
                    MoveWindows(0, -GetWindowsDistanceUp() / ZoomRatio);
                }
                else if (GetWindowsDistanceDown() < -0.25 * mw.MGrid.ActualHeight && GetWindowsDistanceUp() < System.Windows.SystemParameters.PrimaryScreenHeight)
                {
                    MoveWindows(0, GetWindowsDistanceDown() / ZoomRatio);
                }
                if (GetWindowsDistanceLeft() < -0.25 * mw.MGrid.ActualWidth && GetWindowsDistanceRight() < System.Windows.SystemParameters.PrimaryScreenWidth)
                {
                    MoveWindows(-GetWindowsDistanceLeft() / ZoomRatio, 0);
                }
                else if (GetWindowsDistanceRight() < -0.25 * mw.MGrid.ActualWidth && GetWindowsDistanceLeft() < System.Windows.SystemParameters.PrimaryScreenWidth)
                {
                    MoveWindows(GetWindowsDistanceRight() / ZoomRatio, 0);
                }
            });
        }
        public bool CheckPosition() => mw.Dispatcher.Invoke(() =>
               GetWindowsDistanceUp() < -0.25 * mw.MGrid.ActualHeight && GetWindowsDistanceDown() < System.Windows.SystemParameters.PrimaryScreenHeight
            || GetWindowsDistanceDown() < -0.25 * mw.MGrid.ActualHeight && GetWindowsDistanceUp() < System.Windows.SystemParameters.PrimaryScreenHeight
            || GetWindowsDistanceLeft() < -0.25 * mw.MGrid.ActualWidth && GetWindowsDistanceRight() < System.Windows.SystemParameters.PrimaryScreenWidth
            || GetWindowsDistanceRight() < -0.25 * mw.MGrid.ActualWidth && GetWindowsDistanceLeft() < System.Windows.SystemParameters.PrimaryScreenWidth
        );

        public bool RePositionActive { get; set; } = true;

        public double ZoomRatio => mw.Set.ZoomLevel;

        public int PressLength => mw.Set.PressLength;

        public bool EnableFunction => mw.Set.EnableFunction;

        public int InteractionCycle => mw.Set.InteractionCycle;

        public bool AutoChangeWindow => mw.Set.AutoChangeWindow;
    }
}
