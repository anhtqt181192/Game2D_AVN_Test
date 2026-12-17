using System;
using System.Collections.Generic;
using System.Linq;
using CuuCung.Data;

namespace CuuCung.Battle
{
    /// <summary>
    /// Mô phỏng trận đấu tự động theo lượt, thuần C# (không phụ thuộc Unity scene).
    /// Cùng đội hình + cùng seed thì luôn ra cùng một trận, nên chiến báo chỉ cần lưu seed để xem lại.
    ///
    /// Luật chính:
    /// - Mỗi hiệp, đạo quân còn sống hành động theo Tốc độ (cao trước; bằng nhau thì phe ta, hàng trước, cột trái trước).
    /// - Đánh thường +25 Nộ, bị trúng đòn +15 Nộ; đủ 100 Nộ thì tung kỹ năng Nộ theo vùng trên lưới 3x3.
    /// - Chọn mục tiêu: Cung Binh nhắm địch ít máu nhất; Kỵ Binh đột kích cùng cột; còn lại đánh hàng trước gần nhất.
    /// - Khắc chế +30%, Mưu Binh xuyên 50% giáp (xem <see cref="BattleRules"/>), Bộ Binh chịu ít sát thương từ Cung Binh,
    ///   Thương Binh có tỉ lệ phản công khi bị đánh cận chiến.
    /// - Trạng thái: Choáng (mất lượt), Trúng độc (mất máu đầu lượt), Câm lặng (không dùng được Nộ), Tăng công/thủ/tốc.
    /// - Hết số hiệp tối đa mà địch chưa bị diệt thì tính là thua.
    /// </summary>
    public static class BattleSimulator
    {
        public const string PlayerColor = "#a8e27a";
        public const string EnemyColor = "#ff9b7a";

        class Unit
        {
            public int index;
            public UnitSetup s;
            public GeneralData def;
            public Side side;
            public TroopType troop;
            public int maxHp, hp, rage;
            public readonly Dictionary<string, int> status = new Dictionary<string, int>();
            public int poisonSource = -1;
            public bool Alive => hp > 0;
            public bool Has(string st) => status.ContainsKey(st);
        }

        public static BattleResult Run(BattleSetup setup, int seed, GameConfig cfg)
        {
            var sim = new Sim(setup, seed, cfg);
            return sim.Run();
        }

        public static string StatusName(string st)
        {
            switch (st)
            {
                case "stun": return "Choáng";
                case "poison": return "Trúng độc";
                case "silence": return "Câm lặng";
                case "atkUp": return "Tăng công";
                case "defUp": return "Tăng thủ";
                case "spdUp": return "Tăng tốc";
                default: return st;
            }
        }

        public static bool IsBuff(string st) => st == "atkUp" || st == "defUp" || st == "spdUp";

        static string RowName(int row) => row == 0 ? "hàng tiền" : row == 1 ? "hàng trung" : "hàng hậu";

        static string N(long n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');

        class Sim
        {
            readonly BattleSetup setup;
            readonly GameConfig cfg;
            readonly BattleConfig bc;
            readonly Random rng;
            readonly List<Unit> units = new List<Unit>();
            readonly BattleResult result;

            public Sim(BattleSetup setup, int seed, GameConfig cfg)
            {
                this.setup = setup;
                this.cfg = cfg;
                bc = cfg.battle ?? new BattleConfig();
                rng = new Random(seed);
                result = new BattleResult { setup = setup, seed = seed };
                for (int i = 0; i < setup.units.Count; i++)
                {
                    var s = setup.units[i];
                    var u = new Unit
                    {
                        index = i, s = s, def = cfg.General(s.generalId), side = s.Side, troop = s.Troop,
                        maxHp = Math.Max(1, s.hp), hp = Math.Max(1, s.hp)
                    };
                    units.Add(u);
                    result.tally.Add(new UnitTally { hpLeft = u.hp });
                }
            }

            string Name(Unit u) => $"<color={(u.side == Side.Player ? PlayerColor : EnemyColor)}>{u.s.name}</color>";

            BattleEvent Emit(BattleEventKind kind, Unit actor = null, Unit target = null, string text = null)
            {
                var e = new BattleEvent
                {
                    kind = kind,
                    actor = actor != null ? actor.index : -1,
                    target = target != null ? target.index : -1,
                    hp = target != null ? target.hp : 0,
                    rage = target != null ? target.rage : 0,
                    actorRage = actor != null ? actor.rage : -1,
                    text = text
                };
                result.events.Add(e);
                return e;
            }

            IEnumerable<Unit> AliveOf(Side side) => units.Where(u => u.side == side && u.Alive);
            bool Over => !AliveOf(Side.Player).Any() || !AliveOf(Side.Enemy).Any();
            static Side Other(Side s) => s == Side.Player ? Side.Enemy : Side.Player;

            float Buff(Unit u, string st) => u.Has(st) ? 1f + bc.buffPercent : 1f;
            int Atk(Unit u) => (int)Math.Round(u.s.atk * Buff(u, "atkUp"));
            int Def(Unit u) => (int)Math.Round(u.s.def * Buff(u, "defUp"));
            float Spd(Unit u) => u.s.spd * Buff(u, "spdUp");

            public BattleResult Run()
            {
                int round = 0;
                while (!Over && round < bc.maxRounds)
                {
                    round++;
                    var ev = Emit(BattleEventKind.Round, text: $"<b>— Hiệp {round} —</b>");
                    ev.value = round;

                    var order = units.Where(u => u.Alive)
                        .OrderByDescending(Spd).ThenBy(u => (int)u.side).ThenBy(u => u.s.row).ThenBy(u => u.s.col).ToList();
                    foreach (var u in order)
                    {
                        if (Over) break;
                        if (!u.Alive) continue;
                        TakeTurn(u);
                    }
                }

                result.rounds = round;
                result.won = !AliveOf(Side.Enemy).Any() && AliveOf(Side.Player).Any();
                result.playerDeaths = units.Count(u => u.side == Side.Player && !u.Alive);
                result.stars = !result.won ? 0 : result.playerDeaths == 0 ? 3 : result.playerDeaths <= 1 ? 2 : 1;
                for (int i = 0; i < units.Count; i++)
                {
                    result.tally[i].alive = units[i].Alive;
                    result.tally[i].hpLeft = units[i].hp;
                }
                int best = -1, bestScore = -1;
                foreach (var u in units.Where(u => u.side == Side.Player))
                {
                    var t = result.tally[u.index];
                    int score = t.damageDealt + t.healing;
                    if (score > bestScore) { bestScore = score; best = u.index; }
                }
                result.mvp = best;

                string endText = result.won
                    ? $"<b>Phe ta thắng sau {round} hiệp!</b>"
                    : AliveOf(Side.Player).Any() ? $"<b>Hết {round} hiệp mà chưa phá được địch. Phe ta thất bại.</b>" : "<b>Phe ta toàn quân bị diệt. Thất bại!</b>";
                var end = Emit(BattleEventKind.End, text: endText);
                end.value = result.won ? 1 : 0;
                return result;
            }

            void TakeTurn(Unit u)
            {
                // Trúng độc: mất máu đầu lượt
                if (u.Has("poison"))
                {
                    int dmg = Math.Max(1, (int)Math.Round(u.maxHp * bc.poisonPercent));
                    var src = u.poisonSource >= 0 ? units[u.poisonSource] : null;
                    Damage(src, u, dmg);
                    var e = Emit(BattleEventKind.Poison, null, u, $"{Name(u)} trúng độc, mất <b>{N(dmg)}</b> máu");
                    e.value = dmg;
                    if (!u.Alive) { Die(src, u); return; }
                }

                if (u.Has("stun"))
                {
                    Emit(BattleEventKind.Stunned, u, null, $"{Name(u)} bị choáng, mất lượt");
                    Tick(u);
                    return;
                }

                var target = PickTarget(u);
                if (target == null) return;

                if (u.rage >= BattleRules.RageMax && !u.Has("silence") && u.def != null)
                    CastSkill(u, target);
                else
                    NormalAttack(u, target);
                Tick(u);
            }

            /// <summary>Giảm thời hạn trạng thái của u sau lượt của u.</summary>
            void Tick(Unit u)
            {
                if (!u.Alive) return;
                foreach (var st in u.status.Keys.ToList())
                {
                    u.status[st]--;
                    if (u.status[st] > 0) continue;
                    u.status.Remove(st);
                    if (st == "poison") u.poisonSource = -1;
                    var e = Emit(BattleEventKind.StatusEnd, null, u);
                    e.status = st;
                }
            }

            Unit PickTarget(Unit u)
            {
                var foes = AliveOf(Other(u.side)).ToList();
                if (foes.Count == 0) return null;
                if (u.troop == TroopType.CungBinh)
                    return foes.OrderBy(f => f.hp / (float)f.maxHp).ThenBy(f => f.s.row).ThenBy(f => f.s.col).First();
                if (u.troop == TroopType.KyBinh)
                {
                    var sameCol = foes.Where(f => f.s.col == u.s.col).OrderBy(f => f.s.row).FirstOrDefault();
                    if (sameCol != null) return sameCol;
                }
                int front = foes.Min(f => f.s.row);
                return foes.Where(f => f.s.row == front)
                    .OrderBy(f => Math.Abs(f.s.col - u.s.col)).ThenBy(f => f.s.col).First();
            }

            static bool IsMelee(TroopType t) => t == TroopType.BoBinh || t == TroopType.KyBinh || t == TroopType.ThuongBinh;

            int Compute(Unit a, Unit d, float mult, out bool crit, out bool counter)
            {
                float dmg = BattleRules.Damage(Atk(a), Def(d), a.troop, d.troop, mult);
                counter = TroopInfo.IsCounter(a.troop, d.troop);
                crit = rng.NextDouble() < bc.critChance;
                if (crit) dmg *= bc.critMultiplier;
                if (d.troop == TroopType.BoBinh && a.troop == TroopType.CungBinh) dmg *= 1f - bc.infantryRangedReduction;
                return Math.Max(1, (int)Math.Round(dmg));
            }

            void Damage(Unit src, Unit target, int dmg)
            {
                int real = Math.Min(dmg, target.hp);
                target.hp -= real;
                result.tally[target.index].damageTaken += real;
                if (src != null) result.tally[src.index].damageDealt += real;
            }

            void GainRage(Unit u, int amount) => u.rage = Math.Min(BattleRules.RageMax, u.rage + amount);

            void Die(Unit killer, Unit dead)
            {
                dead.hp = 0;
                dead.status.Clear();
                if (killer != null && killer.side != dead.side) result.tally[killer.index].kills++;
                Emit(BattleEventKind.Death, killer, dead, $"{Name(dead)} tử trận!");
            }

            static string Tags(bool crit, bool counter)
            {
                if (!crit && !counter) return "";
                var parts = new List<string>();
                if (crit) parts.Add("Bạo kích!");
                if (counter) parts.Add("Khắc chế!");
                return " (" + string.Join(" ", parts) + ")";
            }

            void NormalAttack(Unit u, Unit t)
            {
                GainRage(u, BattleRules.RageOnAttack);
                Emit(BattleEventKind.Attack, u, t);

                float dodge = bc.dodgeChance + (t.Has("spdUp") ? bc.spdUpDodgeBonus : 0f);
                if (rng.NextDouble() < dodge)
                {
                    Emit(BattleEventKind.Dodge, u, t, $"{Name(t)} né được đòn của {Name(u)}");
                    return;
                }

                int dmg = Compute(u, t, 1f, out bool crit, out bool counter);
                Damage(u, t, dmg);
                GainRage(t, BattleRules.RageOnHit);
                var hit = Emit(BattleEventKind.Hit, u, t, $"{Name(u)} đánh {Name(t)}, gây <b>{N(dmg)}</b> sát thương{Tags(crit, counter)}");
                hit.value = dmg; hit.crit = crit; hit.counter = counter;
                if (!t.Alive) { Die(u, t); return; }

                // Thương Binh phản công đòn cận chiến
                if (t.troop == TroopType.ThuongBinh && IsMelee(u.troop) && rng.NextDouble() < bc.spearRiposteChance)
                {
                    Emit(BattleEventKind.Riposte, t, u);
                    int back = Compute(t, u, bc.spearRiposteRate, out bool c2, out bool k2);
                    Damage(t, u, back);
                    GainRage(u, BattleRules.RageOnHit);
                    var h2 = Emit(BattleEventKind.Hit, t, u, $"{Name(t)} phản công {Name(u)}, gây <b>{N(back)}</b> sát thương{Tags(c2, k2)}");
                    h2.value = back; h2.crit = c2; h2.counter = k2;
                    if (!u.Alive) Die(t, u);
                }
            }

            void Apply(Unit caster, Unit t, string st, int turns, bool selfDuringTurn)
            {
                // Trạng thái lên chính mình trong lượt của mình sẽ bị trừ 1 ngay cuối lượt, nên cộng bù 1
                int n = Math.Max(1, turns) + (selfDuringTurn ? 1 : 0);
                t.status[st] = t.status.TryGetValue(st, out int cur) ? Math.Max(cur, n) : n;
                if (st == "poison") t.poisonSource = caster.index;
                var e = Emit(BattleEventKind.Status, caster, t,
                    IsBuff(st) ? $"{Name(t)} được {StatusName(st)} {turns} lượt" : $"{Name(t)} bị {StatusName(st)} {turns} lượt");
                e.status = st; e.value = turns;
            }

            void CastSkill(Unit u, Unit primary)
            {
                var def = u.def;
                var area = def.RageArea;
                float mult = def.rageMultiplier;
                string effect = def.rageEffect ?? "";
                u.rage = 0;
                result.tally[u.index].skills++;

                if (area == RageArea.AllyBuff)
                {
                    var allies = AliveOf(u.side).ToList();
                    var sk = Emit(BattleEventKind.Skill, u, null, $"{Name(u)} dùng <b>{def.rageSkillName}</b> lên {(u.side == Side.Player ? "toàn quân ta" : "toàn quân địch")}");
                    sk.status = def.rageSkillName;
                    sk.cellsSide = u.side;
                    sk.cells = allies.Select(a => a.s.row * Formation.Size + a.s.col).ToList();
                    int heal = Math.Max(1, (int)Math.Round(Atk(u) * mult * bc.allyBuffHealRate));
                    foreach (var a in allies)
                    {
                        int real = Math.Min(heal, a.maxHp - a.hp);
                        a.hp += real;
                        result.tally[u.index].healing += real;
                        var h = Emit(BattleEventKind.Heal, u, a, real > 0 ? $"  » {Name(a)} hồi <b>{N(real)}</b> máu" : null);
                        h.value = real;
                    }
                    if (IsBuff(effect))
                        foreach (var a in allies) Apply(u, a, effect, def.effectTurns, a == u);
                    return;
                }

                var cells = new HashSet<int>(BattleRules.AreaCells(area, primary.s.row, primary.s.col)
                    .Select(c => c.x * Formation.Size + c.y));
                cells.Add(primary.s.row * Formation.Size + primary.s.col);
                var targets = AliveOf(primary.side).Where(f => cells.Contains(f.s.row * Formation.Size + f.s.col))
                    .OrderBy(f => f.s.row).ThenBy(f => f.s.col).ToList();

                string where;
                switch (area)
                {
                    case RageArea.Column: where = $"cột {primary.s.col + 1}"; break;
                    case RageArea.Row: where = RowName(primary.s.row); break;
                    case RageArea.Cross: where = $"chữ thập quanh {Name(primary)}"; break;
                    case RageArea.BackRowPierce: where = $"xuyên cột {primary.s.col + 1}"; break;
                    case RageArea.WholeGrid: where = primary.side == Side.Enemy ? "toàn quân địch" : "toàn quân ta"; break;
                    default: where = Name(primary); break;
                }
                var skill = Emit(BattleEventKind.Skill, u, primary, $"{Name(u)} dùng <b>{def.rageSkillName}</b> lên {where}");
                skill.status = def.rageSkillName;
                skill.cellsSide = primary.side;
                skill.cells = cells.OrderBy(c => c).ToList();

                foreach (var t in targets)
                {
                    int dmg = Compute(u, t, mult, out bool crit, out bool counter);
                    Damage(u, t, dmg);
                    GainRage(t, BattleRules.RageOnHit);
                    var hit = Emit(BattleEventKind.Hit, u, t, $"  » {Name(t)} mất <b>{N(dmg)}</b>{Tags(crit, counter)}");
                    hit.value = dmg; hit.crit = crit; hit.counter = counter;
                    if (!t.Alive) { Die(u, t); continue; }
                    if ((effect == "stun" || effect == "poison" || effect == "silence") && rng.NextDouble() < def.effectChance)
                        Apply(u, t, effect, def.effectTurns, false);
                }
                if (IsBuff(effect)) Apply(u, u, effect, def.effectTurns, true);
            }
        }
    }
}
