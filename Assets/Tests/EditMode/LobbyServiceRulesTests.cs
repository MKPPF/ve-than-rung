using System.Linq;
using NUnit.Framework;
using TopDownGame.Save;

namespace TopDownGame.Tests.EditMode
{
    public sealed class LobbyServiceRulesTests
    {
        [Test]
        public void WheelProbabilitiesMatchTheDisplayedWeights()
        {
            int[] counts = new int[LobbyServiceRules.WheelPrizes.Count];
            for (int roll = 0; roll < 100; roll++)
                counts[LobbyServiceRules.ResolveWheelPrize(roll)]++;
            Assert.That(counts, Is.EqualTo(LobbyServiceRules.WheelPrizes.Select(prize => prize.Weight)));
        }

        [Test]
        public void OldProgressDefaultsToEmptyPotionsAndAnUnownedMount()
        {
            const string save = "{\"currentMap\":\"Lobby\",\"maxHealth\":100,\"currentHealth\":50," +
                "\"currentMana\":50,\"gold\":42,\"baseDamage\":20,\"armor\":5,\"cooldownRate\":1}";
            Assert.That(ProgressSnapshot.TryDeserialize(save, out ProgressSnapshot snapshot), Is.True);
            Assert.That(snapshot.gold, Is.EqualTo(42));
            Assert.That(snapshot.healingPotions, Is.Zero);
            Assert.That(snapshot.manaTonics, Is.Zero);
            Assert.That(snapshot.travelRations, Is.Zero);
            Assert.That(snapshot.wardCharms, Is.Zero);
            Assert.That(snapshot.lisaMaterials, Is.EqualTo(new int[LobbyGoods.MaterialCount]));
            Assert.That(snapshot.merchantWardSeconds, Is.Zero);
            Assert.That(snapshot.quickLobbyGood, Is.EqualTo(LobbyGoodId.HealingPotion));
            Assert.That(snapshot.ownsTravelMount, Is.False);
        }

        [Test]
        public void SavedMaterialCountsAreBoundedAndCannotBeAssignedToQuickUse()
        {
            const string save = "{\"currentMap\":\"Lobby\",\"maxHealth\":100,\"currentHealth\":50," +
                "\"currentMana\":50,\"gold\":42,\"baseDamage\":20,\"armor\":5,\"cooldownRate\":1," +
                "\"potentialInitialized\":true,\"tutorialInitialized\":true," +
                "\"healingPotions\":3,\"lisaMaterials\":[-1,4,999],\"quickLobbyGood\":5}";
            Assert.That(ProgressSnapshot.TryDeserialize(save, out ProgressSnapshot snapshot), Is.True);
            Assert.That(snapshot.needsMigration, Is.True);
            Assert.That(snapshot.lisaMaterials, Is.EqualTo(new[] { 0, 4, LobbyGoods.MaterialCapacity, 0 }));
            Assert.That(snapshot.healingPotions, Is.EqualTo(3));
            Assert.That(snapshot.quickLobbyGood, Is.EqualTo(LobbyGoodId.HealingPotion));
        }

        [Test]
        public void OutOfRangeGoodsNormalizeWithoutLosingCampaign()
        {
            const string save = "{\"currentMap\":\"Lobby\",\"maxHealth\":100,\"currentHealth\":50," +
                "\"currentMana\":50,\"gold\":42,\"baseDamage\":20,\"armor\":5,\"cooldownRate\":1," +
                "\"tutorialInitialized\":true,\"potentialInitialized\":true," +
                "\"manaTonics\":99,\"travelRations\":-1,\"wardCharms\":99,\"merchantWardSeconds\":90,\"quickLobbyGood\":99}";
            Assert.That(ProgressSnapshot.TryDeserialize(save, out ProgressSnapshot snapshot), Is.True);
            Assert.That(snapshot.needsMigration, Is.True);
            Assert.That(snapshot.gold, Is.EqualTo(42));
            Assert.That(snapshot.manaTonics, Is.EqualTo(LobbyGoods.ManaTonicCapacity));
            Assert.That(snapshot.travelRations, Is.Zero);
            Assert.That(snapshot.wardCharms, Is.EqualTo(LobbyGoods.WardCharmCapacity));
            Assert.That(snapshot.merchantWardSeconds, Is.EqualTo(LobbyGoods.WardSeconds));
            Assert.That(snapshot.quickLobbyGood, Is.EqualTo(LobbyGoodId.HealingPotion));
        }
    }
}
