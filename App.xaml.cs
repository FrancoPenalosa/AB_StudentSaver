using System.Windows;
using StudentSaver.Windows;

namespace StudentSaver;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        new LoadingWindow().Show();
    }
}
