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
        private readonly Func<OtpResult, bool> _onCopyClicked;
        private readonly Action<OtpResult> _onDismissed;

        private static readonly SolidColorBrush Mint = new SolidColorBrush(Color.FromRgb(116, 241, 190));
        private static readonly Brush Warning = new SolidColorBrush(Color.FromRgb(255, 190, 104));
        private static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(10, 39, 31));
        private static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable Text, Segoe UI");
        private static readonly Geometry CopyGlyph = Geometry.Parse(
            "M5.5,4.5 V3.5 Q5.5,1.5 7.5,1.5 H12.5 Q14.5,1.5 14.5,3.5 V8.5 Q14.5,10.5 12.5,10.5 H11.5 " +
            "M1.5,7.5 Q1.5,5.5 3.5,5.5 H8.5 Q10.5,5.5 10.5,7.5 V12.5 Q10.5,14.5 8.5,14.5 H3.5 Q1.5,14.5 1.5,12.5 Z");
        private static readonly Geometry CheckGlyph = Geometry.Parse("M2,8 L6.2,12.2 L14,4");
        private static readonly Geometry PasteGlyph = Geometry.Parse(
            "M5,3 H3.5 Q2,3 2,4.5 V13 Q2,14.5 3.5,14.5 H12.5 Q14,14.5 14,13 V4.5 Q14,3 12.5,3 H11 " +
            "M5,3.5 V2.5 Q5,1.5 6,1.5 H10 Q11,1.5 11,2.5 V3.5 Q11,4.5 10,4.5 H6 Q5,4.5 5,3.5 Z M8,7 V12 M5.8,9.8 L8,12 L10.2,9.8");

        private readonly TranslateTransform _slideTransform = new TranslateTransform();
        private readonly Border _cardBorder;
        private readonly TextBlock _sourceText;
        private readonly TextBlock _codeText;
        private readonly TextBlock _pasteLabel;
        private readonly Path _pasteIcon;
        private readonly Path _copyIcon;
        private readonly Path _ring = new Path();
        private readonly ArcSegment _sweep = new ArcSegment();
        private readonly DispatcherTimer _tickTimer = new DispatcherTimer();
        private readonly DispatcherTimer _copyReset = new DispatcherTimer();
        private readonly DispatcherTimer _hideDelay = new DispatcherTimer();
        private OtpResult _currentOtp;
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
            Func<OtpResult, bool> onCopyClicked,
            Action<OtpResult> onDismissed)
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

            // Keep the shadow on a separate layer so the moving arc never blurs the text.
            Grid root = new Grid { Margin = new Thickness(22, 16, 22, 34), RenderTransform = _slideTransform };
            CornerRadius corners = new CornerRadius(24);
            root.Children.Add(new Border
            {
                CornerRadius = corners, Background = Brushes.Black, IsHitTestVisible = false,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black, BlurRadius = 20, ShadowDepth = 6, Direction = 270, Opacity = 0.42
                }
            });
            _cardBorder = new Border
            {
                CornerRadius = corners, Cursor = Cursors.Hand,
                Background = new LinearGradientBrush(Color.FromRgb(32, 38, 42), Color.FromRgb(23, 24, 29), 24),
                BorderBrush = new LinearGradientBrush(Color.FromArgb(62, 255, 255, 255), Color.FromArgb(23, 255, 255, 255), 90),
                BorderThickness = new Thickness(1), Padding = new Thickness(12, 11, 8, 11)
            };
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(BuildMessagesBadge());

            StackPanel text = new StackPanel
            {
                Width = 119, Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center
            };
            _sourceText = new TextBlock
            {
                FontFamily = UiFont, FontSize = 12, FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush(Color.FromRgb(184, 193, 201)),
                TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 18
            };
            _codeText = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"), FontSize = 23,
                FontWeight = FontWeights.SemiBold, Foreground = Brushes.White,
                Margin = new Thickness(-1, -2, 0, 0)
            };
            System.Windows.Documents.Typography.SetNumeralAlignment(_codeText, FontNumeralAlignment.Tabular);
            text.Children.Add(_sourceText);
            text.Children.Add(new Viewbox
            {
                StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left,
                Height = 30, Child = _codeText
            });
            row.Children.Add(text);

            StackPanel paste = new StackPanel { Orientation = Orientation.Horizontal };
            _pasteIcon = Glyph(PasteGlyph, Ink);
            paste.Children.Add(_pasteIcon);
            _pasteLabel = new TextBlock
            {
                FontFamily = UiFont, FontSize = 13, FontWeight = FontWeights.SemiBold,
                Foreground = Ink, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
            };
            paste.Children.Add(_pasteLabel);
            Button pasteButton = ActionButton(84, paste, "Paste into active field (Ctrl+Alt+V)",
                Mint.Color, Color.FromRgb(151, 255, 210));
            pasteButton.Click += delegate { TriggerPaste(); };
            row.Children.Add(pasteButton);

            _copyIcon = Glyph(CopyGlyph, Brushes.White);
            Button copy = ActionButton(34, _copyIcon, "Copy code to clipboard",
                Color.FromArgb(24, 255, 255, 255), Color.FromArgb(46, 255, 255, 255));
            copy.Margin = new Thickness(6, 0, 3, 0);
            copy.Click += delegate { TriggerCopy(); };
            row.Children.Add(copy);

            Path cross = Glyph(Geometry.Parse("M3.5,3.5 L12.5,12.5 M12.5,3.5 L3.5,12.5"),
                new SolidColorBrush(Color.FromRgb(182, 186, 195)));
            Button close = ActionButton(32, cross, "Dismiss", Color.FromArgb(0, 255, 255, 255),
                Color.FromArgb(32, 255, 255, 255));
            close.Click += delegate { DismissAnimated(); };
            row.Children.Add(close);

            _cardBorder.Child = row;
            root.Children.Add(_cardBorder);
            Content = root;

            _cardBorder.MouseLeftButtonDown += Card_MouseLeftButtonDown;
            _cardBorder.MouseMove += Card_MouseMove;
            _cardBorder.MouseLeftButtonUp += Card_MouseLeftButtonUp;
            _cardBorder.LostMouseCapture += delegate { _isDragging = false; };

            _tickTimer.Interval = TimeSpan.FromMilliseconds(100);
            _tickTimer.Tick += delegate { UpdateCountdown(); };
            _copyReset.Interval = TimeSpan.FromMilliseconds(1000);
            _copyReset.Tick += delegate { ResetCopy(); };
            _hideDelay.Interval = TimeSpan.FromMilliseconds(600);
            _hideDelay.Tick += delegate { DismissAnimated(); };
            SourceInitialized += PillWindow_SourceInitialized;
        }

        private static Path Glyph(Geometry shape, Brush color)
        {
            return new Path
            {
                Width = 16, Height = 16, Data = shape, Stroke = color, StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round, SnapsToDevicePixels = false,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private static Button ActionButton(double width, UIElement content, string label, Color normal, Color hover)
        {
            // Native button capture lets a pointer slide off to cancel without starting a drag.
            FrameworkElementFactory surface = new FrameworkElementFactory(typeof(Border));
            surface.SetValue(Border.CornerRadiusProperty, new CornerRadius(17));
            SolidColorBrush fill = new SolidColorBrush(normal);
            surface.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            surface.AppendChild(presenter);
            ScaleTransform scale = new ScaleTransform();
            Button button = new Button
            {
                Width = width, Height = 34, Background = fill, Content = content,
                Template = new ControlTemplate(typeof(Button)) { VisualTree = surface },
                Cursor = Cursors.Hand, Focusable = false, ToolTip = label,
                RenderTransform = scale, RenderTransformOrigin = new Point(0.5, 0.5)
            };
            System.Windows.Automation.AutomationProperties.SetName(button, label);
            Action<Color> tint = delegate(Color target)
            {
                fill.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(target, TimeSpan.FromMilliseconds(120)));
            };
            button.MouseEnter += delegate(object s, MouseEventArgs e) { if (e.StylusDevice == null) tint(hover); };
            button.MouseLeave += delegate { tint(normal); };
            button.IsMouseCapturedChanged += delegate
            {
                double target = button.IsMouseCaptured && SystemParameters.ClientAreaAnimation ? 0.96 : 1;
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, EaseTo(target, 120));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, EaseTo(target, 120));
            };
            return button;
        }

        private Grid BuildMessagesBadge()
        {
            Grid badge = new Grid { Width = 44, Height = 44, SnapsToDevicePixels = false, UseLayoutRounding = false };
            badge.Children.Add(new Ellipse
            {
                Width = 43, Height = 43, StrokeThickness = 2,
                Stroke = new SolidColorBrush(Color.FromArgb(36, 255, 255, 255))
            });
            // A fixed viewport isolates the arc from the window's SizeToContent measurement.
            Canvas dial = new Canvas { Width = 44, Height = 44, ClipToBounds = true };
            PathFigure arc = new PathFigure { StartPoint = new Point(22, 1.5), IsFilled = false };
            _sweep.Size = new Size(20.5, 20.5);
            _sweep.SweepDirection = SweepDirection.Clockwise;
            arc.Segments.Add(_sweep);
            _ring.Data = new PathGeometry(new[] { arc });
            _ring.StrokeThickness = 2;
            _ring.StrokeStartLineCap = _ring.StrokeEndLineCap = PenLineCap.Round;
            dial.Children.Add(_ring);
            badge.Children.Add(dial);
            badge.Children.Add(new Ellipse
            {
                Width = 34, Height = 34,
                Fill = new LinearGradientBrush(Color.FromRgb(39, 86, 73), Color.FromRgb(25, 56, 49), 90)
            });
            badge.Children.Add(new Path
            {
                Width = 22, Height = 22, Fill = Mint,
                Data = Geometry.Parse("M11,2 C5.5,2 1,5.7 1,10.5 C1,13 2.2,15 4.3,16.7 L3,20.5 L8,18.6 " +
                    "C14.3,20.2 21,16.3 21,10.5 C21,5.7 16.5,2 11,2 Z " +
                    "M6,10.5 a1.25,1.25 0 1 0 2.5,0 a1.25,1.25 0 1 0 -2.5,0 " +
                    "M9.75,10.5 a1.25,1.25 0 1 0 2.5,0 a1.25,1.25 0 1 0 -2.5,0 " +
                    "M13.5,10.5 a1.25,1.25 0 1 0 2.5,0 a1.25,1.25 0 1 0 -2.5,0")
            });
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
            if (_dragMoved || Math.Abs(dx) > 4 || Math.Abs(dy) > 4)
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
            _hideDelay.Stop();
            ResetCopy();
            if (_cardBorder.IsMouseCaptureWithin) Mouse.Capture(null);
            _currentOtp = otp;
            _isClosingAnim = false;
            _sourceText.Text = string.IsNullOrWhiteSpace(otp.SourceLabel)
                ? "Messages" : otp.SourceLabel.Replace('\r', ' ').Replace('\n', ' ').Trim();
            _sourceText.ToolTip = _sourceText.Text;
            _codeText.Text = otp.DisplayCode;
            _pasteLabel.Text = "Paste";
            _pasteIcon.Data = PasteGlyph;
            _pasteIcon.BeginAnimation(OpacityProperty, null);
            if (!UpdateCountdown()) return;

            if (!IsVisible)
            {
                BeginAnimation(OpacityProperty, null);
                _slideTransform.BeginAnimation(TranslateTransform.YProperty, null);
                Opacity = 0;
                _slideTransform.Y = SystemParameters.ClientAreaAnimation ? 10 : 0;
                Show();
                UpdateLayout();
                PositionPill();
            }

            // Reverse an interrupted exit in place. A replacement shouldn't replay the entrance.
            _slideTransform.BeginAnimation(TranslateTransform.YProperty, EaseTo(0, 220));
            BeginAnimation(OpacityProperty, EaseTo(1, 180));
            _tickTimer.Start();
        }

        public void ShowPastedConfirmationAndHide(OtpResult otp)
        {
            if (otp != _currentOtp || !IsVisible || _isClosingAnim) return;
            _isClosingAnim = true;
            _tickTimer.Stop();
            _pasteLabel.Text = "Pasted";
            _pasteIcon.Data = CheckGlyph;
            ShowFeedback(_pasteIcon);
            _hideDelay.Start();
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
            if (_isClosingAnim || !UpdateCountdown()) return;
            if (_onPasteClicked != null) _onPasteClicked(_currentOtp);
        }

        private void TriggerCopy()
        {
            if (_isClosingAnim || !UpdateCountdown() || _onCopyClicked == null) return;
            _copyReset.Stop();
            bool success = _onCopyClicked(_currentOtp);
            _copyIcon.Data = success ? CheckGlyph : Geometry.Parse("M8,2 V9 M8,13 V13.5");
            _copyIcon.Stroke = success ? Mint : Warning;
            ShowFeedback(_copyIcon);
            _copyReset.Start();
        }

        private void ResetCopy()
        {
            _copyReset.Stop();
            _copyIcon.Data = CopyGlyph;
            _copyIcon.Stroke = Brushes.White;
            _copyIcon.BeginAnimation(OpacityProperty, null);
        }

        private bool UpdateCountdown()
        {
            if (_currentOtp == null) return false;
            double remaining = _config.TtlSeconds - (DateTime.UtcNow - _currentOtp.ReceivedAtUtc).TotalSeconds;
            if (remaining <= 0)
            {
                DismissAnimated();
                return false;
            }

            // Coincident arc endpoints draw nothing in WPF. Leave a subpixel gap under the round caps.
            double fraction = Math.Min(0.99999, remaining / _config.TtlSeconds);
            double angle = 2 * Math.PI * fraction;
            _sweep.Point = new Point(22 + 20.5 * Math.Sin(angle), 22 - 20.5 * Math.Cos(angle));
            _sweep.IsLargeArc = fraction > 0.5;
            _ring.Stroke = remaining <= 10 ? Warning : Mint;
            return true;
        }

        private static DoubleAnimationUsingKeyFrames EaseTo(double target, int milliseconds)
        {
            DoubleAnimationUsingKeyFrames animation = new DoubleAnimationUsingKeyFrames();
            animation.Duration = TimeSpan.FromMilliseconds(milliseconds);
            animation.KeyFrames.Add(new SplineDoubleKeyFrame(target, KeyTime.FromPercent(1),
                new KeySpline(0.23, 1, 0.32, 1)));
            return animation;
        }

        private static void ShowFeedback(Path icon)
        {
            icon.BeginAnimation(OpacityProperty, new DoubleAnimation(0.3, 1, TimeSpan.FromMilliseconds(150)));
        }

        public void DismissAnimated()
        {
            if (_currentOtp == null) return;
            _tickTimer.Stop();
            _hideDelay.Stop();
            ResetCopy();
            if (_cardBorder.IsMouseCaptureWithin) Mouse.Capture(null);
            _isClosingAnim = true;
            OtpResult dismissed = _currentOtp;
            _currentOtp = null;
            if (_onDismissed != null) _onDismissed(dismissed);

            _slideTransform.BeginAnimation(TranslateTransform.YProperty, EaseTo(SystemParameters.ClientAreaAnimation ? 6 : 0, 150));
            DoubleAnimationUsingKeyFrames fade = EaseTo(0, 150);
            fade.Completed += delegate
            {
                if (_currentOtp != null) return;
                Hide();
                _sourceText.ToolTip = null;
                _sourceText.Text = _codeText.Text = "";
            };
            BeginAnimation(OpacityProperty, fade);
        }
    }
}
