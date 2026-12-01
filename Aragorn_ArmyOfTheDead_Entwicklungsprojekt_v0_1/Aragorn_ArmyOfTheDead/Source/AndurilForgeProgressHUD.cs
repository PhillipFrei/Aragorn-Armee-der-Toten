using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // A native IMGUI bar attached to the forge's projected map position.
    // No world material or shader; read the actual saved work fraction every draw.
    public sealed class AndurilForgeProgressHUD : MapComponent
    {
        public AndurilForgeProgressHUD(Map map) : base(map) { }

        public override void MapComponentOnGUI()
        {
            if (Find.CurrentMap != map || WorldRendererUtility.WorldRenderedNow) return;
            AragornForgeGame forge = Current.Game?.GetComponent<AragornForgeGame>();
            if (forge == null || !forge.ShowForgeProgress(map)) return;
            Thing bench = forge.ForgeBuilding;
            if (bench == null || !bench.Spawned || bench.Position.Fogged(map)) return;
            Vector2 point = GenMapUI.LabelDrawPosFor(bench, 1.1f);
            if (point.x < 0f || point.x > UI.screenWidth || point.y < 0f || point.y > UI.screenHeight) return;
            var previousFont = Text.Font;
            bool previousWrap = Text.WordWrap;
            try
            {
                Text.Font = GameFont.Small;
                Text.WordWrap = false;
                string label = forge.ForgeProgressLabel;
                float width = Mathf.Max(160f, Text.CalcSize(label).x + 16f);
                Rect outer = AragornUITheme.PixelRect(new Rect(point.x - width / 2f, point.y - 42f, width, 42f));
                Widgets.DrawBoxSolidWithOutline(outer, AragornUITheme.Background, AragornUITheme.Border, 1);
                AragornUITheme.DrawLabel(new Rect(outer.x + 8f, outer.y + 2f, outer.width - 16f, 24f),
                    AragornNotificationUI.Accent(label, AragornNotificationUI.Gold));
                AragornUITheme.Progress(new Rect(outer.x + 8f, outer.y + 27f, outer.width - 16f, 9f),
                    forge.ForgeProgressFraction);
            }
            finally { Text.Font = previousFont; Text.WordWrap = previousWrap; }
        }
    }
}
