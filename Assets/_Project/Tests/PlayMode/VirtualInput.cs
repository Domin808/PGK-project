using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace PGK.Tests
{
    /// <summary>
    /// A keyboard and a mouse that exist only during a test. The real ones are switched off for that time,
    /// so moving the mouse while tests run does not change their result.
    /// </summary>
    public sealed class VirtualInput : IDisposable
    {
        // UI Toolkit drops the input of a window without focus. This is the only switch for it and it is not public.
        private static readonly FieldInfo InterfaceWorksWithoutFocus = typeof(VisualElement).Assembly
            .GetType("UnityEngine.UIElements.DefaultEventSystem")
            ?.GetField("IsEditorRemoteConnected", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        private readonly List<InputDevice> realDevices;
        private readonly InputSettings.BackgroundBehavior backgroundBehavior;
        private readonly InputSettings.EditorInputBehaviorInPlayMode editorBehavior;
        private readonly object interfaceSwitch;
        private readonly Keyboard keyboard;
        private readonly Mouse mouse;
        private Vector2 pointer;
        private ushort buttons;

        public VirtualInput()
        {
            // Tests run in a window without focus, which would otherwise swallow the input.
            backgroundBehavior = InputSystem.settings.backgroundBehavior;
            editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            if (InterfaceWorksWithoutFocus == null)
                throw new NotSupportedException("This version of Unity needs another way to let UI Toolkit work without focus.");

            interfaceSwitch = InterfaceWorksWithoutFocus.GetValue(null);
            Func<bool> always = () => true;
            InterfaceWorksWithoutFocus.SetValue(null, always);

            realDevices = InputSystem.devices.Where(device => device.enabled).ToList();
            foreach (InputDevice device in realDevices)
                InputSystem.DisableDevice(device);

            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        public void Dispose()
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            foreach (InputDevice device in realDevices)
                InputSystem.EnableDevice(device);

            InterfaceWorksWithoutFocus.SetValue(null, interfaceSwitch);
            InputSystem.settings.backgroundBehavior = backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorBehavior;
        }

        /// <summary>Holds exactly these keys. Without arguments it releases all of them.</summary>
        public void Hold(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        /// <summary>Position in pixels from the bottom left corner of the screen.</summary>
        public void MovePointer(Vector2 position)
        {
            Vector2 delta = position - pointer;
            pointer = position;
            SendMouse(delta, Vector2.zero);
        }

        public void Press(MouseButton button)
        {
            buttons |= (ushort)(1 << (int)button);
            SendMouse(Vector2.zero, Vector2.zero);
        }

        public void Release(MouseButton button)
        {
            buttons &= (ushort)~(1 << (int)button);
            SendMouse(Vector2.zero, Vector2.zero);
        }

        /// <summary>One notch is 1. A positive number is the wheel turned away from the player.</summary>
        public void Scroll(float notches) =>
            SendMouse(Vector2.zero, new Vector2(0f, notches));

        /// <summary>Clicks at a place in pixels from the bottom left corner of the screen.</summary>
        public IEnumerator Click(MouseButton button, Vector2 position)
        {
            MovePointer(position);
            yield return null;
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        /// <summary>Presses a key for one frame.</summary>
        public IEnumerator Tap(Key key)
        {
            Hold(key);
            yield return null;
            Hold();
            yield return null;
        }

        private void SendMouse(Vector2 delta, Vector2 scroll) =>
            InputSystem.QueueStateEvent(mouse, new MouseState
            {
                position = pointer, delta = delta, scroll = scroll, buttons = buttons
            });
    }
}
