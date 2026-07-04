using System.Windows;
using System.Windows.Threading;

namespace StudentSaver.Windows;

public partial class LoadingWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(25) };
    private int _value;

    public LoadingWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => _timer.Start();
        _timer.Tick += (_, _) =>
        {
            _value += 2;
            ProgressFill.Width = 4.2 * _value;
            PercentText.Text = $"{_value}%";
            if (_value >= 100)
            {
                _timer.Stop();
                new LoginWindow().Show();
                Close();
            }
        };
    }
}
