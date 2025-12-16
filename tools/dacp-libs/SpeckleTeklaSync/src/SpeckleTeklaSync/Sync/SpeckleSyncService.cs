// High level orchestration of Tekla to Speckle synchronisation.
// A Tekla → Speckle szinkronizáció magas szintű vezérléséért felelős osztály.

using System;                                   // Basic runtime helpers. / Alap futásidejű segédfüggvények.
using System.Collections.Generic;               // Generic collections such as List<T>. / Generikus kollekciók (List<T> stb.).
using Microsoft.Extensions.Logging;             // ILogger abstraction. / ILogger absztrakció.
using Speckle.Core.Api;                        // Speckle Client and commit operations. / Speckle kliens és commit műveletek.
using Speckle.Core.Credentials;                // Account type. / Account típus.
using Speckle.Core.Models;                     // Base model for Speckle objects. / Base típus Speckle objektumokhoz.
using Speckle.Core.Transports;                 // ServerTransport for sending data. / ServerTransport adatküldéshez;
using SpeckleTeklaSync.Tekla;                  // Tekla model info provider. / Tekla modell információ szolgáltató.

namespace SpeckleTeklaSync.Sync
{
    /// <summary>
    /// Coordinates reading Tekla data and sending it to a Speckle server.
    /// Összehangolja a Tekla adatok kiolvasását és Speckle szerverre küldését.
    /// </summary>
    public sealed class SpeckleSyncService
    {
        private readonly ILogger<SpeckleSyncService> _logger;      // ILogger – logger instance for this service. / ILogger – logger példány.
        private readonly TeklaModelInfoProvider _teklaInfo;        // TeklaModelInfoProvider – Tekla metadata access. / Tekla metaadat elérés.
        private readonly Account _account;                         // Account – Speckle account for the self-host server. / Account – Speckle fiók.

        /// <summary>
        /// Creates a new instance of <see cref="SpeckleSyncService"/>.
        /// Új <see cref="SpeckleSyncService"/> példányt hoz létre.
        /// </summary>
        /// <param name="logger">
        /// ILogger&lt;SpeckleSyncService&gt; – Logger used to report progress and errors.
        /// ILogger&lt;SpeckleSyncService&gt; – Logger a folyamat és hibák jelentésére.
        /// </param>
        /// <param name="teklaInfo">
        /// TeklaModelInfoProvider – Helper that reads Tekla model metadata.
        /// TeklaModelInfoProvider – Segéd, amely a Tekla modell metaadatait olvassa.
        /// </param>
        /// <param name="account">
        /// Account – Self-host Speckle account used for all API calls.
        /// Account – Self-host Speckle fiók, amelyet az összes API hívás használ.
        /// </param>
        public SpeckleSyncService(
            ILogger<SpeckleSyncService> logger,
            TeklaModelInfoProvider teklaInfo,
            Account account)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));             // Store logger or throw. / Logger eltárolása vagy hiba dobása.
            _teklaInfo = teklaInfo ?? throw new ArgumentNullException(nameof(teklaInfo));   // Store Tekla info provider. / Tekla info provider eltárolása.
            _account = account ?? throw new ArgumentNullException(nameof(account));         // Store account. / Account eltárolása.
        }

        /// <summary>
        /// Executes a full synchronisation from the current Tekla model to Speckle.
        /// Végrehajt egy teljes szinkronizációt az aktuális Tekla modellből Speckle-re.
        /// </summary>
        public void RunSync()
        {
            // Entry point kept small to respect the method length guideline.
            // A belépési pont kicsi marad, hogy megfeleljünk a metódus hossz irányelvnek.
            string modelName = ReadModelName();
            string streamId = EnsureStream(modelName);
            Base payload = BuildPayload(modelName);
            CreateCommit(streamId, modelName, payload);
        }

        /// <summary>
        /// Reads the Tekla model name and logs it.
        /// Beolvassa a Tekla modell nevét és kiírja a logba.
        /// </summary>
        /// <returns>
        /// string – The Tekla model name.
        /// string – A Tekla modell neve.
        /// </returns>
        private string ReadModelName()
        {
            // Ask the Tekla provider for the model name.
            // A Tekla provider segítségével lekérjük a modell nevét.
            string modelName = _teklaInfo.GetModelName();

            // Informational log entry for easier troubleshooting.
            // Információs log a könnyebb hibakeresés érdekében.
            _logger.LogInformation("Using Tekla model: {ModelName}", modelName);

            // Return the model name to the caller.
            // Visszaadjuk a modell nevét a hívónak.
            return modelName;
        }

        /// <summary>
        /// Ensures that a Speckle stream exists for the given Tekla model.
        /// Gondoskodik arról, hogy létezzen Speckle stream az adott Tekla modellhez.
        /// </summary>
        /// <param name="modelName">
        /// string – Name of the Tekla model used to generate the stream name.
        /// string – A Tekla modell neve, amelyből a stream név készül.
        /// </param>
        /// <returns>
        /// string – The identifier of the existing or newly created stream.
        /// string – A létező vagy újonnan létrehozott stream azonosítója.
        /// </returns>
        private string EnsureStream(string modelName)
        {
            // Use a deterministic stream name so repeated runs sync to the same stream.
            // Determinisztikus stream nevet használunk, hogy az ismételt futások ugyanoda szinkronizáljanak.
            string streamName = $"Tekla_{modelName}";

            // Create a Speckle client using the stored account.
            // Létrehozzuk a Speckle kliens példányt az eltárolt accountból.
            using var client = new Client(_account);

            // Find or create the stream and return its id.
            // Megkeressük vagy létrehozzuk a streamet és visszaadjuk az azonosítóját.
            return FindOrCreateStream(client, streamName);
        }

        /// <summary>
        /// Builds the minimal payload representing the Tekla model for MVP sync.
        /// Elkészíti az MVP szintű payloadot a Tekla modell reprezentálására.
        /// </summary>
        /// <param name="modelName">
        /// string – Name of the Tekla model, stored as metadata.
        /// string – A Tekla modell neve, metaadatként elmentve.
        /// </param>
        /// <returns>
        /// Base – Root Speckle object containing the exported data.
        /// Base – Gyökér Speckle objektum, amely a kiexportált adatokat tartalmazza.
        /// </returns>
        private Base BuildPayload(string modelName)
        {
            // For the MVP we only send basic metadata; geometry can be added later.
            // Az MVP-ben csak alap metaadatokat küldünk; a geometria később adható hozzá.
            var root = new Base();

            // Save model name as a simple property.
            // Modell név mentése egyszerű property-ként.
            root["modelName"] = modelName;

            // Save sync timestamp for traceability.
            // Szinkron időpont mentése az átláthatóság kedvéért.
            root["syncedAtUtc"] = DateTime.UtcNow;

            // Placeholder list to illustrate how real data can be attached later.
            // Helykitöltő lista, hogy lássuk később ide kerülhetnek valódi adatok.
            root["objects"] = new List<string>();

            // Return the built payload.
            // Visszaadjuk a felépített payloadot.
            return root;
        }

        /// <summary>
        /// Sends the payload to Speckle and creates a commit on the target stream.
        /// Elküldi a payloadot Speckle-re és commitot hoz létre a megcélzott streamen.
        /// </summary>
        /// <param name="streamId">
        /// string – Identifier of the stream that receives the data.
        /// string – Annak a streamnek az azonosítója, amely a adatot fogadja.
        /// </param>
        /// <param name="modelName">
        /// string – Name of the Tekla model used in the commit message.
        /// string – A Tekla modell neve, amely a commit üzenetben megjelenik.
        /// </param>
        /// <param name="payload">
        /// Base – Root Speckle object that should be sent to the server.
        /// Base – A gyökér Speckle objektum, amelyet a szerverre küldünk.
        /// </param>
        private void CreateCommit(string streamId, string modelName, Base payload)
        {
            // Create a client specific to this operation.
            // Létrehozunk egy kliens példányt kifejezetten ehhez a művelethez.
            using var client = new Client(_account);

            // Use a server transport to send the payload to the stream.
            // Szerver transzport segítségével küldjük a payloadot a streamre.
            var transport = new ServerTransport(_account, streamId);

            // Send the object and capture the resulting object id.
            // Elküldjük az objektumot és eltároljuk a keletkező object azonosítót.
            string objectId = Speckle.Core.Api.Operations
                .Send(payload, new List<ITransport> { transport })
                .Result;

            // Prepare commit input with a descriptive message.
            // Előkészítjük a commit inputot beszédes üzenettel.
            var commitInput = new CommitCreateInput
            {
                streamId = streamId,
                objectId = objectId,
                branchName = "main",
                message = $"Tekla sync – {modelName}",
                sourceApplication = "SpeckleTeklaSync"
            };

            // Create the commit on the server.
            // Létrehozzuk a commitot a szerveren.
            string commitId = client.CommitCreate(commitInput).Result;

            // Log the resulting commit identifier for traceability.
            // Logoljuk a commit azonosítót az átláthatóság kedvéért.
            _logger.LogInformation("Created commit {CommitId} on stream {StreamId}", commitId, streamId);
        }

        /// <summary>
        /// Searches for a stream by name and creates it if necessary.
        /// Keres egy streamet név alapján, és ha szükséges, létrehozza.
        /// </summary>
        /// <param name="client">
        /// Client – Speckle client used for API calls.
        /// Client – Speckle kliens, amely az API hívásokat végzi.
        /// </param>
        /// <param name="streamName">
        /// string – Desired stream name that should be unique in this context.
        /// string – A kívánt stream név, amely ebben a kontextusban egyedi legyen.
        /// </param>
        /// <returns>
        /// string – Identifier of the existing or newly created stream.
        /// string – A létező vagy újonnan létrehozott stream azonosítója.
        /// </returns>
        private string FindOrCreateStream(Client client, string streamName)
        {
            // Retrieve the list of streams the current user can access.
            // Lekérjük a streamek listáját, amelyet az aktuális felhasználó elér.
            var streams = client.StreamsGet().Result;

            // Try to locate a stream with the given name.
            // Megpróbálunk a megadott névvel streamet találni.
            foreach (var stream in streams)
            {
                if (stream.name == streamName)
                {
                    _logger.LogInformation("Reusing existing stream {StreamId}", stream.id);
                    return stream.id;
                }
            }

            // No existing stream found; create a new one.
            // Nem találtunk meglévő streamet; létrehozunk egy újat.
            var createInput = new StreamCreateInput
            {
                name = streamName,
                description = "Tekla model synchronised by SpeckleTeklaSync",
                isPublic = false
            };

            string newStreamId = client.StreamCreate(createInput).Result;

            // Log creation and return the new identifier.
            // Logoljuk a létrehozást és visszaadjuk az új azonosítót.
            _logger.LogInformation("Created new stream {StreamId}", newStreamId);

            return newStreamId;
        }
    }
}
