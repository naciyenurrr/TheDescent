using System;
using System.Collections.Generic;
using TheDescent.Inventory;
using UnityEngine;

namespace TheDescent.Dialogue
{
    /// <summary>
    /// A data-driven conversation. Each conversation is a list of nodes;
    /// each node is one line of speech, optionally followed by player choices.
    ///
    /// Nothing about the story is hard-coded in C#: writers edit these assets in the Inspector
    /// (or the setup scripts that generate them) and the DialogueManager just plays them.
    /// </summary>
    [CreateAssetMenu(menuName = "The Descent/Dialogue", fileName = "Dialogue_")]
    public class DialogueData : ScriptableObject
    {
        public string startNodeId = "start";
        public List<DialogueNode> nodes = new List<DialogueNode>();

        public DialogueNode GetNode(string id) => nodes.Find(n => n.id == id);
    }

    [Serializable]
    public class DialogueNode
    {
        public string id;
        [Tooltip("Shown above the text. Empty = use the NPC's name.")]
        public string speaker;
        [TextArea(2, 6)] public string text;

        [Tooltip("Player answers. If empty, the conversation continues to Next Node Id.")]
        public List<DialogueChoice> choices = new List<DialogueChoice>();

        [Tooltip("Next node when there are no choices. Empty = end of conversation.")]
        public string nextNodeId;

        [Tooltip("Executed when this line is shown.")]
        public List<DialogueAction> onEnter = new List<DialogueAction>();
    }

    [Serializable]
    public class DialogueChoice
    {
        [TextArea(1, 3)] public string text;
        [Tooltip("Empty = end the conversation.")]
        public string nextNodeId;
        public DialogueCondition condition = new DialogueCondition();
        [Tooltip("If the condition fails: hide the choice (true) or show it greyed out (false).")]
        public bool hideIfUnavailable = true;
        public List<DialogueAction> actions = new List<DialogueAction>();
    }

    /// <summary>All listed requirements must be met. An empty condition is always true.</summary>
    [Serializable]
    public class DialogueCondition
    {
        public List<string> requiredFlags = new List<string>();
        public List<string> forbiddenFlags = new List<string>();
        public List<ClueData> requiredClues = new List<ClueData>();
    }

    public enum DialogueActionType
    {
        SetFlag,
        ClearFlag,
        GiveClue,
        RaiseEvent
    }

    /// <summary>A side effect of a line or choice: set a flag, give a clue, raise a story event.</summary>
    [Serializable]
    public class DialogueAction
    {
        public DialogueActionType type;
        [Tooltip("Flag id or event id.")]
        public string value;
        public ClueData clue;
    }

    /// <summary>
    /// Lets one NPC say different things depending on progress:
    /// the first entry whose condition is met is played.
    /// </summary>
    [Serializable]
    public class ConditionalDialogue
    {
        public string note;
        public DialogueCondition condition = new DialogueCondition();
        public DialogueData dialogue;
    }
}
