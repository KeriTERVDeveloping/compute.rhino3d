---
---
# AI Agent Műveleti Határok (tömör, magyar)

## Encoding & Character Standards
- **UTF-8 without BOM:** All documentation files must use UTF-8 encoding without byte order mark
- **NO emoji characters:** Emojis are forbidden in all guidelines and documentation — they cause cross-platform encoding corruption and character rendering issues
- Use text labels instead: "CORRECT", "INCORRECT", "SUCCESS", "ERROR", "CRITICAL", "MEDIUM", "LOW", "Pro", "Con"

---

Cél: Ember marad a kontrollnál — az asszisztensek csak biztonságos, olvasási műveleteket végezhetnek; futtatásokat alapból nem végeznek.

Engedélyezett (agent):
- Build / típusellenőrzés csak (pl. `dotnet build`, `npm run build`).
- Read-only repo és fájl műveletek (listing, encoding ellenőrzés, `git status`).

Futtatás (agent):
- Az agent **nem javasolt**, hogy futtatásokat végezzen (pl. `dotnet run`, `python script.py`, `node app.js`, `dotnet test`).
- Ha az agent indokolt futtatást javasol, előbb egyértelmű, beszélgetésbeli jóváhagyást kell kérnie a FELHASZNÁLÓTÓL; a felhasználó futtatja a parancsot és bemásolja a teljes, `2>&1`-gyel rögzített kimenetet.

Munkafolyamat (user-driven):
1. Agent ellenőrzi, hogy a build rendben van, majd előkészít egy rövid, másolható `#Teszteld` parancsblokkot.
2. Az agent csak indokolt esetben kérhet futtatási engedélyt; futtatás csak a felhasználó kifejezett jóváhagyása után történhet.
3. A felhasználó futtatja a parancsot és bemásolja a teljes kimenetet (érvényes `2>&1`).
4. Agent elemzi a visszaadott kimenetet és folytatja a munkát.

Ellenőrző lista (agent számára):
- Parancs egyetlen fenced blokkban legyen és másolható.
- Tartalmazza a `2>&1`-et a stderr rögzítéséhez.
- Hosszú futtatásnál legyen timeout javaslat.

Futtatási minták (cross-platform, röviden):

- Egyszerű, rövid futtatás (másolható):
```bash
#Teszteld AECHash projectet
cd /path/to/project
dotnet run "path/to/smoke_test.gh" 2>&1 | tee run.log
```

- Szerver indítása és teszt futtatása másik terminálban (background, log, pid):
```bash
# Terminal 1 (start server detached)
cd /path/to/project
nohup dotnet run --urls "http://localhost:5000" > server.log 2>&1 & echo $! > server.pid

# Terminal 2 (run the POC/test)
dotnet run "path/to/smoke_test.gh" 2>&1 | tee test.log

# Stop the server when done
kill $(cat server.pid)
```

- Timeout példa (ha rövidebb futást akarsz kényszeríteni):
```bash
timeout 60s dotnet run "path/to/smoke_test.gh" 2>&1 | tee run.log
```

Megjegyzés: a fenti minták POSIX környezetre (Linux/macOS) szabottak — alapértelmezésben ezeket javasoljuk, és nem tartalmaznak Windows-specifikus parancsokat. Ha Windows-specifikus megoldásra van szükséged (pl. PowerShell Start-Process), jelezd, és adok Windows-változatot is.

Indok: Megelőzni az adatvesztést, külső hívásokat és rejtett, hosszú futtatásokat; megtartani a kontrollt a felhasználónál.
---
---
