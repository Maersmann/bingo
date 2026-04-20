using System;
using System.Windows;

namespace Bingo
{
    /// <summary>
    /// Interaction logic for DashboardWindow.xaml
    /// </summary>
    public partial class DashboardWindow : Window
    {
        public DashboardWindow()
        {
            InitializeComponent();
            this.Title = "Bingo";
            this.WindowState = WindowState.Maximized;
            this.ResizeMode = ResizeMode.CanResize;
        }
    }
}
