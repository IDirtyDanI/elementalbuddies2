using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElementalBuddies
{
    // Meta-Freischaltungen über Erfolge (gelten erst ab dem nächsten Spiel, siehe Progression)
    public enum UnlockId
    {
        None,
        ChampionKnight,
        ChampionArcher,
        Fusion2,     // alle 6 2er-Fusionen
        Stage4Fire,
        Stage4Ice,
        Stage4Earth,
        Stage4Light,
        TriFusion,   // alle 4 Super-Elementare
        SiegeLevels, // Belagerungsstufen (nach dem ersten Morgengrauen)
        ChampionBerserker, // Berserker (Erfolg „Blutdurst“, Welle 15)
        ChampionShaman,    // Schamane (Erfolg „Geisterrufer“, Welle 20)
    }

    // Bedingungs-Arten; Parameter stehen in AchievementDefinition (Threshold, Level, Element)
    public enum AchievementCondition
    {
        ReachWave,             // Welle Threshold erreichen (im Spiel; neue Wellen-Erfolge werden beim Laden aus der Bestwelle nachgetragen)
        BaseBuddiesAtLevel,    // Threshold Basis-Buddies (Element, -1 = beliebig) gleichzeitig auf Stufe >= Level
        FusionBuddiesOnField,  // Threshold Fusions-Buddies gleichzeitig auf dem Feld (Super-Elementare zählen mit)
        DefeatBoss,            // Threshold Bosse in einem Spiel besiegen
        DefeatBossKinds,       // Threshold verschiedene Boss-Arten besiegt, über alle Spiele (BossKinds)
        ShardsCollected,       // Threshold Seelensplitter in einem Spiel eingenommen (Summe der Gewinne)
        BuildSuper,            // Threshold Super-Elementare in einem Spiel erschaffen
        SurviveDawn,           // die Nacht bis zum Morgengrauen (Welle SiegeLevels.DawnWave) überstehen
    }

    [Serializable]
    public class AchievementDefinition
    {
        [Tooltip("Stabile ID (wird als PlayerPrefs-Schlüssel ach_<Id> gespeichert) – nie umbenennen.")]
        public string Id;
        public string Title;
        [Tooltip("Optional: eigener Bedingungstext. Leer = automatisch aus Bedingung + Parametern.")]
        [TextArea] public string Description;
        public Sprite Icon;

        [Header("Bedingung")]
        public AchievementCondition Condition;
        [Tooltip("Schwelle: Welle, Anzahl Buddies/Bosse/Boss-Arten bzw. Seelensplitter.")]
        public int Threshold = 1;
        [Tooltip("Nur BaseBuddiesAtLevel: Mindeststufe.")]
        public int Level = 2;
        [Tooltip("Nur BaseBuddiesAtLevel: Element 0 Feuer, 1 Eis, 2 Erde, 3 Licht; -1 = beliebig.")]
        public int Element = -1;

        [Header("Einschränkungen (Skin-Erfolge)")]
        [Tooltip("Nur mit diesem Champion (int)ChampionClass – lokal gespielter Champion; -1 = jeder Champion.")]
        public int Champion = -1;
        [Tooltip("Mindest-Schwierigkeitsrang (Progression.Rank: 1 Leicht, 2 Normal, 3 Schwer); 0 = jede Stufe.")]
        public int MinRank = 0;
        [Tooltip("Nur auf dieser Map (MapDefinitionSO.Id); leer = jede Map.")]
        public string MapId = "";
        [Tooltip("Diese Erfolge müssen vorher erreicht sein (Ids, beliebige Stufe).")]
        public string[] Requires = new string[0];

        [Header("Belohnung")]
        [Tooltip("Freischaltung (None = Trophäe). Haben mehrere Erfolge dieselbe Freischaltung, müssen alle erreicht sein.")]
        public UnlockId Unlock = UnlockId.None;

        public bool IsTrophy => Unlock == UnlockId.None;

        // Champion-/Stufen-/Map-gebunden oder mit Voraussetzungen (Skin-Erfolge) – nie rückwirkend aus der Bestwelle
        public bool IsBound => AchievementRules.IsBound(Champion, MinRank, MapId, Requires);
    }

    [Serializable]
    public class UnlockInfo
    {
        public UnlockId Id;
        public string Name;       // z. B. "2er-Fusionen"
        public Sprite Icon;       // optional für die Erfolge-Seite
    }

    // Datenbasis aller Erfolge. Liegt unter Resources/AchievementDatabase (Spielszene + Hauptmenü).
    // Anlegen/Aktualisieren: Menü BuddyTD → Erfolge → Datenbank anlegen-aktualisieren.
    [CreateAssetMenu(fileName = "AchievementDatabase", menuName = "ElementalBuddies/Achievement Database")]
    public class AchievementDatabaseSO : ScriptableObject
    {
        public const string ResourcePath = "AchievementDatabase";

        public List<AchievementDefinition> Achievements = new List<AchievementDefinition>();
        public List<UnlockInfo> Unlocks = new List<UnlockInfo>();
        [Tooltip("Boss-Arten für DefeatBossKinds: Teil des EnemyConfig-Namens (Reihenfolge = Bit im gespeicherten Fortschritt).")]
        public List<string> BossKinds = new List<string> { "BossBoneLord", "BossNecromancer", "BossDeathHunter" };
        [Tooltip("Anzeigenamen der Boss-Arten (gleiche Reihenfolge wie BossKinds).")]
        public List<string> BossKindNames = new List<string> { "Knochenfürst", "Nekromant", "Totenjäger" };

        [Header("UI-Grafiken (Erfolge-Seite, Popup, Sperrhinweise)")]
        [Tooltip("Medaillen-Rahmen erreichter Erfolge (goldener Ring, Mitte transparent).")]
        public Sprite MedalFrame;
        [Tooltip("Medaillen-Rahmen noch nicht erreichter Erfolge (Eisenring).")]
        public Sprite MedalFrameLocked;
        public Sprite LockIcon;
        public Sprite TrophyIcon;

        private static AchievementDatabaseSO _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        public static AchievementDatabaseSO Instance
        {
            get
            {
                if (_instance == null) _instance = Resources.Load<AchievementDatabaseSO>(ResourcePath);
                return _instance;
            }
        }

        public AchievementDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var a in Achievements)
                if (a != null && a.Id == id) return a;
            return null;
        }

        public string GetUnlockName(UnlockId id)
        {
            foreach (var u in Unlocks)
                if (u != null && u.Id == id && !string.IsNullOrEmpty(u.Name)) return u.Name;
            return id.ToString();
        }

        public Sprite GetUnlockIcon(UnlockId id)
        {
            foreach (var u in Unlocks)
                if (u != null && u.Id == id) return u.Icon;
            return null;
        }

        // Alle Erfolge, die für diese Freischaltung nötig sind (leer = immer frei)
        public List<AchievementDefinition> GetRequirements(UnlockId id, List<AchievementDefinition> result = null)
        {
            if (result == null) result = new List<AchievementDefinition>();
            else result.Clear();
            if (id == UnlockId.None) return result;
            foreach (var a in Achievements)
                if (a != null && a.Unlock == id) result.Add(a);
            return result;
        }

        // -1, wenn der Config-Name zu keiner bekannten Boss-Art passt. Walddorf: Boss-Configs anderer Themes zählen über
        // ihre Rolle als dieselbe Art wie der kanonische Untoten-Boss (Ork-Kriegsherr = Knochenfürst, Goblin-Schamane =
        // Nekromant, Ork-Fährtenmeister = Totenjäger) → Bits und gespeicherte Bitmaske bleiben unverändert.
        public int GetBossKindIndex(EnemyConfigSO config)
        {
            if (config == null || BossKinds == null) return -1;
            int i = IndexOfKind(config.name);
            if (i >= 0 || !config.IsBoss) return i;
            string canonical = CanonicalBossKind(config.Role);
            return canonical != null ? IndexOfKind(canonical) : -1;
        }

        private int IndexOfKind(string configName)
        {
            if (string.IsNullOrEmpty(configName)) return -1;
            for (int i = 0; i < BossKinds.Count; i++)
                if (!string.IsNullOrEmpty(BossKinds[i]) && configName.IndexOf(BossKinds[i], StringComparison.OrdinalIgnoreCase) >= 0) return i;
            return -1;
        }

        // Kanonischer Boss-Art-Name (Teil des Untoten-Config-Namens) je Boss-Rolle; null = keine Boss-Rolle
        public static string CanonicalBossKind(EnemyRole role)
        {
            switch (role)
            {
                case EnemyRole.BossMelee: return "BossBoneLord";
                case EnemyRole.BossCaster: return "BossNecromancer";
                case EnemyRole.BossHunter: return "BossDeathHunter";
                default: return null;
            }
        }

        public string GetBossKindName(int index) =>
            BossKindNames != null && index >= 0 && index < BossKindNames.Count ? BossKindNames[index]
            : BossKinds != null && index >= 0 && index < BossKinds.Count ? BossKinds[index] : "?";

        // Schaltet der Erfolg Shop-Skins frei? (Items mit ShopItemSO.AchievementId = Id)
        public static bool HasSkinReward(AchievementDefinition a) => a != null && ShopCatalogSO.ItemsForAchievement(a.Id).Count > 0;

        // Icon für Erfolge-Seite/Popup: eigenes Icon, sonst das des Belohnungs-Skins
        public static Sprite DisplayIcon(AchievementDefinition a)
        {
            if (a == null) return null;
            return a.Icon != null ? a.Icon : ShopCatalogSO.RewardIcon(a.Id);
        }

        // Anzeigename eines Champions ((int)ChampionClass), z. B. "Schwertkämpfer"; leer bei -1/ungültig
        public static string ChampionName(int champion) =>
            champion >= 0 && champion < GameSession.ChampionCount ? PauseMenuUI.ChampionName((ChampionClass)champion) : "";

        // Einschränkungs-Zusatz " im Walddorf als Bogenschütze auf Schwer" (leer ohne Einschränkung)
        public static string QualifierText(AchievementDefinition a)
        {
            if (a == null) return "";
            string map = "";
            if (!string.IsNullOrEmpty(a.MapId))
            {
                var m = MapRegistry.Find(a.MapId);
                map = m != null && !string.IsNullOrEmpty(m.DisplayName) ? m.DisplayName : a.MapId;
            }
            string rank = a.MinRank > 0 ? Progression.RankName(a.MinRank) : "";
            return AchievementRules.Qualifier(map, ChampionName(a.Champion), rank);
        }

        // Voraussetzungs-Zusatz " (nach allen Magier-Erfolgen)" bzw. " (nach „A“ und „B“)"; leer ohne Requires
        public static string RequiresText(AchievementDefinition a)
        {
            if (a == null || a.Requires == null || a.Requires.Length == 0) return "";
            var db = Instance;
            var titles = new List<string>();
            bool allOfChampion = a.Champion >= 0;
            foreach (var id in a.Requires)
            {
                if (string.IsNullOrEmpty(id)) continue;
                var r = db != null ? db.Find(id) : null;
                titles.Add(r != null ? r.Title : id);
                if (r == null || r.Champion != a.Champion) allOfChampion = false;
            }
            // „allen“ nur, wenn wirklich alle übrigen Erfolge dieses Champions gefordert sind
            if (allOfChampion && db != null)
                foreach (var o in db.Achievements)
                    if (o != null && o != a && o.Champion == a.Champion && Array.IndexOf(a.Requires, o.Id) < 0) { allOfChampion = false; break; }
            string s = AchievementRules.RequiresSuffix(titles, allOfChampion, ChampionName(a.Champion));
            return s.Length > 0 ? " " + s : "";
        }

        // Kurzer Auftrag für Sperrhinweise, z. B. "Erreiche Welle 6" (sonst wie GetConditionText);
        // Skin-Erfolge mit Zusätzen: "Erreiche Welle 10 als Magier"
        public static string GetGoalText(AchievementDefinition a)
        {
            if (a == null) return "";
            if (string.IsNullOrEmpty(a.Description) && a.Condition == AchievementCondition.ReachWave)
                return $"Erreiche Welle {a.Threshold}" + QualifierText(a) + RequiresText(a);
            return GetConditionText(a);
        }

        // Bedingungstext, z. B. "2 Buddies gleichzeitig auf Stufe 2"; Skin-Erfolge mit Zusätzen, z. B.
        // "Welle 10 als Magier erreichen", "Überstehe die Nacht … (Welle 20) im Walddorf als Bogenschütze"
        public static string GetConditionText(AchievementDefinition a)
        {
            if (a == null) return "";
            if (!string.IsNullOrEmpty(a.Description)) return a.Description;
            string q = QualifierText(a);
            string text;
            switch (a.Condition)
            {
                // Satz endet auf ein Verb (Infinitiv) → Zusatz davor
                case AchievementCondition.ReachWave:
                case AchievementCondition.DefeatBoss:
                case AchievementCondition.ShardsCollected:
                case AchievementCondition.BuildSuper:
                    text = AchievementRules.InsertBeforeLastWord(BaseConditionText(a), q);
                    break;
                default:
                    text = BaseConditionText(a) + q;
                    break;
            }
            return text + RequiresText(a);
        }

        private static string BaseConditionText(AchievementDefinition a)
        {
            int t = a.Threshold;
            switch (a.Condition)
            {
                case AchievementCondition.ReachWave:
                    return $"Welle {t} erreichen";
                case AchievementCondition.BaseBuddiesAtLevel:
                    return a.Element >= 0 && a.Element < ElementInfo.Names.Length
                        ? $"{t} {ElementInfo.Names[a.Element]}-Buddies gleichzeitig auf Stufe {a.Level}"
                        : $"{t} Buddies gleichzeitig auf Stufe {a.Level}";
                case AchievementCondition.FusionBuddiesOnField:
                    return $"{t} Fusions-Buddies gleichzeitig auf dem Feld";
                case AchievementCondition.DefeatBoss:
                    return t <= 1 ? "Einen Boss besiegen" : $"{t} Bosse in einem Spiel besiegen";
                case AchievementCondition.DefeatBossKinds:
                    return $"{t} verschiedene Boss-Arten besiegen (über alle Spiele)";
                case AchievementCondition.ShardsCollected:
                    return $"{t} Seelensplitter in einem Spiel einsammeln";
                case AchievementCondition.BuildSuper:
                    return t <= 1 ? "Ein Super-Elementar erschaffen" : $"{t} Super-Elementare in einem Spiel erschaffen";
                case AchievementCondition.SurviveDawn:
                    return $"Überstehe die Nacht bis zum Morgengrauen (Welle {SiegeLevels.DawnWave})";
            }
            return "";
        }
    }
}
