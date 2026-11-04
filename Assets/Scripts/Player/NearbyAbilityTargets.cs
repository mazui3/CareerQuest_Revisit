using System.Collections.Generic;
using UnityEngine;

namespace CareerQuest
{
    internal sealed class NearbyAbilityTargets<T> where T : class
    {
        private readonly Dictionary<Collider2D, T> _targets = new Dictionary<Collider2D, T>();
        public void Enter(Collider2D collider)
        {
            var target = collider.GetComponentInParent<T>();
            if (target != null) _targets[collider] = target;
        }
        public void Exit(Collider2D collider) => _targets.Remove(collider);
        public List<T> Snapshot()
        {
            var result = new HashSet<T>();
            var expired = new List<Collider2D>();
            foreach (var pair in _targets)
            {
                if (pair.Key == null || !pair.Key.enabled || !pair.Key.gameObject.activeInHierarchy || !IsAlive(pair.Value))
                    expired.Add(pair.Key);
                else result.Add(pair.Value);
            }
            foreach (var collider in expired) _targets.Remove(collider);
            return new List<T>(result);
        }
        public static bool IsAlive(T target) => target is Component component && component != null && component.gameObject.activeInHierarchy;
        public void Clear() => _targets.Clear();
    }
}
