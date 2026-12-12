using System;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Shared
{
    /// <summary>
    /// The press + position pair every single-pointer module listens to. Remembers what it bound, so
    /// <see cref="Unbind"/> releases the right actions even after the module's config was swapped.
    /// </summary>
    internal sealed class PointerActions
    {
        InputAction _press;
        InputAction _position;

        Action<InputAction.CallbackContext> _onStarted;
        Action<InputAction.CallbackContext> _onCanceled;
        Action<InputAction.CallbackContext> _onMoved;

        /// <summary>
        /// Changes on every <see cref="Unbind"/>. A module compares it around an event to know whether a
        /// listener disabled it or swapped its config, in which case it must not go on with the old gesture.
        /// </summary>
        public int Session { get; private set; }

        public void Bind(InputActionReference press, InputActionReference position,
                         Action<InputAction.CallbackContext> onStarted,
                         Action<InputAction.CallbackContext> onCanceled,
                         Action<InputAction.CallbackContext> onMoved = null)
        {
            Unbind();

            _press      = press    != null ? press.action    : null;
            _position   = position != null ? position.action : null;
            _onStarted  = onStarted;
            _onCanceled = onCanceled;
            _onMoved    = onMoved;

            if (_press != null)
            {
                _press.started  += _onStarted;
                _press.canceled += _onCanceled;
                InputActionLease.Acquire(_press);
            }

            if (_position != null)
            {
                if (_onMoved != null)
                {
                    _position.performed += _onMoved;
                    _position.canceled  += _onMoved;
                }
                InputActionLease.Acquire(_position);
            }
        }

        public void Unbind()
        {
            Session++;

            if (_press != null)
            {
                _press.started  -= _onStarted;
                _press.canceled -= _onCanceled;
                InputActionLease.Release(_press);
            }

            if (_position != null)
            {
                if (_onMoved != null)
                {
                    _position.performed -= _onMoved;
                    _position.canceled  -= _onMoved;
                }
                InputActionLease.Release(_position);
            }

            _press    = null;
            _position = null;
        }
    }
}
