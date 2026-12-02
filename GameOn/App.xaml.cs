using DotNetEnv;
using GameOn.Data;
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

        // Données de démonstration (seulement si DEMO_DATA=true dans le .env)
        try
        {
            Task.Run(DemoDataSeeder.SeedIfNeededAsync).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Données de démo non insérées : {ex.Message}");
        }
    }
}

