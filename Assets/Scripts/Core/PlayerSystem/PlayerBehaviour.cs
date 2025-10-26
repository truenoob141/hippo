using TN141.Core.InputSystem;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.InputSystem;

namespace TN141.Core.PlayerSystem
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerBehaviour : MonoBehaviour
    {
        [Inject]
        private readonly EventDispatcher _eventDispatcher;
        [Inject]
        private readonly InputController _inputController;

        [Header("Movement"), SerializeField]
        private float _walkSpeed = 5f;
        [SerializeField]
        private float _runSpeed = 8f;
        [SerializeField]
        private float _jumpForce = 5f;
        [SerializeField]
        private float _gravity = -9.81f;

        [Header("Camera")]
        [SerializeField]
        private float _mouseSensitivity = 2f;
        [SerializeField]
        private float _minVerticalAngle = -80f;
        [SerializeField]
        private float _maxVerticalAngle = 80f;

        [Header("Interaction"), SerializeField]
        private Transform _handTransform;
        [SerializeField]
        private float _pickupRange = 2f;
        [SerializeField]
        private float _throwForce = 10f;
        [SerializeField]
        private LayerMask _pickupLayer;

        private Camera _cam;
        private CharacterController _characterController;
        private InputActions _inputActions;
        private PlayerInput _playerInput;

        private Vector2 _moveInput;
        private Vector2 _lookInput;

        private Vector3 _horizontalVelocity;
        private Vector3 _verticalVelocity;
        private float _verticalRotation;
        
        private GameObject _aimFood;
        private GameObject _heldFood;
        private Transform _heldFoodParent;
        private Rigidbody _heldFoodRb;

        private void Awake()
        {
            _cam = Camera.main;
            _characterController = GetComponent<CharacterController>();
            _inputActions = _inputController.GetInputActions();

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnEnable()
        {
            var player = _inputActions.Player;

            player.Interact.performed += OnInteractHandler;
            player.Jump.performed += OnJumpHandler;
            player.Throw.performed += OnThrowHandler;
        }

        private void OnDisable()
        {
            var player = _inputActions.Player;

            player.Interact.performed -= OnInteractHandler;
            player.Jump.performed -= OnJumpHandler;
            player.Throw.performed -= OnThrowHandler;
        }

        private void Update()
        {
            var player = _inputActions.Player;
            _moveInput = player.Move.ReadValue<Vector2>();
            _lookInput = player.Look.ReadValue<Vector2>();

            HandleMovement();
            HandleMouseLook();
            HandleAim();
        }
        
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.gameObject.layer != LayerMask.NameToLayer("Food"))
                return;
            
            var body = hit.collider.attachedRigidbody;
            if (body == null || body.isKinematic)
                return;

            var pushDir = new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z);
            body.AddForceAtPosition(pushDir * 10, hit.point, ForceMode.Impulse);
        }

        private void HandleMovement()
        {
            bool isRunning = _inputActions.Player.Sprint.IsPressed();
            float currentSpeed = isRunning ? _runSpeed : _walkSpeed;

            var move = transform.right * _moveInput.x + transform.forward * _moveInput.y;
            _horizontalVelocity = move * currentSpeed;
            _characterController.Move(_horizontalVelocity * Time.deltaTime);

            if (_characterController.isGrounded && _verticalVelocity.y < 0)
                _verticalVelocity.y = -2f;

            _verticalVelocity.y += _gravity * Time.deltaTime;
            _characterController.Move(_verticalVelocity * Time.deltaTime);
        }

        private void HandleMouseLook()
        {
            Assert.IsNotNull(_cam);

            float mouseX = _lookInput.x * _mouseSensitivity * Time.deltaTime;
            float mouseY = _lookInput.y * _mouseSensitivity * Time.deltaTime;

            transform.Rotate(Vector3.up * mouseX);

            _verticalRotation -= mouseY;
            _verticalRotation = Mathf.Clamp(_verticalRotation, _minVerticalAngle, _maxVerticalAngle);
            _cam.transform.localRotation = Quaternion.Euler(_verticalRotation, 0f, 0f);
        }

        private void HandleAim()
        {
            bool hasChanged;
            var cameraTransform = _cam.transform;
            if (!Physics.Raycast(cameraTransform.position,
                    cameraTransform.forward,
                    out var hit,
                    _pickupRange,
                    _pickupLayer))
            {
                hasChanged = _aimFood != null;
                _aimFood = null;
            }
            else if (!hit.collider.CompareTag("Food"))
            {
                hasChanged = _aimFood != null;
                _aimFood = null;
            }
            else
            {
                hasChanged = _aimFood != hit.collider.gameObject;
                _aimFood = hit.collider.gameObject;
            }
            
            if (hasChanged)
                _eventDispatcher.Trigger(new OnAimTargetChanged(_aimFood));
        }

        private void OnJumpHandler(InputAction.CallbackContext context)
        {
            if (_characterController.isGrounded)
                _verticalVelocity.y = Mathf.Sqrt(_jumpForce * -2f * _gravity);
        }

        private void OnInteractHandler(InputAction.CallbackContext context)
        {
            if (_heldFood == null)
                TryPickupFood();
        }

        private void OnThrowHandler(InputAction.CallbackContext context)
        {
            if (_heldFood != null)
            {
                ThrowFood();
            }
        }

        private void TryPickupFood()
        {
            Assert.IsNotNull(_cam);

            if (_aimFood == null)
                return;

            _heldFood = _aimFood;
            _heldFoodParent = _heldFood.transform.parent;
            _heldFoodRb = _heldFood.GetComponent<Rigidbody>();

            if (_heldFoodRb != null)
            {
                _heldFoodRb.isKinematic = true;
                _heldFoodRb.useGravity = false;
            }

            _heldFood.transform.SetParent(_handTransform);
            _heldFood.transform.localPosition = Vector3.zero;

            var foodCollider = _heldFood.GetComponent<Collider>();
            if (foodCollider != null)
                foodCollider.enabled = false;

            _eventDispatcher.Trigger(new OnHeldFoodChanged(_heldFood));
        }

        private void ThrowFood()
        {
            Assert.IsNotNull(_cam);

            if (_heldFood == null)
                return;

            _heldFood.transform.SetParent(_heldFoodParent);

            var foodCollider = _heldFood.GetComponent<Collider>();
            if (foodCollider != null)
                foodCollider.enabled = true;

            if (_heldFoodRb != null)
            {
                _heldFoodRb.isKinematic = false;
                _heldFoodRb.useGravity = true;
                
                var throwVelocity = _cam.transform.forward * _throwForce + _horizontalVelocity;
                _heldFoodRb.AddForce(throwVelocity, ForceMode.VelocityChange);
            }

            _heldFood = null;
            _heldFoodParent = null;
            _heldFoodRb = null;
            
            _eventDispatcher.Trigger(new OnHeldFoodChanged(null));
        }
    }
}