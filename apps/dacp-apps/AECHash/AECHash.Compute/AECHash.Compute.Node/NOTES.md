# POC Input-Output Analysis - Session Notes

**Feature Branch:** `feature/poc-input-output`  
**Status:** IN PROGRESS  
**Start Date:** 2025-12-15  
**Goal:** Simple MAIN INPUT → MAIN OUTPUT identification and test data flow

---

## Session Log

### Session 1 (2025-12-15)

#### Context
- Previous work: GrasshopperGraphAnalyzer with null-reference bugs in GetConnectionMap()
- Decision: Simplify POC scope — remove complex graph analysis, focus on INPUT/OUTPUT only
- Reason: Avoid null-reference trap, deliver minimal working POC first

#### Work Done
1. Created feature branch concept (feature/poc-input-output)
2. Updated DEVELOPING.md with POC v1 scope
3. Deferred graph analysis to later sprint
4. Documented TODO priorities

#### Technical Notes
- **GrasshopperGraphAnalyzer.cs**: Keep existing code (don't delete), but comment out GetConnectionMap() and complex methods
- **Program.cs**: Simplify to only identify MAIN INPUT/OUTPUT components
- **Test workflow**: Inject test Brep → compute → retrieve output

#### Next Steps
1. Simplify Program.cs — remove graph analysis calls
2. Implement basic INPUT/OUTPUT identification (10-15 lines)
3. Add test Brep injection
4. Retrieve and log output

---

## Architecture Decisions

### Decision 1: Graph Analysis Deferral
**Context:** GetConnectionMap() has null-reference issues with Grasshopper API.  
**Decision:** Defer graph analysis to POC v2 (after v1 works).  
**Rationale:** MVP first — get INPUT/OUTPUT working, then add complexity.  
**Impact:** Feature scope reduced, timeline improved.

---

## Code Plan (POC v1)

### Program.cs Structure (Simplified)
```csharp
// 1. Load Rhino
// 2. Load Grasshopper
// 3. Load .gh file
// 4. Find MAIN INPUT (all inputs free)
//    - List all components
//    - Filter: FreeInputs == TotalInputs
//    - Expected: Brep component
// 5. Find MAIN OUTPUT (all outputs free)
//    - List all components
//    - Filter: FreeOutputs == TotalOutputs
//    - Expected: List Item component
// 6. Create test Brep (10x10x10 box)
// 7. Set INPUT parameter with test Brep
// 8. Compute document
// 9. Get OUTPUT parameter value
// 10. Log results (English)
```

### Expected Output (Sample)
```
INFO: Rhino 8 loaded
INFO: Grasshopper loaded
INFO: Definition loaded: CalculateBottomFaces.gh
INFO: Found 12 components
INFO: MAIN INPUT: Brep (all 1 inputs free)
INFO: MAIN OUTPUT: List Item (all 1 outputs free)
INFO: Test data created: Box (10x10x10)
INFO: Injecting test data into INPUT...
INFO: Computing...
INFO: OUTPUT retrieved: [result data]
SUCCESS: POC v1 complete
```

---

## Known Issues (Deferred)

- **Null-reference in GetConnectionMap()**: Deferred to v2
  - Root cause: param.Sources, source.Attributes can be null
  - Fix strategy: Use GetFirstSourceComponent() helper
  - When: POC v2 sprint

---

## Testing Checklist

- [ ] Rhino/GH loads without error
- [ ] .gh file loads without error
- [ ] MAIN INPUT identified (should be Brep)
- [ ] MAIN OUTPUT identified (should be List Item)
- [ ] Test Brep created and injected
- [ ] Output retrieved successfully
- [ ] All output is English (no Hungarian)
- [ ] All output is logged

---

## Related Files
- `Program.cs` - Main entry point (to simplify)
- `GrasshopperGraphAnalyzer.cs` - Keep, but comment out for now
- `#copilot-instruction.md` - Testing & execution policy
- `DEVELOPING.md` - TODO backlog & guardrails
