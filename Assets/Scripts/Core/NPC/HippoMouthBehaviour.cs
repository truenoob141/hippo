using UnityEngine;

namespace TN141.Core.NPC
{
    public class HippoMouthBehaviour : MonoBehaviour
    {
        [Inject]
        private readonly EventDispatcher _eventDispatcher;
        
        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.layer != LayerMask.NameToLayer("Food"))
                return;
            
            var body = other.attachedRigidbody;
            if (body == null || body.isKinematic)
                return;

            _eventDispatcher.Trigger(new OnFoodInMouth(other.gameObject));
        }
    }
}