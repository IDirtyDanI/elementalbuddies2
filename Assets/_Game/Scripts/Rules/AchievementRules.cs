using System;
using System.Collections.Generic;

namespace ElementalBuddies
{
    // Erfolge – reine Regeln (ohne Szene, EditMode-getestet in AchievementRulesTests):
    // 1) Einschränkungen der Skin-Erfolge (AchievementDefinition.Champion/MinRank/MapId/Requires): Darf der Erfolg im
    //    laufenden Spiel geprüft werden (Eligible)? Gebundene Erfolge (IsBound) werden nie rückwirkend aus der
    //    champion-/map-unabhängigen Bestwelle vergeben.
    // 2) Text-Bausteine: „ im Walddorf als Bogenschütze auf Schwer“, „(nach allen Magier-Erfolgen)“.
    // Champion = (int)ChampionClass (Mage 0 … Shaman 4, -1 = jeder), Rang = Progression-Rang (1 Leicht, 2 Normal, 3 Schwer).
    public static class AchievementRules
    {
        // Hat der Erfolg irgendeine Einschränkung (Champion, Mindeststufe, Map, Voraussetzungen)?
        public static bool IsBound(int requiredChampion, int minRank, string requiredMap, IList<string> requires)
        {
            if (requiredChampion >= 0 || minRank > 0 || !string.IsNullOrEmpty(requiredMap)) return true;
            if (requires != null)
                foreach (var id in requires)
                    if (!string.IsNullOrEmpty(id)) return true;
            return false;
        }

        // Darf der Erfolg mit diesem Champion/Rang/dieser Map geprüft werden? isAchieved(id) = Voraussetzung auf
        // beliebiger Stufe erreicht (null = keine Voraussetzung erfüllt). Leere Ids in requires werden ignoriert.
        public static bool Eligible(int requiredChampion, int minRank, string requiredMap, IList<string> requires,
                                    int champion, int rank, string mapId, Func<string, bool> isAchieved)
        {
            if (requiredChampion >= 0 && requiredChampion != champion) return false;
            if (minRank > 0 && rank < minRank) return false;
            if (!string.IsNullOrEmpty(requiredMap) && !string.Equals(requiredMap, mapId, StringComparison.OrdinalIgnoreCase)) return false;
            if (requires != null)
                foreach (var id in requires)
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    if (isAchieved == null || !isAchieved(id)) return false;
                }
            return true;
        }

        // Rang, mit dem „Alle freischalten“ einen Erfolg setzt: mindestens seine Mindeststufe (Gold-Erfolg = Schwer)
        public static int UnlockAllRank(int rank, int minRank, int maxRank) => Math.Min(maxRank, Math.Max(rank, minRank));

        // ---------------- Texte ----------------

        // Ortsangabe einer Map: „in der Stadt“, „im Walddorf“, sonst „auf der Map „X““
        public static string MapPhrase(string mapName)
        {
            if (string.IsNullOrEmpty(mapName)) return "";
            if (mapName == "Stadt") return "in der Stadt";
            if (mapName.EndsWith("dorf", StringComparison.Ordinal) || mapName.EndsWith("wald", StringComparison.Ordinal)) return "im " + mapName;
            return "auf der Map „" + mapName + "“";
        }

        // Einschränkungs-Zusatz mit führendem Leerzeichen, z. B. " im Walddorf als Bogenschütze auf Schwer"; leer = keiner.
        // Teile mit leerem Namen entfallen.
        public static string Qualifier(string mapName, string championName, string rankName)
        {
            string s = "";
            if (!string.IsNullOrEmpty(mapName)) s += " " + MapPhrase(mapName);
            if (!string.IsNullOrEmpty(championName)) s += " als " + championName;
            if (!string.IsNullOrEmpty(rankName)) s += " auf " + rankName;
            return s;
        }

        // Zusatz vor das letzte Wort setzen (Infinitiv am Satzende): „Welle 10 erreichen“ → „Welle 10 als Magier erreichen“
        public static string InsertBeforeLastWord(string text, string qualifier)
        {
            if (string.IsNullOrEmpty(qualifier)) return text ?? "";
            if (string.IsNullOrEmpty(text)) return qualifier.TrimStart();
            int i = text.LastIndexOf(' ');
            if (i <= 0) return text + qualifier;
            return text.Substring(0, i) + qualifier + text.Substring(i);
        }

        // Bestimmungswort für Komposita: „Bogenschütze“ → „Bogenschützen“ (-Erfolge), „Magier“ bleibt
        public static string CompoundStem(string championName)
        {
            if (string.IsNullOrEmpty(championName)) return "";
            return championName.EndsWith("e", StringComparison.Ordinal) ? championName + "n" : championName;
        }

        // Voraussetzungs-Zusatz: alle vom eigenen Champion → „(nach allen Magier-Erfolgen)“, sonst die Titel
        // („(nach „A“ und „B“)“); leer ohne Voraussetzungen
        public static string RequiresSuffix(IList<string> requiredTitles, bool allOfChampion, string championName)
        {
            if (requiredTitles == null || requiredTitles.Count == 0) return "";
            if (allOfChampion && !string.IsNullOrEmpty(championName)) return "(nach allen " + CompoundStem(championName) + "-Erfolgen)";
            var quoted = new List<string>();
            foreach (var t in requiredTitles)
                if (!string.IsNullOrEmpty(t)) quoted.Add("„" + t + "“");
            if (quoted.Count == 0) return "";
            if (quoted.Count == 1) return "(nach " + quoted[0] + ")";
            return "(nach " + string.Join(", ", quoted.GetRange(0, quoted.Count - 1).ToArray()) + " und " + quoted[quoted.Count - 1] + ")";
        }

        // ---------------- Besitz (Shop) ----------------

        // Item besessen: Standard ∨ in der Besitzliste ∨ Erfolg gesetzt und (auf beliebiger Stufe) erreicht
        public static bool IsOwned(bool isStandard, bool inOwnedList, string achievementId, bool achievementReached) =>
            isStandard || inOwnedList || (!string.IsNullOrEmpty(achievementId) && achievementReached);

        // Durch einen (noch fehlenden) Erfolg gesperrt? Dann kein „Holen“ möglich
        public static bool IsAchievementLocked(string achievementId, bool owned) => !string.IsNullOrEmpty(achievementId) && !owned;
    }
}
