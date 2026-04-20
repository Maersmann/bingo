using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;

namespace Bingo
{
    /// <summary>
    /// Interaction logic for DetailsWindow.xaml
    /// </summary>
    public partial class DetailsWindow : Window
    {
        private readonly ObservableCollection<int>[] _collections = new ObservableCollection<int>[9];

        public DetailsWindow()
        {
            InitializeComponent();
            this.Title = "Bingo";

            // build dynamic UI and replace the placeholder content
            var scroll = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            // create a Grid with 9 equal columns (1..9)
            var rangesPanel = new Grid { Margin = new Thickness(12) };
            for (int c = 0; c < 9; c++)
            {
                rangesPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }
            scroll.Content = rangesPanel;
            this.Content = scroll;
            this.WindowState = WindowState.Maximized;

            // two alternating background colors for the ranges
            var colorA = (Brush)new SolidColorBrush(Color.FromRgb(235, 248, 249)); // light
            var colorB = (Brush)new SolidColorBrush(Color.FromRgb(220, 235, 242));

            // prepare a DataTemplate for list items that scales with available space
            string templateXaml =
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
                "<Viewbox Stretch='Uniform' MaxHeight='120' MaxWidth='180' Margin='4'>" +
                "  <Border CornerRadius='8' Background='#FF4DB6AC' Padding='8' HorizontalAlignment='Stretch'>" +
                "    <TextBlock Text='{Binding}' Foreground='White' FontWeight='Bold' FontSize='40' HorizontalAlignment='Center' VerticalAlignment='Center'/>" +
                "  </Border>" +
                "</Viewbox></DataTemplate>";
            var itemTemplate = (DataTemplate)XamlReader.Parse(templateXaml);

            // create 9 range panels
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
                    CornerRadius = new CornerRadius(8),
                    Background = (i % 2 == 0) ? colorA : colorB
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

                var list = new ListBox
                {
                    ItemsSource = col,
                    ItemTemplate = itemTemplate,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0)
                };

                dock.Children.Add(list);
                border.Child = dock;
                Grid.SetColumn(border, i);
                rangesPanel.Children.Add(border);
            }

            // initialize collections from current selected numbers
            foreach (var n in NumberBroadcastService.SelectedNumbers.OrderBy(x => x))
            {
                AddToRange(n);
            }

            // subscribe events
            NumberBroadcastService.NumberAdded += OnNumberAdded;
            NumberBroadcastService.NumberRemoved += OnNumberRemoved;
        }

        private void OnNumberAdded(int number)
        {
            Dispatcher.Invoke(() => AddToRange(number));
        }

        private void OnNumberRemoved(int number)
        {
            Dispatcher.Invoke(() => RemoveFromRange(number));
        }

        private void AddToRange(int number)
        {
            if (number < 1 || number > 90) return;
            int idx = (number - 1) / 10;
            var col = _collections[idx];
            if (col.Contains(number)) return;

            // insert in sorted ascending order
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
        }
    }
}
