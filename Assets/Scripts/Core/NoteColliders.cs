using UnityEngine;

namespace RhythmCut
{
    // Keep a small pool of 2D colliders for the notes currently on screen.
    // The non-allocating Linecast overload finds all candidates. The judge
    // interpolates both boundary crossings and timestamps in stage space.
    public sealed class NoteColliders
    {
        const int Slots = 8;
        readonly RecordNote[] pool = new RecordNote[Slots];
        readonly RaycastHit2D[] hits = new RaycastHit2D[Slots];
        readonly ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
        int count;

        public NoteColliders(Transform parent, RecordNote prefab)
        {
            for (int i = 0; i < Slots; ++i)
            {
                pool[i] = Object.Instantiate(prefab, parent, false);
                pool[i].name = "Visible record " + i;
                pool[i].Bind(null);
            }
        }

        public void Clear()
        {
            count = 0;
            foreach (RecordNote slot in pool) slot.Bind(null);
        }

        public void Sync(Performance run, double from, double time)
        {
            int slot = 0;
            bool dirty = false;
            for (int i = run.First; i < run.Notes.Count && slot < Slots; ++i)
            {
                Note n = run.Notes[i];
                if (n.AppearsAt > time) break;
                if (!n.CanCross(from, time)) continue;
                if (pool[slot].Bound != n)
                {
                    pool[slot].Bind(n);
                    dirty = true;
                }
                ++slot;
            }
            while (slot < Slots && pool[slot].Bound != null)
            {
                pool[slot++].Bind(null);
                dirty = true;
            }
            if (dirty) Physics2D.SyncTransforms();
        }

        public void Scan(Point2 from, Point2 to)
        {
            count = Physics2D.Linecast(StageCanvas.World(from), StageCanvas.World(to), filter, hits);
        }

        public bool Contains(Note note)
        {
            for (int i = 0; i < count; ++i)
            {
                var body = hits[i].collider;
                for (int slot = 0; slot < Slots && pool[slot].Bound != null; ++slot)
                    if (pool[slot].Bound == note && pool[slot].Owns(body)) return true;
            }
            return false;
        }
    }
}
