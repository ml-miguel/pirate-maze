using System;
using System.Collections.Generic;
using System.Text;

namespace PirateMaze.Core
{
    public sealed class CombatResult
    {
        public bool PlayerWon;
        public int PlayerHpLeft;
        public int PlayerDamageTaken;
        public int Turns;
        public string Log;
    }

    /// <summary>
    /// Пошаговый автобой, чистая функция: никаких узлов, таймеров и анимаций.
    /// Лог отдельно от результата — вид просто проигрывает его по шагам.
    /// </summary>
    public static class CombatResolver
    {
        public static CombatResult Resolve(FighterStats player, FighterStats enemy, Rng rng, double variance = 0.15)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (variance < 0) variance = 0;

            int playerHp = player.MaxHp;
            int enemyHp = enemy.MaxHp;
            int turns = 0;
            var log = new StringBuilder();

            while (playerHp > 0 && enemyHp > 0)
            {
                turns++;

                int damage = Damage(player.Attack, enemy.Defense, rng, variance);
                enemyHp -= damage;
                Append(log, "Пират бьёт на " + damage + " (у врага " + Math.Max(0, enemyHp) + ")");
                if (enemyHp <= 0) break;

                damage = Damage(enemy.Attack, player.Defense, rng, variance);
                playerHp -= damage;
                Append(log, "Монстр бьёт на " + damage + " (у пирата " + Math.Max(0, playerHp) + ")");
            }

            int survived = Math.Max(0, playerHp);

            return new CombatResult
            {
                PlayerWon = playerHp > 0,
                PlayerHpLeft = survived,
                PlayerDamageTaken = player.MaxHp - survived,
                Turns = turns,
                Log = log.ToString()
            };
        }

        /// <summary>Урон = атака с разбросом минус защита, но всегда минимум 1.</summary>
        public static int Damage(int attack, int defense, Rng rng, double variance)
        {
            double roll = 1.0 + (rng.NextDouble() * 2.0 - 1.0) * variance;
            int raw = (int)Math.Round(attack * roll);
            int damage = raw - defense;
            return damage < 1 ? 1 : damage;
        }

        private static void Append(StringBuilder log, string line)
        {
            // Лог ограничиваем: он нужен для анимации, а не как летопись.
            log.Append(line);
            log.Append('\n');
        }
    }
}
