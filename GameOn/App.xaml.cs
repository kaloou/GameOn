using DotNetEnv;
using System.Configuration;
using System.Data;
using System.Windows;

namespace GameOn;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public App()
    {
        Env.TraversePath().Load();
    }
}

