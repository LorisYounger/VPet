using LinePutScript;
using LinePutScript.Localization.WPF;
using Microsoft.Win32;
using System;
using System.Windows;
using System.Windows.Controls;

namespace VPet_Simulator.Windows
{
    /// <summary>
    /// DIYViewer.xaml 的交互逻辑
    /// </summary>
    public partial class DIYViewer : UserControl
    {
        public DIYViewer(Action? onHotKeyRecording = null, Action<HotKeyTextBox, bool>? onHotKeyCommitted = null)
        {
            InitializeComponent();
            TextName.ContextMenu = ContextMenu;
            TextContent.ContextMenu = ContextMenu;
            TextHotKey.ContextMenu = ContextMenu;
            TextHotKey.RecordingStarted = onHotKeyRecording;
            if (onHotKeyCommitted != null)
                TextHotKey.HotKeyCommitted += onHotKeyCommitted;
        }

        public DIYViewer(ISub sub, string hotKey = "", Action? onHotKeyRecording = null, Action<HotKeyTextBox, bool>? onHotKeyCommitted = null)
            : this(onHotKeyRecording, onHotKeyCommitted)
        {
            TextName.Text = sub.Name;
            TextContent.Text = sub.Info;
            TextHotKey.Text = hotKey;
        }

        public string HotKey => TextHotKey.Text;

        public Sub ToSub()
        {
            return new Sub(TextName.Text, TextContent.Text);
        }

        private void SelectFilePath_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog sfd = new OpenFileDialog();
            sfd.Filter = "所有可执行文件".Translate() + "|*.exe;*.lnk;*.bat;*.cmd|" + "所有文件".Translate() + "|*.*";
            if (sfd.ShowDialog() == true)
            {
                TextContent.Text = sfd.FileName;
            }
        }

        private void del_this_Click(object sender, RoutedEventArgs e)
        {
            ((StackPanel)this.Parent).Children.Remove(this);
        }

        private void Send_Top_Click(object sender, RoutedEventArgs e)
        {
            var sp = ((StackPanel)this.Parent);
            sp.Children.Remove(this);
            sp.Children.Insert(0, this);
        }

        private void Send_Botton_Click(object sender, RoutedEventArgs e)
        {
            var sp = ((StackPanel)this.Parent);
            sp.Children.Remove(this);
            sp.Children.Add(this);
        }
    }
}
