using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Windows.Media.Animation;
using System.Windows.Media;

namespace Bingo
{
    public partial class AnnouncementWindow : Window
    {
        private System.Threading.Tasks.TaskCompletionSource<object?>? _lifetimeTcs;
        public int DisplayNumber { get; }

        public AnnouncementWindow(int number, System.Windows.Media.Brush? backgroundBrush = null)
        {
            InitializeComponent();
            DisplayNumber = number;
            NumberText.Text = number.ToString();

            // if a background brush was provided, try to set it on the root border (Content is the Border)
            try
            {
                if (backgroundBrush != null && this.Content is System.Windows.Controls.Border root)
                {
                    root.Background = backgroundBrush;
                }
            }
            catch
            {
                // ignore if something unexpected
            }
        }

        public Task ShowAndCloseAsync(TimeSpan displayDuration, System.Threading.CancellationToken cancellationToken = default)
        {
            _lifetimeTcs = new System.Threading.Tasks.TaskCompletionSource<object?>();

            // ensure we complete the lifetime task if the window is closed externally
            this.Closed += (s, e) => _lifetimeTcs?.TrySetResult(null);

            // if cancellation is requested, close the window (on UI thread)
            if (cancellationToken.CanBeCanceled)
            {
                cancellationToken.Register(() =>
                {
                    try { this.Dispatcher.Invoke(() => { try { this.Close(); } catch { } }); } catch { }
                });
            }

            // All UI operations must run on the window's dispatcher. We schedule the animations there
            // and complete the Task when the closing animation finishes.
            this.Dispatcher.Invoke(() =>
            {
                // ensure initial state
                this.Opacity = 0;

                // obtain root Border
                var root = this.Content as Border;
                if (root != null)
                {
                    if (!(root.RenderTransform is ScaleTransform))
                        root.RenderTransform = new ScaleTransform(0.85, 0.85);
                }

                if (!this.IsVisible)
                    this.Show();

                // entrance animations
                var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
                this.BeginAnimation(Window.OpacityProperty, fadeIn);

                if (root?.RenderTransform is ScaleTransform st)
                {
                    var scaleX = new DoubleAnimation(st.ScaleX, 1.0, TimeSpan.FromMilliseconds(300)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
                    var scaleY = new DoubleAnimation(st.ScaleY, 1.0, TimeSpan.FromMilliseconds(300)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
                    st.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
                    st.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
                }

                // after displayDuration elapses, start exit animations on the dispatcher
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = displayDuration };
                timer.Tick += (s, e) =>
                {
                    timer.Stop();

                    var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(300)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
                    this.BeginAnimation(Window.OpacityProperty, fadeOut);

                    if (root?.RenderTransform is ScaleTransform st2)
                    {
                        var scaleX2 = new DoubleAnimation(st2.ScaleX, 0.85, TimeSpan.FromMilliseconds(300)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
                        var scaleY2 = new DoubleAnimation(st2.ScaleY, 0.85, TimeSpan.FromMilliseconds(300)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
                        st2.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX2);
                        st2.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY2);
                    }

                    // do not rely on Completed event; start a short timer equal to animation duration
                    var finishTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(320) };
                    finishTimer.Tick += (fs, fe) =>
                    {
                        finishTimer.Stop();
                        try { this.Close(); } catch { }
                        _lifetimeTcs?.TrySetResult(null);
                    };
                    finishTimer.Start();
                };
                timer.Start();
            });

            return _lifetimeTcs!.Task;
        }
    }
}
