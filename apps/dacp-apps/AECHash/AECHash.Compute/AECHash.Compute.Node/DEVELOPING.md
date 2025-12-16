# AECHash.Compute.Node Development Guidelines

## Code Style

| Aspektus | Szabály |
|----------|---------|
| **Megjegyzések** | English |
| **UI/Logs** | English (100% kötelező) |
| **Max metódus méret** | 15-20 sor |
| **Encoding** | UTF-8 without BOM |
| **Framework** | NET48 (Rhino 8 compatibility) |

---

## Guardrails (Architekturális korlátok)

### Technológiai stack
- NET8.0 Console Application
- RhinoCommon 8 (local DLLs, no NuGet)
- Grasshopper.Kernel (local DLLs)
- System.* standard library only

### Nem tárgyalható szabályok
1. **Zero external NuGet dependencies** - csak Rhino/Grasshopper SDK (local)
2. **No Hungarian in UI/logs** - minden console output English
3. **UTF-8 without BOM** - minden .cs fájl
4. **No emoji in documentation** - karakterkódolási hibák miatt
5. **Null-safe code** - guard `?.` operator, null-coalescing `??`
6. **POC-first mindset** - minimal viable graph analysis

### Tiltott dolgok
- NuGet packages (Newtonsoft, Blazor, etc.)
- Hungarian language in output
- BOM in file encoding
- Emoji characters in docs or code
- Unguarded null references (param.Sources directly)
- Complex algorithms before POC works

---

## TODO Backlog

### ACTIVE (High Priority)

| Priority | TODO | Description | Status |
|----------|------|-------------|--------|
| HIGH | Debug POC execution and capture logs | Run the existing headless Rhino/Grasshopper POC now that runtime tests are approved, gather logs, and diagnose why the solution currently fails | IN PROGRESS |
| HIGH | POC: Simple Input-Output Identification | Load .gh, identify MAIN INPUT (Brep), MAIN OUTPUT (List Item), log results | IN PROGRESS |
| HIGH | POC: Test Data Injection & Computation | Create test Brep, inject into MAIN INPUT, compute, retrieve MAIN OUTPUT | PENDING |
| MEDIUM | LATER: Graph Analysis Engine (Deferred) | Restore GetConnectionMap() null-safety, implement data flow tracing, cycle detection | DEFERRED |
| MEDIUM | LATER: Full Output Format | JSON + DetailedLog, component inventory, connection maps | DEFERRED |

### PLANNED (Medium Priority)

| Priority | TODO | Description | Status |
|----------|------|-------------|--------|
| HIGH | FUTURE: Bridge/Adapter Pattern (Option C) | Abstract all Rhino/GH API calls behind interfaces; enable future net8.0 migration without code rewrite | BACKLOG |
| HIGH | FUTURE: Code Generation via Roslyn (Option D) | Alternative: compile-time reflexió to auto-generate net8.0 compatibility layer | BACKLOG |
| MEDIUM | LATER: Loop Detection (Option A) | Warn on cycles, don't break analysis | DEFERRED |
| MEDIUM | LATER: Disconnected Components | Detect components not linked to MAIN INPUT; log or skip | DEFERRED |
| MEDIUM | LATER: Integration with CanvasAnalyzerComponent | Adapt analyzer output for DACP canvas analyzer | FUTURE |
| HIGH | Configurable definition path & environment checks | Allow the `.gh` path to come from arguments/config, validate Rhino/Grasshopper locations, and log clear errors when invalid | PLANNED |
| HIGH | Integrate analyzer data into POC flow | Reuse or adapt `GrasshopperGraphAnalyzer` to enrich MAIN INPUT/OUTPUT discovery and validation without removing existing graph artifacts | PLANNED |

### COMPLETED

| Date | TODO | Commit |
|------|------|--------|
| 2025-12-05 | Convert UI to English, fix encoding (UTF-8 no BOM) | N/A (local) |
| 2025-12-05 | Create #copilot-instruction.md with guidelines | N/A (local) |
| 2025-12-15 | Initialize directory structure for vc-starter-kit compliance | N/A (local) |
| 2025-12-15 | Create semi-automatic log analysis workflow | N/A (local) |

---

## Session Workflow

1. **Session kezdés:** Olvasd be ezt a DEVELOPING.md-t + #copilot-instruction.md-t
2. **Munka közben:** Frissítsd a TODO Backlog státuszát
3. **Session vége:** Git commit, TODO-k frissítése

---

## Hasznos parancsok

```powershell
# Build
cd 'c:\Users\KTBT\source\repos\KeriTERV\AECHash\AECHash.Compute\AECHash.Compute.Node'
dotnet build

# POC Test (USER ONLY)
dotnet run 2>&1 | tee "logs/poc_run_$(Get-Date -Format 'yyyy-MM-dd_HH-mm-ss').log"

# Encoding check
$file = 'Program.cs'
$bytes = [System.IO.File]::ReadAllBytes($file)
if ($bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) { 
    Write-Host "HAS BOM" 
} else { 
    Write-Host "Clean UTF-8" 
}

# Clean build
dotnet clean; dotnet build
```

## Smoke test: Minimal .gh to test the POC

To validate the POC locally, create a minimal Grasshopper file that follows the MAIN INPUT / MAIN OUTPUT conventions:

1. Add a Brep parameter component (Params > Geometry > Brep). Right-click it and **Set one Brep** or leave it empty — the POC will inject a test Brep when the input is free.
2. Add an Explode Brep (Surface > Analysis > Explode Brep) or Deconstruct Brep component and connect the Brep parameter to it.
3. Leave the Explode Brep outputs unconnected — this makes it a valid MAIN OUTPUT component (all outputs free).
4. Save the file as `smoke_test.gh` and run the console app.

**IMPORTANT — runtime commands must be executed by the USER.** The agent will provide the exact command to run and wait for you to paste the captured output.

Suggested command template (to be run by the USER in PowerShell):

```powershell
#Teszteld AECHash.Compute.Node POC

cd 'c:\Users\KTBT\source\repos\KeriTERV\AECHash\AECHash.Compute\AECHash.Compute.Node'
dotnet run 2>&1 | tee "logs/poc_run_$(Get-Date -Format 'yyyy-MM-dd_HH-mm-ss').log"
```

Expected outcome: the program will inject a 10x10x10 Brep, compute the solution, and report `[PASS]` if at least one output contains a Brep with faces.

Note: You must have Rhino 8 (and Grasshopper) installed on the machine running the test. The AGENT WILL NOT run this command; please run it and paste the full output back into the conversation for analysis.

---

## Feature: POC Input-Output Analysis (feature/poc-input-output)

### Cél
Grasshopper definition-ban a MAIN INPUT és MAIN OUTPUT paraméterek azonosítása, test adat beadása, számítás, és eredmény kiolvasása.

### Scope (POC v1)
- DONE: Rhino 8 + Grasshopper betöltés
- DONE: .gh fájl betöltés (CalculateBottomFaces.gh)
- DONE: MAIN INPUT azonosítás (minden input szabad — Brep)
- DONE: MAIN OUTPUT azonosítás (minden output szabad — List Item)
- DONE: Test Brep adatok (10x10x10 box)
- DONE: Injektálás INPUT-ba
- DONE: Compute & output lekérés
- DONE: Loglás (English)

### NEM része (DEFERRED):
- TODO: Gráf-elemzés (null-reference hibák miatt elhalasztva)
- TODO: Összes komponens inventory
- TODO: Connection maps
- TODO: Data flow tracing
- TODO: JSON output
- TODO: Cycle detection

### Jelenlegi sor
- Rhino/GH betöltés: DONE
- .gh fájl betöltés: DONE
- INPUT/OUTPUT azonosítás: PENDING (test phase)
- Test adat beadása: PENDING (test phase)
- Eredmény lekérés: PENDING (test phase)

### Terv (NEXT)
1. **Teszteld a POC-ot** — futtasd a #Teszteld parancsot
2. **Elemezd a kimenetet** — kérd az agentnek "Olvasd be a log fájlt..."
3. **Iterálj** — javítsd a hibákat a log alapján
