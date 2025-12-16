using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Rhino.Geometry;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;

namespace AECHash.Compute.Node
{
    public static class GhSmokeTest
    {
        // Minimal smoke test: load .gh archive, extract document, find first free Brep input and first free output,
        // inject a test Brep and compute.
        public static bool RunSmokeTest(string ghFilePath)
        {
            if (!File.Exists(ghFilePath))
            {
                Console.WriteLine("GH definition not found: " + ghFilePath);
                return false;
            }

            var io = new GH_IO.Serialization.GH_Archive();
            if (!io.ReadFromFile(ghFilePath))
            {
                Console.WriteLine("Failed to read GH archive");
                return false;
            }

            using (var doc = new GH_Document())
            {
                if (!io.ExtractObject(doc, "Definition"))
                {
                    Console.WriteLine("Failed to extract GH Definition from archive");
                    return false;
                }

                Console.WriteLine("Loaded GH doc. Objects: " + doc.Objects.Count);

                // Find first free Brep input parameter
                var brepParams = doc.Objects
                    .OfType<Grasshopper.Kernel.GH_Component>()
                    .SelectMany(c => c.Params.Input.Select(p => new { Comp = c, Param = p }))
                    .Where(x => x.Param.SourceCount == 0 && x.Param is Grasshopper.Kernel.Parameters.Param_Brep)
                    .ToList();

                if (brepParams.Count == 0)
                {
                    Console.WriteLine("No free Brep input parameters found to inject test Brep");
                    return false;
                }

                var target = brepParams.First();
                var testBrep = Brep.CreateFromBox(new BoundingBox(0, 0, 0, 10, 10, 10));
                var ghBrep = new GH_Brep(testBrep);
                target.Param.AddVolatileData(new Grasshopper.Kernel.Data.GH_Path(0), 0, ghBrep);
                Console.WriteLine($"Injected test Brep into {target.Comp.Name} -> {target.Param.NickName}");

                // Find at least one free output to validate
                var freeOutputs = doc.Objects
                    .OfType<Grasshopper.Kernel.GH_Component>()
                    .SelectMany(c => c.Params.Output.Select(p => new { Comp = c, Param = p }))
                    .Where(x => x.Param.Recipients.Count == 0)
                    .ToList();

                if (freeOutputs.Count == 0)
                {
                    Console.WriteLine("No free outputs found to validate");
                    return false;
                }

                // Compute
                doc.NewSolution(true);
                Console.WriteLine("Document computed. Inspecting outputs...");

                foreach (var item in freeOutputs)
                {
                    var data = item.Param.VolatileData;
                    if (data == null) continue;
                    var all = data.AllData(true);
                    Console.WriteLine($"Output {item.Comp.Name} -> {item.Param.NickName} items: {all.Count()}");
                    foreach (var d in all)
                    {
                        if (d is GH_Brep gb && gb.Value != null)
                        {
                            Console.WriteLine("Found GH_Brep output with faces: " + gb.Value.Faces.Count);
                            if (gb.Value.Faces.Count > 0) return true;
                        }
                        else if (d is IGH_GeometricGoo gg)
                        {
                            var br = gg.ScriptVariable() as Brep;
                            if (br != null && br.Faces.Count > 0)
                                return true;
                        }
                    }
                }

                Console.WriteLine("No Brep outputs with faces found in free outputs");
                return false;
            }
        }
    }
}
