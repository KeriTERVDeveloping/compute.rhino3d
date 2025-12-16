# SpeckleTeklaSync

## Leírás

A **SpeckleTeklaSync** egy .NET 4.8 alapú konzol alkalmazás, amely **Tekla Structures** modellek adatait szinkronizálja egy **Speckle** self-hosting szerverrel.

Az alkalmazás a következő munkafolyamatot hajtja végre:

1. **Speckle account betöltése** – Beolvassa a `%APPDATA%\Speckle\Accounts\` mappából a self-host Speckle szerver hitelesítési adatait.
2. **Tekla modell nevének lekérése** – Csatlakozik az aktuálisan futó Tekla Structures folyamathoz, és lekéri az aktív modell nevét.
3. **Speckle stream keresése/létrehozása** – Megvizsgálja, hogy létezik-e már egy stream a Speckle szerveren az adott modell nevéhez. Ha nem, létrehozza azt.
4. **Szinkronizáció** – A Tekla modell információit (név, szinkronizáció időpontja, és az MVP-ben még csak metadata) payloadként elküldi a Speckle szerverhez.
5. **Commit létrehozása** – Egy commit-ot hoz létre az adott streamen, amely az adatokat rögzíti a verziókezelésben.

## Komponensek

### `Accounts/` – Speckle hitelesítés

- **`SpeckleAccountLoader.cs`** – Beolvassa a local Speckle account adatait az AppData mappából.
  - Az account JSON-ból: token, szerver URL, felhasználó információ.
  - Reflection-alapú feltöltés: támogat több Speckle csomag verziót.

### `Tekla/` – Tekla modellek adatkezelése

- **`TeklaModelInfoProvider.cs`** – Hozzáférést biztosít az aktuális Tekla modell metaadataihoz (név, elérési út).
  - Jelenleg `TODO` state – a Tekla Open API `Model` és `ModelInfo` osztályokkal kell implementálni.
  - Az implementáció a futó Tekla Structures folyamattól olvassa az adatokat.

### `Sync/` – Szinkronizációs logika

- **`SpeckleSyncService.cs`** – A szinkronizáció magas szintű vezérlésének központja.
  - `ReadModelName()` – Lekéri a Tekla modell nevét.
  - `EnsureStream()` – Megtalálja vagy létrehozza a Speckle streamet.
  - `BuildPayload()` – Létrehozza a szinkronizálandó adatok payloadját (jelenleg: modell név, szinkron időpont).
  - `CreateCommit()` – Elküldi az adatokat a szerverhez és commitot hoz létre.

### `Logging/` – Naplózás

- **`LoggerFactoryBuilder.cs`** – Inicializálja a Serilog naplózást.
- **`SimpleFileLoggerProvider.cs`** – Fájl alapú naplózás konfigurációja.
- Az összes lépés naplózva van a `logs/` mappában.

## Előfeltételek

1. **Tekla Structures 2024.0 vagy újabb** – telepítve és futó egy instance.
2. **Speckle self-host szerver** – telepítve és elérhető a hálózaton.
3. **Speckle account létrehozva** – mentve a `%APPDATA%\Speckle\Accounts\speckle-local.json` fájlban.
4. **.NET Framework 4.8** – futásidejű (a projekt ezt célozza).

## Felépítés

```
SpeckleTeklaSync/
├── src/
│   ├── SpeckleTeklaSync.csproj           # Projekt fájl (.NET Framework 4.8)
│   ├── Program.cs                        # Alkalmazás belépési pontja
│   ├── Accounts/
│   │   └── SpeckleAccountLoader.cs       # Speckle account betöltés
│   ├── Tekla/
│   │   └── TeklaModelInfoProvider.cs     # Tekla modell adatszerzés
│   ├── Sync/
│   │   └── SpeckleSyncService.cs         # Szinkronizáció vezérlése
│   ├── Logging/
│   │   ├── LoggerFactoryBuilder.cs
│   │   └── SimpleFileLoggerProvider.cs
│   └── logs/                              # Naplófájlok helye
├── Directory.Packages.props               # Központi csomagkezelés
├── SpeckleTeklaSync.sln                  # Visual Studio solution
└── README.md                              # Ez a fájl
```

## Építés és futtatás

### Build

```powershell
cd .\src
dotnet restore .\SpeckleTeklaSync.csproj
dotnet build .\SpeckleTeklaSync.csproj -c Debug
```

### Futtatás

```powershell
.\bin\Debug\net48\SpeckleTeklaSync.exe
```

**Előfeltétel:** Tekla Structures legyen futva az aktuális gépen!

### Visual Studio-ban

1. Nyisd meg a `SpeckleTeklaSync.sln` fájlt.
2. Indítsd el a projektet (F5 vagy Debug > Start Debugging).

## NuGet csomagok

A projekt az alábbi csomagokra támaszkodik (verziókat lásd `Directory.Packages.props`):

- **Speckle.Core** – Speckle API kommunikáció.
- **Speckle.Objects** – Speckle data modell.
- **Tekla.Structures** – Tekla Open API (compile-time reference, runtime a futó Tekla-ból jön).
- **Tekla.Structures.Model** – Tekla modell adatkezelés.
- **Microsoft.Extensions.Logging** – Naplózás absztrakciók.
- **Serilog** – Naplózás implementáció.

## Konfiguráció

### Speckle account

A `%APPDATA%\Speckle\Accounts\speckle-local.json` fájlban kell lennie az alábbi szerkezetnek:

```json
{
  "token": "YOUR_PAT_TOKEN",
  "isDefault": true,
  "serverInfo": {
    "name": "Local Speckle",
    "company": "Your Company",
    "url": "http://localhost:3000"
  },
  "userInfo": {
    "id": "user-id",
    "name": "User Name",
    "email": "user@example.com"
  }
}
```

### Naplózás

A naplófájlok a `logs/` mappában keletkeznek (napok alapján forgatottak):
- `SpeckleTeklaSync_YYYYMMDD.log`

## Fejlesztési állapot

### Még TODO

1. **Tekla Open API integrációja** – Az `TeklaModelInfoProvider` még nem csatlakozik a valódi Tekla API-hoz.
2. **Geometria szinkronizálása** – MVP-ben csak metadatok; a teljes 3D geometria exportálása később.
3. **Hibakezelés és retry logika** – Robusztus kezelése a hálózati és Tekla-API hibáknak.
4. **Unit tesztek** – Tesztek az egyes komponensekhez.

## Támogatás

Ha problémákba ütközsz:

1. Ellenőrizd, hogy a Tekla Structures futó, és az aktuális modell nyitva van.
2. Ellenőrizd a Speckle account adatait az AppData mappában.
3. Nézd meg a `logs/` mappában lévő naplófájlokat az összes hibáért.
4. Győződj meg róla, hogy a Speckle szerver elérhető a `serverInfo.url` címen.

## Licenc

*Belső fejlesztés – a KeriTERV DACP projekt részét képezi.*
