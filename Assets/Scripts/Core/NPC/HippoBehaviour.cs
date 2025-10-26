using System;
using TN141.Core.FoodSystem;
using TN141.Core.PlayerSystem;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace TN141.Core.NPC
{
    public class HippoBehaviour : MonoBehaviour
    {
        private static readonly int isJawOpened = Animator.StringToHash("IsJawOpened");
        private static readonly int processFood = Animator.StringToHash("ProcessFood");

        [Inject]
        private readonly EventDispatcher _eventDispatcher;

        [SerializeField]
        private Transform _neck;
        [SerializeField]
        private Transform _lookAtTarget;
        [SerializeField] 
        private ParticleSystem _chewParticles;
        [SerializeField]
        private Animator _animator;
        [SerializeField]
        private MultiAimConstraint _multiAimConstraint;

        [Header("Look settings"), SerializeField]
        private float _transitionSpeed = 5f;
        [SerializeField]
        private float _detectDistance = 5f;
        [SerializeField]
        private bool _lookOnlyWhenClose = true;

        private Transform _target;
        private GameObject _heldFood;
        private GameObject _lastHeldFood;
        private float _currentWeight;
        private float _desiredWeight;

        private HippoAnimationStateEnum _currentState = HippoAnimationStateEnum.Idle;

        private void Awake()
        {
            var playerBehaviour = FindAnyObjectByType<PlayerBehaviour>(FindObjectsInactive.Include);
            if (playerBehaviour != null)
                _target = playerBehaviour.transform;
        }

        private void OnEnable()
        {
            _eventDispatcher.Subscribe<OnFoodInMouth>(OnFoodInMouthHandler);
            _eventDispatcher.Subscribe<OnHeldFoodChanged>(OnHeldFoodChangedHandler);
        }

        private void OnDisable()
        {
            _eventDispatcher.Unsubscribe<OnFoodInMouth>(OnFoodInMouthHandler);
            _eventDispatcher.Unsubscribe<OnHeldFoodChanged>(OnHeldFoodChangedHandler);
        }

        private void Update()
        {
            if (_target == null || _lookAtTarget == null || _multiAimConstraint == null)
                return;

            bool lookAtFood = _heldFood == null && _lastHeldFood != null && _lastHeldFood.gameObject.activeInHierarchy;
            var lookTarget = lookAtFood ? _lastHeldFood.transform : _target;

            float distance = Vector3.Distance(_neck.position, lookTarget.position);
            float targetWeight = _desiredWeight;
            if (_lookOnlyWhenClose && distance > _detectDistance)
            {
                targetWeight = 0.1f;
                _animator.SetBool(isJawOpened, false);
            }
            else
            {
                _animator.SetBool(isJawOpened, _heldFood != null || lookAtFood);
            }

            // Smooth change constraint weight
            _currentWeight = Mathf.Lerp(_currentWeight, targetWeight, _transitionSpeed * Time.deltaTime);

            // Refresh constraint weight
            var sourceObjects = _multiAimConstraint.data.sourceObjects;
            if (sourceObjects.Count > 0)
            {
                var sourceObject = sourceObjects[0];
                sourceObject.weight = _currentWeight;
                sourceObjects[0] = sourceObject;
                _multiAimConstraint.data.sourceObjects = sourceObjects;
            }

            // Move look target to real target
            // _lookAtTarget.position = Vector3.Lerp(_lookAtTarget.position, _target.position, _transitionSpeed * Time.deltaTime);

            // Get direction to target
            var directionToTarget = (lookTarget.position - _neck.position).normalized;

            // Get clamp from Multi-Aim Constraint
            var constraintData = _multiAimConstraint.data;
            float maxAngle = constraintData.limits.y;

            // Get angle
            float angleToTarget = Vector3.Angle(transform.forward, directionToTarget);

            // Clamp direction
            var clampedDirection = directionToTarget;
            if (angleToTarget > maxAngle)
            {
                var cross = Vector3.Cross(transform.forward, directionToTarget);
                clampedDirection =
                    Quaternion.AngleAxis(maxAngle * Mathf.Sign(Vector3.Dot(cross, transform.up)), transform.up) *
                    transform.forward;
            }

            float targetDistance = Mathf.Max(distance, 2f);
            var desiredPosition = _neck.position + clampedDirection * targetDistance;

            // Move look target to real target
            _lookAtTarget.position = Vector3.Lerp(
                _lookAtTarget.position,
                desiredPosition,
                _transitionSpeed * Time.deltaTime);
        }

        public void OnAnimationStateChanged(HippoAnimationStateEnum state)
        {
            _currentState = state;
            switch (state)
            {
                case HippoAnimationStateEnum.Idle:
                    ToggleLookAt(false, true);
                    break;
                case HippoAnimationStateEnum.MouthOpened:
                    ToggleLookAt(true);
                    break;
                case HippoAnimationStateEnum.MouthClosed:
                    ToggleLookAt(true);
                    break;
                case HippoAnimationStateEnum.Chewing:
                    ToggleLookAt(false, true);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown animation state");
            }
        }

        private void OnFoodInMouthHandler(OnFoodInMouth ev)
        {
            if (_currentState != HippoAnimationStateEnum.MouthOpened)
                return;

            var go = ev.FoodObject;
            if (go == null)
                return;

            var food = go.GetComponent<FoodBehaviour>();
            if (food == null)
                return;

            _lastHeldFood = null;
            _animator.SetTrigger(processFood);
            _chewParticles.Emit(5);
            _eventDispatcher.Trigger(new OnNeedToDespawnFood(go));
        }

        private void OnHeldFoodChangedHandler(OnHeldFoodChanged ev)
        {
            _heldFood = ev.NewHeldFood;
            
            if (_heldFood != null)
                _lastHeldFood = _heldFood;
        }

        private void ToggleLookAt(bool enable, bool immediate = false)
        {
            if (enable)
            {
                _desiredWeight = 1f;

                if (immediate)
                    _currentWeight = 1f;
            }
            else
            {
                _desiredWeight = 0.1f;

                if (immediate)
                    _currentWeight = 0.1f;
            }
        }
    }
}