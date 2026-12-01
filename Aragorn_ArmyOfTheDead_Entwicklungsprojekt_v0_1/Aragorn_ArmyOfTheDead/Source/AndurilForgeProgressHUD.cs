using RimWorld;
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
            if (Find.CurrentMap != map) return;
            AragornForgeGame forge = Current.Game?.GetComponent<AragornForgeGame>();
            if (forge == null || !forge.ShowForgeProgress(map)) return;
            Thing bench = forge.ForgeBuilding;
            if (bench == null || !bench.Spawned || bench.Position.Fogged(map)) return;
            Vector2 point = GenMapUI.LabelDrawPosFor(bench, 1.1f);
            if (point.x < 0f || point.x > UI.screenWidth || point.y < 0f || point.y > UI.screenHeight) return;
            var previousFont = Text.Font;
            bool previousWrap = Text.WordWrap;
            TextAnchor previousAnchor = Text.Anchor;
            try
            {
                Text.Font = GameFont.Medium;
                Text.WordWrap = true;
                Text.Anchor = TextAnchor.UpperLeft;
                float pad = AragornUITheme.Inset;
                float gap = AragornUITheme.RowGap;
                string label = AragornNotificationUI.Accent(forge.ForgeProgressLabel, AragornNotificationUI.Gold);
                float maxWidth = Mathf.Min(460f, UI.screenWidth - 2f * pad);
                if (maxWidth < 100f) return;
                float width = Mathf.Min(maxWidth, Mathf.Max(180f, Text.CalcSize(label).x + 2f * pad));
                float contentWidth = width - 2f * pad;
                float labelHeight = AragornUITheme.LabelHeight(label, contentWidth, 30f);
                float height = 2f * pad + labelHeight + gap + AragornUITheme.ProgressHeight;
                if (height > UI.screenHeight - 2f * pad) return;
                float x = Mathf.Clamp(point.x - width / 2f, pad, UI.screenWidth - pad - width);
                float y = Mathf.Clamp(point.y - height, pad, UI.screenHeight - pad - height);
                Rect outer = AragornUITheme.PixelRect(new Rect(x, y, width, height));
                AragornUITheme.Panel(outer, AragornUITheme.Background);
                AragornUITheme.DrawLabel(new Rect(outer.x + pad, outer.y + pad, contentWidth, labelHeight), label);
                AragornUITheme.Progress(new Rect(outer.x + pad, outer.y + pad + labelHeight + gap,
                    contentWidth, AragornUITheme.ProgressHeight), forge.ForgeProgressFraction);
            }
            finally
            {
                Text.Font = previousFont;
                Text.WordWrap = previousWrap;
                Text.Anchor = previousAnchor;
            }
        }
    }
}
