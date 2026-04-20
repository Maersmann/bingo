using System;
using System.Windows;

namespace Bingo
{
    /// <summary>
    /// Interaction logic for RecentNumbersWindow.xaml
    /// </summary>
    public partial class RecentNumbersWindow : Window
    {
        private const int MaxItems = 6;

        public RecentNumbersWindow()
        {
            InitializeComponent();
            this.Title = "Bingo";

            // populate with the last up to 10 selected numbers (most recent first)
            var all = NumberBroadcastService.SelectedNumbers;
            for (int i = all.Count - 1; i >= 0 && NumbersListBox.Items.Count < MaxItems; i--)
            {
                // insert so newest appear on the left (index 0) when using UniformGrid
                NumbersListBox.Items.Insert(0, all[i]);
            }

            // subscribe for future numbers
            // Do not update the view immediately on NumberAdded; updates occur after the announcement popup closes.
            NumberBroadcastService.NumberRemoved += OnNumberRemoved;

            // subscribe to announcement events and queue them locally so popups are shown sequentially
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
        private System.Threading.CancellationTokenSource? _currentPopupCts;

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
                    // create popup on UI thread
                    AnnouncementWindow popup = null;
                    var cts = new System.Threading.CancellationTokenSource();
                    await Dispatcher.InvokeAsync(() =>
                    {
                        var highlight = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(70, 86, 96));
                        popup = new AnnouncementWindow(number, highlight) { Owner = this };
                        _currentPopup = popup;
                        _currentPopupCts = cts;
                    });

                    // await popup lifecycle (returns when popup closed). Pass CTS so it can be cancelled on removal.
                    try
                    {
                        await popup.ShowAndCloseAsync(TimeSpan.FromSeconds(5), cts.Token);
                    }
                    catch (OperationCanceledException) { }
                    finally
                    {
                        // clear current popup reference on UI thread and dispose CTS
                        await Dispatcher.InvokeAsync(() => _currentPopup = null);
                        try { _currentPopupCts?.Dispose(); } catch { }
                        _currentPopupCts = null;
                    }

                    // after popup closed, refresh the recent list from the current selected numbers
                    NumbersListBox.Items.Clear();
                    var all = NumberBroadcastService.SelectedNumbers;
                    for (int i = all.Count - 1; i >= 0 && NumbersListBox.Items.Count < MaxItems; i--)
                    {
                        NumbersListBox.Items.Insert(0, all[i]);
                    }

                    // force UI to refresh and layout to ensure items are visible
                    try { NumbersListBox.Items.Refresh(); } catch { }
                    try { NumbersListBox.UpdateLayout(); } catch { }
                    System.Diagnostics.Debug.WriteLine($"RecentNumbersWindow: refreshed, count={NumbersListBox.Items.Count}");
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
                // remove all occurrences of the number in the recent list
                for (int i = NumbersListBox.Items.Count - 1; i >= 0; i--)
                {
                    if (NumbersListBox.Items[i] is int v && v == number)
                        NumbersListBox.Items.RemoveAt(i);
                }

                // if the removed number is currently being shown in a popup, close it
                try
                {
                    if (_currentPopup != null && _currentPopup.DisplayNumber == number)
                    {
                    try
                    {
                        // cancel the popup display via CTS if available, then close
                        try { _currentPopupCts?.Cancel(); } catch { }
                        try { _currentPopup?.Close(); } catch { }
                    }
                    catch { }
                    _currentPopup = null;
                    }
                    else
                    {
                        // remove all queued occurrences of the number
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

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            NumberBroadcastService.NumberAdded -= OnNumberAdded;
            NumberBroadcastService.NumberRemoved -= OnNumberRemoved;
            AnnouncementService.Announced -= OnAnnouncementReceived;
        }
    }
}
