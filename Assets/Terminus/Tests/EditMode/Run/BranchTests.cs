// 분기 (옛 '초월'): 단계 규칙 / 직업별 해금 / 전투(체력·공격·마리 수·광폭화) / 재화 감소 / 정산 판매가
using System;
using System.Linq;
using NUnit.Framework;
using Terminus.Combat;
using Terminus.Data;
using Terminus.Dungeon;
using Terminus.Map;
using Terminus.Run;

namespace Terminus.Tests
{
    public class BranchTests
    {
        [OneTimeSetUp]
        public void LoadData() => TestData.LoadGameData();

        [Test]
        public void Rules_AreCumulative()
        {
            Assert.AreEqual(0f, BranchRules.MonsterHealthBonus(0, true));
            Assert.AreEqual(0.2f, BranchRules.MonsterHealthBonus(1, false), 1e-6);
            Assert.AreEqual(0.2f, BranchRules.MonsterHealthBonus(6, true), 1e-6);
            Assert.AreEqual(0.25f, BranchRules.MonsterHealthBonus(7, true), 1e-6, "7: 가디언·보스 +5% 더");
            Assert.AreEqual(0.2f, BranchRules.MonsterHealthBonus(8, false), 1e-6, "일반 몬스터는 그대로");

            Assert.AreEqual(0, BranchRules.MonsterAttackBonus(1));
            Assert.AreEqual(1, BranchRules.MonsterAttackBonus(2));
            Assert.AreEqual(2, BranchRules.MonsterAttackBonus(8), "8: +1 더");

            Assert.AreEqual(0.3f, BranchRules.RestHealRatio(4, 0.3f), 1e-6);
            Assert.AreEqual(0.15f, BranchRules.RestHealRatio(5, 0.3f), 1e-6, "12-11: 5단계로");

            Assert.AreEqual(1f, BranchRules.FloorClearHealRatio(3));
            Assert.AreEqual(0.8f, BranchRules.FloorClearHealRatio(4), 1e-6, "12-11: 4단계로");

            Assert.AreEqual(10, BranchRules.ScaleCurrencyIncome(2, 10));
            Assert.AreEqual(8, BranchRules.ScaleCurrencyIncome(3, 10));
            Assert.AreEqual(1, BranchRules.ScaleCurrencyIncome(3, 1), "1 은 0 으로 안 만듦");
            Assert.AreEqual(-30, BranchRules.ScaleCurrencyIncome(3, -30), "쓰는 쪽은 그대로");

            Assert.AreEqual(100, BranchRules.ShopPrice(5, 100));
            Assert.AreEqual(120, BranchRules.ShopPrice(6, 100));
            Assert.AreEqual(0, BranchRules.ShopPrice(6, 0), "가격 없는 것은 그대로");

            Assert.AreEqual(0, BranchRules.MinNormalMonsters(5));
            Assert.AreEqual(2, BranchRules.MinNormalMonsters(6));

            Assert.IsFalse(BranchRules.EnrageThisCycle(6, 5));
            CollectionAssert.AreEqual(new[] { 5, 7, 9 }, Enumerable.Range(1, 10).Where(c => BranchRules.EnrageThisCycle(7, c)).ToArray());

            Assert.AreEqual(1.8f, BranchRules.SellPriceScale(8), 1e-6);
            Assert.AreEqual(BranchRules.MaxLevel, BranchRules.NextUnlock(BranchRules.MaxLevel), "최대에서 더 안 올라감");
        }

        static ProfileService NewProfile(MemorySaveStorage storage)
        {
            var p = new ProfileService(storage, new RunXmlTestSerializer(), new Random(9), UpgradeSettings.Default);
            p.Load();
            return p;
        }

        [Test]
        public void Unlock_PerClass_SavedAndKeptByUpgradeReset()
        {
            var storage = new MemorySaveStorage();
            var profile = NewProfile(storage);
            Assert.AreEqual(0, profile.GetBranchUnlocked(CharacterClass.Paladin));

            Assert.IsTrue(profile.UnlockBranchAfterClear(CharacterClass.Paladin, 0));
            Assert.IsFalse(profile.UnlockBranchAfterClear(CharacterClass.Paladin, 0), "낮은 분기를 또 깨도 그대로");
            Assert.AreEqual(1, profile.GetBranchUnlocked(CharacterClass.Paladin));
            Assert.AreEqual(0, profile.GetBranchUnlocked(CharacterClass.Fighter), "직업마다 따로");

            profile.ResetUpgrades();
            var reloaded = NewProfile(storage);
            Assert.AreEqual(1, reloaded.GetBranchUnlocked(CharacterClass.Paladin), "저장되고, 강화 초기화에도 남음");

            // 서버에 알린 강화로 파티 최대를 정함
            var run = new RunPlayer(new Random(1), "P");
            run.SetReportedUpgradesFromClient(reloaded.GetAllUpgrades());
            Assert.AreEqual(1, run.GetReportedBranchUnlocked(CharacterClass.Paladin));
            Assert.AreEqual(0, run.GetReportedBranchUnlocked(CharacterClass.Assassin));
        }

        [Test]
        public void CurrencyTierScale_SurfaceMidDeep()
        {
            Assert.AreEqual(1f, FloorRules.CurrencyScale(2));
            Assert.AreEqual(1.2f, FloorRules.CurrencyScale(3), 1e-6);
            Assert.AreEqual(1.5f, FloorRules.CurrencyScale(6), 1e-6);

            var kit = new DungeonCombatKit(3);
            kit.Host.CurrentFloor = 5;
            kit.Settings.MonsterRewardCurrency = new CombatIntRange(20, 20);
            var p = Player(0);
            kit.StartForced(RoomType.MONSTER, new[] { "mon_slime" }, p);
            DungeonCombatMonsters.Kill(kit.Combat.Monsters[0]);
            kit.EndTurnAll();
            for (int i = 0; i < 10 && kit.Offers.Count == 0; ++i) kit.Step();
            Assert.AreEqual(30, kit.Offers[0].Value.Currency, "심층 20 x 1.5");
        }

        [Test]
        public void Currency_Income80Percent_ShopSaleUnchanged()
        {
            var run = new RunPlayer(new Random(1), "P");
            run.SetBranch(3);
            Assert.AreEqual(8, run.AddCurrency(10));
            Assert.AreEqual(100, run.AddCurrency(100, false));
            Assert.AreEqual(-30, run.AddCurrency(-30));
            Assert.AreEqual(78, run.RunState.Currency);
        }

        [Test]
        public void Settlement_SellPriceUpByBranch()
        {
            var profile = NewProfile(new MemorySaveStorage());
            var state = new RunState { Branch = 3 };
            state.Relics.Add("RLC_Common_004");
            int baseGold = GameData.FindRelicRow("RLC_Common_004").SellPrice_Gold;
            var s = SettlementRules.MakeFromRun(profile, state, null, "", "", 6, false);
            Assert.AreEqual((int)Math.Round(baseGold * 1.3, MidpointRounding.AwayFromZero), s.RelicGold[0]);
        }

        static DungeonPlayer Player(int branch)
        {
            var p = DungeonCombatPlayers.Make(1);
            p.Run.SetBranch(branch);
            return p;
        }

        static DungeonMonster SpawnOne(int branch, RoomType type, string monster)
        {
            var kit = new DungeonCombatKit(3);
            kit.StartForced(type, new[] { monster }, Player(branch));
            return kit.Combat.Monsters[0];
        }

        [Test]
        public void Spawn_HealthAndAttack()
        {
            var b0 = SpawnOne(0, RoomType.MONSTER, "mon_slime");
            var b1 = SpawnOne(1, RoomType.MONSTER, "mon_slime");
            var b8 = SpawnOne(8, RoomType.MONSTER, "mon_slime");
            Assert.AreEqual(CombatMath.RoundToInt(b0.Stats.Stats.MaxHealth * 1.2f), b1.Stats.Stats.MaxHealth);
            Assert.AreEqual(b0.Stats.Stats.Attack, b1.Stats.Stats.Attack);
            Assert.AreEqual(CombatMath.RoundToInt(b0.Stats.Stats.MaxHealth * 1.2f), b8.Stats.Stats.MaxHealth, "일반 몬스터는 7 의 체력 +5% 없음");
            Assert.AreEqual(b0.Stats.Stats.Attack + 2, b8.Stats.Stats.Attack);

            var boss0 = SpawnOne(0, RoomType.BOSS, BossRow());
            var boss6 = SpawnOne(6, RoomType.BOSS, BossRow());
            var boss7 = SpawnOne(7, RoomType.BOSS, BossRow());
            Assert.AreEqual(CombatMath.RoundToInt(boss0.Stats.Stats.MaxHealth * 1.2f), boss6.Stats.Stats.MaxHealth);
            Assert.AreEqual(CombatMath.RoundToInt(boss0.Stats.Stats.MaxHealth * 1.25f), boss7.Stats.Stats.MaxHealth, "7: 가디언·보스 +5% 더");
        }

        [Test]
        public void Shop_PricesUp20Percent_FromBranch6()
        {
            ShopState Make(int branch)
            {
                var run = new RunPlayer(new Random(1), "P");
                run.SetBranch(branch);
                return AreaEventRules.MakeShopState(run, 1, new DungeonAreaSettings(), new Random(7));
            }
            var a = Make(5);
            var b = Make(6);
            Assert.Greater(a.RelicPrices.Count + a.SkillPrices.Count, 0);
            CollectionAssert.AreEqual(a.RelicPrices.Select(v => BranchRules.ShopPrice(6, v)).ToList(), b.RelicPrices);
            CollectionAssert.AreEqual(a.SkillPrices.Select(v => BranchRules.ShopPrice(6, v)).ToList(), b.SkillPrices);
            Assert.AreEqual(60, b.UpgradeCostPerLevel, "스킬 강화 50 -> 60");
        }

        [Test]
        public void Spawn_NormalRoomAtLeastTwo()
        {
            for (int seed = 1; seed <= 30; ++seed)
            {
                var kit = new DungeonCombatKit(seed);
                kit.Start(RoomType.MONSTER, DungeonCombatThemes.Slime, Player(6));
                Assert.GreaterOrEqual(kit.Combat.Monsters.Count, 2, "seed " + seed);
            }
        }

        static string BossRow()
        {
            return GameData.Monsters.RowNames.First(n => GameData.FindMonsterRow(n).MonsterCategory == MonsterCategory.Boss);
        }

        [Test]
        public void Enrage_GuardianBoss_FromCycle5_EveryTwo()
        {
            var kit = new DungeonCombatKit(3);
            var p = Player(7);
            p.Battler.ApplyStatus(StatusEffect.Solid, 999, -1);   // 오래 버팀
            kit.StartForced(RoomType.BOSS, new[] { BossRow() }, p);
            var boss = kit.Combat.Monsters[0];
            var brave = new int[10];
            for (int cycle = 1; cycle <= 9 && kit.Combat.Phase == CombatPhase.PlayerTurn; ++cycle)
            {
                brave[cycle] = boss.Stats.GetStatusValue(StatusEffect.Brave);
                kit.EndTurnAll();
                kit.RunMonsterTurn();
            }
            Assert.AreEqual(0, brave[4]);
            Assert.AreEqual(1, brave[5]);
            Assert.AreEqual(1, brave[6]);
            Assert.AreEqual(2, brave[7]);
            Assert.AreEqual(3, brave[9]);
        }

        [Test]
        public void Enrage_NotBelowBranch7_NotNormalMonsters()
        {
            var kit = new DungeonCombatKit(3);
            var p = Player(7);
            p.Battler.ApplyStatus(StatusEffect.Solid, 999, -1);
            kit.StartForced(RoomType.MONSTER, new[] { "mon_slime" }, p);
            var m = kit.Combat.Monsters[0];
            m.Stats.ApplyStatus(StatusEffect.Solid, 999, -1);
            for (int i = 0; i < 6 && kit.Combat.Phase == CombatPhase.PlayerTurn; ++i) { kit.EndTurnAll(); kit.RunMonsterTurn(); }
            Assert.AreEqual(0, m.Stats.GetStatusValue(StatusEffect.Brave));
        }
    }
}
