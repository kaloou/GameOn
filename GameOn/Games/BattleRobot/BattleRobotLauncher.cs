using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace GameOn.Games.BattleRobot
{
    // Battle Robot vient d'un autre dépôt (sous-module external/BattleRobot-solo), compilé avec GameOn :
    // ses exécutables console sont à côté de GameOn.exe. Duel local : le serveur (joueur 1) et le client
    // (joueur 2) s'ouvrent chacun dans sa console et se parlent en TCP sur 127.0.0.1.
    public static class BattleRobotLauncher
    {
        public static void StartLocalDuel()
        {
            int port = FreePort();
            Start("BattleRobot-solo-server.exe", $"{port}");
            Start("BattleRobot-solo-client.exe", $"127.0.0.1 {port}");
        }

        // Port libre choisi par le système : un 2e duel ne tombe pas sur le serveur du premier
        private static int FreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        // UseShellExecute : chaque joueur a sa propre fenêtre console
        private static void Start(string exe, string arguments)
        {
            Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, exe), arguments)
            {
                UseShellExecute = true
            });
        }
    }
}
