using System.Collections.Generic;
using System.Text;
using TheDescent.Core;
using TheDescent.Interaction;
using TheDescent.Inventory;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// Floor 1, stage 1: the observation terminal. Uploads the records the player collected on the way down.
    /// The mandatory record (the Floor 2 dossier) is always carried; the others are listed if found.
    /// </summary>
    public class RecordTerminal : MonoBehaviour, IInteractable
    {
        [System.Serializable]
        public class Record { public string clueId; public string line; }

        [SerializeField] private List<Record> records = new List<Record>();
        [SerializeField] private string doneFlag = "F1_RECORDS";
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;

        private bool Done => ProgressionManager.Instance != null && ProgressionManager.Instance.HasFlag(doneFlag);
        public string Prompt => Done ? "Gözlem terminali: kayıtlar işlendi" : "Kayıtları gözlem terminaline işle";
        public Transform InteractionPoint => transform;

        public void Configure(List<Record> list, string flag, AudioSource audio, AudioClip sound)
        {
            records = list; doneFlag = flag; source = audio; clip = sound;
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public int CountFound()
        {
            int n = 0;
            foreach (Record r in records) if (InventoryManager.Instance.HasClue(r.clueId)) n++;
            return n;
        }

        public void Interact(PlayerInteractor interactor)
        {
            var sb = new StringBuilder();
            int found = CountFound();
            sb.Append($"İşlenen kayıt: <b>{found}/{records.Count}</b>\n\n");
            foreach (Record r in records)
            {
                bool has = InventoryManager.Instance.HasClue(r.clueId);
                sb.Append(has ? $"<color=#6FD49A>■</color> {r.line}\n" : "<color=#5A5F66>□ — eksik kayıt —</color>\n");
            }
            sb.Append("\n<i>Ekranın altında yanıp sönen satır:</i> <b>SONUÇ ÖLÇÜMÜ HAZIR. DÖNGÜYÜ KAPATMAK İÇİN SİSTEMİ BOŞALTIN.</b>");
            if (!Done)
            {
                ProgressionManager.Instance.SetFlag(doneFlag);
                if (source != null && clip != null) source.PlayOneShot(clip);
            }
            InspectPanel.Instance.Show("GÖZLEM TERMİNALİ", sb.ToString());
        }
    }
}
