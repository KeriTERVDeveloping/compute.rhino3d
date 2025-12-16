// Speckle account loading utilities.
// Speckle fiók betöltéséért felelős segédosztályok.

using System;                              // Basic system helpers. / Alap rendszer segédfüggvények.
using System.IO;                           // File I/O operations. / Fájlkezelési műveletek.
using System.Text.Json;                    // JSON serialization support. / JSON szerializáció.
using Speckle.Core.Credentials;           // Speckle Account types. / Speckle Account típusok.

namespace SpeckleTeklaSync.Accounts
{
    /// <summary>
    /// Represents the on-disk JSON structure of a Speckle account file.
    /// A Speckle fiók JSON fájljának struktúráját reprezentálja.
    /// </summary>
    public sealed class SpeckleAccountFile
    {
        /// <summary>
        /// Personal access token or OAuth token value.
        /// Személyes hozzáférési token vagy OAuth token értéke.
        /// </summary>
        public string token { get; set; } = string.Empty;

        /// <summary>
        /// Indicates whether this account is the default account.
        /// Jelzi, hogy ez az account az alapértelmezett-e.
        /// </summary>
        public bool isDefault { get; set; }

        /// <summary>
        /// Server information for the Speckle backend.
        /// A Speckle backend szerver információi.
        /// </summary>
        public SpeckleServerInfo serverInfo { get; set; } = new();

        /// <summary>
        /// User information associated with the account.
        /// A fiókhoz tartozó felhasználói információk.
        /// </summary>
        public SpeckleUserInfo userInfo { get; set; } = new();
    }

    /// <summary>
    /// Simplified server information as stored in the account JSON.
    /// Egyszerűsített szerver információ, ahogyan az account JSON-ban tároljuk.
    /// </summary>
    public sealed class SpeckleServerInfo
    {
        /// <summary>
        /// Human friendly server name (e.g. "Local Speckle").
        /// Ember által olvasható szerver név (pl. "Local Speckle").
        /// </summary>
        public string name { get; set; } = string.Empty;

        /// <summary>
        /// Company or organisation name that owns the server.
        /// A szervert birtokló cég vagy szervezet neve.
        /// </summary>
        public string company { get; set; } = string.Empty;

        /// <summary>
        /// Root URL of the Speckle server (e.g. "http://localhost").
        /// A Speckle szerver gyökér URL-je (pl. "http://localhost").
        /// </summary>
        public string url { get; set; } = string.Empty;
    }

    /// <summary>
    /// Simplified user information as stored in the account JSON.
    /// Egyszerűsített felhasználói információ, ahogyan az account JSON-ban tároljuk.
    /// </summary>
    public sealed class SpeckleUserInfo
    {
        /// <summary>
        /// Unique identifier of the Speckle user.
        /// A Speckle felhasználó egyedi azonosítója.
        /// </summary>
        public string id { get; set; } = string.Empty;

        /// <summary>
        /// Display name of the Speckle user.
        /// A Speckle felhasználó megjelenített neve.
        /// </summary>
        public string name { get; set; } = string.Empty;

        /// <summary>
        /// Email address associated with the user.
        /// A felhasználóhoz tartozó e-mail cím.
        /// </summary>
        public string email { get; set; } = string.Empty;
    }

    /// <summary>
    /// Helper class responsible for loading and converting Speckle account files.
    /// Speckle account fájlok betöltéséért és konvertálásáért felelős segédosztály.
    /// </summary>
    public static class SpeckleAccountLoader
    {
        /// <summary>
        /// Loads the default self-host Speckle account from the roaming AppData folder.
        /// Betölti az alapértelmezett self-host Speckle accountot a roaming AppData könyvtárból.
        /// </summary>
        /// <returns>
        /// Account – Speckle account instance that can be used to create a client.
        /// Account – Speckle account példány, amely kliens létrehozására használható.
        /// </returns>
        public static Account LoadLocalAccount()
        {
            // Resolve the base AppData roaming directory for the current Windows user.
            // Meghatározzuk az aktuális felhasználó Roaming AppData könyvtárát.
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            // Compose the Speckle accounts directory path (e.g. C:\Users\Me\AppData\Roaming\Speckle\Accounts).
            // Összerakjuk a Speckle accounts könyvtár elérési útját.
            string accountsDir = Path.Combine(appData, "Speckle", "Accounts");

            // Use a fixed file name for the local account; this keeps the example deterministic.
            // Egy fix fájlnevet használunk a lokális accounthoz; így a példa determinisztikus marad.
            string accountFilePath = Path.Combine(accountsDir, "speckle-local.json");

            // Read file content and deserialize JSON into the DTO.
            // Beolvassuk a fájlt és deszerializáljuk a DTO típusba.
            string json = File.ReadAllText(accountFilePath);
            SpeckleAccountFile fileModel =
                JsonSerializer.Deserialize<SpeckleAccountFile>(json)
                ?? throw new InvalidOperationException("Failed to deserialize Speckle account file.");

            // Map DTO into the runtime Account type from Speckle.Core.Credentials.
            // A DTO-t a futásidejű Account típussá alakítjuk (Speckle.Core.Credentials).
            var account = new Account
            {
                token = fileModel.token,
                isDefault = fileModel.isDefault
            };

            // Create and populate serverInfo/userInfo using reflection to avoid
            // compile-time dependency on exact Speckle credential types/versions.
            var acctType = account.GetType();
            var serverProp = acctType.GetProperty("serverInfo");
            if (serverProp != null)
            {
                var serverInstance = Activator.CreateInstance(serverProp.PropertyType);
                var pUrl = serverProp.PropertyType.GetProperty("url");
                var pName = serverProp.PropertyType.GetProperty("name");
                var pCompany = serverProp.PropertyType.GetProperty("company");
                if (pUrl != null) pUrl.SetValue(serverInstance, fileModel.serverInfo.url);
                if (pName != null) pName.SetValue(serverInstance, fileModel.serverInfo.name);
                if (pCompany != null) pCompany.SetValue(serverInstance, fileModel.serverInfo.company);
                serverProp.SetValue(account, serverInstance);
            }

            var userProp = acctType.GetProperty("userInfo");
            if (userProp != null)
            {
                var userInstance = Activator.CreateInstance(userProp.PropertyType);
                var pId = userProp.PropertyType.GetProperty("id");
                var pNameU = userProp.PropertyType.GetProperty("name");
                var pEmail = userProp.PropertyType.GetProperty("email");
                if (pId != null) pId.SetValue(userInstance, fileModel.userInfo.id);
                if (pNameU != null) pNameU.SetValue(userInstance, fileModel.userInfo.name);
                if (pEmail != null) pEmail.SetValue(userInstance, fileModel.userInfo.email);
                userProp.SetValue(account, userInstance);
            }

            // Return the fully initialised account to the caller.
            // Visszaadjuk a teljesen inicializált accountot a hívónak.
            return account;
        }
    }
}
