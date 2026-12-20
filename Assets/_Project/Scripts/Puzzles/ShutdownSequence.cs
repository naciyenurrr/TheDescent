using TheDescent.Core;
using TheDescent.UI;
using UnityEngine;

namespace TheDescent.Puzzles
{
    /// <summary>
    /// Floor 1, stage 2: drain the system. Valves A–D must match the Thursday irrigation lines (Floor 5:
    /// A, C, D open, B closed); then the breakers are pulled in the emergency order 3·1·4·2 (Floor 4).
    /// A breaker pulled with the wrong valves, or out of order, resets the breakers.
    /// </summary>
    public class ShutdownSequence : MonoBehaviour
    {
        [SerializeField] private ShutdownValve[] valves;
        [SerializeField] private bool[] valveSolution = { true, false, true, true };
        [SerializeField] private ShutdownBreaker[] breakers;       // index = breaker number - 1
        [SerializeField] private int[] order = { 3, 1, 4, 2 };
        [SerializeField] private string requiredFlag = "F1_RECORDS";
        [SerializeField] private string solvedFlag = "F1_SHUTDOWN";
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip failClip, stepClip, doneClip;

        private int progress;

        public bool Solved => ProgressionManager.Instance != null && ProgressionManager.Instance.HasFlag(solvedFlag);
        public bool Ready => ProgressionManager.Instance != null && ProgressionManager.Instance.HasFlag(requiredFlag);
        public int Progress => progress;
        public int Failures { get; private set; }

        public void Configure(ShutdownValve[] v, ShutdownBreaker[] b, string required, string solved, AudioSource audio, AudioClip fail, AudioClip step, AudioClip done)
        {
            valves = v; breakers = b; requiredFlag = required; solvedFlag = solved; source = audio; failClip = fail; stepClip = step; doneClip = done;
        }

        private void Start()
        {
            ProgressionManager.Instance.Restored += Sync;
            Sync();
        }

        private void OnDestroy()
        {
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.Restored -= Sync;
        }

        /// <summary>After a load: a solved system shows every control in its final position.</summary>
        private void Sync()
        {
            progress = 0;
            bool solved = Solved;
            for (int i = 0; i < valves.Length; i++) valves[i].SetOpen(solved ? valveSolution[i] : true, false);
            foreach (ShutdownBreaker b in breakers) b.SetDown(solved);
        }

        public bool ValvesCorrect()
        {
            for (int i = 0; i < valves.Length; i++) if (valves[i].IsOpen != valveSolution[i]) return false;
            return true;
        }

        public void OnValveTurned() { /* valves are free to turn until the breakers start */ }

        public bool CanTurnValves => !Solved && progress == 0;

        public void OnBreaker(ShutdownBreaker b)
        {
            if (Solved) return;
            if (!Ready) { HUDController.Notify("Panel kilitli. Önce gözlem terminaline kayıtları işle."); return; }
            if (!ValvesCorrect())
            {
                Fail("BASINÇ HATASI. Hatlarda yanlış vana açık. Kesiciler geri attı.");
                return;
            }
            if (b.Number != order[progress])
            {
                Fail("SIRA HATASI. Kesiciler geri attı.");
                return;
            }
            b.SetDown(true);
            progress++;
            if (progress >= order.Length)
            {
                ProgressionManager.Instance.SetFlag(solvedFlag);
                if (source != null && doneClip != null) source.PlayOneShot(doneClip);
                HUDController.Notify("Uğultu kesildi. Tesis ilk kez sustu. Sonuç odasının kapısı açılıyor.");
            }
            else if (source != null && stepClip != null) source.PlayOneShot(stepClip);
        }

        private void Fail(string message)
        {
            Failures++;
            progress = 0;
            foreach (ShutdownBreaker br in breakers) br.SetDown(false);
            if (source != null && failClip != null) source.PlayOneShot(failClip);
            HUDController.Notify(message);
        }
    }
}
