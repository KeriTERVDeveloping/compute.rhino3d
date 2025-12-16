// Entry point for SpeckleTeklaSync.
// A SpeckleTeklaSync belépési pontja.

using System;                                         // Basic runtime helpers. / Alap futásidejű segédfüggvények.
using Microsoft.Extensions.Logging;                   // Logging abstractions. / Naplózási absztrakciók.
using SpeckleTeklaSync.Accounts;                      // Speckle account loader. / Speckle fiók betöltő.
using SpeckleTeklaSync.Logging;                       // Logger factory builder. / Logger factory építő.
using SpeckleTeklaSync.Sync;                          // Sync service. / Szinkronizáló szolgáltatás.
using SpeckleTeklaSync.Tekla;                         // Tekla model info provider. / Tekla modell információ szolgáltató.

namespace SpeckleTeklaSync
{
    /// <summary>
    /// Application bootstrap class – configures logging, loads accounts and runs the sync.
    /// Az alkalmazás indító osztálya – beállítja a naplózást, betölti az accountot és lefuttatja a szinkront.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Main entry point of the console application.
        /// A konzol alkalmazás fő belépési pontja.
        /// </summary>
        /// <param name="args">
        /// string[] – Command line arguments (currently unused).
        /// string[] – Parancssori argumentumok (jelenleg nem használjuk).
        /// </param>
        private static void Main(string[] args)
        {
            // Initialise logging so that every step of the process is recorded.
            // Inicializáljuk a naplózást, hogy a folyamat minden lépése rögzítésre kerüljön.
            using ILoggerFactory loggerFactory = LoggerFactoryBuilder.CreateLoggerFactory("logs");

            // Create a root logger for the program bootstrap.
            // Létrehozunk egy gyökér loggert a program indításához.
            ILogger logger = loggerFactory.CreateLogger("Program");

            try
            {
                // Report startup and environment information.
                // Jelentjük a program indulását és a környezetet.
                logger.LogInformation("SpeckleTeklaSync starting up.");

                // Load Speckle account information for the self-host server.
                // Betöltjük a Speckle account információkat a self-host szerverhez.
                var account = SpeckleAccountLoader.LoadLocalAccount();

                // Instantiate the Tekla model info provider.
                // Létrehozzuk a Tekla modell információ szolgáltatót.
                var teklaInfoProvider = new TeklaModelInfoProvider();

                // Create the sync service with all dependencies wired up.
                // Létrehozzuk a szinkronizáló szolgáltatást az összes függőséggel.
                var syncService = new SpeckleSyncService(
                    loggerFactory.CreateLogger<SpeckleSyncService>(),
                    teklaInfoProvider,
                    account);

                // Run the synchronisation routine.
                // Lefuttatjuk a szinkronizációs folyamatot.
                syncService.RunSync();

                // Inform the user that the operation has completed successfully.
                // Tájékoztatjuk a felhasználót, hogy a művelet sikeresen lefutott.
                logger.LogInformation("SpeckleTeklaSync finished successfully.");
            }
            catch (Exception ex)
            {
                // Log the exception details for troubleshooting.
                // Naplózzuk a kivétel részleteit a hibakereséshez.
                Console.Error.WriteLine(ex);
            }
        }
    }
}
