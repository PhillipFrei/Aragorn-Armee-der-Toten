using RimWorld;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // Chronicle gold-and-dark progress bar floating above the vanilla forge.
    // Using world rendering avoids UI toolkit dependencies and zoom interference.
    public sealed class AndurilForgeProgressHUD : MapComponent
    {
        private static readonly Material FillMaterial =
            SolidColorMaterials.SimpleSolidColorMaterial(AragornUITheme.Gold);
        private static readonly Material EmptyMaterial =
            SolidColorMaterials.SimpleSolidColorMaterial(AragornUITheme.Background);

        public AndurilForgeProgressHUD(Map map) : base(map) { }

        public override void MapComponentDraw()
        {
            AragornForgeGame forge = Current.Game?.GetComponent<AragornForgeGame>();
            if (forge == null || !forge.ShowForgeProgress(map)) return;
            if (Find.CurrentMap != map) return;
            Thing bench = forge.ForgeBuilding;
            if (bench == null || !bench.Spawned) return;
            GenDraw.DrawFillableBar(new GenDraw.FillableBarRequest {
                center = bench.DrawPos + new Vector3(0f, 0.5f, 1.1f),
                size = new Vector2(2.9f, .28f),
                fillPercent = forge.ForgeProgressFraction,
                filledMat = FillMaterial,
                unfilledMat = EmptyMaterial,
                margin = .12f,
                rotation = Rot4.North
            });
        }
    }
}
