using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// One objective line shown in the HUD. It counts as done when its flag is set.
    /// </summary>
    [Serializable]
    public class ObjectiveStep
    {
        [TextArea(1, 3)] public string text;
        [Tooltip("Flag that completes this step.")]
        public string completeFlag;
        [Tooltip("Shown when the player presses H while this step is active: where to go, what to do.")]
        [TextArea(2, 5)] public string hint;
        [Tooltip("First press of H: a nudge that names no place and no answer.")]
        [TextArea(1, 4)] public string softHint;
        [Tooltip("Third press of H: how the step is solved.")]
        [TextArea(2, 6)] public string solution;

        /// <summary>Hints from vague to explicit; empty levels are left out.</summary>
        public List<string> HintLevels()
        {
            var levels = new List<string>();
            foreach (string s in new[] { softHint, hint, solution }) if (!string.IsNullOrEmpty(s)) levels.Add(s);
            return levels;
        }
    }

    /// <summary>
    /// Design data for one floor of the facility: its name, objectives
    /// and which flag unlocks the elevator. Create via: Assets > Create > The Descent > Floor.
    /// </summary>
    [CreateAssetMenu(menuName = "The Descent/Floor", fileName = "Floor_")]
    public class FloorData : ScriptableObject
    {
        [Range(1, 7)] public int floorNumber = 7;
        public string displayName = "Kayıt Katı";

        [Tooltip("Short line shown under the floor title when the player arrives.")]
        public string subtitle;

        [Tooltip("Objectives in order. The HUD shows the first one that is not finished.")]
        public List<ObjectiveStep> objectives = new List<ObjectiveStep>();

        [Tooltip("When this flag is set, the elevator on this floor unlocks.")]
        public string elevatorUnlockFlag;

        [Tooltip("Shown when the player tries the elevator before the floor's condition is met.")]
        public string elevatorLockedMessage = "ERİŞİM REDDEDİLDİ.";

        [Header("Atmosphere")]
        public Color fogColor = new Color(0.08f, 0.09f, 0.12f);
        [Range(0f, 0.2f)] public float fogDensity = 0.035f;
        public Color ambientColor = new Color(0.12f, 0.13f, 0.16f);
    }
}
