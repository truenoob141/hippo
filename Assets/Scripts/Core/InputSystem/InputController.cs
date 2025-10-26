using UnityEngine.InputSystem;

namespace TN141.Core.InputSystem
{
    public class InputController
    {
        private InputActions _inputActions;
        
        public InputActions GetInputActions()
        {
            if (_inputActions == null)
            {
                _inputActions = new InputActions();
                _inputActions.Enable();
            }

            return _inputActions;
        }

        public string GetBindingDisplay(InputAction action)
        {
            var control = action.activeControl;
            if (control != null)
                return InputControlPath.ToHumanReadableString(control.path,
                    InputControlPath.HumanReadableStringOptions.OmitDevice);

            return action.GetBindingDisplayString();
        }
    }
}