using CardboardXR.Demos;
using CardboardXR.Demos.Duell;
using UnityEngine;

namespace ProjectBootstrap
{
    // Elementduell: its app library entry and its starter scene (see DemoSetup). The build adds the
    // entry and makes the scene once, then never overwrites either.
    class DuellSetup : DemoSetup
    {
        public override string Name => "Duell";

        public override DemoCatalog.Entry Entry => new()
        {
            Id = "duell",
            Title = "Elementduell",
            Description = "Feuer und Erde, eins gegen eins in deinem Zimmer. Schnipsen entzündet Feuer, Stampfen hebt Felsen, offene Hand baut eine Wand. Weich mit dem Körper aus.",
            Tagline = "Bändige Feuer und Erde",
            Icon = "bolt",
            Tint = new Color(0.95f, 0.35f, 0.10f),
            Requirements = new DemoRequirements { SixDof = Need.On, Passthrough = Need.On, Hands = Need.On },
        };

        public override void BuildScene(string folder)
        {
            new GameObject("Duell Demo").AddComponent<DuellDemo>();

            // What the demo shows in VR, which passthrough hides: a dark floor with a faint grid every
            // half meter, for a sense of space and scale.
            var environment = DemoAssets.Environment();
            var grid = StereoBuilder.SaveAsset(DemoAssets.CreateGridTexture(), $"{folder}/Grid.asset");
            const float floorSize = 30f;
            DemoAssets.Floor(environment.transform,
                StereoBuilder.CreateMaterial("Duell Floor", DemoAssets.Unlit, Color.white, grid, floorSize / 0.5f, folder), floorSize);
        }
    }
}
