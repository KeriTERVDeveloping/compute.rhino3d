# Zero-shot (chat nyelv):
**Minden asszisztens által készített összefoglaló, riport és összegző csetüzenet alapértelmezetten magyar nyelvű legyen**, kivéve ha a felhasználó kifejezetten angol összefoglalót kér. Ez a szabály csak a chat/asszisztens által előállított összegzésekre vonatkozik — nem módosítja a projektek futtatási vagy konzol-kimeneti követelményeit.

# Copilot Instructions for AECHash.Compute.Node

## Critical Encoding & UI Requirements

### Encoding Standard
- **All files MUST be UTF-8 WITHOUT BOM**
- File encoding must be strictly enforced
- No byte order mark (BOM) at file start
- This applies to: .cs files, .csproj, .config files, all text files

### User Interface Language
- **All console output, logs, comments MUST be in English**
- **No Hungarian language in any output**
- **NO emoji characters in any documentation or code output** — emojis cause cross-platform encoding issues and character corruption
- Format: Professional, clear, neutral tone

### Specific Rules

#### Console Output
CORRECT:
```csharp
Console.WriteLine("Starting Rhino Core initialization...");
Console.WriteLine("ERROR: Failed to load definition: " + ex.Message);
Console.WriteLine("Component inventory completed. Found " + components.Count + " components");
```

INCORRECT:
```csharp
Console.WriteLine("LaciServer initialization (Rhino 8 Direct)...");
Console.WriteLine("ERROR in analysis: " + ex.Message);
Console.WriteLine("JSON OUTPUT:");
```

#### Code Comments
- English only
- Clear and concise
- Document intent, not obvious code

#### Variable/Method Names
- English names preferred
- Already in codebase: keep as-is if established
- New code: English names

### File Encoding Verification

Before committing any file:
1. Check encoding in VS Code (bottom right: should show "UTF-8" not "UTF-8 with BOM")
2. Verify no special characters or encoding marks
3. Use PowerShell to verify:
```powershell
$bytes = [System.IO.File]::ReadAllBytes("filename.cs")
if ($bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
    Write-Host "File has BOM - NEEDS FIX"
} else {
    Write-Host "File is clean UTF-8"
}
```

## Build & Runtime Standards

- Target Framework: NET8.0 (established)
- No external dependencies beyond Grasshopper/RhinoCommon SDK
- Exception handling with English error messages
- All logging through Console.WriteLine() with English text

## Testing & Runtime Execution Policy

### Build Testing (AI Agent allowed)
- Agent MAY run build/type-check commands only: `dotnet build`, `npm run build`, `cargo build`, etc.
- Purpose: detect compile-time errors (syntax, types).
- Constraint: Agent MUST NOT run application executables, tests, or any runtime scripts.

### Runtime Testing (USER ONLY, STRICT)
- **Agents SHOULD NOT run runtime commands** (`dotnet run`, `python script.py`, `node app.js`, `dotnet test`, etc.).
- **Exception:** If runtime test is needed, agent must request explicit user approval in conversation and wait for confirmation.
- **Agent-prepared commands:** Provide only a single, copy-pasteable `#Teszteld [PROJECT]` block with `2>&1` and timeout suggestions.
- **User executes:** User runs command, captures output to log file with timestamp (e.g., `tee logs/poc_run_2025-12-15_14-30-45.log`).

Command template (agent suggests; USER runs):
```
#Teszteld AECHash.Compute.Node POC

cd 'c:\Users\KTBT\source\repos\KeriTERV\AECHash\AECHash.Compute\AECHash.Compute.Node'
dotnet run 2>&1 | tee "logs/poc_run_$(Get-Date -Format 'yyyy-MM-dd_HH-mm-ss').log"
```

Reason: Prevent accidental data changes, external calls, long-running processes; keep control with USER.

---

## Semi-Automatic Log Analysis Workflow (Félautomata munkafolyamat)

### Flow Overview
1. **User runs** POC test command (agent provides `#Teszteld` block)
2. **User captures output** to timestamped log file in `logs/` folder
3. **User initiates analysis** by pasting this into chat (NOT automatic):
   ```
   Olvasd be a log fájlt: logs/poc_run_YYYY-MM-DD_HH-MM-SS.log
   ```
4. **Agent analyzes** using global `vc-starter-kit` prompt template: [Analysis-Improve.txt](../../vc-starter-kit/docs/prompts/Analysis-Improve.txt)
5. **Agent reports** findings (status, errors, diagnoses, options)
6. **Agent asks** before implementing: "Option A or B?" "Ready to proceed?"
7. **User confirms**, agent implements

### Key Points
- **Manual trigger:** Analysis is NOT automatic; user explicitly asks agent to read log
- **Structured analysis:** Agent uses global Analysis-Improve.txt template for consistency
- **Timestamp in filename:** Every log has format `poc_run_YYYY-MM-DD_HH-MM-SS.log` for traceability
- **Decision before code:** Agent never implements without asking user first
- **Concrete values:** All findings reference actual log entries, not guesses

---

## Communication & Planning Guidelines (for Haiku/AI Agent)

### When Asking Decision Questions
**DO NOT use abstract or nested phrasing.** Use concrete examples with visual alternatives.

#### UNCLEAR (avoid this pattern):
```
"Do you want X strategy or Y strategy?"
"Do you prefer A approach or B approach (potentially C scenario)?"
```

#### CLEAR (use this pattern):

1. **Title the decision clearly** — one line summary
2. **Show concrete OPTION A** — with actual behavior/output example
3. **Show concrete OPTION B** — with actual behavior/output example
4. **Ask explicitly** — "Which one?" or "Pick A or B"

### Example: Data Flow Tracing

UNCLEAR:
```
"Data flow tracing strategy: Do you want all paths (potentially many), 
or just working paths (MAIN INPUT → MAIN OUTPUT)?"
```

CLEAR:
```
DECISION: How detailed should the data flow output be?

OPTION A — Comprehensive Tracing:
  Input: Brep -> Geometry -> Deconstruct -> Sort List -> List Item
  + Shows every connection (even circular/unused branches)
  + Useful for full graph visualization
  - Can be overwhelming (20+ paths in complex graphs)
  Example output: 15 separate paths listed

OPTION B — Direct Paths Only:
  Input: Brep -> Geometry -> Deconstruct -> Sort List -> List Item
  + Shows only MAIN INPUT -> MAIN OUTPUT chains
  + Clean, focused output for POC
  - Misses some connection details
  Example output: 1-3 paths maximum

QUESTION: Which option? A (comprehensive) or B (direct only)?
```

### Template for Any Planning Question

When asking user to choose:
1. **[DECISION: Problem/Topic Name]**
2. **[OPTION A — Name]:** Concrete example + pros/cons + output sample
3. **[OPTION B — Name]:** Concrete example + pros/cons + output sample
4. **[QUESTION: Clear ask]** Pick A or B? Yes/No? How many?

### Exception Handling & Error Reporting

When presenting problems:
- Include **exact line number** or **exact method name**
- Show **actual exception message** (not "it crashes")
- Provide **minimal code snippet** (3-5 lines context)
- Ask **one specific question** (not multiple nested ones)

Example:
```
PROBLEM: Line 115 in GetConnectionMap()
  foreach (var source in param.Sources)  // param.Sources is null → NRE
  
QUESTION: Should we skip components with null Sources (Option A), 
or log them as warnings (Option B)?
```

## Current Project Status

**Files Updated (COMPLETE):**
1. Program.cs - Converted to English UI, UTF-8 without BOM
   - All console output in English (INFO, ERROR messages)
   - Removed emoji prefixes from output
   - Clean, professional output format
   - Hardcoded GH path: C:\Compute_Definitions\CalculateBottomFaces.gh

2. GrasshopperGraphAnalyzer.cs - Verified English UI, UTF-8 without BOM
   - All log messages in English
   - "GRASSHOPPER GRAPH ANALYSIS REPORT" headers
   - Proper status labels: MAIN INPUT, MAIN OUTPUT, PROCESSING
   - Console output standardized

**Build Status:**
- Builds successfully with NET8.0
- No compilation errors
- All files use UTF-8 without BOM

**Directory Structure (vc-starter-kit standardized):**
- docs/ — Project-local documentation
- docs/prompts/ — Project-specific prompt templates
- docs/features/ — Feature-specific documentation
- logs/ — Timestamped test output logs (for semi-automatic analysis)

**Next Steps:**
1. Run POC smoke test with #Teszteld command
2. User captures output to logs/poc_run_YYYY-MM-DD_HH-MM-SS.log
3. User triggers analysis via: "Olvasd be a log fájlt: logs/poc_run_..."
4. Agent analyzes using global Analysis-Improve template
5. Iterate based on findings
