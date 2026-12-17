using CapyMergeDefense.Combat;
using UnityEngine;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private float _wardUntil, _inkUntil;
        private Vector3 _inkOrigin, _inkCenter;
        private RectTransform _inkRing;

        private void ResetSupport()
        {
            _wardUntil = _inkUntil = 0;
            if (_inkRing != null) _inkRing.gameObject.SetActive(false);
        }

        private void TickSupport(float delta)
        {
            foreach (var slot in _units)
            {
                var unit = slot.Unit;
                if (unit == null || _matchClock < unit.SupportReadyAt || unit.AttackCooldown > delta) continue;
                Vector3 origin = slot.Combat.transform.position;
                switch (unit.unitId)
                {
                    case "oveja_sanadora":
                        UnitView patient = null;
                        float lowest = 1, nearest = float.PositiveInfinity;
                        foreach (var ally in _units)
                        {
                            var other = ally.Unit;
                            if (ally == slot || other == null || other.BattleHealth <= 0 || other.BattleHealth >= other.BattleMaxHealth) continue;
                            float distance = (ally.Combat.transform.position - origin).sqrMagnitude;
                            if (distance > 5.4f * 5.4f) continue;
                            float ratio = other.BattleHealth / other.BattleMaxHealth;
                            if (ratio > lowest || (ratio == lowest && distance >= nearest)) continue;
                            nearest = distance;
                            lowest = ratio;
                            patient = ally;
                        }
                        if (patient == null) continue;
                        var target = patient.Unit;
                        float maxHeal = target.BattleMaxHealth * (.23f + .02f * slot.Combat.evolutionStage);
                        float heal = Mathf.Min(target.BattleMaxHealth - target.BattleHealth, Mathf.Min(maxHeal, 2f * slot.Combat.AttackPower));
                        target.BattleHealth += heal;
                        RefreshDefenderHealth(patient);
                        Vector2 at = SlotCenter(target.slotIndex);
                        StageBurst(at, Mint, 7);
                        SpawnFloatingText(at + Vector2.up * 48, $"+{heal:0} vida", Mint, 25, .75f, 1f);
                        unit.SupportReadyAt = _matchClock + 4;
                        break;
                    case "garza_cartografa":
                        if (_matchClock < _inkUntil) continue;
                        var leader = LeadingThreat(origin, slot.Combat.attackRange);
                        if (leader == null) continue;
                        _inkOrigin = origin;
                        _inkCenter = leader.transform.position;
                        _inkUntil = _matchClock + 3;
                        if (_inkRing == null) _inkRing = Ring("Ruta de tinta", Vector2.zero, NovvinAqua);
                        _inkRing.anchoredPosition = (Vector2)_inkCenter * 100;
                        _inkRing.localScale = Vector3.one * (150f / 66);
                        _inkRing.gameObject.SetActive(true);
                        unit.SupportReadyAt = _matchClock + 7f - .25f * slot.Combat.evolutionStage;
                        break;
                    case "salamandra_cristal":
                        if (_matchClock < _wardUntil) continue;
                        var threat = LeadingThreat(origin, float.PositiveInfinity);
                        if (threat == null || threat.PathProgress < .65f) continue;
                        _wardUntil = _matchClock + 4;
                        unit.SupportReadyAt = _matchClock + 12f - .5f * slot.Combat.evolutionStage;
                        SpawnFloatingText(SlotCenter(unit.slotIndex) + Vector2.up * 54, "Escudo · 4 s", NovvinAqua, 25, 1f, 1f);
                        break;
                    default: continue;
                }
                _audioManager?.PlayAttack(unit.unitId);
                unit.LastAttackTime = Time.time;
                unit.AttackCooldown = .52f + delta;
            }
            if (_inkRing != null && _matchClock >= _inkUntil) _inkRing.gameObject.SetActive(false);
            foreach (var slot in _units)
                if (slot.Unit != null)
                    slot.Combat.PriorityZone = _matchClock < _inkUntil &&
                        (slot.Combat.transform.position - _inkOrigin).sqrMagnitude <= 3f * 3f
                        ? _inkCenter : (Vector3?)null;
        }

        private EnemyEntity LeadingThreat(Vector3 origin, float range)
        {
            EnemyEntity best = null;
            foreach (var enemy in _targets)
                if (enemy.IsTargetable && (enemy.transform.position - origin).sqrMagnitude <= range * range &&
                    (best == null || enemy.PathProgress > best.PathProgress)) best = enemy;
            return best;
        }
    }
}
