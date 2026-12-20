// PsychicResearchConditions.cs – Final version (no text injection)
using Base.Defs;
using HarmonyLib;
using PhoenixPoint.Geoscape.Entities.Research;
using PhoenixPoint.Geoscape.Levels;
using PhoenixPoint.Geoscape.Levels.Factions;
using System;
using System.Linq;
using UnityEngine;

namespace SergeyWaytov.AssortedAdjustmentsProject
{
    [HarmonyPatch]
    public static class PsychicResearchConditions
    {
        public const string MindfraggerResearch = "PX_Alien_Mindfragger_ResearchDef";
        public const string PsychicAttackResearch = "PX_PyschicAttack_ResearchDef";

        // Latch for the deferred retroactive gates (see the Update patch below).
        internal static bool GatesAppliedThisLevel;

        [HarmonyPatch(typeof(GeoPhoenixFaction), "OnResearchCompleted")]
        [HarmonyPostfix]
        static void OnResearchCompleted(GeoPhoenixFaction __instance, object research)
        {
            if (__instance == null || research == null) return;

            BaseDef researchDef = Traverse.Create(research)
                .Property("ResearchDef").GetValue<BaseDef>();
            if (researchDef == null) return;

            if (researchDef.name == MindfraggerResearch)
            {
                PsychicBuffManager.MindfraggerResearchCompleted = true;
                Debug.Log("[AAP] Psychic buff: Mindfragger research completed.");
            }
            else if (researchDef.name == PsychicAttackResearch)
            {
                PsychicBuffManager.PsychicInfluencesCompleted = true;
                Debug.Log("[AAP] Psychic buff: Psychic Attack research completed.");
            }
        }
    }

    /// <summary>
    /// OnResearchCompleted only fires at the moment of completion - on saves where
    /// the researches were finished in earlier sessions (or before the mod was
    /// installed) the psychic gate flags never set and both buff stages stayed
    /// inactive. This retroactively activates the gates from the faction's
    /// completed-research list every time a geoscape game loads.
    ///
    /// AAP 1.4.3 TIMING FIX (live-verified via PPCli): at GeoLevelController.
    /// OnLevelStart the Phoenix faction's Research object is still NULL - the
    /// faction initializes later in the level-start sequence - so the gates
    /// silently no-op'd there and the flags stayed false on every save load
    /// (proof: flags read false in a long-running completed-research save).
    /// The localization re-assert below stays at OnLevelStart (it needs no
    /// faction); the flag logic moved to a per-frame retry in the Update
    /// postfix that runs the moment Research becomes available.
    /// </summary>
    [HarmonyPatch(typeof(GeoLevelController), "OnLevelStart")]
    public static class PsychicRetroactiveGates_Patch
    {
        static void Postfix(GeoLevelController __instance)
        {
            PsychicResearchConditions.GatesAppliedThisLevel = false;   // new level -> gates must re-run

            try
            {
                // Re-assert after save load: the game can rebuild its language
                // sources (dropping our imported terms), so re-import the CSV
                // and re-swap the lore binds.
                // AAP L3 fix: call LocalizeAll(true) after ImportLocalization()
                // so instantiated labels refresh immediately -- without this,
                // per-level re-import populates the dictionary but does not
                // update already-rendered UI text until the next localize sweep.
                ModMain.Self?.ImportLocalization();
                I2.Loc.LocalizationManager.LocalizeAll(true);
                ResearchLoreBinds.Apply();
            }
            catch (Exception e)
            {
                Debug.LogError($"[AAP] Psychic localization re-assert failed: {e.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(GeoLevelController), "Update")]
    public static class PsychicRetroactiveGates_Deferred_Patch
    {
        static void Postfix(GeoLevelController __instance)
        {
            if (PsychicResearchConditions.GatesAppliedThisLevel) return;

            var phoenix = __instance?.PhoenixFaction;
            if (phoenix?.Research == null) return;   // faction not ready yet - retry next frame

            try
            {
                // AAP P5 fix: make flag assignments UNCONDITIONAL. The old code
                // only set flags when the query was true, so a completed campaign's
                // true value survived into a new campaign where the research was
                // NOT completed, leaking the psychic buff into saves that should
                // not have it.
                bool mindDone = phoenix.Research.GetResearchesBy(r =>
                    r.State == ResearchState.Completed &&
                    r.ResearchDef != null &&
                    r.ResearchDef.name == PsychicResearchConditions.MindfraggerResearch).Any();

                bool psychicDone = phoenix.Research.GetResearchesBy(r =>
                    r.State == ResearchState.Completed &&
                    r.ResearchDef != null &&
                    r.ResearchDef.name == PsychicResearchConditions.PsychicAttackResearch).Any();

                if (mindDone != PsychicBuffManager.MindfraggerResearchCompleted)
                    Debug.Log($"[AAP] Psychic buff: Mindfragger research completed = {mindDone}.");
                if (psychicDone != PsychicBuffManager.PsychicInfluencesCompleted)
                    Debug.Log($"[AAP] Psychic buff: Psychic Attack research completed = {psychicDone}.");
                PsychicBuffManager.MindfraggerResearchCompleted = mindDone;
                PsychicBuffManager.PsychicInfluencesCompleted = psychicDone;
            }
            catch (Exception e)
            {
                Debug.LogError($"[AAP] Psychic retroactive gates failed: {e.Message}");
            }
            PsychicResearchConditions.GatesAppliedThisLevel = true;   // applied (or errored) - stop retrying
        }
    }
}
