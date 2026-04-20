using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Collections.Generic;
using System;

namespace Bingo
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // single-instance references for child windows
        private RecentNumbersWindow? _recentWindow;
        private RangesWindow? _rangesWindow;
        private DashboardWindow? _dashboardWindow;
        public MainWindow()
        {
            InitializeComponent();
            PopulateButtons();

            OpenRecentBtn.Click += (s, e) => OpenOrActivateRecent();
            OpenRangesBtn.Click += (s, e) => OpenOrActivateRanges();
            OpenDashboardBtn.Click += (s, e) => OpenOrActivateDashboard();
        }

        private void OpenOrActivateRecent()
        {
            if (_recentWindow == null || !_recentWindow.IsLoaded)
            {
                _recentWindow = new RecentNumbersWindow();
                _recentWindow.Owner = this;
                _recentWindow.Closed += (s, e) => _recentWindow = null;
                _recentWindow.Show();
            }
            else
            {
                _recentWindow.Activate();
            }
        }

        private void OpenOrActivateRanges()
        {
            if (_rangesWindow == null || !_rangesWindow.IsLoaded)
            {
                _rangesWindow = new RangesWindow();
                _rangesWindow.Owner = this;
                _rangesWindow.Closed += (s, e) => _rangesWindow = null;
                _rangesWindow.Show();
            }
            else
            {
                _rangesWindow.Activate();
            }
        }

        private void OpenOrActivateDashboard()
        {
            if (_dashboardWindow == null || !_dashboardWindow.IsLoaded)
            {
                _dashboardWindow = new DashboardWindow();
                _dashboardWindow.Owner = this;
                _dashboardWindow.Closed += (s, e) => _dashboardWindow = null;
                _dashboardWindow.Show();
            }
            else
            {
                _dashboardWindow.Activate();
            }
        }

        private void PopulateButtons()
        {
            int rows = 10;
            int cols = 9;
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int number = col * 10 + row + 1;

                    var btn = new Button
                    {
                        Content = number.ToString(),
                        Margin = new Thickness(4),
                        FontSize = 48,
                        HorizontalContentAlignment = HorizontalAlignment.Center,
                        VerticalContentAlignment = VerticalAlignment.Center
                    };

                    if (NumberBroadcastService.IsSelected(number))
                    {
                        btn.Background = Brushes.LightGreen;
                    }

                    btn.Click += (s, e) =>
                    {
                        bool nowSelected = NumberBroadcastService.ToggleNumber(number);
                        btn.Background = nowSelected ? Brushes.LightGreen : SystemColors.ControlBrush;

                        // announce new numbers so windows can show popups (only when selected)
                        if (nowSelected)
                        {
                            AnnouncementService.Announce(number);
                        }
                    };

                    NumbersGrid.Children.Add(btn);
                }
            }
        }
    }
}