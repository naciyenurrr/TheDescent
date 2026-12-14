using System;
using System.Collections.Generic;
using TheDescent.Core;
using TheDescent.Inventory;
using UnityEngine;

namespace TheDescent.Dialogue
{
    /// <summary>One entry in the conversation log (Journal > Konuşmalar).</summary>
    public struct DialogueHistoryEntry
    {
        public string speaker;
        public string text;
    }

    /// <summary>
    /// Plays DialogueData assets. It owns no UI: it raises events (NodeShown, DialogueEnded)
    /// and the DialogueUI draws them. Flow:
    ///   StartDialogue -> ShowNode -> player Continue / Choose -> ShowNode ... -> EndDialogue
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [SerializeField] private int maxHistory = 200;

        private DialogueData current;
        private DialogueNode currentNode;
        private string defaultSpeaker;
        private Action onFinished;
        private readonly List<DialogueHistoryEntry> history = new List<DialogueHistoryEntry>();

        public bool IsRunning => current != null;
        public IReadOnlyList<DialogueHistoryEntry> History => history;

        /// <summary>(speaker, node, visible choices with availability)</summary>
        public event Action<string, DialogueNode, List<(DialogueChoice choice, bool available)>> NodeShown;
        public event Action DialogueEnded;

        private void Awake() => Instance = this;

        public static bool Evaluate(DialogueCondition condition)
        {
            if (condition == null) return true;
            ProgressionManager p = ProgressionManager.Instance;
            foreach (string f in condition.requiredFlags) if (!p.HasFlag(f)) return false;
            foreach (string f in condition.forbiddenFlags) if (p.HasFlag(f)) return false;
            foreach (ClueData c in condition.requiredClues)
                if (InventoryManager.Instance == null || !InventoryManager.Instance.HasClue(c)) return false;
            return true;
        }

        public void StartDialogue(DialogueData data, string speakerName, Action finished = null)
        {
            if (data == null || IsRunning) return;
            current = data;
            defaultSpeaker = speakerName;
            onFinished = finished;
            GameStateManager.Instance.SetState(GameState.Dialogue);
            ShowNode(data.startNodeId);
        }

        private void ShowNode(string id)
        {
            DialogueNode node = string.IsNullOrEmpty(id) ? null : current.GetNode(id);
            if (node == null)
            {
                EndDialogue();
                return;
            }

            currentNode = node;
            Execute(node.onEnter);
            // An action may have ended the dialogue (e.g. game over).
            if (current == null) return;

            string speaker = string.IsNullOrEmpty(node.speaker) ? defaultSpeaker : node.speaker;
            AddHistory(speaker, node.text);

            var visible = new List<(DialogueChoice, bool)>();
            foreach (DialogueChoice choice in node.choices)
            {
                bool ok = Evaluate(choice.condition);
                if (ok || !choice.hideIfUnavailable) visible.Add((choice, ok));
            }
            NodeShown?.Invoke(speaker, node, visible);
        }

        /// <summary>Called by the UI when the player continues a line that has no choices.</summary>
        public void Continue()
        {
            if (currentNode == null || currentNode.choices.Count > 0) return;
            ShowNode(currentNode.nextNodeId);
        }

        /// <summary>Called by the UI when the player picks an answer.</summary>
        public void Choose(DialogueChoice choice)
        {
            if (currentNode == null || choice == null || !Evaluate(choice.condition)) return;
            AddHistory("Sen", choice.text);
            Execute(choice.actions);
            if (current == null) return;
            ShowNode(choice.nextNodeId);
        }

        public void EndDialogue()
        {
            if (current == null) return;
            current = null;
            currentNode = null;
            if (GameStateManager.Instance.State == GameState.Dialogue)
                GameStateManager.Instance.SetState(GameState.Playing);
            DialogueEnded?.Invoke();
            Action callback = onFinished;
            onFinished = null;
            callback?.Invoke();
        }

        private static void Execute(List<DialogueAction> actions)
        {
            foreach (DialogueAction a in actions)
            {
                switch (a.type)
                {
                    case DialogueActionType.SetFlag: ProgressionManager.Instance.SetFlag(a.value); break;
                    case DialogueActionType.ClearFlag: ProgressionManager.Instance.ClearFlag(a.value); break;
                    case DialogueActionType.GiveClue:
                        if (InventoryManager.Instance != null) InventoryManager.Instance.AddClue(a.clue);
                        break;
                    case DialogueActionType.RaiseEvent: StoryEvents.Raise(a.value); break;
                }
            }
        }

        private void AddHistory(string speaker, string text)
        {
            history.Add(new DialogueHistoryEntry { speaker = speaker, text = text });
            if (history.Count > maxHistory) history.RemoveAt(0);
        }
    }
}
