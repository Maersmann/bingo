using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace Bingo
{
    public partial class RangesWindow : Window
    {
        private readonly ObservableCollection<int>[] _collections = new ObservableCollection<int>[9];

        public RangesWindow()
        {
            InitializeComponent();

            this.Title = "Bingo";
            this.WindowState = WindowState.Maximized;
            this.ResizeMode = ResizeMode.CanResize;

            // build UI dynamically
            var rangesGrid = new Grid { Margin = new Thickness(12) };
            for (int c = 0; c < 9; c++)
                rangesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var lightBackgroundBrush = new SolidColorBrush(Color.FromRgb(250, 250, 250));
            var alternateBackgroundBrush = new SolidColorBrush(Color.FromRgb(235, 240, 245));

            // ItemTemplate: Viewbox to scale the number to available cell size
            string itemTemplateXaml =
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
                "<Viewbox Stretch='Uniform'>" +
                "  <TextBlock Text='{Binding}' Foreground='Black' FontWeight='Bold' HorizontalAlignment='Center' VerticalAlignment='Center' />" +
                "</Viewbox></DataTemplate>";
            var itemTemplate = (DataTemplate)XamlReader.Parse(itemTemplateXaml);

            // ItemsPanelTemplate: UniformGrid with 10 rows to reserve space for up to 10 numbers
            string panelTemplateXaml =
                "<ItemsPanelTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
                "<UniformGrid Rows='10' Columns='1'/>" +
                "</ItemsPanelTemplate>";
            var itemsPanel = (ItemsPanelTemplate)XamlReader.Parse(panelTemplateXaml);

            for (int i = 0; i < 9; i++)
            {
                int start = i * 10 + 1;
                int end = start + 9;

                var col = new ObservableCollection<int>();
                _collections[i] = col;

                var border = new Border
                {
                    Margin = new Thickness(6),
                    Padding = new Thickness(8),
                    CornerRadius = new CornerRadius(6),
                    Background = (i % 2 == 0) ? lightBackgroundBrush : alternateBackgroundBrush
                };

                var dock = new DockPanel();

                var header = new TextBlock
                {
                    Text = $"{start} - {end}",
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 18,
                    Margin = new Thickness(4),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                DockPanel.SetDock(header, Dock.Top);
                dock.Children.Add(header);

                var itemsControl = new ItemsControl
                {
                    ItemsSource = col,
                    ItemTemplate = itemTemplate,
                    ItemsPanel = itemsPanel,
                    Background = Brushes.Transparent
                };

                // ensure it stretches
                itemsControl.VerticalAlignment = VerticalAlignment.Stretch;
                itemsControl.HorizontalAlignment = HorizontalAlignment.Stretch;

                dock.Children.Add(itemsControl);
                border.Child = dock;

                Grid.SetColumn(border, i);
                rangesGrid.Children.Add(border);
            }

            // set Content
            this.Content = rangesGrid;

            // initialize from current selection
            foreach (var n in NumberBroadcastService.SelectedNumbers.OrderBy(x => x))
            {
                AddToRange(n);
            }

            NumberBroadcastService.NumberAdded += OnNumberAdded;
            NumberBroadcastService.NumberRemoved += OnNumberRemoved;

            // announcement queue so popups are shown sequentially
            AnnouncementService.Announced += OnAnnouncementReceived;
            _ = ProcessAnnouncementQueue();
        }

        private void OnNumberAdded(int number)
        {
            // intentionally left blank: updates are applied after the announcement popup is closed
        }

        private readonly System.Collections.Concurrent.ConcurrentQueue<int> _announcementQueue = new System.Collections.Concurrent.ConcurrentQueue<int>();
        private bool _announcementProcessing = false;
        private AnnouncementWindow? _currentPopup;

        private void OnAnnouncementReceived(int number)
        {
            _announcementQueue.Enqueue(number);
        }

        private async System.Threading.Tasks.Task ProcessAnnouncementQueue()
        {
            if (_announcementProcessing) return;
            _announcementProcessing = true;
            while (true)
            {
                if (_announcementQueue.TryDequeue(out var number))
                {
                    // create the popup on the UI thread, but run ShowAndCloseAsync (which schedules animations on the dispatcher)
                    AnnouncementWindow popup = null;
                    await Dispatcher.InvokeAsync(() =>
                    {
                        var highlight = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(70, 86, 96));
                        popup = new AnnouncementWindow(number, highlight) { Owner = this };
                        _currentPopup = popup;
                    });

                    // await the popup lifecycle (will return when closed)
                    await popup.ShowAndCloseAsync(TimeSpan.FromSeconds(5));

                    // clear current popup reference on UI thread
                    await Dispatcher.InvokeAsync(() => _currentPopup = null);

                    // after popup closed, rebuild the affected column from the current selected numbers
                    var all = NumberBroadcastService.SelectedNumbers.OrderBy(x => x).ToList();
                    int idx = (number - 1) / 10;
                    var col = _collections[idx];
                    col.Clear();
                    foreach (var n in all.Where(x => (x - 1) / 10 == idx))
                        col.Add(n);

                    // force UI to update layout
                    try { this.UpdateLayout(); } catch { }
                    System.Diagnostics.Debug.WriteLine($"RangesWindow: refreshed column {idx}, count={col.Count}");
                }
                else
                {
                    await System.Threading.Tasks.Task.Delay(200);
                }
            }
        }

        private void OnNumberRemoved(int number)
        {
            Dispatcher.Invoke(() =>
            {
                RemoveFromRange(number);

                try
                {
                    if (_currentPopup != null && _currentPopup.DisplayNumber == number)
                    {
                        try { _currentPopup.Close(); } catch { }
                        _currentPopup = null;
                    }
                    else
                    {
                        // remove queued occurrences of the number
                        var remaining = new System.Collections.Generic.List<int>();
                        while (_announcementQueue.TryDequeue(out var q))
                        {
                            if (q != number) remaining.Add(q);
                        }
                        foreach (var r in remaining) _announcementQueue.Enqueue(r);
                    }
                }
                catch { }
            });
        }

        private void AddToRange(int number)
        {
            if (number < 1 || number > 90) return;
            int idx = (number - 1) / 10;
            var col = _collections[idx];
            if (col.Contains(number)) return;

            // insert in ascending order
            int insertAt = 0;
            while (insertAt < col.Count && col[insertAt] < number) insertAt++;
            col.Insert(insertAt, number);
        }

        private void RemoveFromRange(int number)
        {
            if (number < 1 || number > 90) return;
            int idx = (number - 1) / 10;
            var col = _collections[idx];
            if (col.Contains(number)) col.Remove(number);
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            NumberBroadcastService.NumberAdded -= OnNumberAdded;
            NumberBroadcastService.NumberRemoved -= OnNumberRemoved;
            AnnouncementService.Announced -= OnAnnouncementReceived;
        }
    }
}
