using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BlightedHorizon.Tests
{
    /// <summary>Tests en mode jeu : la logique tourne image après image comme sur le serveur.</summary>
    public class WorldPlayModeTests
    {
        [UnityTest] public IEnumerator Degradation_SansEntretienJusquALEffondrement()
        {
            float hp = BuildingRules.Health[BuildingRules.Wood]; int frames = 0;
            while (hp > 0f && frames < 1000) { hp -= BuildingRules.Decay(BuildingRules.Wood, 0.01f); frames++; yield return null; }
            Assert.LessOrEqual(hp, 0f); Assert.AreEqual(Mathf.CeilToInt(BuildingRules.DecayHours[BuildingRules.Wood] / 0.01f), frames, 1);
        }

        [UnityTest] public IEnumerator Entretien_ArmoireQuiSeVide()
        {
            Items.Creative = false; var cupboard = new Inventory(24); cupboard.Add("bois", 20); var debt = new Dictionary<string, float>(); int paidTicks = 0;
            for (int i = 0; i < 100; i++) { if (!BuildingRules.PayUpkeep(cupboard, BuildingRules.Upkeep(new[] { 1, 1 }, 0.1f), debt)) break; paidTicks++; yield return null; }
            Assert.AreEqual(10, paidTicks, "20 bois / (2 pièces × 10 bois/h × 0,1 h)"); Assert.AreEqual(0, cupboard.Count("bois"));
        }

        [UnityTest] public IEnumerator Sauvegarde_EcritureEtRelecturePendantLaPartie()
        {
            var dir = Path.Combine(Application.temporaryCachePath, "bh_playmode_" + System.Guid.NewGuid().ToString("N")); var path = Path.Combine(dir, "ile.json");
            var w = new WorldSave { seed = 77 }; for (int i = 0; i < 50; i++) w.blocks.Add(new WorldSave.Block { x = i, tier = (byte)(i % 5), health = 100f });
            WorldSave.Write(path, w); yield return null;
            var r = WorldSave.Read(path); Assert.AreEqual(50, r.blocks.Count); Assert.AreEqual(4, r.blocks[49].tier);
            WorldSave.Wipe(dir); Directory.Delete(dir); Assert.IsFalse(File.Exists(path));
        }
    }
}
