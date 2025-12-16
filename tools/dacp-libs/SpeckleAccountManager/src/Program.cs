// Required namespaces:
// - System
// - System.IO
// - System.Text.Json
// - System.Threading.Tasks
// - Speckle.Core.Api
// - Speckle.Core.Credentials
// - Serilog

using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Serilog;
using Serilog.Events;
using Speckle.Core.Api;
using Speckle.Core.Credentials;

namespace SpeckleAccountBootstrapper
{
    /// <summary>
    /// Program osztály – a konzol alkalmazás belépési pontja.
    /// </summary>
    internal class Program
    {
        /// <summary>
        /// Aszinkron main függvény.
        /// </summary>
        /// <param name="args">
        /// string[] – parancssori argumentumok:
        /// 0: serverUrl (pl. http://localhost:3000)
        /// 1: personal access token (PAT)
        /// </param>
        private static async Task Main(string[] args)
        {
            // Setup Serilog logger
            string logDir = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(logDir);
            string logPath = Path.Combine(logDir, "app.log");
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.Console(outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.File(logPath, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7,
                    outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            try
            {
                Log.Information("Application started.");

                if (args.Length < 2)
                {
                    Log.Error("Usage: SpeckleAccountBootstrapper <serverUrl> <token>");
                    Log.Error("Example: SpeckleAccountBootstrapper http://localhost:3000 1234567890abcdef");
                    return;
                }

                string serverUrlString = args[0];
                string token = args[1];
                Uri serverUri = new(serverUrlString);

                Log.Information("Creating account for server: {ServerUrl}", serverUrlString);
                Account account = await CreateAccountAsync(serverUri, token);

                Log.Information("Authentication successful: {UserName} ({UserEmail})", account.userInfo.name, account.userInfo.email);

                await TestClientConnectionAsync(account);

                SaveAccountToJson(account, "speckle-local.json");

                // Determine whether we should pause for console input.
                // Default behaviour: show a prompt and wait for a key press (good for manual runs).
                // CI or explicit flags (--ci, --no-pause, --no-console) disable the pause so the process can end.
                bool skipPause = IsCiOrNoPause(args);

                if (skipPause)
                {
                    Log.Information("Operation completed (CI or --no-pause specified). Exiting without waiting for key press.");
                }
                else
                {
                    Log.Information("Operation completed. Press any key to exit.");
                    Console.ReadKey();
                }
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "An unhandled exception occurred.");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        /// <summary>
        /// Létrehoz egy Speckle Account objektumot a megadott szerver URL és PAT token alapján.
        /// </summary>
        /// <param name="serverUri">
        /// Uri – a Speckle szerver címe (pl. http://localhost:3000).
        /// </param>
        /// <param name="token">
        /// string – a felhasználó Personal Access Tokenje.
        /// </param>
        /// <returns>
        /// Task&lt;Account&gt; – aszinkron feladat, amely a kitöltött Account objektummal tér vissza.
        /// </returns>
        private static async Task<Account> CreateAccountAsync(Uri serverUri, string token)
        {
            // Létrehozzuk az Account objektumot (Speckle.Core.Credentials.Account).
            var account = new Account();

            // Beállítjuk az auth tokent.
            account.token = token;

            // A ServerInfo mezőt kitöltjük az AccountManager statikus metódusával.
            // Ez lekérdezi a szerver nevét, verzióját stb.
            account.serverInfo = await AccountManager.GetServerInfo(serverUri);

            // A UserInfo mezőt is kitöltjük – ez a bejelentkezett user adatait adja vissza.
            account.userInfo = await AccountManager.GetUserInfo(token, serverUri);

            // Beállítjuk default fióknak (nem kötelező, de kényelmes).
            account.isDefault = true;

            // Visszaadjuk a kitöltött Account objektumot.
            return account;
        }

        /// <summary>
        /// Ellenőrzi, hogy a Speckle Client sikeresen csatlakozik-e a szerverhez.
        /// </summary>
        /// <param name="account">
        /// Account – az autentikált Speckle fiók objektum.
        /// </param>
        /// <returns>
        /// Task – aszinkron feladat, visszatérési érték nélkül.
        /// </returns>
        private static async Task TestClientConnectionAsync(Account account)
        {
            using var client = new Client(account);
            var serverInfo = await client.Server.Get();
            Log.Information("Server name: {ServerName}", serverInfo.name);
            Log.Information("Server URL: {ServerUrl}", account.serverInfo.url);
        }

        /// <summary>
        /// Elmenti az Account objektumot egy JSON fájlba a Speckle Accounts mappájába.
        /// </summary>
        /// <param name="account">
        /// Account – az elmentendő Speckle fiók.
        /// </param>
        /// <param name="fileName">
        /// string – a JSON fájl neve (pl. "speckle-local.json").
        /// </param>
        private static void SaveAccountToJson(Account account, string fileName)
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string accountsDir = Path.Combine(appData, "Speckle", "Accounts");
            Directory.CreateDirectory(accountsDir);
            string filePath = Path.Combine(accountsDir, fileName);
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            string json = JsonSerializer.Serialize(account, options);
            File.WriteAllText(filePath, json);
            Log.Information("Account saved to: {AccountPath}", filePath);
        }

        /// <summary>
        /// Decides whether the program should skip the interactive pause at the end.
        /// Returns true if running in CI (CI env var set to true) or if command line flags are present.
        /// </summary>
        /// <param name="args">string[] – original program args.</param>
        /// <returns>bool – true = skip pause, false = pause for key press.</returns>
        private static bool IsCiOrNoPause(string[] args)
        {
            // 1) Environment variable often set by CI systems
            var ciEnv = Environment.GetEnvironmentVariable("CI");
            if (!string.IsNullOrWhiteSpace(ciEnv) && ciEnv.Equals("true", StringComparison.OrdinalIgnoreCase))
                return true;

            // 2) Command-line flags that explicitly disable the interactive pause
            if (args != null && args.Any(a =>
                a.Equals("--ci", StringComparison.OrdinalIgnoreCase) ||
                a.Equals("--no-pause", StringComparison.OrdinalIgnoreCase) ||
                a.Equals("--no-console", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            return false;
        }
    }
}
