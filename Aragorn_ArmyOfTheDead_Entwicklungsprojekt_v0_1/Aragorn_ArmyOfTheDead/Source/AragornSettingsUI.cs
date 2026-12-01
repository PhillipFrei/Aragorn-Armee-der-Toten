using RimWorld;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // A single responsive scroll page. Only the six pre-existing settings are
    // edited. The measuring pass never writes settings or invokes game actions.
    internal sealed class AragornSettingsUI
    {
        private Vector2 scroll;
        private const float Pad = 14f;
        private float width, y;
        private bool paint;
        private static string T(string key) => AragornText.T(key);
        private static string ColorText(string s, string color) => AragornUITheme.Accent(s, color);
        private static string Mult(float value, string format) => "×" + value.ToString(format);
        private static string Hours(float value) => value.ToString("0") + " h";
        private static string Number(float value) => value.ToString("0");

        internal void Draw(Rect rect, AragornSettings config)
        {
            GameFont oldFont = Text.Font;
            bool oldWrap = Text.WordWrap;
            try
            {
                Text.Font = GameFont.Small;
                Text.WordWrap = true;
                Widgets.DrawBoxSolidWithOutline(rect, AragornUITheme.Background, AragornUITheme.Border, 1);
                Rect view = rect.ContractedBy(2f);
                width = Mathf.Max(60f, view.width - 18f);
                paint = false;
                y = 0;
                Layout(config);
                float height = Mathf.Max(view.height - 1f, y + Pad);
                scroll.y = Mathf.Clamp(scroll.y, 0f, Mathf.Max(0f, height - view.height));
                Widgets.BeginScrollView(view, ref scroll, new Rect(0, 0, width, height));
                try
                {
                    paint = true;
                    y = 0;
                    Layout(config);
                }
                finally { Widgets.EndScrollView(); }
            }
            finally
            {
                Text.Font = oldFont;
                Text.WordWrap = oldWrap;
            }
        }

        private float ContentWidth => Mathf.Max(30f, width - 2f * Pad);
        private void Label(Rect rect, string text)
        {
            if (paint) AragornUITheme.DrawLabel(rect, text);
        }
        private void Paragraph(string text, string color, float gap = 8f)
        {
            float h = Mathf.Max(22f, Text.CalcHeight(text, ContentWidth) + 2f);
            Label(new Rect(Pad, y, ContentWidth, h), ColorText(text, color));
            y += h + gap;
        }
        private void Header()
        {
            string title = T("AR_Settings_Header");
            string subtitle = T("AR_Settings_Subtitle");
            Text.Font = GameFont.Medium;
            float titleHeight = Mathf.Max(30f, Text.CalcHeight(title, ContentWidth - 8f) + 2f);
            Text.Font = GameFont.Small;
            float subHeight = Mathf.Max(24f, Text.CalcHeight(subtitle, ContentWidth - 8f) + 2f);
            float h = 16f + titleHeight + subHeight + 8f;
            if (paint) Widgets.DrawBoxSolidWithOutline(new Rect(6f, y + 6f, width - 12f, h),
                AragornUITheme.Header, AragornUITheme.Border, 1);
            y += 14f;
            Text.Font = GameFont.Medium;
            Label(new Rect(Pad + 4f, y, ContentWidth - 8f, titleHeight),
                ColorText(title, AragornUITheme.GoldHex));
            y += titleHeight;
            Text.Font = GameFont.Small;
            Label(new Rect(Pad + 4f, y, ContentWidth - 8f, subHeight),
                ColorText(subtitle, AragornUITheme.SpiritHex));
            y += subHeight + 20f;
        }
        private void Section(string key, string iconName, bool first = false)
        {
            if (!first)
            {
                if (paint) Widgets.DrawLineHorizontal(Pad, y + 3f, ContentWidth, AragornUITheme.Border);
                y += 16f;
            }
            string title = T(key);
            Text.Font = GameFont.Medium;
            float h = Mathf.Max(38f, Text.CalcHeight(title, Mathf.Max(20f, ContentWidth - 40f)) + 6f);
            if (paint)
            {
                var icon = ContentFinder<Texture2D>.Get("Aragorn/Gizmos/" + iconName, false);
                if (icon != null) Widgets.DrawTextureFitted(new Rect(Pad, y, 30f, 30f), icon, 1f);
                Label(new Rect(Pad + 40f, y + 3f, ContentWidth - 40f, h),
                    ColorText(title, AragornUITheme.GoldHex));
            }
            Text.Font = GameFont.Small;
            y += h + 10f;
        }

        private float Slider(string labelKey, string helpKey, float value, float min,
            float max, float step, System.Func<float, string> format)
        {
            Text.Font = GameFont.Medium;
            // Reserve width using both ends so the label does not reflow
            // when the displayed value changes during dragging.
            string current = format(value);
            string left = format(min), right = format(max);
            float vw = Mathf.Max(Text.CalcSize(current).x,
                Mathf.Max(Text.CalcSize(left).x, Text.CalcSize(right).x)) + 10f;
            vw = Mathf.Min(ContentWidth, Mathf.Max(60f, vw));
            string label = T(labelKey);
            float lw = ContentWidth - vw - 8f;
            if (lw < 90f)
            {
                Paragraph(label, AragornUITheme.LightHex, 0f);
                Label(new Rect(Pad + ContentWidth - vw, y, vw, 32f), ColorText(current, AragornUITheme.SpiritHex));
                y += 34f;
            }
            else
            {
                float h = Mathf.Max(32f, Text.CalcHeight(label, lw) + 4f);
                Label(new Rect(Pad, y, lw, h), ColorText(label, AragornUITheme.LightHex));
                Label(new Rect(Pad + ContentWidth - vw, y, vw, h), ColorText(current, AragornUITheme.SpiritHex));
                y += h + 3f;
            }

            Text.Font = GameFont.Small;
            Rect sliderRect = AragornUITheme.PixelRect(new Rect(Pad, y, ContentWidth, 28f));
            float result = value;
            if (paint)
            {
                // One native draw and input path; no second track or thumb
                // painted over the vanilla control at fractional UI scales.
                float raw = Widgets.HorizontalSlider(sliderRect, value, min, max, true);
                result = Mathf.Clamp(min + Mathf.Round((raw - min) / step) * step, min, max);
            }
            y += 30f;
            Label(new Rect(Pad, y, ContentWidth / 2f, 24f), ColorText(left, AragornUITheme.MutedHex));
            float rw = Mathf.Min(ContentWidth / 2f, Text.CalcSize(right).x + 4f);
            Label(new Rect(Pad + ContentWidth - rw, y, rw, 24f), ColorText(right, AragornUITheme.MutedHex));
            y += 24f;
            Paragraph(T(helpKey), AragornUITheme.LightHex, 18f);
            return result;
        }

        private void Armor(AragornSettings config)
        {
            bool before = config.questArmorEnabled;
            string label = T("AR_Settings_NameArmor");
            Text.Font = GameFont.Medium;
            float h = Mathf.Max(34f, Text.CalcHeight(label, Mathf.Max(20f, ContentWidth - 32f)) + 4f);
            if (paint)
            {
                var ls = new Listing_Standard();
                ls.Begin(new Rect(Pad, y, ContentWidth, h));
                ls.CheckboxLabeled(ColorText(label, AragornUITheme.LightHex), ref config.questArmorEnabled);
                ls.End();
                if (before != config.questArmorEnabled)
                    GhostDefinitions.RefreshQuestArmorOnLoadedMaps();
            }
            Text.Font = GameFont.Small;
            y += h + 4f;
            string enabled = AragornText.F("AR_Settings_ArmorOn", AragornSettings.FixedGhostArmorPercent.ToString("0"));
            string disabled = T("AR_Settings_ArmorOff");
            float stateHeight = Mathf.Max(24f, Mathf.Max(Text.CalcHeight(enabled, ContentWidth),
                Text.CalcHeight(disabled, ContentWidth)) + 2f);
            Label(new Rect(Pad, y, ContentWidth, stateHeight),
                ColorText(config.questArmorEnabled ? enabled : disabled,
                    config.questArmorEnabled ? AragornUITheme.SpiritHex : AragornUITheme.MutedHex));
            y += stateHeight + 3f;
            Paragraph(T("AR_Settings_ArmorFullHelp"), AragornUITheme.LightHex, 18f);
        }

        private bool DevButton(string key)
        {
            string title = T(key);
            float height = Mathf.Max(36f, Text.CalcHeight(title, ContentWidth - 12f) + 12f);
            bool clicked = paint && AragornUITheme.Button(new Rect(Pad, y, ContentWidth, height), title, true);
            y += height + 8f;
            return clicked;
        }

        private void NotificationCheckbox(string key, string help, ref bool enabled)
        {
            string title = T(key);
            float h = Mathf.Max(30f, Text.CalcHeight(title, Mathf.Max(20f, ContentWidth - 32f)) + 6f);
            if (paint)
            {
                var ls = new Listing_Standard();
                ls.Begin(new Rect(Pad, y, ContentWidth, h));
                ls.CheckboxLabeled(title, ref enabled);
                ls.End();
            }
            y += h + 4f;
            Paragraph(T(help), AragornUITheme.LightHex, 16f);
        }

        private void Layout(AragornSettings c)
        {
            Header();
            Section("AR_Settings_SectionQuests", "GhostTrial", true);
            float danger = Slider("AR_Settings_NameDanger", "AR_Settings_HelpDanger", c.questDangerMultiplier,
                .5f, 5f, .25f, v => Mult(v, "0.00"));
            if (paint) c.questDangerMultiplier = danger;

            Section("AR_Settings_SectionSpirits", "SummonGhosts");
            float duration = Slider("AR_Settings_NameDuration", "AR_Settings_HelpDuration", c.summonHours,
                6f, 13f, 1f, Hours);
            if (paint) c.summonHours = Mathf.RoundToInt(duration);
            Armor(c);
            float king = Slider("AR_Settings_NameKing", "AR_Settings_HelpKing", c.kingBuff,
                1.5f, 3f, .5f, v => Mult(v, "0.0"));
            if (paint) c.kingBuff = king;

            Section("AR_Settings_SectionAbilities", "KingsLightning");
            float emp = Slider("AR_Settings_NameEmp", "AR_Settings_HelpEmp", c.empDamage,
                0f, 300f, 10f, Number);
            if (paint) c.empDamage = emp;
            float lightning = Slider("AR_Settings_NameLightning", "AR_Settings_HelpLightning", c.kingLightningDamage,
                5f, 100f, 5f, Number);
            if (paint) c.kingLightningDamage = lightning;

            Section("AR_Settings_SectionNotifications", "GhostTrial");
            NotificationCheckbox("AR_Settings_NotifyOffers", "AR_Settings_NotifyOffersHelp", ref c.notifyOffers);
            NotificationCheckbox("AR_Settings_NotifyProgress", "AR_Settings_NotifyProgressHelp", ref c.notifyProgress);
            if (Prefs.DevMode)
            {
                Section("AR_Settings_SectionDev", "DevComplete");
                var rescue = Current.Game?.GetComponent<AragornRescueGame>();
                if (DevButton("AR_Settings_OfferRescue"))
                    AragornNotificationUI.Message(rescue == null
                        ? T("AR_Settings_NoQuestComponent")
                        : rescue.ForceOfferQuest(), MessageTypeDefOf.NeutralEvent);
                var forge = Current.Game?.GetComponent<AragornForgeGame>();
                if (forge != null && forge.Completed && DevButton("AR_Settings_RetryForge"))
                    AragornNotificationUI.Message(forge.RestartForTesting(), MessageTypeDefOf.NeutralEvent);
            }
        }
    }
}
