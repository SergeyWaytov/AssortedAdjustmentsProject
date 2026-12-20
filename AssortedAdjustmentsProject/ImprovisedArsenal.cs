using Base.Core;
using Base.Defs;
using Base.UI;
using HarmonyLib;
using PhoenixPoint.Common.Entities.GameTags;
using PhoenixPoint.Common.Entities.Items;
using PhoenixPoint.Geoscape.Levels;
using PhoenixPoint.Tactical.Entities.Weapons;
using System;
using UnityEngine;

namespace SergeyWaytov.AssortedAdjustmentsProject
{
    /// <summary>
    /// IMPROVISED ARSENAL (AAP 1.4.0) - three cheap "tier 0.5" weapons for a force
    /// building itself up from scratch. Someone SURELY thought about fitting a handle
    /// on a piece of rebar, and a repurposed nail gun is a staple of post-apoc fiction.
    /// Intended to arm fresh recruits cheaply until proper Phoenix gear comes online;
    /// deliberately inferior to real weapons so nothing supersedes the tech curve.
    ///
    /// All three are DEF CLONES of existing, live-verified base weapons (names, stats,
    /// tags and ammo links confirmed against the running Sep-23 game via PPCli):
    ///
    ///   Rebar Spear - clone of AN_Blade_WeaponDef (Anu blade)
    ///     base 140 dmg / 50 bleed -> 90 dmg / 25 bleed, range 1, 2 AP, weight 2
    ///     cost 10 materials / 0 tech / 1 mfg point (base: 82 mat)
    ///   Nail Gun - clone of NE_AssaultRifle_WeaponDef (Independent AR)
    ///     base 30 dmg / 1 shred / rng 17 / spread 2.3 / 30 chg
    ///     -> 18 dmg / rng 11 / spread 4.5 / 24 chg
    ///     cost 12 mat / 0 tech / 1 point (base: 59 mat / 3 tech / 11 pts)
    ///   DIY Railgun - clone of NE_SniperRifle_WeaponDef (Independent sniper)
    ///     base 100 dmg / rng 45 / spread 0.9 / 6 chg / 3 AP
    ///     -> 45 dmg / rng 25 / spread 3.5 (jerry-rigged scope) / 3 chg
    ///     cost 10 mat / 1 TECH (per design) / 2 points (base: 84 mat / 5 tech)
    ///
    /// Ammo: the NE bases consume clips, so each gun gets its own cloned clip
    /// (nail bundle / capacitor bank) with cleared unlock requirements - everything
    /// craftable from campaign start. Cloning is idempotent (GUID-keyed), so the
    /// module is safe to re-apply on config change; toggling OFF does not remove
    /// already-crafted items (standard AAP limitation, noted in the tooltip).
    /// </summary>
    public static class ImprovisedArsenal
    {
        // GUID block for AAP Improvised Arsenal defs (hex-valid, unique)
        private const string SpearWeaponGuid = "7aa00101-0001-4a01-b001-000000000001";
        private const string SpearViewGuid = "7aa00101-0002-4a02-b002-000000000002";
        private const string NailGunWeaponGuid = "7aa00101-0003-4a03-b003-000000000003";
        private const string NailGunViewGuid = "7aa00101-0004-4a04-b004-000000000004";
        private const string NailGunClipGuid = "7aa00101-0005-4a05-b005-000000000005";
        private const string NailGunClipViewGuid = "7aa00101-0006-4a06-b006-000000000006";
        private const string RailgunWeaponGuid = "7aa00101-0007-4a07-b007-000000000007";
        private const string RailgunViewGuid = "7aa00101-0008-4a08-b008-000000000008";
        private const string RailgunClipGuid = "7aa00101-0009-4a09-b009-000000000009";
        private const string RailgunClipViewGuid = "7aa00101-000a-4a0a-b00a-00000000000a";

        public static void Apply(DefCache cache)
        {
            if (cache == null) return;
            var cfg = ModMain.Cfg;
            if (cfg == null || !cfg.EnableImprovisedArsenal)
            {
                Debug.Log("[AAP][IA] Improvised Arsenal disabled in config - no defs created.");
                return;
            }

            try
            {
                int made = 0;

                // ── Rebar Spear (melee) ───────────────────────────────────
                made += MakeWeapon(cache, "AN_Blade_WeaponDef",
                    "AAP_RebarSpear_WeaponDef", SpearWeaponGuid, SpearViewGuid,
                    "AAP_REBAR_SPEAR", "AAP_REBAR_SPEAR_DESC", weapon =>
                {
                    SetKeyword(weapon, "Damage_DamageKeywordDataDef", 90f);
                    SetKeyword(weapon, "Bleeding_DamageKeywordDataDef", 25f);
                    weapon.ManufactureMaterials = 10f;
                    weapon.ManufactureTech = 0f;
                    weapon.ManufacturePointsCost = 1f;
                    weapon.UnlockRequirements = null;
                    // Swap the Anu faction identity for neutral salvage-gear tags;
                    // keep the melee proficiency + class tags from the base set.
                    weapon.Tags = MakeTags(cache,
                        "MeleeWeapon_TagDef", "MeleeItem_TagDef", "ManufacturableItem_TagDef",
                        "StandaloneItem_TagDef", "Neutral_FactionTagDef", "Berserker_ClassTagDef");
                }) != null ? 1 : 0;

                // ── Nail Gun (assault rifle) ──────────────────────────────
                made += MakeGun(cache,
                    baseWeaponName: "NE_AssaultRifle_WeaponDef",
                    weaponDefName: "AAP_NailGun_WeaponDef", weaponGuid: NailGunWeaponGuid, viewGuid: NailGunViewGuid,
                    nameKey: "AAP_NAIL_GUN", descKey: "AAP_NAIL_GUN_DESC",
                    baseClipName: "NE_AssaultRifle_AmmoClip_ItemDef",
                    clipDefName: "AAP_NailGun_AmmoClip_ItemDef", clipGuid: NailGunClipGuid, clipViewGuid: NailGunClipViewGuid,
                    clipNameKey: "AAP_NAILGUN_CLIP", clipDescKey: "AAP_NAILGUN_CLIP_DESC",
                    damage: 18f, range: 11, spread: 4.5f, charges: 24,
                    matCost: 12f, techCost: 0f, pointsCost: 1f, clipMatCost: 2f, clipCharges: 24,
                    itemTag: "AssaultRifleItem_TagDef", classTag: "Assault_ClassTagDef");

                // ── DIY Railgun (sniper) ──────────────────────────────────
                made += MakeGun(cache,
                    baseWeaponName: "NE_SniperRifle_WeaponDef",
                    weaponDefName: "AAP_Railgun_WeaponDef", weaponGuid: RailgunWeaponGuid, viewGuid: RailgunViewGuid,
                    nameKey: "AAP_DIY_RAILGUN", descKey: "AAP_DIY_RAILGUN_DESC",
                    baseClipName: "NE_SniperRifle_AmmoClip_ItemDef",
                    clipDefName: "AAP_Railgun_AmmoClip_ItemDef", clipGuid: RailgunClipGuid, clipViewGuid: RailgunClipViewGuid,
                    clipNameKey: "AAP_RAILGUN_CLIP", clipDescKey: "AAP_RAILGUN_CLIP_DESC",
                    damage: 45f, range: 25, spread: 3.5f, charges: 3,
                    matCost: 10f, techCost: 1f, pointsCost: 2f, clipMatCost: 1f, clipCharges: 3,
                    itemTag: "SniperRifleItem_TagDef", classTag: "Sniper_ClassTagDef");

                Debug.Log($"[AAP][IA] Improvised Arsenal: {made}/3 improvised weapon sets created (Rebar Spear, Nail Gun, DIY Railgun).");
            }
            catch (Exception e)
            {
                Debug.LogError($"[AAP][IA] Improvised Arsenal failed: {e}");
            }
        }

        // ── Helpers ───────────────────────────────────────────────────

        /// <summary>Clones a base weapon, retunes it per the spec action, localizes
        /// name/desc. Returns the created (or pre-existing, idempotent) def, or null.</summary>
        private static WeaponDef MakeWeapon(DefCache cache, string baseName, string defName,
            string weaponGuid, string viewGuid, string nameKey, string descKey, Action<WeaponDef> tune)
        {
            var source = cache.GetDef<WeaponDef>(baseName);
            if (source == null)
            {
                Debug.LogWarning($"[AAP][IA] base def not found: {baseName} - skipped.");
                return null;
            }

            var weapon = Helpers.CreateDefFromClone(source, weaponGuid, defName);
            if (weapon == null) return null;

            // Localized identity (EN+RU via AAP_Localization.csv, AAP_ term keys)
            var view = Helpers.CreateDefFromClone(source.ViewElementDef, viewGuid, $"E_View [{defName}]");
            if (view != null)
            {
                view.DisplayName1 = new LocalizedTextBind(nameKey);
                view.Description = new LocalizedTextBind(descKey);
                weapon.ViewElementDef = view;
            }

            tune(weapon);
            return weapon;
        }

        /// <summary>Full gun set: weapon clone + own cloned ammo clip, linked together.</summary>
        private static int MakeGun(DefCache cache, string baseWeaponName,
            string weaponDefName, string weaponGuid, string viewGuid, string nameKey, string descKey,
            string baseClipName, string clipDefName, string clipGuid, string clipViewGuid,
            string clipNameKey, string clipDescKey,
            float damage, int range, float spread, int charges,
            float matCost, float techCost, float pointsCost, float clipMatCost, int clipCharges,
            string itemTag, string classTag)
        {
            var baseWeapon = cache.GetDef<WeaponDef>(baseWeaponName);
            var baseClip = cache.GetDef<PhoenixPoint.Common.Entities.Items.ItemDef>(baseClipName);
            if (baseWeapon == null || baseClip == null)
            {
                Debug.LogWarning($"[AAP][IA] base gun or clip not found ({baseWeaponName} / {baseClipName}) - skipped.");
                return 0;
            }

            // Weapon
            var weapon = MakeWeapon(cache, baseWeaponName, weaponDefName, weaponGuid, viewGuid, nameKey, descKey, w =>
            {
                SetKeyword(w, "Damage_DamageKeywordDataDef", damage);
                // EffectiveRange's public setter doesn't exist (compile-verified);
                // use the backing field, the same proven pattern as WeaponPatches.
                Traverse.Create(w).Field("_effectiveRange").SetValue(range);
                w.SpreadDegrees = spread;
                w.ChargesMax = charges;
                w.ManufactureMaterials = matCost;
                w.ManufactureTech = techCost;
                w.ManufacturePointsCost = pointsCost;
                w.UnlockRequirements = null;
                w.Tags = MakeTags(cache,
                    "StandaloneItem_TagDef", "GunWeapon_TagDef", "ManufacturableItem_TagDef",
                    "Neutral_FactionTagDef", itemTag, classTag);
            });
            if (weapon == null) return 0;

            // Ammo clip
            var clip = Helpers.CreateDefFromClone(baseClip, clipGuid, clipDefName);
            if (clip == null) return 0;

            var clipView = Helpers.CreateDefFromClone(baseClip.ViewElementDef, clipViewGuid, $"E_View [{clipDefName}]");
            if (clipView != null)
            {
                clipView.DisplayName1 = new LocalizedTextBind(clipNameKey);
                clipView.Description = new LocalizedTextBind(clipDescKey);
                clip.ViewElementDef = clipView;
            }

            clip.ChargesMax = clipCharges;
            clip.ManufactureMaterials = clipMatCost;
            clip.ManufactureTech = 0f;
            clip.ManufacturePointsCost = 1f;
            clip.UnlockRequirements = null;

            // Link: the gun accepts only its own clip. AAP 1.4.1 fix - the first
            // build re-looked the weapon up through DefCache, whose name map is
            // snapshotted at boot and never sees defs cloned after that, so the
            // link silently no-op'd (live-caught via PPCli: guns kept pointing at
            // the research-gated NE base clips). Use the direct MakeWeapon result.
            if (clip is PhoenixPoint.Tactical.Entities.Equipments.TacticalItemDef clipItem)
            {
                weapon.CompatibleAmmunition = new[] { clipItem };
                Debug.Log($"[AAP][IA] {weapon.name} linked to its own clip {clipDefName}.");
            }
            else
            {
                Debug.LogWarning($"[AAP][IA] {clipDefName} is not a TacticalItemDef - ammo link skipped.");
            }

            return 1;
        }

        private static void SetKeyword(WeaponDef weapon, string keywordDefName, float value)
        {
            var payload = weapon.DamagePayload;
            if (payload?.DamageKeywords == null) return;
            foreach (var kw in payload.DamageKeywords)
            {
                if (kw.DamageKeywordDef != null && kw.DamageKeywordDef.name == keywordDefName)
                {
                    kw.Value = value;
                    return;
                }
            }
            Debug.LogWarning($"[AAP][IA] {weapon.name}: keyword {keywordDefName} not found in cloned payload.");
        }

        private static GameTagsList MakeTags(DefCache cache, params string[] tagNames)
        {
            var tags = new GameTagsList();
            foreach (var tagName in tagNames)
            {
                var tag = cache.GetDef<GameTagDef>(tagName);
                if (tag != null) tags.Add(tag);
                else Debug.LogWarning($"[AAP][IA] tag def not found: {tagName}");
            }
            return tags;
        }

        // ── MANUFACTURING REGISTRATION (AAP 1.4.2 → fixed 1.4.3) ────────
        // The Manufacturing menu does NOT scan the DefRepository: GeoFaction's
        // item list is seeded from GeoFactionDef.StartingManufacturableItems
        // (a fixed serialized array) and grows only via Manufacture.AddAvailableItem
        // or when a soldier learns a NEW specialization. Defs cloned into the
        // repository therefore never appear in the menu by themselves - live
        // user report (FelixRaigh): "nothing appears in manufacture even in a
        // new campaign". Additionally, the 1.4.2 attempt to register from a
        // GeoLevelController.OnLevelStart postfix silently no-op'd: live-verified
        // via PPCli that PhoenixFaction.Manufacture (and .Research) are still
        // NULL at OnLevelStart - the faction initializes later in the level
        // sequence, and the same trap silently disabled the psychic retroactive
        // gates. Fix: OnLevelStart now only RESETS the per-level latch; the
        // Update postfix below retries every frame until the faction is ready
        // and registers (AddAvailableItem itself skips duplicates, so this is
        // idempotent). Proven live: invoking the registration body once the
        // faction is ready registers all 5 items and logs success.
        private static readonly (string guid, string label)[] ManufacturableGuids =
        {
            (SpearWeaponGuid, "Rebar Spear"),
            (NailGunWeaponGuid, "Nail Gun"),
            (NailGunClipGuid, "Nail Gun Magazine"),
            (RailgunWeaponGuid, "DIY Railgun"),
            (RailgunClipGuid, "Capacitor Bank")
        };

        private static bool _registeredThisLevel;

        [HarmonyPatch(typeof(GeoLevelController), "OnLevelStart")]
        public static class ImprovisedArsenal_RegisterManufacturing_Patch
        {
            // New level started -> registration must re-run once the faction
            // is up (GeoLevelController.Update postfix does the actual work).
            static void Postfix()
            {
                _registeredThisLevel = false;
            }
        }

        [HarmonyPatch(typeof(GeoLevelController), "Update")]
        public static class ImprovisedArsenal_DeferredRegistration_Patch
        {
            static void Postfix(GeoLevelController __instance)
            {
                if (_registeredThisLevel) return;
                try
                {
                    var cfg = ModMain.Cfg;
                    if (cfg == null || !cfg.EnableImprovisedArsenal) return;

                    var phoenix = __instance?.PhoenixFaction;
                    if (phoenix?.Manufacture == null) return;   // not ready yet - retry next frame

                    var repo = GameUtl.GameComponent<DefRepository>();
                    int added = 0;
                    foreach (var (guid, label) in ManufacturableGuids)
                    {
                        var itemDef = repo.GetDef(guid) as ItemDef;
                        if (itemDef == null)
                        {
                            Debug.LogWarning($"[AAP][IA] manufacturing registration: def {label} not in repository.");
                            continue;
                        }
                        phoenix.Manufacture.AddAvailableItem(itemDef);
                        added++;
                    }
                    if (added > 0)
                        Debug.Log($"[AAP][IA] Manufacturing: {added} improvised item(s) registered with the Phoenix faction.");
                }
                catch (Exception e)
                {
                    Debug.LogError($"[AAP][IA] manufacturing registration failed: {e.Message}");
                }
                // Applied (or errored) - stop retrying this level either way,
                // so a failure cannot spam the log every frame.
                _registeredThisLevel = true;
            }
        }
    }
}
