using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Godot;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Runs;

[assembly: AssemblyTitle("AdvisorLink")]
[assembly: AssemblyCompany("baiye24")]
[assembly: AssemblyVersion("1.2.10.0")]
[assembly: AssemblyFileVersion("1.2.10.0")]

namespace AdvisorLink;

// Both game versions scan the types in the manifest's main assembly. Keep references
// to incompatible game and advisor APIs in the two separately compiled adapters.
[ModInitializer("Init")]
public static class Entry {
    const string StableGame = "a5742661-f95f-4ba1-8b21-18dedf86422b";
    const string BetaGame = "6672e056-6803-48b0-bd60-8036a84e7fbd";
    const string StableAdvisor = "3faed1d8-6fac-41cc-9ed6-8942fc61cb3f";
    const string BetaAdvisor = "e1f9fdf2-a346-483a-8429-2476f90b1172";
    const string Ink = "d842da4a-4c9e-4940-899f-3375e2cb2e07";

    static void Require(string name, string id, string expected) {
        var matches = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && a.GetName().Name == name).ToArray();
        if (matches.Length != 1 || matches[0].ManifestModule.ModuleVersionId.ToString() != id)
            throw new NotSupportedException("Expected one enabled copy of " + expected);
    }

    public static void Init() {
        try {
            string game = typeof(RunManager).Assembly.ManifestModule.ModuleVersionId.ToString();
            bool stable = game switch {
                StableGame => true,
                BetaGame => false,
                _ => throw new NotSupportedException("Unsupported STS2 build " + game +
                    ". Use Windows v0.111.1 or v0.115.0 with the matching advisor.")
            };
            Require("SpireAdvisor", stable ? StableAdvisor : BetaAdvisor,
                stable ? "SpireAdvisor 1.9.0 Stable for v0.111.1 from the AdvisorLink release"
                       : "original SpireAdvisor 1.9.0 for v0.115.0");
            Require("XiaoSpireHint", Ink, "Ink Spark 0.1.46");
            var main = typeof(Entry).Assembly;
            string adapter = stable ? "AdvisorLink.Stable" : "AdvisorLink.Beta";
            string path = Path.Combine(Path.GetDirectoryName(main.Location), adapter + ".dll");
            var name = AssemblyName.GetAssemblyName(path);
            if (name.Name != adapter || name.Version != main.GetName().Version)
                throw new InvalidDataException("Reinstall all AdvisorLink files together. Wrong adapter: " + path);
            var context = AssemblyLoadContext.GetLoadContext(main);
            var assembly = context.LoadFromAssemblyPath(path);
            var entry = assembly.GetType("AdvisorLink.Bridge", true).GetMethod("Init",
                BindingFlags.Static | BindingFlags.Public);
            entry.CreateDelegate<Action>()();
        } catch (Exception e) {
            GD.PrintErr("[AdvisorLink] Integration disabled: " + e);
        }
    }
}
