using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
namespace AragornArmy
{
    // Clamp native inputs only inside Aragorn's synchronous query, without
    // modifying the global storyteller difficulty or the actual colony wealth.
    [HarmonyPatch(typeof(StorytellerUtility), nameof(StorytellerUtility.DefaultThreatPointsNow))]
    internal static class QuestNativeThreat
    {
        [ThreadStatic] private static int depth;
        private static bool installed;
        internal static float LimitWealth(float v) => depth > 0 ? QuestThreatPolicy.Wealth(v) : v;
        internal static float LimitScale(float v) => depth > 0 ? QuestThreatPolicy.Storyteller(v) : v;
        internal static float Read(IIncidentTarget target)
        {
            if (!installed)
            {
                Log.ErrorOnce("[Aragorn] Native threat input limiter unavailable; using conservative 35-point fallback.", 392765);
                return 35f;
            }
            depth++;
            try { return StorytellerUtility.DefaultThreatPointsNow(target); }
            finally { depth--; }
        }
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            var wealth = code.Where(i => i.operand is MethodInfo m &&
                m.Name == "get_PlayerWealthForStoryteller" && m.ReturnType == typeof(float)).ToList();
            var scale = code.Where(i => i.opcode == OpCodes.Ldfld && i.operand is FieldInfo f &&
                f.Name == "threatScale" && f.FieldType == typeof(float) &&
                f.DeclaringType == typeof(Difficulty)).ToList();
            installed = wealth.Count == 1 && scale.Count == 1;
            if (!installed)
            {
                Log.Warning("[Aragorn] Native threat limiter did not find exactly one wealth and difficulty read.");
                return code;
            }
            var output = new List<CodeInstruction>();
            foreach (var instruction in code)
            {
                output.Add(instruction);
                if (ReferenceEquals(instruction, wealth[0]))
                    output.Add(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(QuestNativeThreat), nameof(LimitWealth))));
                if (ReferenceEquals(instruction, scale[0]))
                    output.Add(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(QuestNativeThreat), nameof(LimitScale))));
            }
            return output;
        }
    }
}
