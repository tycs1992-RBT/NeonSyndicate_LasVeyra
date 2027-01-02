using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The Crystal War save block (CrystalWarSave): its fields are frozen like SaveData's (later sprints only append), a
    /// fresh block has the defaults an old save needs (version 1, nothing claimed, no Strains), and a JsonUtility round
    /// trip keeps every field (that last test needs the engine). Unity NOT RUN here.
    /// </summary>
    public sealed class CrystalWarSaveTests
    {
        /// <summary>Every shipped CrystalWarSave field with its type. Append new fields here; never edit or remove a line.</summary>
        private static readonly string[] WarFields =
        {
            "Version:Int32", "Keeps:List<CrystalWarKeepSave>", "StrainsOwned:List<String>", "Sockets:List<String>",
            "HearthLevels:Int32[]", "HearthOffline:Boolean", "NightsWon:Int32", "NightsLost:Int32", "LastNightDay:Int32", "NightChest:Int32",
            "HearthGuard:Int32", "LastReportDay:Int32", "LastSkirmishDay:Int32", "LastSurgeDay:Int32",
            "PendingEchoes:List<String>", "Serial:Int32", "CoreLevel:Int32", "Battle:BattleSave",
            "Horde:HordeSave", "Heartfall:HeartfallSave"
        };

        private static readonly string[] KeepFields =
        {
            "Id:String", "State:Int32", "FirstSiphonDone:Boolean", "SiphonFull:Boolean", "Level:Int32", "ClaimedAt:Single",
            "AttackAt:Single", "Announced:Boolean", "Attacks:Int32", "AftershockUntil:Single", "ShatteredAt:Single", "TributeDays:Single"
        };

        private static readonly string[] BattleFields =
        {
            "Version:Int32", "Main:Int32", "Off:Int32", "Forms:Int32", "FormUse:Int32[]", "Quick:Int32[]", "Facet:Int32[]", "FacetOpen:Int32[]",
            "PlaceState:Int32[]", "PlaceTaught:Int32", "ObjOpen:Int32[]", "NodeDay:Int32", "Steles:Int32", "NodesCut:Int32",
            "PowerUse:Int32[]", "PetXp:Int32[]", "HeartXp:Int32[]", "Trials:Int32", "Taught:Int32", "Once:Int32", "TrialBest:Single[]",
            "Fusions:Int32", "Answers:Int32[]", "TrialMedal:Int32[]", "Ring:Int32",
            "Shells:List<LootGauntletSave>", "Worn:Int32[]", "ShellSerial:Int32", "NamedFound:Int32",
            "Artifacts:Int32", "Artifact:Int32", "ArtifactNew:Int32"
        };

        [Test]
        public void TheWarBlockOnlyEverGrows()
        {
            Check(typeof(BattleSave), BattleFields);
            Check(typeof(CrystalWarSave), WarFields);
            Check(typeof(CrystalWarKeepSave), KeepFields);
        }

        [Test]
        public void AFreshBlockSuitsAnOldSave()
        {
            CrystalWarSave s = new CrystalWarSave();
            Assert.That(s.Version, Is.EqualTo(1));
            Assert.That(s.Keeps, Is.Empty);
            Assert.That(s.StrainsOwned, Is.Empty);
            Assert.That(s.Sockets, Is.Empty);
            Assert.That(s.PendingEchoes, Is.Empty);
            CrystalWarKeepSave k = new CrystalWarKeepSave();
            Assert.That(k.State, Is.EqualTo((int)SiegeState.Dormant));
            Assert.That(k.Level, Is.EqualTo(1));
            Assert.That(k.AttackAt, Is.EqualTo(-1f));
            Assert.That(k.ClaimedAt, Is.EqualTo(-1f));
            Assert.That(k.ShatteredAt, Is.EqualTo(-1f));
            Assert.That(k.AftershockUntil, Is.EqualTo(-1f));
            Assert.That((int)SiegeState.Rebuilding, Is.EqualTo(6), "state numbers are saved: never renumber");
        }

        [Test]
        [Category(TestData.NeedsEngine)]
        public void JsonKeepsEveryField()
        {
            SiegeBook b = new SiegeBook(CrystalWarSiegeBookTests.ReadCatalog(), TestData.DefaultSeed);
            b.Begin("keep_ember_court", true, false);
            for (int i = 0; i < 3; i++) b.DestroyPylon("keep_ember_court", i);
            b.DebugFillSiphon("keep_ember_court");
            b.Choose("keep_ember_court", SiegeChoice.Claim, 12f);
            b.InfuseEcho(StrainRules.Chainflare, true);
            CrystalWarSave s = b.Capture();
            string json = JsonUtility.ToJson(s, true);
            CrystalWarSave back = JsonUtility.FromJson<CrystalWarSave>(json);
            Assert.That(CrystalWarSiegeBookTests.Describe(back), Is.EqualTo(CrystalWarSiegeBookTests.Describe(s)));
        }

        private static void Check(Type type, string[] frozen)
        {
            Dictionary<string, string> now = new Dictionary<string, string>();
            foreach (FieldInfo f in type.GetFields(BindingFlags.Public | BindingFlags.Instance)) now[f.Name] = TypeName(f.FieldType);
            foreach (string entry in frozen)
            {
                string[] parts = entry.Split(':');
                string found;
                Assert.That(now.TryGetValue(parts[0], out found), Is.True, type.Name + "." + parts[0] + " was renamed or removed. Only append new fields.");
                Assert.That(found, Is.EqualTo(parts[1]), type.Name + "." + parts[0] + " changed type. Add a new field instead.");
            }
            Assert.That(now.Count, Is.EqualTo(frozen.Length), type.Name + " gained a field: add it to the frozen list in this test.");
        }

        private static string TypeName(Type t)
        {
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>)) return "List<" + t.GetGenericArguments()[0].Name + ">";
            return t.Name;
        }
    }
}
