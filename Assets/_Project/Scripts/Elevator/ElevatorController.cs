using System;
using System.Collections;
using System.Collections.Generic;
using TheDescent.Core;
using TheDescent.Player;
using TheDescent.UI;
using Unity.Cinemachine;
using UnityEngine;

namespace TheDescent.Elevator
{
    /// <summary>Where the cabin stops on one floor and that floor's landing doors.</summary>
    [Serializable]
    public class ElevatorStop
    {
        public int floorNumber;
        [Tooltip("Cabin floor position when parked at this level.")]
        public Transform stopPoint;
        public ElevatorDoors doors;
    }

    /// <summary>
    /// The central elevator: the spine of the whole game.
    ///
    /// State machine:
    ///   Parked  --(floor unlocked + call panel)-->  DoorsOpen
    ///   DoorsOpen --(cabin panel, player inside)--> Departing (doors close)
    ///   Departing --> Moving (cabin travels down the shaft, player parented to it)
    ///   Moving --> Arriving (next floor's doors open) --> DoorsOpen on the new floor
    ///
    /// Whether a floor is unlocked is NOT stored here: it simply asks the ProgressionManager
    /// whether that floor's unlock flag (from FloorData) is set.
    /// </summary>
    public class ElevatorController : MonoBehaviour
    {
        public enum ElevatorState { Parked, DoorsOpen, Departing, Moving, Arriving }

        public static ElevatorController Instance { get; private set; }

        [SerializeField] private Transform cabin;
        [SerializeField] private List<ElevatorStop> stops = new List<ElevatorStop>();
        [SerializeField] private int startFloor = 7;

        [Header("Ride")]
        [Tooltip("Seconds to travel one floor.")]
        [SerializeField] private float travelDuration = 7f;
        [SerializeField] private AnimationCurve travelCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("Feedback")]
        [SerializeField] private AudioSource cabinAudio;
        [SerializeField] private AudioClip lockedClip;
        [SerializeField] private AudioClip startClip;
        [SerializeField] private AudioClip arriveClip;
        [SerializeField] private AudioSource rideLoop;
        [SerializeField] private CinemachineImpulseSource impulse;

        public ElevatorState State { get; private set; } = ElevatorState.Parked;
        public int CurrentFloor { get; private set; }
        public bool PlayerInside { get; set; }
        public Transform Cabin => cabin;

        /// <summary>Raised when the cabin arrives at a floor (argument: floor number).</summary>
        public event Action<int> Arrived;

        public List<ElevatorStop> Stops => stops;

        public void Configure(Transform cabinTransform, AudioSource audioSource, AudioSource loop,
            AudioClip locked, AudioClip start, AudioClip arrive, CinemachineImpulseSource impulseSource)
        {
            cabin = cabinTransform; cabinAudio = audioSource; rideLoop = loop;
            lockedClip = locked; startClip = start; arriveClip = arrive; impulse = impulseSource;
        }

        private void Awake()
        {
            Instance = this;
            CurrentFloor = startFloor;
        }

        private void Start()
        {
            ElevatorStop stop = GetStop(CurrentFloor);
            if (stop != null) cabin.position = stop.stopPoint.position;
        }

        public ElevatorStop GetStop(int floor) => stops.Find(s => s.floorNumber == floor);

        /// <summary>Loading a save: park the cabin at <paramref name="floor"/> with its doors closed.</summary>
        public void RestoreAt(int floor)
        {
            ElevatorStop stop = GetStop(floor);
            if (stop == null) return;
            StopAllCoroutines();
            CurrentFloor = floor;
            cabin.position = stop.stopPoint.position;
            State = ElevatorState.Parked;
            PlayerInside = false;
        }

        private static string LockedMessage(int floor)
        {
            FloorEntry entry = FloorManager.Instance != null ? FloorManager.Instance.GetFloor(floor) : null;
            string msg = entry != null && entry.data != null ? entry.data.elevatorLockedMessage : null;
            return string.IsNullOrEmpty(msg) ? "ERİŞİM REDDEDİLDİ." : msg;
        }

        public bool IsFloorUnlocked(int floor)
        {
            FloorEntry entry = FloorManager.Instance != null ? FloorManager.Instance.GetFloor(floor) : null;
            if (entry == null || entry.data == null) return false;
            string flag = entry.data.elevatorUnlockFlag;
            return string.IsNullOrEmpty(flag) || ProgressionManager.Instance.HasFlag(flag);
        }

        /// <summary>Landing call panel was pressed on <paramref name="floor"/>.</summary>
        public void Call(int floor)
        {
            if (State != ElevatorState.Parked || floor != CurrentFloor) return;
            if (!IsFloorUnlocked(floor))
            {
                Play(lockedClip);
                HUDController.Notify(LockedMessage(floor));
                return;
            }
            GetStop(floor)?.doors.Open();
            State = ElevatorState.DoorsOpen;
            Play(arriveClip);
        }

        /// <summary>Is there a floor below the current one we could ride to?</summary>
        public bool HasFloorBelow => GetStop(CurrentFloor - 1) != null;

        /// <summary>Cabin panel was pressed by the player inside the cabin.</summary>
        public void RequestDescent(PlayerController player)
        {
            if (State != ElevatorState.DoorsOpen || !PlayerInside) return;
            ElevatorStop next = GetStop(CurrentFloor - 1);
            if (next == null)
            {
                HUDController.Notify("Bu kattan aşağısı yok.");
                return;
            }
            // The doors stay open after arriving, so the cabin itself must also respect the floor's condition.
            if (!IsFloorUnlocked(CurrentFloor))
            {
                Play(lockedClip);
                HUDController.Notify(LockedMessage(CurrentFloor));
                return;
            }
            StartCoroutine(Ride(player, next));
        }

        private IEnumerator Ride(PlayerController player, ElevatorStop next)
        {
            ElevatorStop from = GetStop(CurrentFloor);
            GameStateManager.Instance.SetState(GameState.Cutscene);

            State = ElevatorState.Departing;
            from.doors.Close();
            yield return new WaitForSeconds(from.doors.Duration + 0.2f);

            // Ride: the player becomes a passenger (child of the cabin) so they move with it.
            player.SetRiding(true);
            player.transform.SetParent(cabin, true);
            Play(startClip);
            if (impulse != null) impulse.GenerateImpulse(0.6f);
            if (rideLoop != null) rideLoop.Play();

            State = ElevatorState.Moving;
            FloorManager.Instance.SetCurrentFloor(next.floorNumber); // activates the destination floor
            Vector3 a = from.stopPoint.position, b = next.stopPoint.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / travelDuration)
            {
                cabin.position = Vector3.LerpUnclamped(a, b, travelCurve.Evaluate(t));
                yield return null;
            }
            cabin.position = b;
            if (rideLoop != null) rideLoop.Stop();
            if (impulse != null) impulse.GenerateImpulse(1f);
            Play(arriveClip);

            CurrentFloor = next.floorNumber;
            State = ElevatorState.Arriving;
            yield return new WaitForSeconds(0.6f);
            next.doors.Open();
            yield return new WaitForSeconds(next.doors.Duration * 0.5f);

            player.transform.SetParent(null, true);
            player.SetRiding(false);
            State = ElevatorState.DoorsOpen;
            GameStateManager.Instance.SetState(GameState.Playing);
            ProgressionManager.Instance.SetFlag($"ARRIVED_F{next.floorNumber}");
            Arrived?.Invoke(next.floorNumber);
        }

        private void Play(AudioClip clip)
        {
            if (cabinAudio != null && clip != null) cabinAudio.PlayOneShot(clip);
        }
    }
}
