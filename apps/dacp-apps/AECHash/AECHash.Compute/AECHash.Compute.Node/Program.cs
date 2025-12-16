using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using Rhino.Geometry;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace AECHash.Compute.Node
{
    class Program
    {
        static string ghFilePath = @"C:\Compute_Definitions\CalculateBottomFaces.gh";

        [STAThread]
        static void Main(string[] args)
        {
            try
            {
                Console.WriteLine("=== AECHash POC v1: Input-Output Test ===");
                Console.WriteLine();

                // 1. lépés: Rhino inicializálása (headless mód)
                Console.WriteLine("[1/8] Initializing Rhino Core...");
                string rhinoSystemDir = @"C:\Program Files\Rhino 8\System";
                if (!Directory.Exists(rhinoSystemDir))
                {
                    throw new DirectoryNotFoundException("Rhino 8 System directory not found: " + rhinoSystemDir);
                }

                Console.WriteLine("  [A] Loading RhinoCore...");
                using (new Rhino.Runtime.InProcess.RhinoCore(new string[] { "/nosplash" }, Rhino.Runtime.InProcess.WindowStyle.Hidden))
                {
                    Console.WriteLine("  [B] Rhino Core loaded successfully");

                    // 2. lépés: Grasshopper plugin betöltése
                    Console.WriteLine("[2/8] Loading Grasshopper plugin...");
                    var ghPluginId = new Guid("b45a29b1-4343-4035-989e-044e8580d9cf");
                    if (!Rhino.PlugIns.PlugIn.LoadPlugIn(ghPluginId))
                    {
                        throw new InvalidOperationException("Failed to load Grasshopper plugin");
                    }
                    Console.WriteLine("  DONE: Grasshopper loaded successfully");

                    // 3. lépés: Grasshopper definíció betöltése
                    Console.WriteLine("[3/8] Loading definition file: " + ghFilePath);
                    if (!File.Exists(ghFilePath))
                    {
                        throw new FileNotFoundException("Definition file not found: " + ghFilePath);
                    }

                    var io = new GH_IO.Serialization.GH_Archive();
                    if (!io.ReadFromFile(ghFilePath))
                    {
                        throw new InvalidOperationException("Failed to read Grasshopper archive file");
                    }
                    Console.WriteLine("  [A] Archive file read");

                    using (var doc = new GH_Document())
                    {
                        if (!io.ExtractObject(doc, "Definition"))
                        {
                            throw new InvalidOperationException("Failed to extract Definition from archive");
                        }
                        Console.WriteLine("  [B] Definition extracted. Total objects: " + doc.Objects.Count);

                        // 4. lépés: MAIN INPUT komponensek keresése
                        Console.WriteLine("[4/8] Identifying MAIN INPUT parameters...");
                        var mainInputs = FindMainInputComponents(doc);
                        if (mainInputs.Count == 0)
                        {
                            Console.WriteLine("  [WARN] No MAIN INPUT components found (all inputs must be free)");
                        }
                        else
                        {
                            foreach (var comp in mainInputs)
                            {
                                Console.WriteLine("  DONE: MAIN INPUT: " + comp.Name + " (" + comp.Params.Input.Count + " inputs, all free)");
                            }
                        }

                        // 5. lépés: MAIN OUTPUT komponensek keresése
                        Console.WriteLine("[5/8] Identifying MAIN OUTPUT parameters...");
                        var mainOutputs = FindMainOutputComponents(doc);
                        if (mainOutputs.Count == 0)
                        {
                            Console.WriteLine("  [WARN] No MAIN OUTPUT components found (all outputs must be free)");
                        }
                        else
                        {
                            foreach (var comp in mainOutputs)
                            {
                                Console.WriteLine("  DONE: MAIN OUTPUT: " + comp.Name + " (" + comp.Params.Output.Count + " outputs, all free)");
                            }
                        }

                        // 6. lépés: teszt Brep létrehozása
                        Console.WriteLine("[6/8] Creating test Brep (10x10x10 box)...");
                        double boxSize = 10.0;
                        var testBrep = Brep.CreateFromBox(new BoundingBox(0, 0, 0, boxSize, boxSize, boxSize));
                        Console.WriteLine("  DONE: Test Brep created");

                        // 7. lépés: próba-számítás futtatása mintabemenettel
                        Console.WriteLine("[7/8] Running test solution with sample Brep...");
                        bool testPassed = RunTestSolution(doc, testBrep, mainInputs, mainOutputs);

                        // 8. lépés: összefoglaló
                        Console.WriteLine("[8/8] POC Summary:");
                        Console.WriteLine();
                        Console.WriteLine("=== RESULTS ===");
                        Console.WriteLine("Total components found: " + doc.Objects.Count);
                        Console.WriteLine("MAIN INPUT components: " + mainInputs.Count);
                        Console.WriteLine("MAIN OUTPUT components: " + mainOutputs.Count);
                        Console.WriteLine("Test Brep: 10x10x10 box (ready for injection)");
                        Console.WriteLine();
                        Console.WriteLine($"Status: {(testPassed ? "SUCCESS" : "FAILED")} - POC v1 complete");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine("=== ERROR ===");
                Console.WriteLine("Exception type: " + ex.GetType().Name);
                Console.WriteLine("Message: " + ex.Message);
                if (ex.InnerException != null)
                {
                    Console.WriteLine("Inner exception: " + ex.InnerException.Message);
                }
                Console.WriteLine("Stack trace: " + ex.StackTrace);
            }
        }

        static List<GH_Component> FindMainInputComponents(GH_Document doc)
        {
            var result = new List<GH_Component>();
            try
            {
                foreach (var obj in doc.Objects)
                {
                    if (obj is GH_Component comp)
                    {
                        // MAIN INPUT: component where ALL inputs are free (no sources)
                        bool allInputsFree = comp.Params.Input.Count > 0 && 
                                           comp.Params.Input.All(inp => inp.SourceCount == 0);
                        if (allInputsFree)
                        {
                            result.Add(comp);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("WARN: Error in FindMainInputComponents: " + ex.Message);
            }
            return result;
        }

        static List<GH_Component> FindMainOutputComponents(GH_Document doc)
        {
            var result = new List<GH_Component>();
            try
            {
                foreach (var obj in doc.Objects)
                {
                    if (obj is GH_Component comp)
                    {
                        // MAIN OUTPUT: component where ALL outputs are free (no recipients)
                        bool allOutputsFree = comp.Params.Output.Count > 0 && 
                                            comp.Params.Output.All(outp => outp.Recipients.Count == 0);
                        if (allOutputsFree)
                        {
                            result.Add(comp);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("WARN: Error in FindMainOutputComponents: " + ex.Message);
            }
            return result;
        }

        static bool RunTestSolution(GH_Document doc, Brep testBrep, List<GH_Component> mainInputs, List<GH_Component> mainOutputs)
        {
            bool allInputsSet = false;
            try
            {
                if (mainInputs.Count == 0)
                {
                    Console.WriteLine("  [ERROR] No MAIN INPUT components found — POC requires at least one MAIN INPUT.");
                    return false;
                }

                allInputsSet = InjectDataIntoAllMainInputs(mainInputs, testBrep);
                if (!allInputsSet)
                {
                    Console.WriteLine("  [ERROR] Could not inject test data into required MAIN INPUTS. Aborting test.");
                    return false;
                }

                if (mainOutputs == null || mainOutputs.Count == 0)
                {
                    Console.WriteLine("  [ERROR] No MAIN OUTPUT components found — POC requires at least one MAIN OUTPUT.");
                    return false;
                }

                Console.WriteLine("  [B] Computing new solution...");
                doc.NewSolution(true);
                Console.WriteLine("  [C] Solution computed.");

                return ValidateMainOutputs(mainOutputs);
            }
            catch (Exception ex)
            {
                Console.WriteLine("  [ERROR] Test solve failed: " + ex.Message);
                return false;
            }
        }

        static bool InjectDataIntoAllMainInputs(List<GH_Component> mainInputs, Brep testBrep)
        {
            int injectionCount = 0;
            int requiredBrepParams = 0;

            foreach (var comp in mainInputs)
            {
                foreach (var param in comp.Params.Input)
                {
                    if (param.SourceCount == 0 && param is Grasshopper.Kernel.Parameters.Param_Brep)
                    {
                        requiredBrepParams++;
                        var ghBrep = new GH_Brep(testBrep);
                        param.AddVolatileData(new GH_Path(0), 0, ghBrep);
                        Console.WriteLine($"  [OK] Injected test Brep into: {comp.Name} -> {param.NickName}");
                        injectionCount++;
                    }
                    else if (param.SourceCount == 0)
                    {
                        Console.WriteLine($"  [WARN] Unhandled free input: {comp.Name} -> {param.NickName} (Type: {param.TypeName}). Not a Brep, skipping.");
                    }
                }
            }

            if (requiredBrepParams == 0)
            {
                Console.WriteLine("  [ERROR] No free Brep input parameters found in MAIN INPUT components to inject data into.");
                return false; // We require at least one Brep input to perform the POC smoke test.
            }

            return injectionCount >= requiredBrepParams;
        }

        static bool ValidateMainOutputs(List<GH_Component> mainOutputs)
        {
            if (mainOutputs == null || mainOutputs.Count == 0)
            {
                Console.WriteLine("  [WARN] No MAIN OUTPUT components to inspect. Cannot validate result.");
                return true; // Nincs mit validálni, feltételezzük, hogy ez a várt állapot.
            }

            Console.WriteLine("  [D] Validating outputs...");
            // We want at least one output parameter that contains a Brep with faces (face list)
            bool foundFaceList = false;
            foreach (var comp in mainOutputs)
            {
                foreach (var param in comp.Params.Output)
                {
                    var volatileData = param.VolatileData;
                    if (volatileData == null)
                    {
                        Console.WriteLine($"  [INFO] Output '{param.NickName}' on '{comp.Name}' has no volatile data.");
                        continue;
                    }

                    var allData = volatileData.AllData(true);
                    int total = allData.Count();
                    Console.WriteLine($"  [INFO] Inspecting output '{param.NickName}' on '{comp.Name}' — items: {total}");

                    foreach (var item in allData)
                    {
                        try
                        {
                            if (item is GH_Brep ghBrep && ghBrep?.Value != null)
                            {
                                int faces = ghBrep.Value.Faces.Count;
                                Console.WriteLine($"    [FOUND] GH_Brep with {faces} faces.");
                                if (faces > 0)
                                {
                                    foundFaceList = true;
                                }
                            }
                            else if (item is IGH_GeometricGoo geoGoo)
                            {
                                // Try to handle possible Brep-like geometry
                                var brep = geoGoo.ScriptVariable() as Brep;
                                if (brep != null)
                                {
                                    int faces = brep.Faces.Count;
                                    Console.WriteLine($"    [FOUND] Geometric goo convertible to Brep with {faces} faces.");
                                    if (faces > 0)
                                        foundFaceList = true;
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"    [WARN] Failed to inspect output item: {ex.Message}");
                        }
                    }
                }
            }

            if (foundFaceList)
            {
                Console.WriteLine("  [PASS] At least one output contains a Brep with faces (face list found).");
                return true;
            }
            else
            {
                Console.WriteLine("  [FAIL] No outputs contained a Brep with faces. Smoke test failed.");
                return false;
            }
        }
    }
}

