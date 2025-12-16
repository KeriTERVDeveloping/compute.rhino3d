using System;
using System.IO;
using System.Reflection;

namespace AECHash.Compute.Node
{
    /// Assembly resolver for net48 compatibility
    /// Registers AppDomain.AssemblyResolve to handle Rhino/GH DLLs
    public static class AssemblyResolution
    {
        // Static constructor runs early during assembly load
        static AssemblyResolution()
        {
            System.Diagnostics.Trace.WriteLine("AssemblyResolution static constructor called");
            Console.WriteLine("[DEBUG] AssemblyResolution static constructor called");
            RegisterResolver();
        }

        // Call this to ensure static constructor has run
        public static void EnsureInitialized()
        {
            Console.WriteLine("[DEBUG] EnsureInitialized called");
            // Just accessing this type ensures static constructor ran
        }

        private static void RegisterResolver()
        {
            Console.WriteLine("[DEBUG] RegisterResolver called");
            string rhinoSystemDir = @"C:\Program Files\Rhino 8\System";
            string grasshopperDir = @"C:\Program Files\Rhino 8\Plug-ins\Grasshopper";

            AppDomain.CurrentDomain.AssemblyResolve += (sender, resolveArgs) =>
            {
                Console.WriteLine("[RESOLVE] Attempting to resolve: " + resolveArgs.Name);
                string assemblyName = new AssemblyName(resolveArgs.Name).Name;

                // Try Rhino System directory first
                string systemPath = Path.Combine(rhinoSystemDir, assemblyName + ".dll");
                if (File.Exists(systemPath))
                {
                    try
                    {
                        return Assembly.LoadFrom(systemPath);
                    }
                    catch (Exception)
                    {
                        // Silently fail - let other resolution mechanisms try
                    }
                }

                // Try Grasshopper directory
                string ghPath = Path.Combine(grasshopperDir, assemblyName + ".dll");
                if (File.Exists(ghPath))
                {
                    try
                    {
                        return Assembly.LoadFrom(ghPath);
                    }
                    catch (Exception)
                    {
                        // Silently fail
                    }
                }

                return null;
            };
        }
    }
}
