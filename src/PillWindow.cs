using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace OtpBridge
{
    public class PillWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int MA_NOACTIVATE = 3;

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new IntPtr(GetWindowLong32(hWnd, nIndex));
        }

        private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
        {
            return IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));
        }

        private readonly AppConfig _config;
        private readonly Action<OtpResult> _onPasteClicked;
        private readonly Action<OtpResult> _onCopyClicked;
        private readonly Action _onDismissed;

        private readonly Border _cardBorder;
        private readonly TranslateTransform _slideTransform;
        private readonly TextBlock _sourceText;
        private readonly TextBlock _codeText;
        private readonly Border _pasteButton;
        private readonly TextBlock _pasteButtonText;
        private readonly Border _copyButton;
        private readonly TextBlock _copyIconText;
        private readonly Border _closeButton;
        private readonly Rectangle _progressFill;

        private readonly DispatcherTimer _tickTimer;
        private OtpResult _currentOtp;
        private double _remainingSeconds;
        private double _totalSeconds;
        private bool _isHovering;
        private bool _isDragging;
        private bool _dragMoved;
        private POINT _dragStartScreen;
        private double _dragStartLeft;
        private double _dragStartTop;
        private double _dpiScaleX = 1.0;
        private double _dpiScaleY = 1.0;
        private bool _isClosingAnim;

        public PillWindow(
            AppConfig config,
            Action<OtpResult> onPasteClicked,
            Action<OtpResult> onCopyClicked,
            Action onDismissed)
        {
            _config = config;
            _onPasteClicked = onPasteClicked;
            _onCopyClicked = onCopyClicked;
            _onDismissed = onDismissed;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            _slideTransform = new TranslateTransform(0, 16);

            // Root container with margin so drop shadow never clips
            Grid root = new Grid();
            root.Margin = new Thickness(20, 14, 20, 22);
            root.RenderTransform = _slideTransform;

            // Main frosted-dark pill surface
            _cardBorder = new Border();
            _cardBorder.CornerRadius = new CornerRadius(22);
            _cardBorder.Background = new SolidColorBrush(Color.FromArgb(242, 24, 24, 28));
            _cardBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(52, 255, 255, 255));
            _cardBorder.BorderThickness = new Thickness(1);
            _cardBorder.Cursor = Cursors.Hand;
            _cardBorder.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 26,
                ShadowDepth = 8,
                Direction = 270,
                Opacity = 0.48
            };

            // Inner clipped layout so bottom TTL bar respects rounded corners
            Border clipHost = new Border();
            clipHost.CornerRadius = new CornerRadius(21);
            clipHost.ClipToBounds = true;

            Grid innerGrid = new Grid();
            innerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            innerGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(2.5) });

            // Content row
            Grid contentRow = new Grid();
            contentRow.Margin = new Thickness(12, 10, 11, 10);
            contentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            contentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            contentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // 1. Messages icon badge
            Border iconBadge = BuildMessagesBadge();
            Grid.SetColumn(iconBadge, 0);
            contentRow.Children.Add(iconBadge);

            // 2. Source label + OTP digits
            StackPanel textStack = new StackPanel();
            textStack.VerticalAlignment = VerticalAlignment.Center;
            textStack.Margin = new Thickness(12, 0, 18, 0);

            _sourceText = new TextBlock();
            _sourceText.Text = "From Messages";
            _sourceText.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            _sourceText.FontSize = 11;
            _sourceText.Foreground = new SolidColorBrush(Color.FromRgb(158, 158, 168));
            _sourceText.MaxWidth = 200;
            _sourceText.TextTrimming = TextTrimming.CharacterEllipsis;

            _codeText = new TextBlock();
            _codeText.Text = "482 910";
            _codeText.FontFamily = new FontFamily("Segoe UI Variable Display, Cascadia Mono, Consolas, Segoe UI");
            _codeText.FontSize = 19;
            _codeText.FontWeight = FontWeights.SemiBold;
            _codeText.Foreground = Brushes.White;
            _codeText.Margin = new Thickness(0, 1, 0, 0);

            textStack.Children.Add(_sourceText);
            textStack.Children.Add(_codeText);
            Grid.SetColumn(textStack, 1);
            contentRow.Children.Add(textStack);

            // 3. Action buttons (Paste + Copy + Close)
            StackPanel actions = new StackPanel();
            actions.Orientation = Orientation.Horizontal;
            actions.VerticalAlignment = VerticalAlignment.Center;

            // Primary Paste button
            _pasteButton = new Border();
            _pasteButton.CornerRadius = new CornerRadius(14);
            _pasteButton.Background = new SolidColorBrush(Color.FromRgb(10, 132, 255));
            _pasteButton.Padding = new Thickness(14, 7, 14, 7);
            _pasteButton.Margin = new Thickness(0, 0, 6, 0);
            _pasteButton.Cursor = Cursors.Hand;
            _pasteButton.ToolTip = "Paste into active field (Ctrl+Alt+V)";

            _pasteButtonText = new TextBlock();
            _pasteButtonText.Text = "Paste";
            _pasteButtonText.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            _pasteButtonText.FontSize = 12.5;
            _pasteButtonText.FontWeight = FontWeights.SemiBold;
            _pasteButtonText.Foreground = Brushes.White;
            _pasteButton.Child = _pasteButtonText;

            _pasteButton.MouseEnter += delegate
            {
                if (!_isClosingAnim) _pasteButton.Background = new SolidColorBrush(Color.FromRgb(42, 150, 255));
            };
            _pasteButton.MouseLeave += delegate
            {
                if (!_isClosingAnim) _pasteButton.Background = new SolidColorBrush(Color.FromRgb(10, 132, 255));
            };
            _pasteButton.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                TriggerPaste();
            };

            // Copy icon button
            _copyButton = new Border();
            _copyButton.Width = 28;
            _copyButton.Height = 28;
            _copyButton.CornerRadius = new CornerRadius(14);
            _copyButton.Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255));
            _copyButton.Margin = new Thickness(0, 0, 5, 0);
            _copyButton.Cursor = Cursors.Hand;
            _copyButton.ToolTip = "Copy code to clipboard";

            _copyIconText = new TextBlock();
            _copyIconText.Text = "\uE8C8"; // Segoe MDL2 Assets Copy icon
            _copyIconText.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets, Segoe UI");
            _copyIconText.FontSize = 12;
            _copyIconText.Foreground = new SolidColorBrush(Color.FromRgb(215, 215, 222));
            _copyIconText.HorizontalAlignment = HorizontalAlignment.Center;
            _copyIconText.VerticalAlignment = VerticalAlignment.Center;
            _copyButton.Child = _copyIconText;

            _copyButton.MouseEnter += delegate { _copyButton.Background = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)); };
            _copyButton.MouseLeave += delegate { _copyButton.Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)); };
            _copyButton.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                TriggerCopy();
            };

            // Close button
            _closeButton = new Border();
            _closeButton.Width = 26;
            _closeButton.Height = 26;
            _closeButton.CornerRadius = new CornerRadius(13);
            _closeButton.Background = Brushes.Transparent;
            _closeButton.Cursor = Cursors.Hand;
            _closeButton.ToolTip = "Dismiss";

            TextBlock closeGlyph = new TextBlock();
            closeGlyph.Text = "\u2715";
            closeGlyph.FontFamily = new FontFamily("Segoe UI");
            closeGlyph.FontSize = 11;
            closeGlyph.Foreground = new SolidColorBrush(Color.FromRgb(142, 142, 152));
            closeGlyph.HorizontalAlignment = HorizontalAlignment.Center;
            closeGlyph.VerticalAlignment = VerticalAlignment.Center;
            _closeButton.Child = closeGlyph;

            _closeButton.MouseEnter += delegate
            {
                _closeButton.Background = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255));
                closeGlyph.Foreground = Brushes.White;
            };
            _closeButton.MouseLeave += delegate
            {
                _closeButton.Background = Brushes.Transparent;
                closeGlyph.Foreground = new SolidColorBrush(Color.FromRgb(142, 142, 152));
            };
            _closeButton.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                DismissAnimated();
            };

            actions.Children.Add(_pasteButton);
            actions.Children.Add(_copyButton);
            actions.Children.Add(_closeButton);
            Grid.SetColumn(actions, 2);
            contentRow.Children.Add(actions);

            Grid.SetRow(contentRow, 0);
            innerGrid.Children.Add(contentRow);

            // Bottom subtle TTL countdown bar
            Grid progressTrack = new Grid();
            progressTrack.Background = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255));
            _progressFill = new Rectangle();
            _progressFill.HorizontalAlignment = HorizontalAlignment.Left;
            _progressFill.Fill = new SolidColorBrush(Color.FromArgb(180, 10, 132, 255));
            _progressFill.Height = 2.5;
            progressTrack.Children.Add(_progressFill);

            Grid.SetRow(progressTrack, 1);
            innerGrid.Children.Add(progressTrack);

            clipHost.Child = innerGrid;
            _cardBorder.Child = clipHost;
            root.Children.Add(_cardBorder);
            Content = root;

            // Hover pauses countdown
            MouseEnter += delegate { _isHovering = true; };
            MouseLeave += delegate { _isHovering = false; };

            // Non-activating click-to-paste or drag-to-move on card body
            _cardBorder.MouseLeftButtonDown += Card_MouseLeftButtonDown;
            _cardBorder.MouseMove += Card_MouseMove;
            _cardBorder.MouseLeftButtonUp += Card_MouseLeftButtonUp;

            _tickTimer = new DispatcherTimer();
            _tickTimer.Interval = TimeSpan.FromMilliseconds(100);
            _tickTimer.Tick += TickTimer_Tick;

            SourceInitialized += PillWindow_SourceInitialized;
        }

        private static Border BuildMessagesBadge()
        {
            Border badge = new Border();
            badge.Width = 34;
            badge.Height = 34;
            badge.CornerRadius = new CornerRadius(11);
            badge.Background = new LinearGradientBrush(
                Color.FromRgb(64, 214, 100),
                Color.FromRgb(32, 162, 68),
                90.0);

            // Clean vector speech bubble
            Path bubble = new Path();
            bubble.Fill = Brushes.White;
            bubble.Stretch = Stretch.Uniform;
            bubble.Width = 17;
            bubble.Height = 16;
            bubble.HorizontalAlignment = HorizontalAlignment.Center;
            bubble.VerticalAlignment = VerticalAlignment.Center;
            bubble.Data = Geometry.Parse("M12,2 C6.48,2 2,5.88 2,10.67 C2,13.28 3.33,15.62 5.44,17.2 L4.4,21.2 L8.7,19.1 C9.74,19.38 10.85,19.53 12,19.53 C17.52,19.53 22,15.65 22,10.86 C22,6.07 17.52,2 12,2 Z");

            badge.Child = bubble;
            return badge;
        }

        private void PillWindow_SourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            IntPtr exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
            long newStyle = exStyle.ToInt64() | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(newStyle));

            HwndSource source = HwndSource.FromHwnd(hwnd);
            if (source != null)
            {
                source.AddHook(WndProc);
                if (source.CompositionTarget != null)
                {
                    Matrix m = source.CompositionTarget.TransformToDevice;
                    _dpiScaleX = m.M11 > 0 ? m.M11 : 1.0;
                    _dpiScaleY = m.M22 > 0 ? m.M22 : 1.0;
                }
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_MOUSEACTIVATE)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }
            return IntPtr.Zero;
        }

        private void Card_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_isClosingAnim) return;
            _isDragging = true;
            _dragMoved = false;
            GetCursorPos(out _dragStartScreen);
            _dragStartLeft = Left;
            _dragStartTop = Top;
            _cardBorder.CaptureMouse();
            e.Handled = true;
        }

        private void Card_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;
            POINT cur;
            GetCursorPos(out cur);
            double dx = (cur.X - _dragStartScreen.X) / _dpiScaleX;
            double dy = (cur.Y - _dragStartScreen.Y) / _dpiScaleY;
            if (Math.Abs(dx) > 4 || Math.Abs(dy) > 4)
            {
                _dragMoved = true;
                Left = _dragStartLeft + dx;
                Top = _dragStartTop + dy;
            }
        }

        private void Card_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            _cardBorder.ReleaseMouseCapture();

            if (_dragMoved)
            {
                _config.PillLeft = Left;
                _config.PillTop = Top;
                ConfigManager.Save(_config);
            }
            else
            {
                // Clicking the pill body / code triggers one-click Paste just like iOS QuickType
                TriggerPaste();
            }
            e.Handled = true;
        }

        public void ShowOtp(OtpResult otp)
        {
            if (otp == null) return;
            _currentOtp = otp;
            _isClosingAnim = false;
            _totalSeconds = _config.TtlSeconds;
            _remainingSeconds = _totalSeconds;

            _sourceText.Text = string.IsNullOrEmpty(otp.SourceLabel)
                ? "From Messages"
                : "From Messages \u00B7 " + otp.SourceLabel;
            _codeText.Text = otp.DisplayCode;

            _pasteButtonText.Text = "Paste";
            _pasteButton.Background = new SolidColorBrush(Color.FromRgb(10, 132, 255));
            _copyIconText.Text = "\uE8C8";
            _progressFill.Fill = new SolidColorBrush(Color.FromArgb(180, 10, 132, 255));

            UpdateLayout();
            PositionPill();

            if (!IsVisible)
            {
                Opacity = 0;
                _slideTransform.Y = 16;
                Show();
                // Re-position once actual rendered width/height are known
                UpdateLayout();
                PositionPill();
            }

            UpdateProgressWidth();
            AnimateIn();
            _tickTimer.Start();
        }

        public void ShowPastedConfirmationAndHide()
        {
            if (!IsVisible) return;
            _isClosingAnim = true;
            _tickTimer.Stop();

            _pasteButtonText.Text = "Pasted \u2713";
            _pasteButton.Background = new SolidColorBrush(Color.FromRgb(48, 209, 88));
            _progressFill.Fill = new SolidColorBrush(Color.FromRgb(48, 209, 88));

            DispatcherTimer hideDelay = new DispatcherTimer();
            hideDelay.Interval = TimeSpan.FromMilliseconds(520);
            hideDelay.Tick += delegate
            {
                hideDelay.Stop();
                DismissAnimated();
            };
            hideDelay.Start();
        }

        public void ResetPosition()
        {
            _config.PillLeft = null;
            _config.PillTop = null;
            ConfigManager.Save(_config);
            if (IsVisible)
            {
                PositionPill();
            }
        }

        private void PositionPill()
        {
            Rect work = SystemParameters.WorkArea;
            double w = ActualWidth > 0 ? ActualWidth : 340;
            double h = ActualHeight > 0 ? ActualHeight : 96;

            if (_config.PillLeft.HasValue && _config.PillTop.HasValue)
            {
                double clampedLeft = Math.Max(work.Left - 10, Math.Min(work.Right - w + 10, _config.PillLeft.Value));
                double clampedTop = Math.Max(work.Top - 10, Math.Min(work.Bottom - h + 10, _config.PillTop.Value));
                Left = clampedLeft;
                Top = clampedTop;
            }
            else
            {
                Left = work.Left + (work.Width - w) / 2.0;
                Top = work.Bottom - h - 6;
            }
        }

        private void TriggerPaste()
        {
            if (_currentOtp == null || _isClosingAnim) return;
            OtpResult otp = _currentOtp;
            if (_onPasteClicked != null)
            {
                _onPasteClicked(otp);
            }
        }

        private void TriggerCopy()
        {
            if (_currentOtp == null) return;
            OtpResult otp = _currentOtp;
            if (_onCopyClicked != null)
            {
                _onCopyClicked(otp);
            }
            _copyIconText.Text = "\uE73E"; // Checkmark
            DispatcherTimer revert = new DispatcherTimer();
            revert.Interval = TimeSpan.FromMilliseconds(900);
            revert.Tick += delegate
            {
                revert.Stop();
                _copyIconText.Text = "\uE8C8";
            };
            revert.Start();
        }

        private void TickTimer_Tick(object sender, EventArgs e)
        {
            if (_isHovering || _isDragging) return;
            _remainingSeconds -= 0.1;
            if (_remainingSeconds <= 0)
            {
                _remainingSeconds = 0;
                DismissAnimated();
                return;
            }
            UpdateProgressWidth();
        }

        private void UpdateProgressWidth()
        {
            double cardWidth = _cardBorder.ActualWidth > 0 ? _cardBorder.ActualWidth : 300;
            double frac = _totalSeconds > 0 ? Math.Max(0.0, Math.Min(1.0, _remainingSeconds / _totalSeconds)) : 0.0;
            _progressFill.Width = cardWidth * frac;
        }

        private void AnimateIn()
        {
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };

            DoubleAnimation slide = new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(220));
            slide.EasingFunction = ease;
            _slideTransform.BeginAnimation(TranslateTransform.YProperty, slide);

            DoubleAnimation fade = new DoubleAnimation(Opacity, 1.0, TimeSpan.FromMilliseconds(180));
            fade.EasingFunction = ease;
            BeginAnimation(OpacityProperty, fade);
        }

        public void DismissAnimated()
        {
            _tickTimer.Stop();
            _isClosingAnim = true;

            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseIn };
            DoubleAnimation slide = new DoubleAnimation(_slideTransform.Y, 12, TimeSpan.FromMilliseconds(150));
            slide.EasingFunction = ease;
            _slideTransform.BeginAnimation(TranslateTransform.YProperty, slide);

            DoubleAnimation fade = new DoubleAnimation(Opacity, 0.0, TimeSpan.FromMilliseconds(150));
            fade.EasingFunction = ease;
            fade.Completed += delegate
            {
                if (_isClosingAnim)
                {
                    Hide();
                    _currentOtp = null;
                    _isClosingAnim = false;
                    if (_onDismissed != null) _onDismissed();
                }
            };
            BeginAnimation(OpacityProperty, fade);
        }
    }
}
