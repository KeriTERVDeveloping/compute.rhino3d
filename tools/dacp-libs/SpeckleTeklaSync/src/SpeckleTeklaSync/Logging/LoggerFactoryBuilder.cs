// Copyright (c) 2025.
// SpeckleTeklaSync logging utilities.
// SpeckleTeklaSync naplózási segédosztályai.

using System;                                    // Provides basic system types. / Alap rendszer típusok.
using System.IO;                                 // File and directory operations. / Fájl- és könyvtárműveletek.
using Microsoft.Extensions.Logging;              // Logging abstractions. / Naplózási absztrakciók.

namespace SpeckleTeklaSync.Logging
{
    /// <summary>
    /// Builds an <see cref="ILoggerFactory"/> instance that logs to console and to a rolling file.
    /// Egy <see cref="ILoggerFactory"/> példányt hoz létre, amely konzolra és fájlba is naplóz.
    /// </summary>
    public static class LoggerFactoryBuilder
    {
        /// <summary>
        /// Creates and configures the logger factory for the application.
        /// Létrehozza és konfigurálja az alkalmazás naplózó gyárát.
        /// </summary>
        /// <param name="logsDirectoryPath">
        /// string – Directory where log files will be stored (e.g. "logs").
        /// string – A könyvtár, ahová a naplófájlok kerülnek (pl. "logs").
        /// </param>
        /// <returns>
        /// ILoggerFactory – Configured logger factory for dependency injection or direct use.
        /// ILoggerFactory – Konfigurált logger gyár DI-hez vagy közvetlen használatra.
        /// </returns>
        public static ILoggerFactory CreateLoggerFactory(string logsDirectoryPath)
        {
            // Ensure the logs directory exists before any file logging happens.
            // Gondoskodunk róla, hogy a logs könyvtár létezzen, mielőtt fájlba naplóznánk.
            Directory.CreateDirectory(logsDirectoryPath);

            // Build a file path that includes the current date. This keeps log files small and manageable.
            // Olyan fájlnevet hozunk létre, amely tartalmazza a dátumot – így a logfájlok kezelhető méretűek maradnak.
            string logFilePath = Path.Combine(
                logsDirectoryPath,
                $"SpeckleTeklaSync_{DateTime.UtcNow:yyyyMMdd}.log"
            );

            // Create the logger factory using the built-in console logger provider.
            // Létrehozzuk a logger factoryt a beépített konzol naplózóval.
            ILoggerFactory factory = LoggerFactory.Create(builder =>
            {
                // Set the minimum log level to Information for normal runs.
                // Normál futásnál az Information szint az alap.
                builder.SetMinimumLevel(LogLevel.Information);

                // Add console logging so that the user can see progress in real time.
                // Konzol naplózás, hogy a felhasználó valós időben lássa a folyamatot.
                builder.AddConsole();

                // Add our simple file logger provider for persistent logs.
                // Hozzáadjuk az egyszerű fájl naplózó providert a tartós logokhoz.
                builder.AddProvider(new SimpleFileLoggerProvider(logFilePath));
            });

            // Return the configured logger factory to the caller.
            // Visszaadjuk a konfigurált logger factoryt a hívónak.
            return factory;
        }
    }
}
