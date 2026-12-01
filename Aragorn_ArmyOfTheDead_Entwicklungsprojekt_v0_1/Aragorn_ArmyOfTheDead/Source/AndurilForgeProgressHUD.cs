using RimWorld;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // Compact native map label, not a window or a world-shader material.
    // Zoom changes layout density, never the saved work or wave counters.
    public sealed class AndurilForgeProgressHUD : MapComponent
    {
        public AndurilForgeProgressHUD(Map map) : base(map) { }

        public override void MapComponentOnGUI()
        {
            if (Find.CurrentMap != map) return;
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
                // Projected size of a map cell decreases as the player zooms out.
                // Keep native readable text; remove words and reduce the panel,
                // rather than scaling the whole GUI or enlarging the map overlay.
                float cellSize = Find.CameraDriver.CellSizePixels;
                float zoom = Mathf.InverseLerp(10f, 40f, cellSize);
                float pad = Mathf.Lerp(3f, 5f, zoom);
                float gap = 2f;
                float barHeight = Mathf.Lerp(4f, 6f, zoom);
                string compact = forge.ForgeHudLabel(false);
                string label = cellSize >= 30f ? forge.ForgeHudLabel(true) : compact;
                float maxWidth = Mathf.Min(180f, UI.screenWidth - 2f * pad);
                if (Text.CalcSize(label).x + 2f + 2f * pad > maxWidth) label = compact;
                float textWidth = Text.CalcSize(label).x + 2f;
                if (textWidth + 2f * pad > maxWidth) return;
                float width = Mathf.Min(maxWidth, Mathf.Max(Mathf.Lerp(76f, 156f, zoom),
                    textWidth + 2f * pad));
                float contentWidth = width - 2f * pad;
                float labelHeight = AragornUITheme.LabelHeight(label, contentWidth, 20f);
                float height = 2f * pad + labelHeight + gap + barHeight;
                if (height > UI.screenHeight - 2f * pad) return;
                float x = Mathf.Clamp(point.x - width / 2f, pad, UI.screenWidth - pad - width);
                float y = Mathf.Clamp(point.y - height, pad, UI.screenHeight - pad - height);
                Rect outer = AragornUITheme.PixelRect(new Rect(x, y, width, height));
                AragornUITheme.Panel(outer, AragornUITheme.Background);
                AragornUITheme.DrawLabel(new Rect(outer.x + pad, outer.y + pad, contentWidth, labelHeight),
                    AragornNotificationUI.Accent(label, AragornNotificationUI.Gold));
                AragornUITheme.Progress(new Rect(outer.x + pad, outer.y + pad + labelHeight + gap,
                    contentWidth, barHeight), forge.ForgeProgressFraction);
                TooltipHandler.TipRegion(outer, forge.ForgeProgressLabel);
            }
            finally
            {
                Text.Font = previousFont;
                Text.WordWrap = previousWrap;
            }
        }
    }
}
