using System.Collections.Generic;
using NUnit.Framework;

namespace ElementalBuddies.Tests
{
    // Skin-Erfolge: Filter (Champion/Stufe/Map/Voraussetzungen), Text-Bausteine, Besitz-/Sperrregel im Shop.
    // Champion als Zahl (ChampionClass: Mage 0, Knight 1, Archer 2, Berserker 3, Shaman 4), Rang 1 Leicht … 3 Schwer.
    public class AchievementRulesTests
    {
        private static readonly string[] None = new string[0];
        private static readonly string[] MageFour = { "mage_apprentice", "mage_fusion", "mage_bosses", "mage_dawn" };

        [Test]
        public void Ungebunden_ImmerPruefbar()
        {
            Assert.IsFalse(AchievementRules.IsBound(-1, 0, "", None));
            Assert.IsFalse(AchievementRules.IsBound(-1, 0, null, null));
            Assert.IsFalse(AchievementRules.IsBound(-1, 0, "", new[] { "", null }), "leere Ids zählen nicht");
            for (int c = 0; c < 5; c++)
                Assert.IsTrue(AchievementRules.Eligible(-1, 0, "", None, c, 1, "city", null));
        }

        [Test]
        public void Gebunden_JedeEinschraenkung()
        {
            Assert.IsTrue(AchievementRules.IsBound(0, 0, "", None));
            Assert.IsTrue(AchievementRules.IsBound(-1, 3, "", None));
            Assert.IsTrue(AchievementRules.IsBound(-1, 0, "forest", None));
            Assert.IsTrue(AchievementRules.IsBound(-1, 0, "", new[] { "x" }));
        }

        [Test]
        public void Champion_NurDerGespielte()
        {
            Assert.IsTrue(AchievementRules.Eligible(0, 0, "", None, 0, 2, "city", null));
            Assert.IsFalse(AchievementRules.Eligible(0, 0, "", None, 1, 2, "city", null));
            Assert.IsFalse(AchievementRules.Eligible(4, 0, "", None, 3, 2, "city", null));
        }

        [Test]
        public void MinRank_SchwerNurAufSchwer()
        {
            Assert.IsFalse(AchievementRules.Eligible(0, 3, "", None, 0, 1, "city", null));
            Assert.IsFalse(AchievementRules.Eligible(0, 3, "", None, 0, 2, "city", null));
            Assert.IsTrue(AchievementRules.Eligible(0, 3, "", None, 0, 3, "city", null));
        }

        [Test]
        public void Map_NurDieGeforderte_OhneGrossKlein()
        {
            Assert.IsFalse(AchievementRules.Eligible(2, 0, "forest", None, 2, 2, "city", null));
            Assert.IsTrue(AchievementRules.Eligible(2, 0, "forest", None, 2, 2, "forest", null));
            Assert.IsTrue(AchievementRules.Eligible(2, 0, "forest", None, 2, 2, "Forest", null));
            Assert.IsFalse(AchievementRules.Eligible(2, 0, "forest", None, 2, 2, null, null));
        }

        [Test]
        public void Requires_AlleNoetig()
        {
            var done = new HashSet<string> { "mage_apprentice", "mage_fusion", "mage_bosses" };
            Assert.IsFalse(AchievementRules.Eligible(0, 3, "", MageFour, 0, 3, "city", done.Contains), "einer fehlt");
            done.Add("mage_dawn");
            Assert.IsTrue(AchievementRules.Eligible(0, 3, "", MageFour, 0, 3, "city", done.Contains));
            Assert.IsFalse(AchievementRules.Eligible(0, 3, "", MageFour, 0, 3, "city", null), "ohne Abfrage gilt nichts als erreicht");
        }

        [Test]
        public void UnlockAllRank_MindestensMinRank()
        {
            Assert.AreEqual(3, AchievementRules.UnlockAllRank(1, 3, 3), "Gold bekommt Schwer");
            Assert.AreEqual(2, AchievementRules.UnlockAllRank(2, 0, 3));
            Assert.AreEqual(3, AchievementRules.UnlockAllRank(3, 0, 3));
            Assert.AreEqual(3, AchievementRules.UnlockAllRank(5, 0, 3), "begrenzt auf MaxRank");
        }

        // ---------------- Texte ----------------

        [Test]
        public void Qualifier_Reihenfolge_MapChampionStufe()
        {
            Assert.AreEqual("", AchievementRules.Qualifier("", "", ""));
            Assert.AreEqual(" als Magier", AchievementRules.Qualifier(null, "Magier", null));
            Assert.AreEqual(" im Walddorf als Bogenschütze", AchievementRules.Qualifier("Walddorf", "Bogenschütze", ""));
            Assert.AreEqual(" als Magier auf Schwer", AchievementRules.Qualifier("", "Magier", "Schwer"));
        }

        [Test]
        public void MapPhrase_Artikel()
        {
            Assert.AreEqual("im Walddorf", AchievementRules.MapPhrase("Walddorf"));
            Assert.AreEqual("in der Stadt", AchievementRules.MapPhrase("Stadt"));
            Assert.AreEqual("auf der Map „Untote“", AchievementRules.MapPhrase("Untote"));
            Assert.AreEqual("", AchievementRules.MapPhrase(""));
        }

        [Test]
        public void InsertBeforeLastWord_VorDasVerb()
        {
            Assert.AreEqual("Welle 10 als Magier erreichen", AchievementRules.InsertBeforeLastWord("Welle 10 erreichen", " als Magier"));
            Assert.AreEqual("2 Bosse in einem Spiel als Berserker besiegen",
                AchievementRules.InsertBeforeLastWord("2 Bosse in einem Spiel besiegen", " als Berserker"));
            Assert.AreEqual("Welle 10 erreichen", AchievementRules.InsertBeforeLastWord("Welle 10 erreichen", ""));
            Assert.AreEqual("Text als X", AchievementRules.InsertBeforeLastWord("Text", " als X"));
        }

        [Test]
        public void RequiresSuffix_AlleDesChampions_OderTitel()
        {
            var titles = new List<string> { "A", "B", "C", "D" };
            Assert.AreEqual("(nach allen Magier-Erfolgen)", AchievementRules.RequiresSuffix(titles, true, "Magier"));
            Assert.AreEqual("(nach allen Bogenschützen-Erfolgen)", AchievementRules.RequiresSuffix(titles, true, "Bogenschütze"));
            Assert.AreEqual("(nach allen Schamanen-Erfolgen)", AchievementRules.RequiresSuffix(titles, true, "Schamane"));
            Assert.AreEqual("(nach allen Schwertkämpfer-Erfolgen)", AchievementRules.RequiresSuffix(titles, true, "Schwertkämpfer"));
            Assert.AreEqual("(nach „A“)", AchievementRules.RequiresSuffix(new List<string> { "A" }, false, "Magier"));
            Assert.AreEqual("(nach „A“, „B“ und „C“)", AchievementRules.RequiresSuffix(new List<string> { "A", "B", "C" }, false, ""));
            Assert.AreEqual("", AchievementRules.RequiresSuffix(new List<string>(), true, "Magier"));
            Assert.AreEqual("", AchievementRules.RequiresSuffix(null, true, "Magier"));
        }

        // ---------------- Besitz ----------------

        [Test]
        public void IsOwned_StandardBesitzOderErfolg()
        {
            Assert.IsTrue(AchievementRules.IsOwned(true, false, "", false), "Standard");
            Assert.IsTrue(AchievementRules.IsOwned(false, true, "mage_gold", false), "Altbesitz bleibt");
            Assert.IsTrue(AchievementRules.IsOwned(false, false, "mage_gold", true), "Erfolg erreicht");
            Assert.IsFalse(AchievementRules.IsOwned(false, false, "mage_gold", false));
            Assert.IsFalse(AchievementRules.IsOwned(false, false, "", true), "ohne Erfolgs-Id zählt kein Erfolg");
        }

        [Test]
        public void AchievementLocked_NurMitIdUndOhneBesitz()
        {
            Assert.IsTrue(AchievementRules.IsAchievementLocked("mage_dawn", false));
            Assert.IsFalse(AchievementRules.IsAchievementLocked("mage_dawn", true));
            Assert.IsFalse(AchievementRules.IsAchievementLocked("", false), "Kauf-Items ohne Erfolg bleiben holbar");
            Assert.IsFalse(AchievementRules.IsAchievementLocked(null, false));
        }
    }
}
