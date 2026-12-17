using System;
using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class CombatInteractionTests
    {
        [Test]
        public void CooldownAllowsCastAtFloatDeadline()
        {
            var skill = new Ability(1, 0, 0.4f, 1);
            var caster = new Combatant(10);
            var target = new Combatant(10);
            Assert.IsTrue(skill.TryCast(caster, target, 1, 0.1f));
            Assert.IsFalse(skill.TryCast(caster, target, 1, 0.499f));
            Assert.IsTrue(skill.TryCast(caster, target, 1, 0.5f));
        }

        [Test]
        public void CriticalDamagePrecedesDefenseAndHealingStopsAtMaxHp()
        {
            var unit = new Combatant(30, 4);
            var hit = unit.TakeDamage(8, true);
            Assert.AreEqual(12, hit);
            Assert.AreEqual(18, unit.Hp);
            Assert.AreEqual(12, unit.Heal(100));
            Assert.AreEqual(30, unit.Hp);
        }

        [Test]
        public void DeathRequiresExplicitReviveAndOnlyKillsOnce()
        {
            var unit = new Combatant(30, 4);
            Assert.AreEqual(30, unit.TakeDamage(int.MaxValue, true));
            Assert.IsFalse(unit.IsAlive);
            Assert.AreEqual(0, unit.Heal(10));
            Assert.AreEqual(0, unit.TakeDamage(40));
            Assert.IsTrue(unit.Revive(5));
            Assert.AreEqual(5, unit.Hp);
            Assert.IsFalse(unit.Revive(30));
            Assert.AreEqual(5, unit.Hp);
        }

        [Test]
        public void FailedCastsPreserveManaAndTargetHp()
        {
            var caster = new Combatant(20, 0, 10);
            var target = new Combatant(40);
            var skill = new Ability(5, 4, 2, 3);
            Assert.IsFalse(skill.TryCast(caster, target, 4, 0));
            Assert.IsTrue(skill.TryCast(caster, target, 3, 0, true));
            Assert.IsFalse(skill.TryCast(caster, target, 3, 1));
            Assert.AreEqual(6, caster.Mana);
            Assert.AreEqual(30, target.Hp);
            Assert.IsTrue(skill.TryCast(caster, target, 3, 2));
            Assert.IsFalse(skill.TryCast(caster, target, 3, 4));
            Assert.AreEqual(2, caster.Mana);
            Assert.AreEqual(25, target.Hp);
        }

        [Test]
        public void DeadTargetsAndDeadCastersCannotConsumeMana()
        {
            var caster = new Combatant(20, 0, 10);
            var target = new Combatant(10);
            var skill = new Ability(5, 4, 2, 3);
            target.TakeDamage(10);
            Assert.IsFalse(skill.TryCast(caster, target, 3, 4));
            target.Revive(10);
            caster.TakeDamage(20);
            Assert.IsFalse(skill.TryCast(caster, target, 3, 4));
            Assert.AreEqual(10, caster.Mana);
            Assert.AreEqual(10, target.Hp);
        }

        [Test]
        public void InteractionChecksRangeAndConditionBeforeAction()
        {
            var service = new InteractionService();
            var point = new Vector3(3, 4, 0);
            int count = 0;
            bool Act() { count++; return true; }
            Assert.IsFalse(service.TryInteract(Vector3.zero, point, 4, () => true, Act));
            Assert.IsFalse(service.TryInteract(Vector3.zero, point, 5, () => false, Act));
            Assert.AreEqual(0, count);
            Assert.IsTrue(service.TryInteract(Vector3.zero, point, 5, () => true, Act));
            Assert.AreEqual(1, count);
        }

        [Test]
        public void InteractionRejectsReentryAndRecoversAfterExceptions()
        {
            var service = new InteractionService();
            bool Run(Func<bool> condition, Func<bool> action) =>
                service.TryInteract(Vector3.zero, Vector3.right, 2, condition, action);
            bool Allow() => true;
            bool Nested() => Run(Allow, Allow);
            bool Fail() => throw new InvalidOperationException();
            Assert.IsFalse(Run(Nested, Allow));
            Assert.IsFalse(Run(Allow, Nested));
            Assert.Throws<InvalidOperationException>(() => Run(Fail, Allow));
            Assert.Throws<InvalidOperationException>(() => Run(Allow, Fail));
            Assert.IsTrue(Run(Allow, Allow));
        }
    }
}
