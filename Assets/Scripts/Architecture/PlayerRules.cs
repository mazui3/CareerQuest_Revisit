using System;
using System.Collections.Generic;

namespace CareerQuest
{
    public sealed class InputLockSet
    {
        private readonly HashSet<object> _owners = new HashSet<object>();
        public bool GameplayEnabled => _owners.Count == 0;
        public bool Acquire(object owner) => owner != null && _owners.Add(owner);
        public bool Release(object owner) => owner != null && _owners.Remove(owner);
        public void Clear() => _owners.Clear();
    }

    public sealed class AbilityBlockWindow
    {
        private float _until;
        public bool IsBlocked(float now) => now < _until;
        public void Block(float now, float duration) => _until = Math.Max(_until, now + Math.Max(0, duration));
        public void Clear() => _until = 0;
    }
}
