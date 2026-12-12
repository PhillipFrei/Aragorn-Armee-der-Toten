using System;
namespace AragornArmy
{
    public static class QuestThreatPolicy
    {
        public const int MaxEnemies = 300;
        public const float MaxWealth = 1000000f, MaxStoryteller = 2.2f;
        public static float Danger(float d) => float.IsNaN(d) || float.IsInfinity(d) ? 1f : Math.Max(.5f, Math.Min(3f, d));
        public static float Wealth(float w) => float.IsNaN(w) ? 0f : Math.Max(0f, Math.Min(MaxWealth, w));
        public static float Storyteller(float s) => float.IsNaN(s) ? 0f : Math.Max(0f, Math.Min(MaxStoryteller, s));
        public static int Cap(float d, float wealth, float storyteller)
        {
            d = Danger(d);
            double basic = d <= 1f ? 100d * d : 100d + 50d * (d - 1f);
            double bonus = 100d * Math.Max(0d, d - 2f) * (Wealth(wealth) / MaxWealth) *
                Math.Max(0d, (Storyteller(storyteller) - 1f) / (MaxStoryteller - 1f));
            return Math.Min(MaxEnemies, (int)Math.Round(basic + bonus, MidpointRounding.AwayFromZero));
        }
        public static int Slots(int cap, int existing) => Math.Max(0, Math.Min(MaxEnemies, cap) - Math.Max(0, existing));
        public static float Budget(float nativePoints, float d, float missionFactor) =>
            Math.Max(0f, (float.IsNaN(nativePoints) ? 0f : Math.Max(0f, Math.Min(10000f, nativePoints))) * Danger(d) * Math.Max(0f, missionFactor));
        public static int Count(int baseline, float budget, int slots)
        {
            if (baseline <= 0 || slots <= 0 || budget <= 0 || float.IsNaN(budget)) return 0;
            return (int)Math.Min(slots, Math.Max(1d, Math.Round(baseline * (double)budget / 1000d, MidpointRounding.AwayFromZero)));
        }
    }
}
