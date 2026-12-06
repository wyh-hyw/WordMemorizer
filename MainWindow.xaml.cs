using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WordMemorizer.Models;
using WordMemorizer.Services;

namespace WordMemorizer;

public partial class MainWindow : Window
{
    private readonly AppConfig _config;
    private readonly ObservableCollection<WordItem> _items = new();
    private bool _suppressFilter;
    private bool _resizing;
    private Point _resizeStart;
    private double _resizeWidth, _resizeHeight;

    // 自动轮播
    private readonly DispatcherTimer _carouselTimer;
    private const double CarouselStep = 1.5;
    private bool _carouselHover;
    private IReadOnlyList<WordItem> _singleView = Array.Empty<WordItem>();
    private bool _carouselDoubled;
    private double _carouselWrapAt;

    // 手动拖动
    private bool _dragging;
    private Point _dragStartScreen;
    private double _dragStartLeft, _dragStartTop;

    public MainWindow()
    {
        InitializeComponent();
        _config = ConfigService.Load();
        ItemHost.ItemsSource = _items;

        _carouselTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _carouselTimer.Tick += Carousel_Tick;
    }

    // ── 生命周期 ──────────────────────────────────────────────
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyWindowConfig();

        _suppressFilter = true;
        foreach (string word in _config.Words)
            AddWord(word, persist: false);
        _suppressFilter = false;
        ApplyFilter();
        UpdateStatus();
        UpdateCarousel();
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        SaveConfig();
    }

    private void SaveConfig()
    {
        _config.Left = Left;
        _config.Top = Top;
        _config.Width = ActualWidth;
        _config.Height = ActualHeight;
        _config.Words = _items.Select(i => i.Text).ToList();
        ConfigService.Save(_config);
    }

    /// <summary>应用上次的窗口位置/大小/透明度；无记录时贴屏幕右侧居中。</summary>
    private void ApplyWindowConfig()
    {
        Opacity = Math.Clamp(_config.Opacity, 0.3, 1.0);
        OpacitySlider.Value = Opacity;

        double w = Math.Max(MinWidth, _config.Width);
        double h = Math.Max(MinHeight, _config.Height);
        Width = w; Height = h;

        bool hasSaved = !double.IsNaN(_config.Left)
                        && !double.IsNaN(_config.Top)
                        && IsOnVirtualScreen(_config.Left, _config.Top, w, h);
        if (hasSaved)
        {
            Left = _config.Left;
            Top = _config.Top;
        }
        else
        {
            var wa = SystemParameters.WorkArea;
            Left = wa.Right - w - 24;
            Top = wa.Top + (wa.Height - h) / 2;
        }
    }

    private static bool IsOnVirtualScreen(double x, double y, double w, double h)
    {
        double vx = SystemParameters.VirtualScreenLeft;
        double vy = SystemParameters.VirtualScreenTop;
        double vw = SystemParameters.VirtualScreenWidth;
        double vh = SystemParameters.VirtualScreenHeight;
        double cx = x + w / 2;
        double cy = y + h / 2;
        return cx >= vx && cx <= vx + vw && cy >= vy && cy <= vy + vh;
    }

    // ── 窗口拖动（标题栏）与缩放（右下角手柄） ──────────────────
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsInsideInteractive(e.OriginalSource as DependencyObject)) return;

        _dragging = true;
        _dragStartScreen = PointToScreen(e.GetPosition(this));
        _dragStartLeft = Left;
        _dragStartTop = Top;
        TitleBar.CaptureMouse();
        e.Handled = true;
    }

    private void TitleBar_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging) return;

        Point screenNow = PointToScreen(e.GetPosition(this));
        var dpi = VisualTreeHelper.GetDpi(this);
        double dx = (screenNow.X - _dragStartScreen.X) / dpi.DpiScaleX;
        double dy = (screenNow.Y - _dragStartScreen.Y) / dpi.DpiScaleY;

        Left = _dragStartLeft + dx;
        Top = _dragStartTop + dy;
    }

    private void TitleBar_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        TitleBar.ReleaseMouseCapture();
        e.Handled = true;
    }

    private static bool IsInsideInteractive(DependencyObject? node)
    {
        while (node != null)
        {
            if (node is System.Windows.Controls.Primitives.ButtonBase
                or System.Windows.Controls.Primitives.TextBoxBase)
                return true;
            node = VisualTreeHelper.GetParent(node);
        }
        return false;
    }

    private void ResizeGrip_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _resizing = true;
        _resizeStart = e.GetPosition(this);
        _resizeWidth = ActualWidth;
        _resizeHeight = ActualHeight;
        ResizeGrip.CaptureMouse();
        e.Handled = true;
    }

    private void ResizeGrip_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_resizing) return;
        Point p = e.GetPosition(this);
        Width = Math.Max(MinWidth, _resizeWidth + p.X - _resizeStart.X);
        Height = Math.Max(MinHeight, _resizeHeight + p.Y - _resizeStart.Y);
    }

    private void ResizeGrip_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_resizing) return;
        _resizing = false;
        ResizeGrip.ReleaseMouseCapture();
        e.Handled = true;
    }

    // ── 单词管理 ──────────────────────────────────────────────
    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new InputDialog { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            AddWords(dlg.Words);
            SaveConfig();
        }
    }

    private void AddWords(IEnumerable<string> words)
    {
        bool changed = false;
        foreach (string word in words)
        {
            if (AddWord(word, persist: true)) changed = true;
        }
        if (!changed) return;

        ApplyFilter();
        UpdateStatus();
    }

    /// <summary>加入单词（去重，忽略大小写）。返回是否真的新增。</summary>
    private bool AddWord(string text, bool persist)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        string word = text.Trim();

        if (_items.Any(i => string.Equals(i.Text, word, StringComparison.OrdinalIgnoreCase)))
            return false;

        _items.Add(new WordItem(word));

        if (!persist && _config.Words.All(w =>
                !string.Equals(w, word, StringComparison.OrdinalIgnoreCase)))
            _config.Words.Add(word);

        return true;
    }

    private void RemoveItem(WordItem item)
    {
        _items.Remove(item);
        _config.Words.RemoveAll(w =>
            string.Equals(w, item.Text, StringComparison.OrdinalIgnoreCase));
        ApplyFilter();
        UpdateStatus();
    }

    // ── 单击复制 / 右键菜单 ───────────────────────────────────
    private void Item_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WordItem item)
        {
            e.Handled = true;
            CopyWord(item.Text);
        }
    }

    private static void CopyWord(string text)
    {
        try { Clipboard.SetText(text); }
        catch { /* 剪贴板被占用时忽略 */ }
    }

    private void Menu_Copy(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is WordItem item)
            CopyWord(item.Text);
    }

    private void Menu_Remove(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is WordItem item)
            RemoveItem(item);
    }

    // ── 搜索过滤 ──────────────────────────────────────────────
    private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (!IsLoaded || _suppressFilter) return;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string query = SearchBox.Text.Trim();
        IReadOnlyList<WordItem> view;

        if (query.Length == 0)
        {
            view = _items;
        }
        else
        {
            string[] keys = query.Split(
                new[] { ' ', '，', ',', '　' }, StringSplitOptions.RemoveEmptyEntries);
            view = _items
                .Where(i => keys.All(k =>
                    i.Text.Contains(k, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        _singleView = view;
        _carouselDoubled = false;
        _carouselWrapAt = 0;
        _suppressFilter = true;
        ItemHost.ItemsSource = view;
        _suppressFilter = false;

        EmptyHint.Visibility = view.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateStatus();
        UpdateCarousel();
    }

    private void UpdateStatus()
    {
        int total = _items.Count;
        int shown = (ItemHost.ItemsSource as IReadOnlyCollection<WordItem>)?.Count
                    ?? ((ItemHost.ItemsSource as System.Collections.ICollection)?.Count ?? 0);
        if (shown == 0 && SearchBox.Text.Trim().Length > 0)
        {
            StatusText.Text = $"共 {total} 个单词，无匹配结果";
        }
        else
        {
            StatusText.Text = total == 0
                ? "点 ＋ 添加输入单词"
                : $"共 {total} 个单词" + (shown != total ? $" · 显示 {shown} 个" : "");
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    // ── 透明度滑条 ────────────────────────────────────────────
    private void OpacitySlider_ValueChanged(object sender,
        System.Windows.RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded) return;
        Opacity = e.NewValue;
        _config.Opacity = e.NewValue;
    }

    private void OpacitySlider_DragCompleted(object sender, MouseButtonEventArgs e)
    {
        _config.Opacity = OpacitySlider.Value;
        SaveConfig();
    }

    // ── 竖向自动轮播（仅内容超出可视高度时启动，无缝循环） ────
    private void Carousel_Tick(object? sender, EventArgs e)
    {
        if (_carouselHover) return;
        if (_carouselWrapAt <= 0 || Scroll.ScrollableHeight <= 0)
        {
            _carouselTimer.Stop();
            return;
        }

        double next = Scroll.VerticalOffset + CarouselStep;
        if (next >= _carouselWrapAt)
            next = 0;
        Scroll.ScrollToVerticalOffset(next);
    }

    private void UpdateCarousel()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (_singleView.Count == 0)
            {
                _carouselTimer.Stop();
                _carouselDoubled = false;
                _carouselWrapAt = 0;
                return;
            }

            if (!_carouselDoubled)
            {
                if (Scroll.ScrollableHeight > 0)
                {
                    _carouselDoubled = true;
                    _carouselWrapAt = Scroll.ExtentHeight;
                    var doubled = new List<WordItem>(_singleView.Count * 2);
                    doubled.AddRange(_singleView);
                    doubled.AddRange(_singleView);
                    ItemHost.ItemsSource = doubled;
                    Scroll.ScrollToVerticalOffset(0);
                    if (!_carouselTimer.IsEnabled) _carouselTimer.Start();
                }
                else
                {
                    _carouselTimer.Stop();
                    Scroll.ScrollToVerticalOffset(0);
                }
            }
            else
            {
                if (Scroll.ScrollableHeight <= 0)
                {
                    _carouselDoubled = false;
                    _carouselWrapAt = 0;
                    ItemHost.ItemsSource = _singleView;
                    _carouselTimer.Stop();
                    Scroll.ScrollToVerticalOffset(0);
                }
                else if (!_carouselTimer.IsEnabled)
                {
                    _carouselTimer.Start();
                }
            }
        }));
    }

    private void Scroll_MouseEnter(object sender, MouseEventArgs e) => _carouselHover = true;
    private void Scroll_MouseLeave(object sender, MouseEventArgs e) => _carouselHover = false;

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (IsLoaded) UpdateCarousel();
    }
}
