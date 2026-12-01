using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace AragornArmy
{
    // Saved presentation-only grouping. The first progress event is immediate;
    // further equivalent events in one game hour are reported as one snapshot.
    public sealed class AragornNotificationBatch : IExposable
    {
        internal string key, latest;
        internal Quest quest;
        internal Thing target;
        internal int until, repeats;

        public void ExposeData()
        {
            Scribe_Values.Look(ref key, "key");
            Scribe_Values.Look(ref latest, "latest");
            Scribe_References.Look(ref quest, "quest");
            Scribe_References.Look(ref target, "target");
            Scribe_Values.Look(ref until, "until");
            Scribe_Values.Look(ref repeats, "repeats");
        }
    }

    public sealed class AragornNotificationLedger : GameComponent
    {
        private const int GroupTicks = 2500;
        private List<AragornNotificationBatch> batches = new List<AragornNotificationBatch>();

        public AragornNotificationLedger(Game game) { }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref batches, "arNotificationBatches", LookMode.Deep);
            if (batches == null) batches = new List<AragornNotificationBatch>();
        }

        internal void Record(string key, string body, Thing target, Quest quest)
        {
            if (quest == null || quest.Historical || string.IsNullOrEmpty(key) ||
                string.IsNullOrWhiteSpace(body) || AragornMod.Config?.notifyProgress == false) return;
            int now = Find.TickManager.TicksGame;
            Flush(now);
            var batch = batches.FirstOrDefault(b => b != null && b.quest == quest && b.key == key);
            if (batch == null)
            {
                batches.Add(new AragornNotificationBatch {
                    key = key, quest = quest, target = target,
                    until = now + GroupTicks, latest = body
                });
                AragornNotificationUI.ProgressNow(body, target);
                return;
            }
            batch.repeats++;
            batch.latest = body;
            batch.target = target;
        }

        public override void GameComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            if (now % 60 == 0) Flush(now);
        }

        private void Flush(int now)
        {
            if (AragornMod.Config?.notifyProgress == false)
            {
                batches.Clear();
                return;
            }
            for (int i = batches.Count - 1; i >= 0; i--)
            {
                var b = batches[i];
                if (b == null || b.quest == null || b.quest.Historical)
                {
                    batches.RemoveAt(i);
                    continue;
                }
                if (now < b.until) continue;
                batches.RemoveAt(i); // remove before sending; not repeated after save/load
                if (b.repeats > 0)
                    AragornNotificationUI.ProgressNow(
                        AragornText.F("AR_Notify_GroupedProgress", b.repeats, b.latest), b.target);
            }
        }
    }
}
