using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // Presentation only; reads live quest state, never advances quest objectives.
    internal sealed class ChronicleStatus
    {
        internal string Title, Body;
        internal Quest Quest;
        internal LookTargets Target;
        internal bool Ready;
        internal float Progress = -1f;
        internal static int Active(IEnumerable<Pawn> pawns) =>
            pawns == null ? 0 : pawns.Count(p => p != null && p.Spawned && !p.Dead && !p.Downed);
        internal static ChronicleStatus For(Quest quest, Site site, bool completed, string title)
        {
            if (completed || quest == null || quest.Historical) return null;
            var s = new ChronicleStatus { Title = title, Quest = quest };
            if (site != null) s.Target = site;
            s.Ready = quest.State == QuestState.Ongoing && site != null && site.HasMap;
            s.Body = AragornText.T(quest.State == QuestState.NotYetAccepted ?
                "AR_UI_Accept" : "AR_UI_Travel");
            return s;
        }
    }

    internal sealed class AragornChronicleStatusWindow : Window
    {
        private readonly Pawn viewer;
        private ChronicleStatus status;
        private string body;
        private float refreshAt = -1f;
        private Vector2 scroll;
        private static readonly Color Bg = AragornUITheme.Background;
        private static readonly Color Border = AragornUITheme.Border;
        private static readonly Color Primary = AragornUITheme.Primary;
        private static readonly Color Light = AragornUITheme.Light;
        public override Vector2 InitialSize => new Vector2(
            Mathf.Min(460f, UI.screenWidth - 40f), Mathf.Min(480f, UI.screenHeight - 40f));

        internal AragornChronicleStatusWindow(Pawn pawn)
        {
            viewer = pawn;
            forcePause = false;
            absorbInputAroundWindow = false;
            closeOnAccept = false;
            closeOnCancel = true;
            draggable = true;
            doCloseX = true;
            layer = WindowLayer.GameUI;
            onlyOneOfTypeAllowed = true;
        }

        internal static bool IsMissionMap(Map map)
        {
            if (map == null || Current.Game == null) return false;
            return Current.Game.GetComponent<AragornRescueGame>()?.ChronicleOnMap(map) == true ||
                Current.Game.GetComponent<AragornForgeGame>()?.ChronicleOnMap(map) == true ||
                Current.Game.GetComponent<AragornGame>()?.ChronicleOnMap(map) == true ||
                Current.Game.GetComponent<AragornMechQuestGame>()?.ChronicleOnMap(map) == true;
        }

        private void Refresh()
        {
            if (Time.realtimeSinceStartup < refreshAt) return;
            refreshAt = Time.realtimeSinceStartup + .5f;
            var rescue = Current.Game.GetComponent<AragornRescueGame>();
            var forge = Current.Game.GetComponent<AragornForgeGame>();
            var army = Current.Game.GetComponent<AragornGame>();
            var mech = Current.Game.GetComponent<AragornMechQuestGame>();
            Map map = viewer?.Map ?? Find.CurrentMap;
            status = rescue?.ChronicleOnMap(map) == true ? rescue.Chronicle() :
                forge?.ChronicleOnMap(map) == true ? forge.Chronicle() :
                army?.ChronicleOnMap(map) == true ? army.ChronicleTrial() :
                mech?.ChronicleOnMap(map) == true ? mech.Chronicle() : null;
            if (status == null) status = rescue?.Chronicle() ?? forge?.Chronicle() ??
                army?.ChronicleTrial() ?? mech?.Chronicle();
            body = AragornNotificationUI.Accent(status?.Title ??
                AragornText.T("AR_UI_NoMission"), AragornUITheme.SpiritHex) + "\n\n" +
                (status?.Body ?? AragornText.T("AR_UI_NoMissionHint"));
            if (army != null)
                body += "\n\n" + AragornNotificationUI.Accent(AragornText.T("AR_UI_Army"), AragornUITheme.GoldHex) +
                    "\n" + AragornText.F("AR_UI_ArmyUnlocked", army.Unlocked) +
                    "\n" + AragornText.F("AR_UI_ArmyActive", army.ActiveSpiritCount) +
                    "\n" + AragornText.F("AR_UI_ArmyDuration", (army.SummonDurationRemaining / 2500f).ToString("0.0")) +
                    "\n" + AragornText.F("AR_UI_ArmyCooldown", (army.SummonCooldownRemaining / 2500f).ToString("0.0"));
        }

        private static bool Button(Rect rect, string key) =>
            Widgets.CustomButtonText(ref rect, AragornText.T(key), Primary, Light, Border,
                cacheHeight: false, borderSize: 1f);

        public override void DoWindowContents(Rect rect)
        {
            Refresh();
            var oldFont = Text.Font;
            bool oldWrap = Text.WordWrap;
            try
            {
                Text.Font = GameFont.Small;
                Text.WordWrap = true;
                Widgets.DrawBoxSolidWithOutline(rect, Bg, Border, 1);
                float x = rect.x + 12, w = rect.width - 24;
                AragornChronicleWindow.DrawLabel(new Rect(x, rect.y + 8, w, 26),
                    AragornNotificationUI.Accent(AragornText.T("AR_UI_StatusTitle"), AragornUITheme.GoldHex));
                float top = rect.y + 42;
                if (status != null && status.Progress >= 0)
                {
                    Widgets.DrawBoxSolidWithOutline(new Rect(x, top, w, 12), Bg, Border, 1);
                    Widgets.DrawBoxSolid(new Rect(x + 1, top + 1,
                        (w - 2) * Mathf.Clamp01(status.Progress), 10), Primary);
                    AragornChronicleWindow.DrawLabel(new Rect(x, top + 16, w, 22),
                        Mathf.RoundToInt(status.Progress * 100) + "%");
                    top += 44;
                }
                Rect view = new Rect(x, top, w, Mathf.Max(30, rect.yMax - top - 88));
                float contentW = w - 20;
                float contentH = Mathf.Max(view.height - 1, Text.CalcHeight(body, contentW) + 10);
                Widgets.BeginScrollView(view, ref scroll, new Rect(0, 0, contentW, contentH));
                try { AragornChronicleWindow.DrawLabel(new Rect(0, 0, contentW, contentH), body); }
                finally { Widgets.EndScrollView(); }

                float y = rect.yMax - 76;
                float half = (w - 6) / 2;
                if (status?.Target != null && status.Target.IsValid &&
                    CameraJumper.CanJump(status.Target.PrimaryTarget) &&
                    Button(new Rect(x, y, half, 31), "AR_UI_ShowTarget"))
                    CameraJumper.TryJumpAndSelect(status.Target.PrimaryTarget);
                if (status?.Quest != null && Button(new Rect(x + half + 6, y, half, 31), "AR_UI_OpenQuest"))
                {
                    Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Quests);
                    (MainButtonDefOf.Quests.TabWindow as MainTabWindow_Quests)?.Select(status.Quest);
                }
                var army = Current.Game.GetComponent<AragornGame>();
                if (viewer != null && !viewer.Dead && viewer.Spawned &&
                    viewer.Faction == Faction.OfPlayer && GhostDefinitions.IsAragorn(viewer) &&
                    army != null && army.HasSummonedGhosts &&
                    Button(new Rect(x, y + 37, half, 31), "AR_Gizmo_RecallTitle"))
                {
                    army.RecallAll();
                    refreshAt = -1f;
                }
                if (Button(new Rect(x + half + 6, y + 37, half, 31), "AR_UI_Close")) Close();
            }
            finally { Text.Font = oldFont; Text.WordWrap = oldWrap; }
        }
    }
}