using RimWorld;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // A single responsive scroll page for the eight existing options.
    // The measuring pass never writes settings or invokes game actions.
    internal sealed class AragornSettingsUI
    {
        private Vector2 scroll;
        private const float Pad = AragornUITheme.Inset;
        private const float RowGap = AragornUITheme.RowGap;
        private const float ParagraphGap = AragornUITheme.ParagraphGap;
        private const float SectionGap = AragornUITheme.SectionGap;
        private const float ButtonGap = AragornUITheme.ButtonGap;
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
                AragornUITheme.Panel(rect, AragornUITheme.Background);
                Rect view = AragornUITheme.PixelRect(rect.ContractedBy(2f));
                if (view.width < 80f || view.height < 30f) return;
                width = view.width - 18f; // fixed scrollbar reserve, no horizontal scroll
                paint = false;
                y = 0;
                Layout(config);
                float height = Mathf.Max(view.height - 1f, y + Pad);
                scroll.x = 0f;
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
        private void Paragraph(string text, string color, float gap = ParagraphGap)
        {
            Text.Font = GameFont.Small;
            string styled = ColorText(text, color);
            float h = AragornUITheme.LabelHeight(styled, ContentWidth, 22f);
            Label(new Rect(Pad, y, ContentWidth, h), styled);
            y += h + gap;
        }

        private void Header()
        {
            string title = ColorText(T("AR_Settings_Header"), AragornUITheme.GoldHex);
            string subtitle = ColorText(T("AR_Settings_Subtitle"), AragornUITheme.SpiritHex);
            float textWidth = Mathf.Max(1f, ContentWidth - 2f * RowGap);
            Text.Font = GameFont.Medium;
            float titleHeight = AragornUITheme.LabelHeight(title, textWidth, 30f);
            Text.Font = GameFont.Small;
            float subHeight = AragornUITheme.LabelHeight(subtitle, textWidth, 22f);
            float h = Pad + titleHeight + RowGap + subHeight + Pad;
            if (paint) AragornUITheme.Panel(new Rect(Pad, y + Pad, ContentWidth, h),
                AragornUITheme.Header);
            y += 2f * Pad;
            Text.Font = GameFont.Medium;
            Label(new Rect(Pad + RowGap, y, textWidth, titleHeight), title);
            y += titleHeight + RowGap;
            Text.Font = GameFont.Small;
            Label(new Rect(Pad + RowGap, y, textWidth, subHeight), subtitle);
            y += subHeight + Pad;
        }

        private void Section(string key, string iconName, bool first = false)
        {
            // Gap is shared by all sections, not dependent on language or icon.
            if (paint && !first)
                Widgets.DrawLineHorizontal(Pad, y + SectionGap / 2f, ContentWidth, AragornUITheme.Border);
            y += SectionGap;
            Text.Font = GameFont.Small;
            string title = ColorText("<b>" + T(key) + "</b>", AragornUITheme.GoldHex);
            bool showIcon = ContentWidth >= 120f;
            float offset = showIcon ? AragornUITheme.IconSize + ButtonGap : 0f;
            float labelWidth = Mathf.Max(1f, ContentWidth - offset);
            float titleHeight = AragornUITheme.LabelHeight(title, labelWidth, 22f);
            float h = Mathf.Max(showIcon ? AragornUITheme.IconSize : 0f, titleHeight);
            if (paint)
            {
                if (showIcon)
                {
                    var icon = AragornUITheme.Icon(iconName);
                    if (icon != null) Widgets.DrawTextureFitted(AragornUITheme.PixelRect(
                        new Rect(Pad, y, AragornUITheme.IconSize, AragornUITheme.IconSize)), icon, 1f);
                }
                Label(new Rect(Pad + offset, y + (h - titleHeight) / 2f, labelWidth, titleHeight), title);
            }
            y += h + RowGap;
        }

        private float Slider(string labelKey, string helpKey, float value, float min,
            float max, float step, System.Func<float, string> format)
        {
            Text.Font = GameFont.Medium;
            string current = format(value);
            string left = format(min), right = format(max);
            float vw = Mathf.Max(Text.CalcSize(current).x,
                Mathf.Max(Text.CalcSize(left).x, Text.CalcSize(right).x)) + RowGap;
            vw = Mathf.Min(ContentWidth, Mathf.Max(60f, vw));
            string label = ColorText(T(labelKey), AragornUITheme.LightHex);
            string styledValue = ColorText(current, AragornUITheme.SpiritHex);
            float lw = ContentWidth - vw - ButtonGap;
            if (lw < 90f)
            {
                // Both text runs retain Medium font even in the stacked layout.
                float h = AragornUITheme.LabelHeight(label, ContentWidth, 30f);
                Label(new Rect(Pad, y, ContentWidth, h), label);
                y += h + RowGap;
                float vh = AragornUITheme.LabelHeight(styledValue, ContentWidth, 30f);
                Label(new Rect(Pad, y, ContentWidth, vh), styledValue);
                y += vh + RowGap;
            }
            else
            {
                float h = Mathf.Max(AragornUITheme.LabelHeight(label, lw, 30f),
                    AragornUITheme.LabelHeight(styledValue, vw, 30f));
                Label(new Rect(Pad, y, lw, h), label);
                Label(new Rect(Pad + ContentWidth - vw, y, vw, h), styledValue);
                y += h + RowGap;
            }

            Text.Font = GameFont.Small;
            Rect sliderRect = AragornUITheme.PixelRect(new Rect(Pad, y, ContentWidth, 28f));
            float result = value;
            if (paint)
            {
                // Exactly one native slider draws and handles input.
                float raw = Widgets.HorizontalSlider(sliderRect, value, min, max, true);
                result = Mathf.Clamp(min + Mathf.Round((raw - min) / step) * step, min, max);
            }
            y += 28f + RowGap;
            string low = ColorText(left, AragornUITheme.MutedHex);
            string high = ColorText(right, AragornUITheme.MutedHex);
            float half = Mathf.Max(1f, (ContentWidth - ButtonGap) / 2f);
            float rw = Mathf.Min(half, Text.CalcSize(right).x + 4f);
            float boundsHeight = Mathf.Max(AragornUITheme.LabelHeight(low, half, 22f),
                AragornUITheme.LabelHeight(high, rw, 22f));
            Label(new Rect(Pad, y, half, boundsHeight), low);
            Label(new Rect(Pad + ContentWidth - rw, y, rw, boundsHeight), high);
            y += boundsHeight + RowGap;
            Paragraph(T(helpKey), AragornUITheme.LightHex);
            return result;
        }

        private void Armor(AragornSettings config)
        {
            bool before = config.questArmorEnabled;
            Text.Font = GameFont.Medium;
            string label = ColorText(T("AR_Settings_NameArmor"), AragornUITheme.LightHex);
            float h = AragornUITheme.LabelHeight(label, ContentWidth - 32f, 34f);
            if (paint)
            {
                var ls = new Listing_Standard();
                ls.Begin(AragornUITheme.PixelRect(new Rect(Pad, y, ContentWidth, h)));
                ls.CheckboxLabeled(label, ref config.questArmorEnabled);
                ls.End();
                if (before != config.questArmorEnabled)
                    GhostDefinitions.RefreshQuestArmorOnLoadedMaps();
            }
            Text.Font = GameFont.Small;
            y += h + RowGap;
            float oldValue = config.questArmorMultiplier;
            float value = Slider("AR_Settings_QuestArmorMultiplier", "AR_Settings_QuestArmorMultiplierHelp",
                GhostArmorRules.NormalizeMultiplier(oldValue), .5f, 2f, .05f, v => (v * 100f).ToString("0") + " %");
            if (paint)
            {
                config.questArmorMultiplier = value;
                if (oldValue != value) GhostDefinitions.RefreshQuestArmorOnLoadedMaps();
            }
            string enabled = ColorText(AragornText.F("AR_Settings_ArmorOn", (AragornSettings.FixedQuestArmorPercent * value).ToString("0.#")),
                AragornUITheme.SpiritHex);
            string disabled = ColorText(T("AR_Settings_ArmorOff"), AragornUITheme.MutedHex);
            float stateHeight = Mathf.Max(AragornUITheme.LabelHeight(enabled, ContentWidth, 24f),
                AragornUITheme.LabelHeight(disabled, ContentWidth, 24f));
            Label(new Rect(Pad, y, ContentWidth, stateHeight), config.questArmorEnabled ? enabled : disabled);
            y += stateHeight + RowGap;
            Paragraph(T("AR_Settings_ArmorFullHelp"), AragornUITheme.LightHex);
        }

        private void GhostArmorControls(AragornSettings config)
        {
            bool before = config.ghostArmorEnabled;
            float oldValue = config.ghostArmorMultiplier;
            NotificationCheckbox("AR_Settings_GhostArmor", "AR_Settings_GhostArmorHelp", ref config.ghostArmorEnabled);
            float value = Slider("AR_Settings_GhostArmorMultiplier", "AR_Settings_GhostArmorMultiplierHelp",
                GhostArmorRules.NormalizeMultiplier(oldValue), .5f, 2f, .05f, v => (v * 100f).ToString("0") + " %");
            if (paint)
            {
                config.ghostArmorMultiplier = value;
                if (before != config.ghostArmorEnabled || oldValue != value)
                    GhostDefinitions.RefreshQuestArmorOnLoadedMaps();
            }
            string[] roles = { "Archer", "Bombardier", "Sword", "Axe", "Captain", "King" };
            float[] bases = { 450f, 450f, 512f, 555f, 575f, 600f };
            for (int i = 0; i < roles.Length; i++)
                Paragraph(T("AR_Role_" + roles[i]) + ": " +
                    (config.ghostArmorEnabled ? (bases[i] * value).ToString("0.#") + " %" :
                        T("AR_Settings_GhostArmorDisabled")), AragornUITheme.SpiritHex, RowGap);
        }

        private bool DevButton(string key)
        {
            Text.Font = GameFont.Small;
            string title = T(key);
            float height = Mathf.Max(36f, AragornUITheme.LabelHeight(title, ContentWidth - 2f * RowGap) + 2f * RowGap);
            bool clicked = paint && AragornUITheme.Button(new Rect(Pad, y, ContentWidth, height), title, true);
            y += height + ButtonGap;
            return clicked;
        }

        private void NotificationCheckbox(string key, string help, ref bool enabled)
        {
            Text.Font = GameFont.Medium;
            string title = ColorText(T(key), AragornUITheme.LightHex);
            float h = AragornUITheme.LabelHeight(title, ContentWidth - 32f, 34f);
            if (paint)
            {
                var ls = new Listing_Standard();
                ls.Begin(AragornUITheme.PixelRect(new Rect(Pad, y, ContentWidth, h)));
                ls.CheckboxLabeled(title, ref enabled);
                ls.End();
            }
            Text.Font = GameFont.Small;
            y += h + RowGap;
            string on = ColorText(T("AR_Settings_OptionOn"), AragornUITheme.SpiritHex);
            string off = ColorText(T("AR_Settings_OptionOff"), AragornUITheme.MutedHex);
            float stateHeight = Mathf.Max(AragornUITheme.LabelHeight(on, ContentWidth, 22f),
                AragornUITheme.LabelHeight(off, ContentWidth, 22f));
            Label(new Rect(Pad, y, ContentWidth, stateHeight), enabled ? on : off);
            y += stateHeight + RowGap;
            Paragraph(T(help), AragornUITheme.LightHex);
        }

        private void Layout(AragornSettings c)
        {
            Header();
            Section("AR_Settings_SectionQuests", "QuestBook", true);
            float danger = Slider("AR_Settings_NameDanger", "AR_Settings_HelpDanger", c.questDangerMultiplier,
                .5f, 5f, .25f, v => Mult(v, "0.00"));
            if (paint) c.questDangerMultiplier = danger;

            Section("AR_Settings_SectionSpirits", "SummonGhosts");
            float duration = Slider("AR_Settings_NameDuration", "AR_Settings_HelpDuration", c.summonHours,
                6f, 13f, 1f, Hours);
            if (paint) c.summonHours = Mathf.RoundToInt(duration);
            GhostArmorControls(c);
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

            Section("AR_Settings_SectionNotifications", "Notifications");
            NotificationCheckbox("AR_Settings_NotifyOffers", "AR_Settings_NotifyOffersHelp", ref c.notifyOffers);
            NotificationCheckbox("AR_Settings_NotifyProgress", "AR_Settings_NotifyProgressHelp", ref c.notifyProgress);
            if (Prefs.DevMode)
            {
                Section("AR_Settings_SectionDev", "DevComplete");
                var rescue = Current.Game?.GetComponent<AragornRescueGame>();
                if (DevButton("AR_Settings_OfferRescue"))
                    AragornNotificationUI.Feedback(rescue == null
                        ? T("AR_Settings_NoQuestComponent")
                        : rescue.ForceOfferQuest());
                var forge = Current.Game?.GetComponent<AragornForgeGame>();
                if (forge != null && forge.Completed && DevButton("AR_Settings_RetryForge"))
                    AragornNotificationUI.Feedback(forge.RestartForTesting());
            }
        }
    }
}
