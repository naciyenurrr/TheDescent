using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheDescent.Player
{
    /// <summary>
    /// The ONLY place that talks to the Input System for the player.
    /// Other scripts read simple values (Move, Look, SprintHeld) or subscribe to events
    /// (InteractPressed, PausePressed). Changing a key binding never requires touching gameplay code:
    /// just edit DescentControls.inputactions.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        private InputActionMap playerMap;
        private InputActionMap dialogueMap;
        private InputAction move, look, sprint, jump, interact, pause, journal, hint, crouch;
        private InputAction dialogueContinue;
        private readonly InputAction[] choices = new InputAction[4];

        public Vector2 Move => move != null ? move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => look != null ? look.ReadValue<Vector2>() : Vector2.zero;
        public bool SprintHeld => sprint != null && sprint.IsPressed();
        public bool JumpPressedThisFrame => jump != null && jump.WasPressedThisFrame();

        public event Action InteractPressed;
        public event Action PausePressed;
        public event Action JournalPressed;
        public event Action HintPressed;
        public event Action CrouchPressed;
        public event Action DialogueContinuePressed;
        /// <summary>Argument: zero-based choice index.</summary>
        public event Action<int> DialogueChoicePressed;

        public InputActionAsset Actions { get => actions; set => actions = value; }

        private void Awake()
        {
            if (actions == null)
            {
                Debug.LogError("PlayerInputReader: no InputActionAsset assigned.", this);
                enabled = false;
                return;
            }

            playerMap = actions.FindActionMap("Player", true);
            dialogueMap = actions.FindActionMap("Dialogue", true);
            move = playerMap.FindAction("Move", true);
            look = playerMap.FindAction("Look", true);
            sprint = playerMap.FindAction("Sprint", true);
            jump = playerMap.FindAction("Jump", true);
            interact = playerMap.FindAction("Interact", true);
            pause = playerMap.FindAction("Pause", true);
            journal = playerMap.FindAction("Journal", true);
            hint = playerMap.FindAction("Hint", true);
            crouch = playerMap.FindAction("Crouch", true);
            dialogueContinue = dialogueMap.FindAction("Continue", true);
            for (int i = 0; i < choices.Length; i++) choices[i] = dialogueMap.FindAction($"Choice{i + 1}", true);
        }

        private void OnEnable()
        {
            if (playerMap == null) return;
            interact.performed += OnInteract;
            pause.performed += OnPause;
            journal.performed += OnJournal;
            hint.performed += OnHint;
            crouch.performed += OnCrouch;
            dialogueContinue.performed += OnContinue;
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i; // capture a copy for the lambda
                choices[i].performed += _ => DialogueChoicePressed?.Invoke(index);
            }
            playerMap.Enable();
            dialogueMap.Enable();
        }

        private void OnDisable()
        {
            if (playerMap == null) return;
            interact.performed -= OnInteract;
            pause.performed -= OnPause;
            journal.performed -= OnJournal;
            hint.performed -= OnHint;
            crouch.performed -= OnCrouch;
            dialogueContinue.performed -= OnContinue;
            playerMap.Disable();
            dialogueMap.Disable();
        }

        private void OnInteract(InputAction.CallbackContext _) => InteractPressed?.Invoke();
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
        private void OnJournal(InputAction.CallbackContext _) => JournalPressed?.Invoke();
        private void OnHint(InputAction.CallbackContext _) => HintPressed?.Invoke();
        private void OnCrouch(InputAction.CallbackContext _) => CrouchPressed?.Invoke();
        private void OnContinue(InputAction.CallbackContext _) => DialogueContinuePressed?.Invoke();
    }
}
