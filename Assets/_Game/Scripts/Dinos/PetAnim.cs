using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// One move/idle switch for every ripped monster rig:
    /// Steal-Escape pets use a "Run" bool, Steal-Eggs pets an "IsMoving" bool, and the biome bosses
    /// (MonsterBase controller) have no move parameter at all, so their Walk/Idle states are played directly.
    /// </summary>
    public static class PetAnim
    {
        static readonly int Run = Animator.StringToHash("Run");
        static readonly int IsMoving = Animator.StringToHash("IsMoving");
        static readonly int WalkState = Animator.StringToHash("Walk");
        static readonly int RunState = Animator.StringToHash("Run");
        static readonly int IdleState = Animator.StringToHash("Idle");

        static bool HasParam(Animator a, int hash, AnimatorControllerParameterType type)
        {
            foreach (var p in a.parameters) if (p.nameHash == hash && p.type == type) return true;
            return false;
        }

        public static void SetMoving(Animator a, bool moving)
        {
            if (!a || !a.runtimeAnimatorController || !a.isActiveAndEnabled) return;
            if (HasParam(a, Run, AnimatorControllerParameterType.Bool)) { a.SetBool(Run, moving); return; }
            if (HasParam(a, IsMoving, AnimatorControllerParameterType.Bool)) { a.SetBool(IsMoving, moving); return; }
            // no parameter: drive the states (boss rigs start asleep, so this also wakes them up)
            int target = moving ? (a.HasState(0, WalkState) ? WalkState : RunState) : IdleState;
            if (!a.HasState(0, target)) return;
            var cur = a.GetCurrentAnimatorStateInfo(0);
            if (cur.shortNameHash != target && !a.IsInTransition(0)) a.CrossFadeInFixedTime(target, 0.2f);
        }
    }
}
