using UnityEngine;

namespace TheDescent.Interaction
{
    /// <summary>
    /// Anything the player can use with E: NPCs, documents, panels, doors.
    /// PlayerInteractor only knows this interface, so adding a new kind of interactable
    /// never requires changing the player code.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Text shown in the prompt, e.g. "Konuş" (talk).</summary>
        string Prompt { get; }

        /// <summary>Where the prompt / focus check is measured from.</summary>
        Transform InteractionPoint { get; }

        bool CanInteract(PlayerInteractor interactor);

        void Interact(PlayerInteractor interactor);
    }
}
