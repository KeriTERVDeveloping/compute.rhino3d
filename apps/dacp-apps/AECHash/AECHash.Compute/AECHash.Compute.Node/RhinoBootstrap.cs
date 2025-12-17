using System;
using System.Reflection;

namespace AECHash.Compute.Node
{
    // More complete Rhino initialization based on compute.geometry patterns
    public static class RhinoBootstrap
    {
        static IDisposable _core;

        // Plugin GUIDs from compute.geometry
        static readonly Guid RhinoCodePluginId = new Guid("c9cba87a-23ce-4f15-a918-97645c05cde7");
        static readonly Guid RhinoCommandsPluginId = new Guid("02bf604d-799c-4cc2-830e-8d72f21b14b7");

        public static void Initialize(bool loadGrasshopper = true)
        {
            Console.WriteLine("[RhinoBootstrap] Initializing RhinoInside resolver...");
            TryInitializeRhinoInsideResolver();

            try
            {
                Console.WriteLine("[RhinoBootstrap] Creating RhinoCore (headless)...");
                _core = new Rhino.Runtime.InProcess.RhinoCore(new string[] { "/nosplash" }, Rhino.Runtime.InProcess.WindowStyle.NoWindow);
                Console.WriteLine("[RhinoBootstrap] RhinoCore created");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to start Rhino runtime: " + ex.Message, ex);
            }

            // Ensure Rhino writes are captured to console while loading plugins
            try
            {
                Rhino.RhinoApp.SendWriteToConsole = true;
            }
            catch { }

            // Register exception handler to route to console
            try
            {
                Rhino.Runtime.HostUtils.OnExceptionReport += (source, ex) =>
                {
                    Console.WriteLine("[RhinoBootstrap][ERROR] Exception reported: " + ex?.ToString());
                };
            }
            catch { }

            // Load commands plugin
            try
            {
                Console.WriteLine("[RhinoBootstrap] Loading Rhino commands plugin...");
                if (Rhino.PlugIns.PlugIn.LoadPlugIn(RhinoCommandsPluginId))
                    Console.WriteLine("[RhinoBootstrap] Successfully loaded commands plugin");
                else
                    Console.WriteLine("[RhinoBootstrap] Error loading commands plugin");
            }
            catch (Exception ex)
            {
                Console.WriteLine("[RhinoBootstrap] Exception loading commands plugin: " + ex.Message);
            }

            // Load scripting plugin (RhinoCode) and configure
            try
            {
                Console.WriteLine("[RhinoBootstrap] Loading Rhino scripting plugin (RhinoCode)...");
                if (Rhino.PlugIns.PlugIn.LoadPlugIn(RhinoCodePluginId))
                {
                    Console.WriteLine("[RhinoBootstrap] Successfully loaded scripting plugin");
                    try
                    {
                        var obj = Rhino.RhinoApp.GetPlugInObject(RhinoCodePluginId);
                        if (obj != null)
                        {
                            dynamic dyn = obj;
                            try
                            {
                                dyn.SendReportsToConsole = true;
                                Console.WriteLine("[RhinoBootstrap] Configured scripting plugin to send reports to console");
                            }
                            catch { }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("[RhinoBootstrap] Error configuring scripting plugin: " + ex.Message);
                    }
                }
                else
                {
                    Console.WriteLine("[RhinoBootstrap] Error loading scripting plugin. Script components may fail.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[RhinoBootstrap] Exception loading scripting plugin: " + ex.Message);
            }

            // Optionally load Grasshopper headless
            if (loadGrasshopper)
            {
                try
                {
                    Console.WriteLine("[RhinoBootstrap] Attempting to load Grasshopper and run headless...");
                    var ghPluginObject = Rhino.RhinoApp.GetPlugInObject("Grasshopper");
                    if (ghPluginObject != null)
                    {
                        var runHeadless = ghPluginObject.GetType().GetMethod("RunHeadless");
                        if (runHeadless != null)
                        {
                            runHeadless.Invoke(ghPluginObject, null);
                            Console.WriteLine("[RhinoBootstrap] Invoked Grasshopper.RunHeadless() successfully");
                        }
                        else
                        {
                            Console.WriteLine("[RhinoBootstrap] Grasshopper plugin found but RunHeadless method not available");
                        }
                    }
                    else
                    {
                        Console.WriteLine("[RhinoBootstrap] Grasshopper plugin object not found (plugin may not be installed)");
                    }

                    // After loading, capture any collected command window lines
                    try
                    {
                        var lines = Rhino.RhinoApp.CapturedCommandWindowStrings(true);
                        if (lines != null && lines.Length > 0)
                        {
                            Console.WriteLine("[RhinoBootstrap] Captured Rhino console output during plugin load:");
                            foreach (var line in lines)
                                Console.WriteLine("  " + line.Trim());
                        }
                    }
                    catch { }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[RhinoBootstrap] Exception during Grasshopper headless load: " + ex.Message);
                }
            }
            else
            {
                Console.WriteLine("[RhinoBootstrap] Skipping Grasshopper load (disabled)");
            }

            // Load compute extension plugins if available
            try
            {
                var loadComputePlugins = typeof(Rhino.PlugIns.PlugIn).GetMethod("LoadComputeExtensionPlugins");
                if (loadComputePlugins != null)
                {
                    loadComputePlugins.Invoke(null, null);
                    Console.WriteLine("[RhinoBootstrap] LoadComputeExtensionPlugins invoked");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[RhinoBootstrap] Error invoking LoadComputeExtensionPlugins: " + ex.Message);
            }

        }

        private static void TryInitializeRhinoInsideResolver()
        {
            const string resolverTypeName = "RhinoInside.Resolver, RhinoInside";
            var resolverType = Type.GetType(resolverTypeName);
            if (resolverType == null)
            {
                Console.WriteLine("[RhinoBootstrap] RhinoInside.Resolver type not available; attempting PATH fallback.");

                // Fallback: try to locate Rhino install folder and add its System dir to PATH so native RhinoLibrary can be found.
                try
                {
                    string[] candidates = new string[] {
                        Environment.ExpandEnvironmentVariables("%ProgramFiles%\\Rhino 8\\System"),
                        Environment.ExpandEnvironmentVariables("%ProgramFiles(x86)%\\Rhino 8\\System"),
                        "C:\\Program Files\\Rhino 8\\System"
                    };
                    foreach (var cand in candidates)
                    {
                        if (System.IO.Directory.Exists(cand))
                        {
                            var oldPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
                            if (oldPath.IndexOf(cand, StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                Environment.SetEnvironmentVariable("PATH", cand + ";" + oldPath, EnvironmentVariableTarget.Process);
                                Console.WriteLine("[RhinoBootstrap] Added Rhino System dir to PATH: " + cand);
                            }

                            // Try to load RhinoCommon into the process to help assembly resolution
                            try
                            {
                                var rcPath = System.IO.Path.Combine(cand, "RhinoCommon.dll");
                                if (System.IO.File.Exists(rcPath))
                                {
                                    Assembly.LoadFrom(rcPath);
                                    Console.WriteLine("[RhinoBootstrap] Loaded RhinoCommon from: " + rcPath);
                                }
                            }
                            catch (Exception exLoad)
                            {
                                Console.WriteLine("[RhinoBootstrap] Failed to load RhinoCommon.dll from System dir: " + exLoad.Message);
                            }

                            // We modified PATH and attempted a load; return so caller will try creating RhinoCore again.
                            return;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[RhinoBootstrap] Exception while attempting PATH fallback: " + ex.Message);
                }

                Console.WriteLine("[RhinoBootstrap] RhinoInside.Resolver not found and no PATH fallback applied; skipping resolver initialization.");
                return;
            }

            var initializeMethod = resolverType.GetMethod("Initialize", BindingFlags.Public | BindingFlags.Static);
            if (initializeMethod == null)
            {
                Console.WriteLine("[RhinoBootstrap] RhinoInside.Resolver.Initialize() method not found; skipping initialization.");
                return;
            }

            var systemDirProperty = resolverType.GetProperty("RhinoSystemDirectory", BindingFlags.Public | BindingFlags.Static);
            try
            {
                initializeMethod.Invoke(null, null);
                var systemDir = systemDirProperty?.GetValue(null) as string;
                Console.WriteLine("[RhinoBootstrap] RhinoInside resolver initialized. System dir: " + (systemDir ?? "unknown"));
            }
            catch (TargetInvocationException ex)
            {
                throw new InvalidOperationException("Failed to initialize RhinoInside.Resolver: " + (ex.InnerException?.Message ?? ex.Message), ex.InnerException ?? ex);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to initialize RhinoInside.Resolver: " + ex.Message, ex);
            }
        }

        public static void Shutdown()
        {
            try
            {
                Console.WriteLine("[RhinoBootstrap] Disposing RhinoCore...");
                _core?.Dispose();
                _core = null;
                Console.WriteLine("[RhinoBootstrap] RhinoCore disposed");
            }
            catch (Exception ex)
            {
                Console.WriteLine("[RhinoBootstrap] Exception during shutdown: " + ex.Message);
            }
        }
    }
}
