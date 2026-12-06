using System.ComponentModel;

namespace WordMemorizer.Models;

/// <summary>一条单词/文本条目。</summary>
public sealed class WordItem : INotifyPropertyChanged
{
    private string _text;

    public WordItem(string text)
    {
        _text = text;
    }

    /// <summary>单词文本。</summary>
    public string Text
    {
        get => _text;
        set
        {
            if (_text == value) return;
            _text = value;
            OnPropertyChanged(nameof(Text));
            OnPropertyChanged(nameof(Initial));
        }
    }

    /// <summary>首字母（用于左侧圆形徽章展示）。</summary>
    public string Initial
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Text)) return "?";
            char c = Text.TrimStart()[0];
            return char.ToUpperInvariant(c).ToString();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
