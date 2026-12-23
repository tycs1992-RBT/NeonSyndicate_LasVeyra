using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The tailored gear pieces on Malik: which file each gear slot shows, how slot names are read, and that every file is there.</summary>
    public class LookGearTests
    {
        [Test]
        public void EverySetHasItsOwnKeyInTheOrderTheSavesStore()
        {
            Assert.AreEqual(GearSystem.SetNames.Length, LookGearRules.Keys.Length);
            Assert.AreEqual(LookGearRules.Keys.Length, new HashSet<string>(LookGearRules.Keys).Count);
            for (int i = 0; i < LookGearRules.Keys.Length; i++)
            {
                // "vanta" stands for "Vanta Shroud", "rift" for "Rift Walker" and so on.
                string plain = GearSystem.SetNames[i].ToLowerInvariant();
                StringAssert.Contains(LookGearRules.Keys[i], plain, "set " + i);
            }
            Assert.AreEqual((int)GearSlot.Striders + 1, LookGearRules.Parts.Length);
        }

        [Test]
        public void WithoutASetNothingIsReplaced()
        {
            int[] none = { -1, -1, -1, -1 };
            Assert.IsFalse(LookGearRules.Any(none));
            Assert.IsFalse(LookGearRules.Any(null));
            for (int part = 0; part < LookGearRules.Parts.Length; part++) Assert.IsNull(LookGearRules.File(part, none));
            Assert.IsNull(LookGearRules.File(0, null));
            Assert.IsNull(LookGearRules.File(9, none));
        }

        [Test]
        public void MixedGearShowsMixedAndHisOwnClothesFillTheRest()
        {
            int[] shell = { -1, 4, -1, -1 };
            Assert.IsNull(LookGearRules.File(0, shell), "no visor, no helmet");
            Assert.AreEqual("malik_stoneward_shell", LookGearRules.File(1, shell));
            Assert.AreEqual("malik_base_hands", LookGearRules.File(2, shell));
            Assert.AreEqual("malik_base_legs", LookGearRules.File(3, shell));
            int[] arms = { 2, -1, 6, -1 };
            Assert.AreEqual("malik_rift_helm", LookGearRules.File(0, arms));
            Assert.AreEqual("malik_slim_shell", LookGearRules.File(1, arms), "close sleeves under the bracers of a set");
            Assert.AreEqual("malik_resonant_hands", LookGearRules.File(2, arms));
            int[] unknown = { 42, -1, -1, -1 };
            Assert.IsNull(LookGearRules.File(0, unknown), "a set from a newer save must not break the look");
        }

        [Test]
        public void RarityCrystalsLeaveThePlatesOfASetFree()
        {
            for (int rarity = 0; rarity <= (int)Rarity.Mythic; rarity++) Assert.AreEqual(1f, LookGearRules.Growth(-1, rarity), "plain gear grows as before");
            HashSet<Color> lights = new HashSet<Color>();
            for (int set = 0; set < LookGearRules.Keys.Length; set++)
            {
                Assert.AreEqual(0f, LookGearRules.Growth(set, (int)Rarity.Epic));
                Assert.Greater(LookGearRules.Growth(set, (int)Rarity.Legendary), 0f);
                Assert.Greater(LookGearRules.Growth(set, (int)Rarity.Mythic), LookGearRules.Growth(set, (int)Rarity.Legendary));
                Assert.Less(LookGearRules.Growth(set, (int)Rarity.Mythic), 1f);
                lights.Add(LookGearRules.Light(set));
            }
            Assert.AreEqual(LookGearRules.Keys.Length, lights.Count, "every set has a light of its own");
        }

        [Test]
        public void SlotNamesCarryTheirColour()
        {
            string cloth;
            Color colour;
            Assert.IsTrue(LookGearRules.Split("leather2#33271f", out cloth, out colour));
            Assert.AreEqual("leather2", cloth);
            Assert.AreEqual(0x33 / 255f, colour.r, 1e-4f);
            Assert.AreEqual(0x27 / 255f, colour.g, 1e-4f);
            Assert.AreEqual(0x1f / 255f, colour.b, 1e-4f);
            Assert.IsFalse(LookGearRules.Split("coat", out cloth, out colour));
            Assert.AreEqual("coat", cloth);
            Assert.IsFalse(LookGearRules.Split("steel#12", out cloth, out colour));
            Assert.AreEqual("steel", cloth);
            Assert.IsFalse(LookGearRules.Split(null, out cloth, out colour));
        }

        [Test]
        public void EveryPieceIsInTheProjectAndFitsTheShader()
        {
            List<string> files = new List<string>();
            for (int set = 0; set < LookGearRules.Keys.Length; set++)
                for (int part = 0; part < LookGearRules.Parts.Length; part++) files.Add(LookGearRules.File(part, new[] { set, set, set, set }));
            for (int part = 1; part < LookGearRules.Parts.Length; part++) files.Add(LookGearRules.File(part, new[] { 0, -1, -1, -1 }));
            files.Add(LookGearRules.File(1, new[] { -1, -1, 0, -1 }));
            string folder = Path.Combine(Application.dataPath, "NeonSyndicate/Resources/Look/Wardrobe");
            foreach (string name in files)
            {
                string path = Path.Combine(folder, name + ".bytes");
                Assert.IsTrue(System.IO.File.Exists(path), name);
                using (BinaryReader r = new BinaryReader(System.IO.File.OpenRead(path)))
                {
                    Assert.AreEqual("LKW3", Encoding.ASCII.GetString(r.ReadBytes(4)), name);
                    r.BaseStream.Position += 12;
                    int bones = r.ReadInt32();
                    for (int i = 0; i < bones; i++) r.ReadBytes(r.ReadInt32());
                    int slots = r.ReadInt32();
                    Assert.LessOrEqual(slots, 10, name + ": the shader knows ten kinds of cloth per piece");
                    for (int i = 0; i < slots; i++) r.ReadBytes(r.ReadInt32());
                    Assert.GreaterOrEqual(r.ReadInt32(), 1, name);
                    int points = r.ReadInt32(), faces = r.ReadInt32();
                    Assert.That(points, Is.InRange(3, 65535), name);
                    Assert.Greater(faces, 0, name);
                }
            }
        }
    }
}
