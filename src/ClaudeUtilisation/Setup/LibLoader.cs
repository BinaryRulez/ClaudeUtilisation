using System;
using System.IO;
using System.Linq;
using System.Reflection;
using ClaudeUtilisation.Core;

namespace ClaudeUtilisation.Setup
{
    /// <summary>
    /// The WebView2 SDK DLLs are embedded in the exe (single-file distribution). They are extracted
    /// next to the installed exe (lib\) and loaded from there on demand.
    /// </summary>
    internal static class LibLoader
    {
        private const string ResourcePrefix = "lib.";
        private static readonly string[] ManagedLibs =
        {
            "Microsoft.Web.WebView2.Core.dll",
            "Microsoft.Web.WebView2.WinForms.dll",
        };
        public const string NativeLoader = "WebView2Loader.dll";

        private static readonly object Gate = new object();
        private static bool _extracted;

        /// <summary>Folder the libraries are extracted to (overridable for the self-test).</summary>
        public static string Directory { get; set; } = AppInfo.LibDir;

        public static void Register()
        {
            AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
        }

        private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
        {
            string file = new AssemblyName(args.Name).Name + ".dll";
            if (!ManagedLibs.Contains(file, StringComparer.OrdinalIgnoreCase)) return null;
            EnsureExtracted();
            return Assembly.LoadFrom(Path.Combine(Directory, file));
        }

        public static string ProcessArchitectureFolder
        {
            get
            {
                // PROCESSOR_ARCHITECTURE describes the current process (x86 under WOW64, AMD64 under x64 emulation).
                string arch = Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") ?? "";
                if (arch.Equals("ARM64", StringComparison.OrdinalIgnoreCase)) return "win-arm64";
                if (!Environment.Is64BitProcess) return "win-x86";
                return "win-x64";
            }
        }

        /// <summary>Extracts the embedded libraries if they are missing or belong to another app version.</summary>
        public static void EnsureExtracted()
        {
            lock (Gate)
            {
                if (_extracted) return;
                System.IO.Directory.CreateDirectory(Directory);
                string marker = Path.Combine(Directory, "version.txt");
                string stamp = AppInfo.VersionString + " " + ProcessArchitectureFolder;
                bool upToDate = File.Exists(marker) && File.ReadAllText(marker).Trim() == stamp
                                && ManagedLibs.Concat(new[] { NativeLoader }).All(f => File.Exists(Path.Combine(Directory, f)));
                if (!upToDate)
                {
                    foreach (var lib in ManagedLibs) ExtractResource(ResourcePrefix + lib, lib);
                    ExtractResource(ResourcePrefix + ProcessArchitectureFolder + "." + NativeLoader, NativeLoader);
                    File.WriteAllText(marker, stamp);
                }
                _extracted = true;
            }
        }

        private static void ExtractResource(string resourceName, string fileName)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null) throw new InvalidOperationException("Missing embedded resource " + resourceName);
                string target = Path.Combine(Directory, fileName);
                string tmp = target + ".tmp";
                using (var f = File.Create(tmp)) s.CopyTo(f);
                try
                {
                    if (File.Exists(target)) File.Delete(target);
                    File.Move(tmp, target);
                }
                catch (IOException ex)
                {
                    // Locked by a still-running instance: the existing copy is used.
                    Log.Error("Could not replace " + fileName, ex);
                    File.Delete(tmp);
                    if (!File.Exists(target)) throw;
                }
            }
        }
    }
}
