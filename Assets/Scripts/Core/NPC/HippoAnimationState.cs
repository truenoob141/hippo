using UnityEngine;

namespace TN141.Core.NPC
{
    public class HippoAnimationState : StateMachineBehaviour
    {
        [SerializeField]
        private HippoAnimationStateEnum _state;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            var hippo = animator.GetComponent<HippoBehaviour>();
            hippo?.OnAnimationStateChanged(_state);
        }
    }
}