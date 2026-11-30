using System;
using QFramework;

namespace CareerQuest
{
    public enum ItemId { Tie, Socks, Resume }
    public enum AbilityId { Sneeze, Wave, Dash, Bow }
    public struct InventoryChanged { }
    public struct AbilitiesChanged { }

    // In-memory state for one run; persistence is a separate responsibility.
    public sealed class GameSessionModel : AbstractModel
    {
        private readonly bool[] _items = new bool[Enum.GetValues(typeof(ItemId)).Length];
        private readonly bool[] _unlocked = new bool[Enum.GetValues(typeof(AbilityId)).Length];
        private readonly int[] _uses = new int[Enum.GetValues(typeof(AbilityId)).Length];
        public bool HasItem(ItemId item) => _items[(int)item];
        public bool IsUnlocked(AbilityId ability) => _unlocked[(int)ability];
        public int GetUses(AbilityId ability) => _uses[(int)ability];
        protected override void OnInit() { }

        public void SetItem(ItemId item, bool collected)
        {
            if (_items[(int)item] == collected) return;
            _items[(int)item] = collected;
            this.SendEvent<InventoryChanged>();
        }

        public void Unlock(AbilityId ability)
        {
            if (_unlocked[(int)ability]) return;
            _unlocked[(int)ability] = true;
            this.SendEvent<AbilitiesChanged>();
        }

        public void RecordUse(AbilityId ability) => _uses[(int)ability]++;
        public void ResetStatistics() => Array.Clear(_uses, 0, _uses.Length);
        public void ResetRun()
        {
            Array.Clear(_items, 0, _items.Length);
            Array.Clear(_unlocked, 0, _unlocked.Length);
            ResetStatistics();
            this.SendEvent<InventoryChanged>();
            this.SendEvent<AbilitiesChanged>();
        }
    }
}
