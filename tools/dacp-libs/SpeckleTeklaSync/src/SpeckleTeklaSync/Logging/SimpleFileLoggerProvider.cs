// Simple file logger implementation for SpeckleTeklaSync.
// Egyszerű fájl alapú logger implementáció SpeckleTeklaSync-hez.

using System;                                     // Provides DateTime and IDisposable. / DateTime és IDisposable.
using System.IO;                                  // File I/O operations. / Fájlkezelési műveletek.
using System.Text;                                // StringBuilder support. / StringBuilder használata.
using Microsoft.Extensions.Logging;               // ILogger and related abstractions. / ILogger és társai.

namespace SpeckleTeklaSync.Logging
{
    /// <summary>
    /// Provides ILogger instances that append log entries to a single text file.
    /// ILogger példányokat biztosít, amelyek egyetlen szövegfájlba írják a napló bejegyzéseket.
    /// </summary>
    public sealed class SimpleFileLoggerProvider : ILoggerProvider
    {
        private readonly string _filePath;        // string – path of the log file. / string – a naplófájl elérési útja.
        private readonly object _lockObject = new(); // object – lock for concurrent writes. / object – zár az egyidejű írásokhoz.
        private bool _disposed;                   // bool – indicates whether the provider has been disposed. / bool – felszabadítottuk-e már a providert.

        /// <summary>
        /// Initializes a new instance of the <see cref="SimpleFileLoggerProvider"/> class.
        /// Új <see cref="SimpleFileLoggerProvider"/> példányt hoz létre.
        /// </summary>
        /// <param name="filePath">
        /// string – Path of the log file that will receive all log events.
        /// string – Annak a naplófájlnak az elérési útja, amely minden napló eseményt kap.
        /// </param>
        public SimpleFileLoggerProvider(string filePath)
        {
            _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath)); // Store the file path or throw if null. / Elmentjük a fájl elérési útját vagy hibát dobunk.
        }

        /// <summary>
        /// Creates an <see cref="ILogger"/> instance for the specified category name.
        /// Létrehoz egy <see cref="ILogger"/> példányt a megadott kategória névhez.
        /// </summary>
        /// <param name="categoryName">
        /// string – Logical category of the logger (usually the full type name).
        /// string – A logger logikai kategóriája (általában a típus teljes neve).
        /// </param>
        /// <returns>
        /// ILogger – Logger that writes messages to the configured log file.
        /// ILogger – Logger, amely az üzeneteket a beállított log fájlba írja.
        /// </returns>
        public ILogger CreateLogger(string categoryName)
        {
            // Return a new SimpleFileLogger bound to this provider and file path.
            // Egy új SimpleFileLogger példányt adunk vissza, amely ehhez a providerhez és fájlhoz kötődik.
            return new SimpleFileLogger(categoryName, _filePath, _lockObject);
        }

        /// <summary>
        /// Disposes the logger provider and releases managed resources.
        /// Felszabadítja a logger providert és a kezelt erőforrásokat.
        /// </summary>
        public void Dispose()
        {
            // Use a simple flag to prevent multiple disposals.
            // Egy egyszerű jelzővel megakadályozzuk a többszöri felszabadítást.
            if (_disposed)
                return;

            _disposed = true;
        }

        /// <summary>
        /// Internal file-based logger implementation.
        /// Belső, fájl alapú logger implementáció.
        /// </summary>
        private sealed class SimpleFileLogger : ILogger
        {
            private readonly string _categoryName;  // string – logger category (class name). / string – logger kategória (osztály neve).
            private readonly string _filePath;      // string – target log file path. / string – célnapló fájl elérési útja.
            private readonly object _lockObject;    // object – lock shared between loggers. / object – megosztott zár objektum.

            /// <summary>
            /// Initializes a new instance of the <see cref="SimpleFileLogger"/> class.
            /// Új <see cref="SimpleFileLogger"/> példányt hoz létre.
            /// </summary>
            /// <param name="categoryName">
            /// string – Logical category of the logger.
            /// string – A logger logikai kategóriája.
            /// </param>
            /// <param name="filePath">
            /// string – Path of the log file where entries are written.
            /// string – A naplófájl elérési útja, ahová az üzenetek kerülnek.
            /// </param>
            /// <param name="lockObject">
            /// object – Shared lock used to synchronize file writes.
            /// object – Megosztott zár, amely a fájl írásait szinkronizálja.
            /// </param>
            public SimpleFileLogger(string categoryName, string filePath, object lockObject)
            {
                _categoryName = categoryName;      // Store category for later use in log lines. / Kategória eltárolása a log sorokhoz.
                _filePath = filePath;              // Store the file path for writes. / Fájl elérési útjának eltárolása.
                _lockObject = lockObject;          // Store the shared lock object. / Megosztott zár objektum eltárolása.
            }

            /// <summary>
            /// Begins a logical operation scope. Not used in this simple logger.
            /// Egy logikai műveleti scope-ot kezd – ebben az egyszerű loggerben nem használjuk.
            /// </summary>
            public IDisposable BeginScope<TState>(TState state) where TState : notnull
            {
                // No custom scope implementation needed, return a dummy disposable.
                // Nincs szükség saját scope implementációra, egy üres IDisposable elég.
                return NullScope.Instance;
            }

            /// <summary>
            /// Checks whether the specified log level is enabled.
            /// Ellenőrzi, hogy a megadott naplózási szint engedélyezve van-e.
            /// </summary>
            /// <param name="logLevel">
            /// LogLevel – The log level to check.
            /// LogLevel – Az ellenőrizendő naplózási szint.
            /// </param>
            /// <returns>
            /// bool – Always true in this simple implementation.
            /// bool – Ebben az egyszerű implementációban mindig igaz.
            /// </returns>
            public bool IsEnabled(LogLevel logLevel)
            {
                // In a more advanced logger we could filter levels here.
                // Egy fejlettebb logger itt szűrhetné a szinteket.
                return true;
            }

            /// <summary>
            /// Writes a log entry to the file.
            /// Napló bejegyzést ír a fájlba.
            /// </summary>
            /// <typeparam name="TState">
            /// Type of the state object passed into the logger.
            /// A loggernek átadott state objektum típusa.
            /// </typeparam>
            /// <param name="logLevel">
            /// LogLevel – Severity of the log entry.
            /// LogLevel – A naplóbejegyzés súlyossági szintje.
            /// </param>
            /// <param name="eventId">
            /// EventId – Event identifier (usually not used in small apps).
            /// EventId – Esemény azonosító (kis alkalmazásokban ritkán használt).
            /// </param>
            /// <param name="state">
            /// TState – The log state object (message template and parameters).
            /// TState – A napló állapot objektum (üzenet sablon és paraméterek).
            /// </param>
            /// <param name="exception">
            /// Exception? – Optional exception associated with the log entry.
            /// Exception? – Opcionális kivétel, amely a naplóbejegyzéshez tartozik.
            /// </param>
            /// <param name="formatter">
            /// Func&lt;TState, Exception?, string&gt; – Formats the final log message.
            /// Func&lt;TState, Exception?, string&gt; – A végső log üzenetet formázó függvény.
            /// </param>
            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter
            ) where TState : notnull
            {
                // Null check on the formatter to avoid unexpected null reference errors.
                // Null ellenőrzés a formázón, hogy elkerüljük a null referencia hibát.
                if (formatter is null)
                    throw new ArgumentNullException(nameof(formatter));

                // Build the log line in memory first to keep file append operations short.
                // A log sort először memóriában építjük fel, hogy a fájlírás rövid legyen.
                var builder = new StringBuilder();

                // Timestamp in UTC for consistent log ordering.
                // UTC időbélyeg a következetes napló sorrendért.
                builder.Append(DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                builder.Append(" ");

                // Log level as text (e.g. Information, Error).
                // Log szint szövegként (pl. Information, Error).
                builder.Append(logLevel);
                builder.Append(" ");

                // Category name to know which component produced the entry.
                // Kategória név, hogy lássuk melyik komponens írta a sort.
                builder.Append("[");
                builder.Append(_categoryName);
                builder.Append("] ");

                // The actual formatted message.
                // Maga a formázott üzenet.
                string message = formatter(state, exception);
                builder.Append(message);

                // If there is an exception, append its full text as well.
                // Ha van kivétel, a teljes szövegét is hozzáfűzzük.
                if (exception is not null)
                {
                    builder.Append(" | EX: ");
                    builder.Append(exception);
                }

                // Finalize the log line with a newline terminator.
                // Végezetül hozzáadjuk az újsor jelet.
                builder.AppendLine();

                string logLine = builder.ToString(); // Convert builder to string once. / Stringgé alakítjuk a buildert.

                // Lock the shared object to make file writes thread-safe.
                // Zárjuk a megosztott objektumot, hogy a fájlírás szálbiztos legyen.
                lock (_lockObject)
                {
                    // Append the log line to the file using UTF-8 encoding.
                    // Hozzáfűzzük a log sort a fájlhoz UTF-8 kódolással.
                    File.AppendAllText(_filePath, logLine, Encoding.UTF8);
                }
            }

            /// <summary>
            /// Represents a no-op disposable scope.
            /// Egy semmit nem csináló IDisposable scope-ot reprezentál.
            /// </summary>
            private sealed class NullScope : IDisposable
            {
                /// <summary>
                /// A singleton instance for re-use.
                /// Egyetlen, újrahasznosítható példány.
                /// </summary>
                public static readonly NullScope Instance = new(); // Static instance field. / Statikus példány mező.

                /// <summary>
                /// Disposes the scope – does nothing in this implementation.
                /// Felszabadítja a scope-ot – ebben az implementációban nem csinál semmit.
                /// </summary>
                public void Dispose()
                {
                    // No resources to clean up.
                    // Nincs felszabadítandó erőforrás.
                }
            }
        }
    }
}
