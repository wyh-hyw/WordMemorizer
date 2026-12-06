using System.Windows;
using System.Windows.Input;

namespace WordMemorizer;

/// <summary>添加单词的输入弹窗。每行一个条目。</summary>
public partial class InputDialog : Window
{
    /// <summary>用户确认后返回的单词列表（已去除空行、去重）。</summary>
    public List<string> Words { get; } = new();

    public InputDialog()
    {
        InitializeComponent();
        Loaded += (_, _) => WordInput.Focus();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); }
            catch (InvalidOperationException) { }
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        // 按行拆分，去空白、去重
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in WordInput.Text.Split('\n'))
        {
            string word = raw.Trim();
            if (word.Length > 0 && seen.Add(word))
                Words.Add(word);
        }

        if (Words.Count == 0)
        {
            MessageBox.Show(this, "请输入至少一个单词。", "单词记忆器",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
