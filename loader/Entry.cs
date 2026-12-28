extern alias BetaAdapter;

using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Runs;

namespace AdvisorLink;

// v0.111.1 runs the built-in bridge. v0.115.0 loads the extra_dlls declared
// in AdvisorLink.json before it calls the main assembly's initializer.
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

    // Keep the beta reference out of the method JIT-compiled on stable.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void InitBeta() => BetaAdapter::AdvisorLink.Bridge.Init();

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
            if (stable) {
                Bridge.Init();
                return;
            }
            var beta = AppDomain.CurrentDomain.GetAssemblies()
                .SingleOrDefault(a => !a.IsDynamic && a.GetName().Name == "AdvisorLink.Beta");
            if (beta == null || beta.GetName().Version != typeof(Entry).Assembly.GetName().Version)
                throw new NotSupportedException("Expected the game to preload the matching AdvisorLink.Beta.dll. Reinstall the complete AdvisorLink folder.");
            InitBeta();
        } catch (Exception e) {
            GD.PrintErr("[AdvisorLink] Integration disabled: " + e);
        }
    }
}
