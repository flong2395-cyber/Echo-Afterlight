using System.Collections.Generic;
using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    // Per-encounter component; the inspector list explicitly defines membership.
    public sealed class EnemyCombatCoordinator : MonoBehaviour
    {
        [SerializeField, Min(1)] private int simultaneousAttacks = 1;
        [SerializeField] private List<BasicEnemyMeleeAI> participants = new List<BasicEnemyMeleeAI>();
        private readonly HashSet<BasicEnemyMeleeAI> holders = new HashSet<BasicEnemyMeleeAI>();
        private readonly List<BasicEnemyMeleeAI> queue = new List<BasicEnemyMeleeAI>();
        private readonly Dictionary<BasicEnemyMeleeAI, float> refreshed = new Dictionary<BasicEnemyMeleeAI, float>();
        private const float RequestExpiry = .25f;

        public bool Request(BasicEnemyMeleeAI enemy)
        {
            if (!isActiveAndEnabled || !participants.Contains(enemy)) return true;
            Prune();
            if (holders.Contains(enemy)) return true;
            if (!refreshed.ContainsKey(enemy)) queue.Add(enemy);
            refreshed[enemy] = Time.realtimeSinceStartup;
            if (holders.Count >= Mathf.Max(1, simultaneousAttacks) || queue.Count == 0 || queue[0] != enemy) return false;
            queue.RemoveAt(0); refreshed.Remove(enemy); holders.Add(enemy); return true;
        }
        public void Release(BasicEnemyMeleeAI enemy)
        {
            if (ReferenceEquals(enemy, null)) return;
            holders.Remove(enemy); queue.Remove(enemy); refreshed.Remove(enemy);
        }
        private void Prune()
        {
            holders.RemoveWhere(e => e == null || !e.isActiveAndEnabled);
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                var e = queue[i];
                if (e == null || !e.isActiveAndEnabled || !participants.Contains(e) || !refreshed.TryGetValue(e, out float last) || Time.realtimeSinceStartup - last > RequestExpiry)
                {
                    queue.RemoveAt(i);
                    if (!ReferenceEquals(e, null)) refreshed.Remove(e);
                }
            }
        }
        private void OnDisable() { holders.Clear(); queue.Clear(); refreshed.Clear(); }
    }
}
