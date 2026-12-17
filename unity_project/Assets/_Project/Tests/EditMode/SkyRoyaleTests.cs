using System.Linq;
using CapyMergeDefense.Core;
using NUnit.Framework;
using UnityEngine;

namespace CapyMergeDefense.Tests
{
    public sealed class SkyRoyaleTests
    {
        [Test]
        public void EveryLandingIsPlayableAndTheSameSeedReplays()
        {
            var a = new SkyRoyale(78, 1);
            var b = new SkyRoyale(78, 1);
            Assert.AreEqual(16, a.Remaining);
            Assert.AreEqual(100, a.Loot.Count);
            foreach (var f in a.Fighters)
            {
                Assert.IsTrue(a.Loot.Any(d => d.Kind == 3 && (d.Pos - f.Pos).magnitude <= 146));
                Assert.IsFalse(a.Blocks.Any(w => Mathf.Abs(w.Pos.x - f.Pos.x) < w.Size.x / 2 + SkyRoyale.Body
                    && Mathf.Abs(w.Pos.y - f.Pos.y) < w.Size.y / 2 + SkyRoyale.Body));
            }
            for (int i = 0; i < 50; i++)
            {
                a.Tick(.2f, Vector2.left, Vector2.zero, true, false);
                for (int j = 0; j < 10; j++) b.Tick(.02f, Vector2.left, Vector2.zero, true, false);
            }
            for (int i = 0; i < a.Fighters.Length; i++)
            {
                Assert.AreEqual(a.Fighters[i].Pos, b.Fighters[i].Pos);
                Assert.AreEqual(a.Fighters[i].Hp, b.Fighters[i].Hp);
            }
        }

        [Test]
        public void ChestAndSkillsCannotBeClaimedTwice()
        {
            var game = new SkyRoyale(27);
            var f = game.Fighters[0];
            var chest = game.Loot.First(d => d.Kind == 3);
            f.Pos = chest.Pos;
            game.Tick(.01f, Vector2.zero, Vector2.zero, false, true);
            game.Tick(.01f, Vector2.zero, Vector2.zero, false, false);
            Assert.IsTrue(chest.Taken);
            Assert.AreEqual(2, f.Level);
            Assert.AreEqual(16f, f.Shield);
            Assert.AreEqual(1, f.Collected);
            Assert.AreEqual(12, game.Shots.Count);
            game.Tick(.02f, Vector2.zero, Vector2.zero, false, true);
            Assert.AreEqual(1, f.Collected);
            Assert.LessOrEqual(game.Shots.Count, 12);
            Assert.Less(f.SkillCooldown, SkyRoyale.SkillDelay);
        }

        [Test]
        public void CastleBlocksMovingAndCastingAcrossTheCourtyard()
        {
            var game = new SkyRoyale(1);
            game.Fighters[0].Pos = Vector2.zero;
            for (int i = 0; i < 6; i++) game.Tick(.2f, Vector2.up, Vector2.up, true, false);
            Assert.LessOrEqual(game.Fighters[0].Pos.y, 200 - SkyRoyale.Body);
            Assert.IsTrue(game.Shots.All(s => s.Pos.y < 200));
        }

        [Test]
        public void BothBanksHavePassableBridgesAndDryLandmarks()
        {
            var game = new SkyRoyale(120); // Seed 120 exhausted the original random placement budget.
            Assert.AreEqual(100, game.Loot.Count);
            Assert.AreEqual(6, SkyRoyale.Bridges.Length);
            Assert.AreEqual(6, game.Loot.Count(d => d.Kind == 4));
            for (int kind = SkyRoyale.Comet; kind <= SkyRoyale.Echo; kind++)
                Assert.AreEqual(5, game.Loot.Count(d => d.Kind == kind));
            Assert.IsFalse(game.Loot.Any(d => SkyRoyale.InWater(d.Pos)));
            foreach (var bridge in SkyRoyale.Bridges)
            {
                Assert.IsFalse(SkyRoyale.InWater(bridge.center));
                Assert.IsTrue(SkyRoyale.InWater(bridge.center + Vector2.right * 120));
                Assert.IsTrue(game.Loot.Any(d => d.Kind == 4 && (d.Pos - bridge.center).magnitude < 130));
                Assert.IsFalse(game.Blocks.Any(b =>
                    Mathf.Abs(b.Pos.x - bridge.center.x) < b.Size.x / 2 + SkyRoyale.Body &&
                    Mathf.Abs(b.Pos.y - bridge.center.y) < b.Size.y / 2 + bridge.height / 2 + SkyRoyale.Body));
            }
            Assert.AreEqual("Palacio", SkyRoyale.Region(Vector2.zero));
            Assert.AreNotEqual(SkyRoyale.Region(Vector2.up * 1300), SkyRoyale.Region(Vector2.down * 1300));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void BothPlayerAndBotPayTheSameWadingPenalty(int index)
        {
            float Walk(float x)
            {
                var game = new SkyRoyale(77);
                game.Loot.Clear();
                var f = game.Fighters[index];
                f.Pos = new Vector2(x, 800);
                f.Think = 1;
                f.Move = Vector2.right;
                game.Tick(.2f, Vector2.right, Vector2.zero, false, false);
                return f.Pos.x - x;
            }
            float onBridge = Walk(0);
            Assert.Greater(onBridge, 30);
            Assert.AreEqual(.62f, Walk(600) / onBridge, .001f);
        }

        [Test]
        public void ASearchingBotUsesANearbyBridgeToAvoidWading()
        {
            var game = new SkyRoyale(7);
            game.Loot.Clear();
            var bot = game.Fighters[1];
            bot.Pos = new Vector2(1410, 620);
            bot.Wander = new Vector2(1410, 1000);
            bot.WanderTime = 4;
            for (int i = 0; i < 100 && bot.Pos.y < 870; i++)
            {
                game.Tick(.02f, Vector2.zero, Vector2.zero, false, false);
                Assert.IsFalse(SkyRoyale.InWater(bot.Pos));
            }
            Assert.Greater(bot.Pos.y, 868);
        }

        [Test]
        public void FeatherCrossesWaterAtFullSpeedWithoutStackingAndExpires()
        {
            var game = new SkyRoyale(90);
            var f = game.Fighters[0];
            var feathers = game.Loot.Where(d => d.Kind == 4).ToArray();
            f.Pos = feathers[0].Pos;
            game.Tick(.02f, Vector2.zero, Vector2.zero, false, false);
            Assert.IsTrue(feathers[0].Taken);
            Assert.AreEqual(8, f.Feather);
            f.Pos = feathers[1].Pos;
            game.Tick(.02f, Vector2.zero, Vector2.zero, false, false);
            Assert.IsFalse(feathers[1].Taken);
            f.Pos = new Vector2(600, 800);
            game.Tick(.2f, Vector2.right, Vector2.zero, false, false);
            Assert.AreEqual(212 * .2f * 1.22f, f.Pos.x - 600, .001f);
            for (int i = 0; i < 40; i++) game.Tick(.2f, Vector2.zero, Vector2.zero, false, false);
            Assert.Zero(f.Feather);
        }

        [Test]
        public void JumpDodgesAtTheApexButTheLandingHasARecoveryTime()
        {
            var game = new SkyRoyale(61);
            var f = game.Fighters[0];
            var spark = new SkyRoyale.Shot { Owner = 1, Pos = f.Pos, Damage = 10, Life = .02f * 2 };
            Assert.IsTrue(game.Jump());
            Assert.IsFalse(game.Jump());
            for (int i = 0; i < 2; i++) game.Tick(.2f, Vector2.zero, Vector2.zero, false, false);
            Assert.AreEqual(88, f.Height, .001f);
            game.Shots.Add(spark);
            for (int i = 0; i < 2; i++) game.Tick(.2f, Vector2.zero, Vector2.zero, false, false);
            Assert.AreEqual(100, f.Hp);
            Assert.Zero(f.Height);
            Assert.IsFalse(game.Jump());
            game.Shots.Add(spark);
            for (int i = 0; i < 7; i++) game.Tick(.1f, Vector2.zero, Vector2.zero, false, false);
            Assert.AreEqual(90, f.Hp);
            Assert.Zero(f.JumpCooldown);
            Assert.IsTrue(game.Jump());
        }

        [Test]
        public void BotsCanJumpDuringExploration()
        {
            var game = new SkyRoyale(71);
            for (int i = 0; i < 34; i++) game.Tick(.2f, Vector2.zero, Vector2.zero, false, false);
            Assert.IsTrue(game.Fighters.Skip(1).Any(f => f.JumpCooldown > 0));
        }

        [TestCase(SkyRoyale.Comet)]
        [TestCase(SkyRoyale.Prism)]
        [TestCase(SkyRoyale.Echo)]
        public void FocusChangesBasicMagicForPlayerAndBots(int kind)
        {
            for (int owner = 0; owner <= 1; owner++)
            {
                var game = new SkyRoyale(4);
                game.Loot.Clear();
                foreach (var bot in game.Fighters) bot.Think = 20;
                var f = game.Fighters[owner];
                f.Pos = Vector2.zero;
                f.Class = 0;
                game.Fighters[1 - owner].Pos = Vector2.right * 160;
                var drop = new SkyRoyale.Drop { Kind = kind, Pos = f.Pos };
                game.Loot.Add(drop);
                for (int i = 0; i < 36; i++) game.Tick(.2f, Vector2.zero, Vector2.zero, false, false);
                Assert.IsTrue(drop.Taken);
                Assert.AreEqual(kind, f.Focus);
                f.Target = 1 - owner;
                game.Tick(.02f, Vector2.zero, Vector2.right, owner == 0, false);
                Assert.AreEqual(kind == SkyRoyale.Prism ? 3 : 1, game.Shots.Count);
                Assert.IsTrue(game.Shots.All(s => s.Owner == owner && s.Focus == kind));
                if (kind == SkyRoyale.Comet) Assert.Greater(game.Shots[0].Vel.magnitude, 900);
                if (kind == SkyRoyale.Echo) Assert.Less(f.Cooldown, .49f);
                if (kind == SkyRoyale.Prism) Assert.AreNotEqual(game.Shots[1].Vel, game.Shots[2].Vel);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ALocalRoundHasAFinalStandingAndStopsSimulating(int heroClass)
        {
            var game = new SkyRoyale(15 + heroClass, heroClass);
            for (int i = 0; i < 760 && !game.Finished; i++)
                game.Tick(.2f, Vector2.zero, Vector2.zero, true, i % 44 == 0);
            Assert.IsTrue(game.Finished);
            Assert.IsFalse(game.Jump());
            Assert.That(game.Placement, Is.InRange(1, 16));
            Assert.AreEqual(game.Remaining, game.Fighters.Count(f => f.Alive));
            Assert.AreEqual(game.Placement == 1, game.Winner == 0);
            float elapsed = game.Elapsed;
            game.Tick(.2f, Vector2.up, Vector2.up, true, true);
            Assert.AreEqual(elapsed, game.Elapsed);
        }
    }
}
