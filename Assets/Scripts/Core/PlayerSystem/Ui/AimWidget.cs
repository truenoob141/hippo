using DG.Tweening;
using TMPro;
using TN141.Core.InputSystem;
using UnityEngine;
using UnityEngine.UI;

namespace TN141.Core.PlayerSystem.Ui
{
    public class AimWidget : MonoBehaviour
    {
        private const string hasHeldFoodActionLabelText = "Press [{0}] to throw food";
        private const string hasAimTargetActionLabelText = "Press [{0}] to interact";
        
        [Inject]
        private readonly EventDispatcher _eventDispatcher;
        [Inject]
        private readonly InputController _inputController;

        [SerializeField]
        private GameObject _actionLabelContainer;
        [SerializeField]
        private Color _hasTargetColor = new(0.66f, 0.66f, 0.66f, 0.66f);
        [SerializeField]
        private float _hasTargetScale = 1.5f;
        [SerializeField]
        private Image _aimImage;
        [SerializeField]
        private TMP_Text _actionLabel;
        
        private Color _initialColor;
        
        private bool _hasTarget;
        private bool _hasHeldFood;

        private void Awake()
        {
            _initialColor = _aimImage.color;
        }

        private void OnEnable()
        {
            _eventDispatcher.Subscribe<OnAimTargetChanged>(OnAimTargetChangedHandler);
            _eventDispatcher.Subscribe<OnHeldFoodChanged>(OnHeldFoodChangedHandler);
            OnAimTargetChangedHandler(new OnAimTargetChanged(null));
        }
        
        private void OnDisable()
        {
            _eventDispatcher.Unsubscribe<OnAimTargetChanged>(OnAimTargetChangedHandler);
            _eventDispatcher.Unsubscribe<OnHeldFoodChanged>(OnHeldFoodChangedHandler);
        }

        private void OnAimTargetChangedHandler(OnAimTargetChanged ev)
        {
            _hasTarget = ev.NewTarget != null;
            _aimImage.DOKill();
            _aimImage.DOColor(_hasTarget ? _hasTargetColor : _initialColor, 0.5f);
            
            var trans = _aimImage.transform;
            trans.DOKill();
            trans.DOScale(_hasTarget ? _hasTargetScale : 1f, 0.5f);

            UpdateLabel();
        }
        
        private void OnHeldFoodChangedHandler(OnHeldFoodChanged ev)
        {
            _hasHeldFood = ev.NewHeldFood != null;
            UpdateLabel();
        }

        private void UpdateLabel()
        {
            var actions = _inputController.GetInputActions();
            if (_hasHeldFood)
            {
                string throwKey = _inputController.GetBindingDisplay(actions.Player.Throw);
                _actionLabel.text = string.Format(hasHeldFoodActionLabelText, throwKey);
                _actionLabelContainer.SetActive(true);
                return;
            }

            string interactKey = _inputController.GetBindingDisplay(actions.Player.Interact);
            _actionLabel.text = string.Format(hasAimTargetActionLabelText, interactKey);
            _actionLabelContainer.SetActive(_hasTarget);
        }
    }
}