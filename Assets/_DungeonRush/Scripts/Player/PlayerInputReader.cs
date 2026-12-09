using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonRush.Player
{
    /// <summary>
    /// Reads keyboard/mouse and gamepad once per frame so every other script reads the same values.
    /// Bindings are created in code (no .inputactions asset to keep in sync).
    /// While a menu or cutscene is open (Blocked), gameplay reads nothing.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputReader : MonoBehaviour
    {
        /// <summary>Set by menus, dialogue cutscenes and the death screen.</summary>
        public static bool Blocked;

        public Vector2 Move { get; private set; }
        public Vector2 AimStick { get; private set; }
        public Vector2 PointerPosition { get; private set; }
        public bool UsingGamepad { get; private set; }

        public bool AttackPressed { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool HeavyPressed { get; private set; }
        public bool HeavyHeld { get; private set; }
        public bool HeavyReleased { get; private set; }
        public bool RollPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool FlaskPressed { get; private set; }
        public bool DashPressed { get; private set; }
        public bool ParryPressed { get; private set; }
        public bool SwapPressed { get; private set; }
        public int WeaponSlotPressed { get; private set; }
        public float Scroll { get; private set; }

        private InputAction move, aim, attack, heavy, roll, interact, flask, dash, parry, swap, slot1, slot2, slot3;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Blocked = false;

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            aim = new InputAction("Aim", InputActionType.Value, "<Gamepad>/rightStick");
            attack = Button("Attack", "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            heavy = Button("Heavy", "<Mouse>/rightButton", "<Gamepad>/buttonNorth");
            roll = Button("Roll", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonEast");
            flask = Button("Flask", "<Keyboard>/f", "<Gamepad>/dpad/up");
            dash = Button("Dash", "<Keyboard>/leftShift", "<Gamepad>/leftTrigger");
            parry = Button("Parry", "<Keyboard>/r", "<Gamepad>/rightTrigger");
            swap = Button("Swap", "<Keyboard>/q", "<Gamepad>/rightShoulder");
            slot1 = Button("Slot1", "<Keyboard>/1", null);
            slot2 = Button("Slot2", "<Keyboard>/2", null);
            slot3 = Button("Slot3", "<Keyboard>/3", null);
        }

        private static InputAction Button(string name, string a, string b)
        {
            var action = new InputAction(name, InputActionType.Button, a);
            if (b != null) action.AddBinding(b);
            return action;
        }

        private InputAction[] AllActions => new[] { move, aim, attack, heavy, roll, interact, flask, dash, parry, swap, slot1, slot2, slot3 };

        private void OnEnable()
        {
            foreach (var a in AllActions) a.Enable();
        }

        private void OnDisable()
        {
            foreach (var a in AllActions) a.Disable();
        }

        private void OnDestroy()
        {
            foreach (var a in AllActions) a.Dispose();
        }

        private void Update()
        {
            if (Mouse.current != null) PointerPosition = Mouse.current.position.ReadValue();

            if (Blocked)
            {
                Move = AimStick = Vector2.zero;
                AttackPressed = AttackHeld = HeavyPressed = HeavyHeld = HeavyReleased = false;
                RollPressed = InteractPressed = FlaskPressed = DashPressed = ParryPressed = SwapPressed = false;
                WeaponSlotPressed = 0;
                Scroll = 0f;
                return;
            }

            Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            AimStick = aim.ReadValue<Vector2>();

            AttackPressed = attack.WasPressedThisFrame();
            AttackHeld = attack.IsPressed();
            HeavyPressed = heavy.WasPressedThisFrame();
            HeavyHeld = heavy.IsPressed();
            HeavyReleased = heavy.WasReleasedThisFrame();
            RollPressed = roll.WasPressedThisFrame();
            InteractPressed = interact.WasPressedThisFrame();
            FlaskPressed = flask.WasPressedThisFrame();
            DashPressed = dash.WasPressedThisFrame();
            ParryPressed = parry.WasPressedThisFrame();
            SwapPressed = swap.WasPressedThisFrame();
            WeaponSlotPressed = slot1.WasPressedThisFrame() ? 1 : slot2.WasPressedThisFrame() ? 2 : slot3.WasPressedThisFrame() ? 3 : 0;
            Scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;

            var pad = Gamepad.current;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool padUsed = pad != null && (pad.leftStick.ReadValue().sqrMagnitude > 0.04f
                || AimStick.sqrMagnitude > 0.04f
                || pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
                || pad.buttonNorth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
                || pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame
                || pad.rightShoulder.wasPressedThisFrame);
            bool kbmUsed = (kb != null && kb.anyKey.wasPressedThisFrame)
                || (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 1f
                    || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame));
            if (padUsed) UsingGamepad = true;
            else if (kbmUsed) UsingGamepad = false;
        }
    }
}
