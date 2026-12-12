using System;
using System.Collections.Generic;

namespace AragornArmy
{
    // Private to the final mission. Do not modify the common storyteller or
    // other quest threat calculation, nor any shared mechanoid PawnKindDef.
    internal static class MechFortressThreat
    {
        internal const int BaseCount = 24;
        internal const float BudgetMultiplier = 4f;
        internal static float Points(float originalPoints) =>
            Math.Min(100000f, Math.Max(200f, originalPoints * BudgetMultiplier));

        internal static int MinimumCount(float slider)
        {
            if (float.IsNaN(slider) || float.IsInfinity(slider)) slider = 1f;
            slider = Math.Max(.5f, Math.Min(3f, slider));
            return Math.Min(AragornThreat.MaxEnemies,
                (int)Math.Round(BaseCount * slider, MidpointRounding.AwayFromZero));
        }

        internal static int Capacity(int existingHostiles, int frozenMinimum, int frozenCap)
        {
            int remaining = Math.Max(0, Math.Min(AragornThreat.MaxEnemies, Math.Max(0, frozenCap)) - Math.Max(0, existingHostiles));
            // At the minimum slider use exactly the requested twelve new
            // defenders when there is room. At higher settings the native
            // budget may generate more than the minimum, up to the global cap.
            return frozenMinimum == 12 ? Math.Min(12, remaining) : remaining;
        }

        internal static bool CanUpgrade(bool completed, bool hasMap, bool populated,
            bool built, int savedCount, bool trackedDefenders, int frozenMinimum) =>
            !completed && !hasMap && !populated && !built && savedCount <= 0 &&
            !trackedDefenders && frozenMinimum < 0;

        // Native faction group makers determine types and initial budget.
        // If a valid but expensive group is too small, top it up with more
        // native groups, rather than hardcoding vanilla pawn kinds. Bounds
        // stop broken modded group makers from looping indefinitely.
        internal static int Fill<T>(float budget, int minimum, int capacity,
            Func<float, IEnumerable<T>> generate, Func<T, bool> place,
            Action<T> discard, Action<Exception> onError) where T : class
        {
            capacity = Math.Max(0, Math.Min(AragornThreat.MaxEnemies, capacity));
            minimum = Math.Max(0, Math.Min(capacity, minimum));
            if (capacity == 0) return 0;
            int placed = 0, noProgress = 0;
            var seen = new HashSet<T>();
            for (int attempt = 0; attempt < capacity + 4; attempt++)
            {
                int before = placed;
                int missing = Math.Max(1, minimum - placed);
                // First native group retains full budget. Subsequent groups
                // aim for the shortfall, with full budget on a stalled retry.
                float points = attempt == 0 || noProgress > 0 ? budget :
                    Math.Max(200f, budget * missing / Math.Max(1, minimum));
                try
                {
                    foreach (T pawn in generate(points))
                    {
                        if (pawn == null || !seen.Add(pawn)) continue;
                        if (placed < capacity && place(pawn)) placed++;
                        else discard(pawn);
                    }
                }
                catch (Exception ex) { onError(ex); }
                if (placed >= capacity || placed >= minimum) break;
                noProgress = placed == before ? noProgress + 1 : 0;
                if (noProgress >= 3) break;
            }
            return placed;
        }
    }
}
