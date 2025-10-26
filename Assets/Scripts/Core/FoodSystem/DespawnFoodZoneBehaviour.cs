using UnityEngine;

namespace TN141.Core.FoodSystem
{
    [RequireComponent(typeof(Collider))]
    public class DespawnFoodZoneBehaviour : MonoBehaviour
    {
        [Inject]
        private readonly EventDispatcher _eventDispatcher;

        [SerializeField]
        private float _despawnDelay = 5f;
        
        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.layer != LayerMask.NameToLayer("Food"))
                return;
            
            var body = other.attachedRigidbody;
            if (body == null || body.isKinematic)
                return;

            _eventDispatcher.Trigger(new OnNeedToDespawnFood(other.gameObject, _despawnDelay));
        }
    }
}