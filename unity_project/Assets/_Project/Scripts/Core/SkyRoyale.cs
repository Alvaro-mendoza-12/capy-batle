using System;
using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Core
{
    /// <summary>One self-contained local match. No GameObjects, server, global RNG or persistent currency.</summary>
    internal sealed class SkyRoyale
    {
        public const int PlayerCount = 16, LevelLimit = 5;
        public const float MapHalf = 3000f, Duration = 150f, Body = 32f, SkillDelay = 8f;
        public const float FeatherDuration = 8f;
        public const float JumpDelay = 1.5f;
        private const float JumpVelocity = 440, Gravity = 1100, DodgeHeight = 48;
        public const int Comet = 5, Prism = 6, Echo = 7;
        private const float FordSpeed = .62f, RiverY = 800f, RiverWidth = 136f;
        private const int Grid = 60;
        private const float Tile = 100f, Step = 1f / 50f;

        // World coordinates shared with the terrain and radar. Water never blocks a route.
        public static readonly Rect[] Rivers =
        {
            new Rect(-MapHalf, -RiverY - RiverWidth / 2, 2 * MapHalf, RiverWidth),
            new Rect(-MapHalf,  RiverY - RiverWidth / 2, 2 * MapHalf, RiverWidth)
        };
        public static readonly Rect[] Bridges =
        {
            Bridge(-1300, -RiverY), Bridge(0, -RiverY), Bridge(1300, -RiverY),
            Bridge(-1300,  RiverY), Bridge(0,  RiverY), Bridge(1300,  RiverY)
        };
        private static Rect Bridge(float x, float y) => new Rect(x - 89, y - 92, 178, 184);

        public static bool InWater(Vector2 p)
        {
            if (!Rivers[0].Contains(p) && !Rivers[1].Contains(p)) return false;
            foreach (var bridge in Bridges) if (bridge.Contains(p)) return false;
            return true;
        }

        public static string Region(Vector2 p)
        {
            if (Rivers[1].Contains(p)) return "Río Boreal";
            if (Rivers[0].Contains(p)) return "Río Ámbar";
            if (p.y > RiverY) return p.x < -700 ? "Atalaya" : p.x > 700 ? "Fortín" : "Cumbres";
            if (p.y < -RiverY) return p.x < -700 ? "Cantera" : p.x > 700 ? "Baluarte" : "Ruinas";
            return p.x < -700 ? "Murallas" : p.x > 700 ? "Torreón" : "Palacio";
        }

        public static string FocusName(int focus) =>
            focus == Comet ? "Cometa" : focus == Prism ? "Prisma" : focus == Echo ? "Eco" : "Chispa";

        public sealed class Fighter
        {
            public Vector2 Pos, Facing;
            public int Class, Level = 1, Kills, Collected, Xp, Focus;
            public int NextXp => Level < LevelLimit ? Level + 2 : 0;
            public float Hp = 100, MaxHp = 100, Shield, SkillCooldown, HitFlash, Slow, AttackFlash, SkillFlash, Feather;
            public float Height, JumpCooldown;
            public bool Alive => Hp > 0;
            public bool Moving;
            internal float Cooldown, Think, Boost, WanderTime, VerticalSpeed;
            internal int Target = -1, Strafe;
            internal Vector2 Move, Wander;
        }

        public struct Shot
        {
            public Vector2 Pos, Vel;
            public int Class, Owner, Focus;
            internal float Damage, Life;
        }

        public sealed class Drop
        {
            public Vector2 Pos;
            public int Kind; // rune, tonic, shield, chest, feather, comet, prism, echo
            public bool Taken;
        }

        public struct Block
        {
            public Vector2 Pos, Size; // Center and full size of a solid footprint
            public int Kind; // castle, tower, wall, boulder
        }

        public readonly Fighter[] Fighters = new Fighter[PlayerCount];
        public readonly List<Shot> Shots = new List<Shot>(128);
        public readonly List<Drop> Loot = new List<Drop>(120);
        public readonly List<Block> Blocks = new List<Block>(48);
        public Vector2 Center { get; private set; }
        public float Radius { get; private set; } = 4243;
        public float Elapsed { get; private set; }
        public float TimeLeft => Math.Max(0f, Duration - Elapsed);
        public int Remaining { get; private set; } = PlayerCount;
        public int Placement { get; private set; } = PlayerCount;
        public int Winner { get; private set; } = -1;
        public bool Finished { get; private set; }

        private readonly System.Random _random;
        private readonly Vector2 _eye;
        private readonly bool[] _walls = new bool[Grid * Grid];
        private readonly int[] _queue = new int[Grid * Grid], _parent = new int[Grid * Grid];
        private static readonly int[] Edges = { -Grid, 1, Grid, -1 };
        private float _pending;
        private int _steps;
        private bool _fire, _skill;
        private Vector2 _aim;

        public SkyRoyale(int seed, int heroClass = 0)
        {
            _random = new System.Random(seed);
            _eye = new Vector2(_random.Next(-95, 96), _random.Next(-100, 3));
            // The royal court stays open around the late-game eye of the storm.
            AddBlock(0, 400, 400, 400, 0);
            for (int x = -1; x <= 1; x += 2)
            {
                AddBlock(x * 2400, 0, 400, 400, 0);
                AddBlock(x * 1870, 600, 100, 200, 3);
                AddBlock(x * 400, 300, 200, 200, 1);
                AddBlock(x * 550, -200, 100, 400, 2);
                AddBlock(x * 250, -650, 300, 100, 2);
                for (int y = -1; y <= 1; y += 2)
                {
                    AddBlock(x * 2650, y * 2450, 300, 300, 1);
                    AddBlock(x * 1850, y * 2600, 100, 400, 2);
                    AddBlock(x * 1300, y * 2550, 200, 100, 3);
                    AddBlock(x * 850, y * 2700, 300, 200, 1);
                    AddBlock(x * 350, y * 2550, 100, 300, 2);
                    AddBlock(x * 2200, y * 1550, 200, 100, 3);
                    AddBlock(x * 2700, y * 1280, 200, 200, 1);
                    AddBlock(x * 1900, y * 1200, 200, 200, 3);
                    AddBlock(x * 2700, y * 500, 200, 200, 3);
                    AddBlock(x * 1100, y * 1000, 200, 200, 1);
                    AddBlock(x * 900, y * 450, 400, 100, 2);
                    AddBlock(x * 600, y * 1150, 200, 100, 3);
                    AddBlock(x * 1500, y * 400, 200, 200, 3);
                    AddBlock(x * 150, y * 1300, 100, 400, 2);
                    AddBlock(x * 950, y * 1550, 100, 100, 3);
                }
            }
            for (int i = 0; i < _walls.Length; i++)
                _walls[i] = Blocked(CellCenter(i), Body);

            int start = _random.Next(PlayerCount);
            for (int i = 0; i < PlayerCount; i++)
            {
                int gridSlot = (i + start) % PlayerCount;
                Vector2 p = new Vector2(SpawnAxis(gridSlot % 4), SpawnAxis(gridSlot / 4));
                if (Blocked(p, Body)) p.y -= 300;
                var f = Fighters[i] = new Fighter
                {
                    Pos = p, Facing = -p.normalized, Class = i == 0 ? Math.Max(0, Math.Min(2, heroClass)) : (i + start) % 3,
                    Strafe = _random.Next(2) == 0 ? -1 : 1,
                    Think = i * .01f
                };
                // A visible first reward in every landing area. No random loot under a wall.
                var chest = p + f.Facing * 145;
                if (Crosses(p, chest, Body)) chest = p - f.Facing * 145;
                if (!Crosses(p, chest, Body)) AddDrop(chest, 3);
            }
            // A feather on each outer bank gives a reason to visit the crossings early.
            foreach (var bridge in Bridges)
                AddDrop(bridge.center + Vector2.up * (Math.Sign(bridge.center.y) * 124), 4);
            for (int i = 0; i < 84 - Bridges.Length; i++)
            {
                Vector2 p = LootPoint();
                int roll = _random.Next(10);
                // Five of each focus among the random drops. All sixteen first chests stay put.
                AddDrop(p, i < 15 ? Comet + i % 3 : roll < 4 ? 0 : roll < 6 ? 1 : roll < 9 ? 2 : 3);
            }
        }

        private static float SpawnAxis(int i) => i == 0 ? -2250 : i == 1 ? -650 : i == 2 ? 650 : 2250;

        private Vector2 LootPoint()
        {
            // Rare crowded rolls fall back to a deterministic scan rather than omitting an item.
            const int attempts = 24;
            for (int i = 0; i < attempts + Grid * Grid; i++)
            {
                var p = i < attempts ? new Vector2(_random.Next(-2895, 2896), _random.Next(-2895, 2896))
                    : CellCenter(i - attempts);
                if (!Blocked(p, 58) && !InWater(p) && !NearLoot(p) && !NearSpawn(p)) return p;
            }
            throw new InvalidOperationException("No available ground for loot.");
        }

        private void AddBlock(int x, int y, int w, int h, int kind)
        {
            Blocks.Add(new Block { Pos = new Vector2(x, y), Size = new Vector2(w, h), Kind = kind });
        }

        private void AddDrop(Vector2 p, int kind) => Loot.Add(new Drop { Pos = p, Kind = kind });
        private bool NearSpawn(Vector2 p)
        {
            foreach (var f in Fighters) if ((p - f.Pos).sqrMagnitude < 120 * 120) return true;
            return false;
        }

        private bool NearLoot(Vector2 p)
        {
            foreach (var d in Loot) if ((p - d.Pos).sqrMagnitude < 130 * 130) return true;
            return false;
        }

        public bool Jump() => !Finished && Jump(Fighters[0]);

        private static bool Jump(Fighter f)
        {
            if (!f.Alive || f.JumpCooldown > 0 || f.Height > 0) return false;
            f.JumpCooldown = JumpDelay;
            f.VerticalSpeed = JumpVelocity;
            return true;
        }

        private static void AdvanceJump(Fighter f)
        {
            f.JumpCooldown = f.JumpCooldown <= Step + .00001f ? 0 : f.JumpCooldown - Step;
            if (f.Height == 0 && f.VerticalSpeed == 0) return;
            // Integrate the arc independently of horizontal collisions. Walls still stop a jump.
            f.Height += (f.VerticalSpeed - Gravity * Step * .5f) * Step;
            f.VerticalSpeed -= Gravity * Step;
            if (f.Height <= .0001f) f.Height = f.VerticalSpeed = 0;
        }

        // Buffer one-frame taps between fixed steps. A pause is represented by not ticking.
        public void Tick(float dt, Vector2 move, Vector2 aim, bool fire, bool skill)
        {
            if (Finished || !(dt > 0)) return;
            _pending += Math.Min(dt, .25f);
            _fire |= fire;
            _skill |= skill;
            if (fire || skill || (!_fire && !_skill)) _aim = aim;
            if (move.sqrMagnitude > 1) move.Normalize();
            bool advanced = false;
            while (!Finished && _pending + .000001f >= Step)
            {
                _pending -= Step;
                Advance(move, _aim, _fire, _skill);
                advanced = true;
                _fire = fire;
                _skill = false;
            }
            if (_pending < 0) _pending = 0;
            if (advanced) _fire = false;
        }

        private void Advance(Vector2 move, Vector2 aim, bool fire, bool skill)
        {
            Elapsed = ++_steps * Step;
            float phase = Saturate((Elapsed - 10) / 140f);
            Center = _eye * phase;
            Radius = 45 + 4198 * (1 - phase) * (1 - phase * .45f);
            for (int i = 0; i < Fighters.Length; i++)
            {
                var f = Fighters[i];
                if (!f.Alive) continue;
                f.Cooldown = Math.Max(0, f.Cooldown - Step);
                f.HitFlash = Math.Max(0, f.HitFlash - Step);
                f.AttackFlash = Math.Max(0, f.AttackFlash - Step);
                f.SkillFlash = Math.Max(0, f.SkillFlash - Step);
                f.SkillCooldown = Math.Max(0, f.SkillCooldown - Step);
                f.Slow = Math.Max(0, f.Slow - Step);
                f.Boost = Math.Max(0, f.Boost - Step);
                f.Feather = Math.Max(0, f.Feather - Step);
                if (i == 0) f.Move = move;
                else if ((f.Think -= Step) <= 0) Think(i, f);
                AdvanceJump(f);
                MoveFighter(f);
                Collect(f);
                if ((f.Pos - Center).sqrMagnitude > Radius * Radius)
                {
                    Hurt(i, -1, Step * (6f + 14 * phase + 24 * Saturate((Elapsed - 130) / 20)), true);
                    if (!f.Alive) continue;
                }

                if (i == 0)
                {
                    if (aim.sqrMagnitude > .001f) f.Facing = aim.normalized;
                    else if (fire || skill)
                    {
                        int enemy = NearestOpponent(i, 740);
                        if (enemy >= 0)
                        {
                            var diff = Fighters[enemy].Pos - f.Pos;
                            f.Facing = (diff + Fighters[enemy].Move * (.19f * diff.magnitude)).normalized;
                        }
                    }
                    if (skill && f.SkillCooldown <= 0) Cast(i, f);
                    if (fire && f.Cooldown <= 0) Shoot(i, f);
                }
                else if (f.Target >= 0 && Fighters[f.Target].Alive && f.Cooldown <= 0 && Elapsed > 7f)
                {
                    Vector2 to = Fighters[f.Target].Pos - f.Pos;
                    if (to.sqrMagnitude > 645 * 645 || Crosses(f.Pos, Fighters[f.Target].Pos, 9)) continue;
                    Vector2 lead = Fighters[f.Target].Move * (to.magnitude * .14f);
                    f.Facing = (to + lead + new Vector2(_random.Next(-54,55), _random.Next(-54,55))).normalized;
                    if (Elapsed >= 14 && f.SkillCooldown <= 0 && to.sqrMagnitude < 255 * 255) Cast(i, f);
                    Shoot(i, f);
                }
            }
            AdvanceShots();
            Placement = Fighters[0].Alive ? Remaining : Placement;
            if (Remaining <= 1 || !Fighters[0].Alive || Elapsed >= Duration)
            {
                Finished = true;
                if (Remaining == 1 || Elapsed >= Duration)
                    Winner = BestSurvivor();
                if (Fighters[0].Alive) Placement = Winner == 0 ? 1 : 2;
            }
        }

        private static float Saturate(float v) => Math.Min(1f, Math.Max(0f, v));

        private int BestSurvivor()
        {
            float best = float.NegativeInfinity;
            int winner = -1;
            for (int i = 0; i < Fighters.Length; i++)
            {
                Fighter f = Fighters[i];
                if (!f.Alive) continue;
                float score = f.Hp + f.Shield + f.Kills * 10 - (f.Pos - Center).magnitude;
                if (score <= best) continue;
                winner = i;
                best = score;
            }
            return winner;
        }

        private void MoveFighter(Fighter f)
        {
            Vector2 direction = f.Move;
            foreach (var other in Fighters)
            {
                if (!other.Alive || other == f) continue;
                Vector2 offset = f.Pos - other.Pos;
                if (offset.sqrMagnitude < Body * Body * 4)
                    direction += offset.normalized * (1 - offset.magnitude / (2 * Body)) * 2;
            }
            float speed = (f == Fighters[0] ? 1f : .77f) * (f.Class == 2 ? 236 : 212)
                * (f.Slow > 0 ? .58f : 1) * (f.Boost > 0 ? 2.6f : 1)
                * (f.Feather > 0 ? 1.22f : InWater(f.Pos) ? FordSpeed : 1);
            Vector2 step = direction * (Step * speed);
            Vector2 prev = f.Pos;
            if (!Blocked(f.Pos + new Vector2(step.x, 0), Body)) f.Pos.x += step.x;
            if (!Blocked(f.Pos + new Vector2(0, step.y), Body)) f.Pos.y += step.y;
            f.Moving = (f.Pos - prev).sqrMagnitude > .01f;
            if (f.Moving && f.AttackFlash <= 0) f.Facing = direction.normalized;
        }

        private static bool Wants(Fighter f, int kind)
        {
            switch (kind)
            {
                case 0: return f.Level < LevelLimit;
                case 1: return f.Hp < f.MaxHp;
                case 2: return f.Shield < 50;
                case 4: return f.Feather <= 0;
                case Comet:
                case Prism:
                case Echo: return f.Focus != kind;
                default: return f.Level < LevelLimit || f.Hp < f.MaxHp || f.Shield < 50;
            }
        }

        private void Collect(Fighter f)
        {
            foreach (var loot in Loot)
            {
                if (loot.Taken || (loot.Pos - f.Pos).sqrMagnitude > 72 * 72 || !Wants(f, loot.Kind)) continue;
                loot.Taken = true;
                f.Collected++;
                switch (loot.Kind)
                {
                    case 0: Experience(f, 2); break;
                    case 1: f.Hp = Math.Min(f.MaxHp, f.Hp + 38); break;
                    case 2: f.Shield = Math.Min(50, f.Shield + 30); break;
                    case 4: f.Feather = FeatherDuration; break;
                    case Comet:
                    case Prism:
                    case Echo: f.Focus = loot.Kind; break;
                    default:
                        f.Shield = Math.Min(50, f.Shield + 16);
                        f.Hp = Math.Min(f.MaxHp, f.Hp + 12);
                        Experience(f, 3);
                        break;
                }
            }
        }

        private static void Experience(Fighter f, int amount)
        {
            if (f.Level >= LevelLimit) return;
            f.Xp += amount;
            if (f.Xp < f.NextXp) return;
            f.Xp -= f.NextXp;
            f.Level++;
            f.MaxHp += 8;
            f.Hp += 8;
            if (f.Level == LevelLimit) f.Xp = 0;
        }

        private void Shoot(int owner, Fighter f)
        {
            f.AttackFlash = .24f;
            f.Cooldown = (f.Class == 2 ? .36f : .49f) * (owner == 0 ? 1 : 1.35f);
            float power = f.Class == 0 ? 20 : f.Class == 1 ? 17 : 13;
            switch (f.Focus)
            {
                case Comet:
                    f.Cooldown *= 1.24f;
                    Launch(owner, f, f.Facing, power * 1.38f, Comet);
                    break;
                case Prism:
                    f.Cooldown *= 1.12f;
                    var side = new Vector2(-f.Facing.y, f.Facing.x) * .23f;
                    Launch(owner, f, f.Facing, power * .79f, Prism);
                    Launch(owner, f, (f.Facing + side).normalized, power * .42f, Prism);
                    Launch(owner, f, (f.Facing - side).normalized, power * .42f, Prism);
                    break;
                case Echo:
                    f.Cooldown *= .65f;
                    Launch(owner, f, f.Facing, power * .72f, Echo);
                    break;
                default: Launch(owner, f, f.Facing, power); break;
            }
        }

        private void Launch(int owner, Fighter f, Vector2 direction, float power, int focus = 0)
        {
            // Give the opening looting phase breathing room, then ramp up pressure on the way to the court.
            float scale = owner == 0 ? .85f : .4f + .42f * Saturate(Elapsed / 70);
            Shots.Add(new Shot
            {
                Pos = f.Pos, Vel = direction * (f.Class == 2 ? 775 : 710) * (focus == Comet ? 1.32f : 1),
                Owner = owner, Class = f.Class, Focus = focus,
                Life = 1.08f, Damage = scale * power * (1 + (f.Level - 1) * .09f)
            });
        }

        private void Cast(int owner, Fighter f)
        {
            f.SkillCooldown = SkillDelay;
            f.SkillFlash = .45f;
            switch (f.Class)
            {
                case 0:
                    for (int k = 0; k < 12; k++)
                    {
                        double angle = 2 * Math.PI * k / 12;
                        Launch(owner, f, new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)), 16);
                    }
                    break;
                case 1:
                    for (int i = 0; i < Fighters.Length; i++)
                    {
                        var victim = Fighters[i];
                        if (i == owner || !victim.Alive || (victim.Pos - f.Pos).sqrMagnitude > 315 * 315 ||
                            Crosses(f.Pos, victim.Pos, 0)) continue;
                        victim.Slow = 2.8f;
                        Hurt(i, owner, owner == 0 ? 24 : 13);
                    }
                    break;
                case 2:
                    f.Slow = 0;
                    f.Boost = .7f;
                    f.Shield = Math.Min(50, f.Shield + 18);
                    break;
            }
        }

        private void AdvanceShots()
        {
            for (int index = Shots.Count - 1; index >= 0; index--)
            {
                Shot s = Shots[index];
                s.Pos += s.Vel * Step;
                s.Life -= Step;
                bool expired = s.Life <= 0 || Blocked(s.Pos, 9);
                if (!expired)
                {
                    for (int i = 0; i < Fighters.Length; i++)
                    {
                        Fighter hit = Fighters[i];
                        if (i == s.Owner || !hit.Alive || hit.Height > DodgeHeight ||
                            (s.Pos - hit.Pos).sqrMagnitude > 42 * 42) continue;
                        if (s.Class == 1) hit.Slow = Math.Max(.65f, hit.Slow);
                        Hurt(i, s.Owner, s.Damage);
                        expired = true;
                        break;
                    }
                }
                if (expired) Shots.RemoveAt(index);
                else Shots[index] = s;
            }
        }

        private void Hurt(int victim, int owner, float damage, bool storm = false)
        {
            var f = Fighters[victim];
            if (!f.Alive || Remaining <= 1) return;
            if (!storm)
            {
                float absorbed = Math.Min(f.Shield, damage);
                f.Shield -= absorbed;
                damage -= absorbed;
                f.HitFlash = .17f;
            }
            f.Hp = Math.Max(0, f.Hp - damage);
            if (f.Alive) return;
            if (victim == 0) Placement = Remaining;
            Remaining--;
            if (owner >= 0)
            {
                Fighters[owner].Kills++;
                if (Fighters[owner].Alive) Experience(Fighters[owner], 2);
            }
            AddDrop(f.Pos, 3);
        }

        private int NearestOpponent(int index, float range)
        {
            int nearest = -1;
            float best = range * range;
            var origin = Fighters[index].Pos;
            for (int i = 0; i < Fighters.Length; i++)
            {
                if (i == index || !Fighters[i].Alive) continue;
                float distance = (Fighters[i].Pos - origin).sqrMagnitude;
                if (distance >= best || Crosses(origin, Fighters[i].Pos, 9)) continue;
                nearest = i;
                best = distance;
            }
            return nearest;
        }

        private void Think(int index, Fighter f)
        {
            f.Think = .18f + (float)_random.NextDouble() * .09f;
            f.Target = NearestOpponent(index, 385 + 220 * Saturate(Elapsed / 90));
            Vector2 goal;
            if ((f.Pos - Center).magnitude > Radius - 126) goal = Center;
            else if (f.Target >= 0 && Elapsed > 7)
            {
                Vector2 offset = Fighters[f.Target].Pos - f.Pos;
                Vector2 dir = offset.normalized;
                if (_random.Next(10) == 0) f.Strafe *= -1;
                float approach = offset.magnitude > 315 ? 1 : offset.magnitude < 185 ? -.85f : 0;
                goal = f.Pos + 185 * (dir * approach + new Vector2(-dir.y, dir.x) * (f.Strafe * .66f));
                if (Blocked(goal, Body)) { f.Strafe *= -1; goal = Fighters[f.Target].Pos; }
            }
            else
            {
                float best = 560 * 560;
                Drop selected = null;
                foreach (var d in Loot)
                {
                    if (d.Taken || !Wants(f, d.Kind) || (d.Pos - Center).magnitude > Radius - 75) continue;
                    float cost = (d.Pos - f.Pos).sqrMagnitude * (d.Kind == 3 ? .6f : 1);
                    if (cost >= best) continue;
                    best = cost;
                    selected = d;
                }
                if (selected != null) goal = selected.Pos;
                else
                {
                    if (Elapsed >= f.WanderTime || (f.Pos - f.Wander).sqrMagnitude < 95 * 95)
                    {
                        f.WanderTime = Elapsed + 3;
                        f.Wander = Center + new Vector2(_random.Next(-70,71),_random.Next(-70,71))
                            * (Math.Min(1400, Radius) / 100f);
                        if (Blocked(f.Wander, Body)) f.Wander = Center;
                    }
                    goal = f.Wander;
                }
            }
            goal.x = Mathf.Clamp(goal.x, -MapHalf+Body, MapHalf-Body);
            goal.y = Mathf.Clamp(goal.y, -MapHalf+Body, MapHalf-Body);
            var next = Waypoint(f.Pos, goal);
            if (f.Target < 0 && f.Feather <= 0) next = Crossing(f.Pos, next);
            f.Move = (next - f.Pos).normalized;
            if (Elapsed > 1 && f.Moving && f.JumpCooldown <= 0 &&
                _random.Next(f.Target < 0 ? 36 : 18) == 0) Jump(f);
        }

        // Compare the extra walk to the time lost wading. Never force a distant detour.
        private Vector2 Crossing(Vector2 start, Vector2 goal)
        {
            int dir = Math.Sign(goal.y - start.y);
            if (dir == 0 || InWater(start)) return goal;
            foreach (var bridge in Bridges)
            {
                float gap = (bridge.center.y - start.y) * dir;
                if (gap < -RiverWidth / 2 || (goal.y - bridge.center.y) * dir < RiverWidth / 2) continue;
                if (Math.Abs(start.x - bridge.center.x) > 300) continue;
                float x = Mathf.Clamp(start.x, bridge.xMin + Body, bridge.xMax - Body);
                var exit = new Vector2(x, bridge.center.y + dir * RiverWidth / 2);
                if (gap <= RiverWidth / 2)
                    return bridge.Contains(start) && dir * (exit.y - start.y) > 0 ? exit : goal;
                var entry = exit - Vector2.up * (dir * RiverWidth);
                float detour = (start - entry).magnitude + RiverWidth + (goal - exit).magnitude;
                float wade = (start - goal).magnitude + RiverWidth * (1 / FordSpeed - 1);
                if (detour < wade && !Crosses(start, entry, Body) && !Crosses(exit, goal, Body))
                    return (start - entry).sqrMagnitude < Body * Body ? exit : entry;
            }
            return goal;
        }

        private bool Blocked(Vector2 point, float margin)
        {
            if (Math.Abs(point.x) > MapHalf - margin || Math.Abs(point.y) > MapHalf - margin) return true;
            foreach (var b in Blocks)
                if (Math.Abs(b.Pos.x - point.x) < b.Size.x * .5f + margin &&
                    Math.Abs(b.Pos.y - point.y) < b.Size.y * .5f + margin) return true;
            return false;
        }

        // Segment vs expanded rectangle via the separating axes x, y and the segment normal.
        internal bool Occluded(Vector2 a,Vector2 b) => Crosses(a,b,0);

        private bool Crosses(Vector2 a, Vector2 b, float margin)
        {
            Vector2 mid = (a + b) * .5f;
            Vector2 delta = (b - a) * .5f;
            float dx = Math.Abs(delta.x), dy = Math.Abs(delta.y);
            foreach (var wall in Blocks)
            {
                Vector2 p = mid - wall.Pos;
                float w = wall.Size.x * .5f + margin, h = wall.Size.y * .5f + margin;
                if (Math.Abs(p.x) > dx + w || Math.Abs(p.y) > dy + h) continue;
                if (Math.Abs(delta.x*p.y - delta.y*p.x) <= w*dy + h*dx) return true;
            }
            return false;
        }

        private static Vector2 CellCenter(int i) =>
            new Vector2((i % Grid + .5f) * Tile - MapHalf, (i / Grid + .5f) * Tile - MapHalf);
        private static int Cell(Vector2 p) => (int)((p.y + MapHalf) / Tile) * Grid + (int)((p.x + MapHalf) / Tile);

        // One reusable breadth-first queue. Only bots whose direct route is blocked need this search.
        private Vector2 Waypoint(Vector2 start, Vector2 goal)
        {
            if (!Crosses(start, goal, Body)) return goal;
            Array.Clear(_parent, 0, _parent.Length);
            int from = Cell(start), target = Cell(goal);
            _queue[0] = from;
            _parent[from] = -1;
            int read = 0, written = 1;
            while (read < written && _parent[target] == 0)
            {
                int current = _queue[read++];
                foreach (int edge in Edges)
                {
                    int next = current + edge;
                    if ((uint)next >= (uint)_parent.Length || _walls[next] || _parent[next] != 0 ||
                        Math.Abs(next % Grid - current % Grid) > 1) continue;
                    _parent[next] = current + 1;
                    _queue[written++] = next;
                }
            }
            if (_parent[target] == 0) return CellCenter(from);
            while (target != from && Crosses(start, CellCenter(target), Body))
                target = _parent[target] - 1;
            return CellCenter(target);
        }
    }
}
