using System;
using UnityEngine;

namespace RhythmCut
{
    public sealed partial class NoteManager : MonoBehaviour
    {
        [SerializeField] RecordNote notePrefab;
        Camera stageCamera;
        NoteColliders colliders;
        Beatmap map;
        bool playing;
        double songTime;
        public Performance Run { get; private set; }
        public double SongTime => songTime;
        public double Beat { get; private set; }
        public Point2 Pointer { get; private set; }
        public bool InFrame { get; private set; }
        public bool Pressed { get; private set; }
        public bool Held { get; private set; }
        public event Action<Judgement> Cut;
        public event Action<Point2,Point2> Moved;
        public event Action PointerReset;

        public void Initialize(Camera camera)
        {
            stageCamera = camera;
            colliders = new NoteColliders(transform, notePrefab);
            StartSampling();
        }

        public void Begin(Beatmap track, bool remix)
        {
            Clear();
            map = track;
            Run = new Performance(map, remix) { Judged = Notify, Candidate = colliders.Contains };
        }

        void Notify(Judgement hit) => Cut?.Invoke(hit);

        public void SetGameplay(bool active)
        {
            playing = active;
            ResetPointer();
        }

        public void SyncClock(double time)
        {
            songTime = time;
            Beat = map.BeatAt(time);
        }

        public void Clear()
        {
            if (Run != null) { Run.Judged = null; Run.Candidate = null; }
            Run = null;
            colliders.Clear();
        }

        void OnDestroy() => StopSampling();
    }
}
