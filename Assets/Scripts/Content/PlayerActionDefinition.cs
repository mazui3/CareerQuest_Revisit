using UnityEngine;

namespace CareerQuest
{
    [CreateAssetMenu(menuName = "Career Quest/Player Action")]
    public sealed class PlayerActionDefinition : ScriptableObject
    {
        public AbilityId Id;
        [Min(0)] public float Duration = 0.65f;
        [Min(0)] public float EffectDelay = 0.5f;
        [Min(0)] public float Cooldown = 1;
        public ActionMovementRequirement Movement = ActionMovementRequirement.Stationary;
        public bool BlocksMovement = true;
        public bool BlocksJump = true;
        public string AnimationTrigger;
        public string AnimationBool;
        [Header("Sound")]
        public AudioClip StartSound;
        [Range(0, 1)] public float SoundVolume = 1;

        public ActionDefinition CreateRuntimeDefinition() =>
            new ActionDefinition(Duration, EffectDelay, Cooldown, Movement, BlocksMovement, BlocksJump);
    }
}
