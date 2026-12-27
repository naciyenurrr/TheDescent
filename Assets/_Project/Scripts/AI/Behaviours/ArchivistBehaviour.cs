using System;
using TheDescent.Core;
using TheDescent.Inventory;
using UnityEngine;

namespace TheDescent.AI
{
    /// <summary>
    /// Floor 2, the Archivist: a blind thing made of files, with a gramophone horn for an ear. The shared brain does the
    /// hunting by sound (its GuardConfig has no view distance but very sharp hearing); this part adds what it wants:
    /// not the player, but the papers. Whoever is caught is dragged out and the last document goes back to its shelf.
    /// </summary>
    public class ArchivistBehaviour : GuardBehaviour
    {
        [Serializable]
        public struct Paper { public ClueData clue; public string flag; public string shelf; }

        [SerializeField] private Paper[] papers;
        [Tooltip("Once the elevator is open the papers have done their work and stay with the player.")]
        [SerializeField] private string finishedFlag;
        [SerializeField] private Transform horn;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip callClip;

        private Vector3 listenTo;
        private float listenUntil;

        public override string HudLabel => Guard.State == GuardState.Chase ? "ARŞİVCİ SENİ DUYDU — UZAKLAŞ, SUS" : "ARŞİVCİ DİNLİYOR";

        public void Configure(Paper[] documents, string finished, Transform ear, AudioSource source, AudioClip call)
        {
            papers = documents; finishedFlag = finished; horn = ear; voice = source; callClip = call;
        }

        private void Start() => Guard.StateChanged += OnStateChanged;
        private void OnDestroy() { if (Guard != null) Guard.StateChanged -= OnStateChanged; }
        private void OnStateChanged(GuardState s) { if (s == GuardState.Chase) voice.PlayOneShot(callClip); }

        public override bool Think(float dt)
        {
            if (Guard.HasHeardNoise) { listenTo = Guard.NoisePosition; listenUntil = Time.time + 3f; }
            return false; // the shared brain hunts by ear
        }

        private void LateUpdate()
        {
            // The horn turns to the last sound; otherwise it sweeps like an ear.
            Quaternion want = transform.rotation * Quaternion.Euler(-8f, Mathf.Sin(Time.time * 0.8f) * 55f, 0f);
            if (Time.time < listenUntil)
            {
                Vector3 d = listenTo + Vector3.up - horn.position;
                if (d.sqrMagnitude > 0.2f) want = Quaternion.LookRotation(d);
            }
            horn.rotation = Quaternion.RotateTowards(horn.rotation, want, 260f * Time.deltaTime);
        }

        public override string OnPlayerTaken()
        {
            const string dragged = "Kâğıttan eller seni raflar boyunca sürükledi.";
            var p = ProgressionManager.Instance; var inv = InventoryManager.Instance;
            if (p.HasFlag(finishedFlag)) return dragged;
            for (int i = inv.Clues.Count - 1; i >= 0; i--)
                foreach (Paper paper in papers)
                {
                    if (paper.clue != inv.Clues[i]) continue;
                    inv.RemoveClue(paper.clue);
                    p.ClearFlag(paper.flag);
                    return $"{dragged}\n\"{paper.clue.title}\" yerine döndü: {paper.shelf}.";
                }
            return dragged;
        }
    }
}
