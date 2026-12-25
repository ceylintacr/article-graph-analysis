using System.Windows;

namespace ArticleGraph.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        UiText.Load();
        var window = new MainWindow();
        window.Show();
        if (e.Args.Length > 0)
        {
            window.Open(e.Args[0]);
        }
        else
        {
            window.OpenSample();
        }
    }
}
