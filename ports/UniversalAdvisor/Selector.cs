using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using Godot;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Runs;

namespace AdvisorLink.UniversalAdvisor;

// Only this assembly is named SpireAdvisor.Selector. The game finds it by its
// file name (SpireAdvisor.dll). AdvisorLink and other mods still resolve the
// original assembly named SpireAdvisor in the game's own load context.
[ModInitializer("Init")]
public static class Selector
{
    private const string StableGame = "a5742661-f95f-4ba1-8b21-18dedf86422b";
    private const string BetaGame = "6672e056-6803-48b0-bd60-8036a84e7fbd";
    private const string StableAdvisor = "3faed1d8-6fac-41cc-9ed6-8942fc61cb3f";
    private const string BetaAdvisor = "e1f9fdf2-a346-483a-8429-2476f90b1172";
    private static bool initialized;

    public static void Init()
    {
        if (initialized) return;
        var game = typeof(RunManager).Assembly.ManifestModule.ModuleVersionId.ToString();
        var (label, relative, expected) = game switch
        {
            StableGame => ("Stable 0.111.1", Path.Combine("Stable", "SpireAdvisor.Stable.dll"), StableAdvisor),
            BetaGame => ("Beta 0.115.0", "SpireAdvisor.Beta.dll", BetaAdvisor),
            _ => throw new NotSupportedException($"[SpireAdvisor] Unsupported game build {game}. Expected Windows v0.111.1 or v0.115.0.")
        };
        if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "SpireAdvisor"))
            throw new InvalidOperationException("[SpireAdvisor] Another advisor has already loaded. Enable only one copy.");

        var self = typeof(Selector).Assembly;
        var directory = Path.GetDirectoryName(self.Location)!;
        string path = Path.Combine(directory, relative);
        // A wrong build must never occupy the shared assembly name. Read its
        // identity from disk before asking the runtime to load any of its types.
        using (var pe = new PEReader(File.OpenRead(path)))
        {
            var md = pe.GetMetadataReader();
            if (md.GetString(md.GetAssemblyDefinition().Name) != "SpireAdvisor" ||
                md.GetGuid(md.GetModuleDefinition().Mvid).ToString() != expected)
                throw new InvalidDataException($"[SpireAdvisor] Incorrect {label} adapter. Reinstall the complete universal package.");
        }
        var context = AssemblyLoadContext.GetLoadContext(self)!;
        var advisor = context.LoadFromAssemblyPath(path);
        if (advisor.ManifestModule.ModuleVersionId.ToString() != expected)
            throw new InvalidDataException($"[SpireAdvisor] Another copy resolved instead of {label}.");
        ModManager.AssociateAssemblyWithMod("SpireAdvisor", advisor);
        var init = advisor.GetType("SpireAdvisor.Entry", throwOnError: true)!
            .GetMethod("Init", BindingFlags.Static | BindingFlags.Public, Type.EmptyTypes)!
            .CreateDelegate<Action>();
        initialized = true;
        GD.Print($"[SpireAdvisor] Selected / {label} / {relative}");
        init();
    }
}
