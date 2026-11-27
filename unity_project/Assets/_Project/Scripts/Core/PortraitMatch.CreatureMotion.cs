using CapyMergeDefense.Animation;
using UnityEngine;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        // The articulated roar reserves its last four poses for release and recovery.
        private const int ArticulatedPoseCount = 16;
        private const int RoarHoldFrame = 11;
        private const float RoarRecoverySeconds = 0.25f;

        private void ReleaseBossRoarPose()
        {
            if (IsReducedMotionPreferred) return;
            foreach (EnemyView view in _enemies)
            {
                if (view.Enemy != _activeBoss) continue;
                if (view.RoarStrip?.FrameCount == ArticulatedPoseCount)
                    view.RoarRecoveryRemaining = RoarRecoverySeconds;
                return;
            }
        }

        private void AdvanceEnemyPose(EnemyView view, float delta, int instanceIndex)
        {
            bool reduced = IsReducedMotionPreferred;
            bool stunned = view.Enemy.stunTimer > 0f;
            if (view.RoarStrip != null && view.Enemy == _activeBoss && !stunned)
            {
                bool articulated = view.RoarStrip.FrameCount == ArticulatedPoseCount;
                if (_bossTelegraphCountdown > 0f)
                {
                    int finalTellFrame = articulated ? RoarHoldFrame : view.RoarStrip.FrameCount - 1;
                    float progress = Mathf.Clamp01(1f - _bossTelegraphCountdown / BossRoarWindup);
                    int frame = reduced ? finalTellFrame : Mathf.Min(finalTellFrame, (int)(progress * (finalTellFrame + 1)));
                    FrameStripLibrary.ApplyFrame(view.Art, view.RoarStrip, frame);
                    return;
                }
                if (view.RoarRecoveryRemaining > 0f && !reduced)
                {
                    float recovery = 1f - view.RoarRecoveryRemaining / RoarRecoverySeconds;
                    int frame = RoarHoldFrame + 1 + Mathf.Min(3, (int)(recovery * 4));
                    FrameStripLibrary.ApplyFrame(view.Art, view.RoarStrip, frame);
                    view.RoarRecoveryRemaining = Mathf.Max(0f, view.RoarRecoveryRemaining - delta);
                    return;
                }
            }

            view.RoarRecoveryRemaining = 0f;
            if (view.WalkStrip == null)
            {
                if (!stunned && view.Animation[0] != null)
                {
                    int frame = reduced ? 0 : (int)(_matchClock * (view.Enemy.isBoss ? 6 : 12) + instanceIndex) % view.Animation.Length;
                    view.Art.texture = view.Animation[frame] ?? view.Animation[0];
                }
                return;
            }
            if (reduced)
            {
                FrameStripLibrary.ApplyFrame(view.Art, view.WalkStrip, 0);
                return;
            }
            float fps = view.Kind switch
            {
                EnemyKind.Flyer => 10.5f,
                EnemyKind.Scout or EnemyKind.Bandit => 8.5f,
                EnemyKind.Tank => 5.5f,
                EnemyKind.Queen => 8f,
                _ => 6.8f
            };
            if (view.WalkStrip.FrameCount == ArticulatedPoseCount) fps *= 2f;
            if (!stunned)
            {
                float pace = view.Enemy.slowTimer > 0f ? Mathf.Max(.1f, 1f - view.Enemy.slowFactor) : 1f;
                if (view.Raged && view.Kind == EnemyKind.Queen) pace *= 11f / 8f;
                if (view.Raged && view.Kind == EnemyKind.Scout) pace *= 1.24f;
                view.WalkTime += delta * pace;
            }
            FrameStripLibrary.ApplyLoop(view.Art, view.WalkStrip, view.WalkTime, fps);
        }
    }
}
