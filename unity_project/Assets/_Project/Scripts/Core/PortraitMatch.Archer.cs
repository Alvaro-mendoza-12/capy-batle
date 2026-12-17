using CapyMergeDefense.Animation;
using CapyMergeDefense.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const int MaxLiveArrows = 24;
        private sealed class ArcherArrow
        {
            public RawImage Image;
            public EnemyEntity Target;
            public int LifeVersion;
            public Vector2 Origin, Endpoint;
            public float Damage, Elapsed, Duration;
            public bool Critical, BreakShield;
        }

        private readonly ArcherArrow[] _archerArrows = new ArcherArrow[MaxLiveArrows];

        private void AnimateArcher(UnitView view)
        {
            var combat = view.Combat;
            var strip = view.AttackStrip;
            int preparation = strip.FrameCount >= 6 ? 4 : 2;
            if (combat.DrawingBow)
            {
                int frame = Mathf.Min(preparation - 1, Mathf.FloorToInt(combat.BowDrawFraction * preparation));
                FrameStripLibrary.ApplyFrame(view.Art, strip, frame);
            }
            else if (combat.RecoveringBow)
                FrameStripLibrary.ApplyFrame(view.Art, strip, preparation + (combat.BowRecoveryProgress >= .5f ? 1 : 0));
            else
                FrameStripLibrary.ApplyIdle(view.Art, view.IdleStrip, strip, _matchClock + view.Unit.slotIndex * .43f);
        }

        private void LaunchArcherArrow(Vector3 from, EnemyEntity target, float damage, bool critical, bool breakShield)
        {
            for (int i = 0; i < _archerArrows.Length; i++)
            {
                var arrow = _archerArrows[i];
                if (arrow?.Target != null) continue;
                if (arrow == null)
                {
                    arrow = new ArcherArrow
                    {
                        Image = AddArt(Rect("Flecha en vuelo", _effectLayer, Vector2.zero, new Vector2(72, 26)),
                            V2Tex("VFX/ProjArrow"), Color.white)
                    };
                    _archerArrows[i] = arrow;
                }
                arrow.Target = target;
                arrow.LifeVersion = target.LifeVersion;
                Vector2 aim = (target.transform.position - from).normalized;
                arrow.Origin = (Vector2)from * 100 + aim * 39f;
                arrow.Endpoint = (Vector2)target.transform.position * 100;
                arrow.Damage = damage;
                arrow.BreakShield = breakShield;
                arrow.Critical = critical;
                arrow.Elapsed = 0;
                arrow.Duration = Mathf.Clamp(Vector2.Distance(arrow.Origin, arrow.Endpoint) / 2450f, .065f, .20f);
                arrow.Image.gameObject.SetActive(true);
                DrawArrow(arrow, 0);
                _audioManager?.PlayAttack("capi_archer");
                return;
            }
            // All twelve defenders can only release once within a flight window under normal tuning.
            ResolveArcherStrike(target, damage, critical, breakShield);
        }

        private static void DrawArrow(ArcherArrow arrow, float flight)
        {
            var node = arrow.Image.rectTransform;
            Vector2 direction = arrow.Endpoint - arrow.Origin;
            node.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            node.anchoredPosition = Vector2.Lerp(arrow.Origin, arrow.Endpoint, flight);
        }

        private void AdvanceArcherArrows(float delta)
        {
            foreach (var arrow in _archerArrows)
            {
                if (arrow?.Target == null) continue;
                EnemyEntity target = arrow.Target;
                bool alive = target.isActiveAndEnabled && arrow.LifeVersion == target.LifeVersion;
                if (alive) arrow.Endpoint = (Vector2)target.transform.position * 100;
                arrow.Elapsed += delta;
                if (arrow.Elapsed < arrow.Duration)
                {
                    DrawArrow(arrow, arrow.Elapsed / arrow.Duration);
                    continue;
                }
                arrow.Target = null;
                arrow.Image.gameObject.SetActive(false);
                if (alive) ResolveArcherStrike(target, arrow.Damage, arrow.Critical, arrow.BreakShield);
            }
        }

        private void ResolveArcherStrike(EnemyEntity target, float damage, bool critical, bool breakShield)
        {
            Vector3 point = target.transform.position;
            target.TakeDamage(damage, critical, breakShield);
            OnUnitHitDetail(point, point, "capi_archer", damage, critical, false);
        }

        private void ClearArcherArrows()
        {
            foreach (var arrow in _archerArrows)
            {
                if (arrow == null) continue;
                arrow.Target = null;
                arrow.Image.gameObject.SetActive(false);
            }
        }
    }
}
