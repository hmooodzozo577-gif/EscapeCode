using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeCode.Tests
{
    public class ArabicShaperTests
    {
        [Test]
        public void ShapesJoiningLettersIntoContextualForms()
        {
            // "سلام": seen(initial) lam+alef ligature(final) meem(isolated)
            string shaped = ArabicShaper.Shape("سلام");
            Assert.AreEqual("ﺳﻼﻡ", shaped);
        }

        [Test]
        public void IsolatedLetterUsesIsolatedForm()
        {
            Assert.AreEqual("ﺏ", ArabicShaper.Shape("ب"));
        }

        [Test]
        public void MedialAndFinalFormsAreUsed()
        {
            // "بيت" = beh(initial) yeh(medial) teh(final)
            Assert.AreEqual("ﺑﻴﺖ", ArabicShaper.Shape("بيت"));
        }

        [Test]
        public void RightJoiningLetterBreaksTheChain()
        {
            // "دار": dal(isolated) alef(isolated, dal does not join forward) reh(isolated)
            Assert.AreEqual("ﺩﺍﺭ", ArabicShaper.Shape("دار"));
        }

        [Test]
        public void LatinTextIsUnchanged()
        {
            Assert.AreEqual("Hello 123", ArabicShaper.Shape("Hello 123"));
        }

        [Test]
        public void DiacriticsAreRemoved()
        {
            Assert.AreEqual(ArabicShaper.Shape("ب"), ArabicShaper.Shape("بَ"));
        }
    }

    public class BidiTests
    {
        [Test]
        public void ArabicRunIsReversed()
        {
            Assert.AreEqual("ﺖﺑﺏ", BidiFormatter.ToVisual("ﺏﺑﺖ"));
        }

        [Test]
        public void NumbersKeepLeftToRightOrder()
        {
            string visual = BidiFormatter.ToVisual("ﺏﺑ 12/45");
            Assert.IsTrue(visual.StartsWith("12/45 "), visual);
            Assert.IsTrue(visual.EndsWith("ﺑﺏ"), visual);
        }

        [Test]
        public void LatinWordsKeepOrderInsideArabic()
        {
            string visual = BidiFormatter.ToVisual("ﺏ W A S D ﺑ");
            Assert.IsTrue(visual.Contains("W A S D"), visual);
            Assert.AreEqual('ﺑ', visual[0]);
            Assert.AreEqual('ﺏ', visual[visual.Length - 1]);
        }

        [Test]
        public void BracketsAreMirroredInRtlRuns()
        {
            string visual = BidiFormatter.ToVisual("ﺏ (1/2)");
            Assert.AreEqual("(1/2) ﺏ", visual);
        }

        [Test]
        public void TrailingPunctuationEndsOnTheLeft()
        {
            string visual = BidiFormatter.ToVisual("ﺏﺑ!");
            Assert.AreEqual('!', visual[0]);
        }
    }

    public class LocalizationTableTests
    {
        TextAsset table;

        [OneTimeSetUp]
        public void Load()
        {
            table = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Localization/strings.txt");
            Assert.IsNotNull(table, "Localization table missing");
            LocalizationManager.LoadTable(table.text);
        }

        [Test]
        public void EveryKeyHasEnglishAndArabic()
        {
            var keys = LocalizationManager.Keys.ToList();
            Assert.Greater(keys.Count, 60);
            foreach (var key in keys)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(LocalizationManager.Get(key, Language.English)), key + " en");
                Assert.IsFalse(string.IsNullOrWhiteSpace(LocalizationManager.Get(key, Language.Arabic)), key + " ar");
            }
        }

        [Test]
        public void RequiredKeysExist()
        {
            string[] required =
            {
                "menu.play", "menu.level_select", "menu.settings", "menu.quit", "level1.title", "level5.title",
                "fail.title", "victory.title", "settings.language", "pause.resume", "objective.chip", "objective.exit",
                "hint.move", "complete.next", "levelselect.locked", "common.back", "story.text"
            };
            foreach (var key in required) Assert.IsTrue(LocalizationManager.HasKey(key), key);
        }

        [Test]
        public void SpecificationArabicStrings()
        {
            Assert.AreEqual("العب", LocalizationManager.Get("menu.play", Language.Arabic));
            Assert.AreEqual("نجحت في الهروب!", LocalizationManager.Get("victory.title", Language.Arabic));
            Assert.AreEqual("المفتاح الأول", LocalizationManager.Get("level1.title", Language.Arabic));
            Assert.AreEqual("You Escaped!", LocalizationManager.Get("victory.title", Language.English));
        }

        [Test]
        public void FormattedKeysAcceptArguments()
        {
            LocalizationManager.SetLanguage(Language.English, false);
            Assert.AreEqual("LEVEL 3", LocalizationManager.Format("level.label", 3));
            Assert.AreEqual("Collect the code chips (1/2)", LocalizationManager.Format("objective.chips", 1, 2));
        }

        [Test]
        public void MissingKeyFallsBackToKey()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Assert.AreEqual("no.such.key", LocalizationManager.Get("no.such.key"));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
        }

        [Test]
        public void EveryArabicStringShapesWithoutLooseLetters()
        {
            foreach (var key in LocalizationManager.Keys)
            {
                string shaped = ArabicShaper.Shape(LocalizationManager.Get(key, Language.Arabic));
                foreach (char c in shaped)
                    Assert.IsFalse(c >= 'ء' && c <= 'ي' && c != 'ـ', $"{key}: unshaped letter U+{(int)c:X4}"); // U+0640 tatweel is a joiner, not a letter
            }
        }
    }
}
