using UnityEngine;

namespace RhythmCut
{
    [RequireComponent(typeof(CircleCollider2D), typeof(BoxCollider2D))]
    public sealed class RecordNote : MonoBehaviour
    {
        [SerializeField] CircleCollider2D vinyl;
        [SerializeField] BoxCollider2D sleeve;
        public Note Bound { get; private set; }

        public void Bind(Note note)
        {
            Bound = note;
            vinyl.enabled = note != null && !note.Paper;
            sleeve.enabled = note != null && note.Paper;
            if (note == null) return;
            vinyl.radius = note.Radius * .01f;
            sleeve.size = Vector2.one * (.02f * note.Radius);
            transform.SetPositionAndRotation(StageCanvas.World(note.Target),
                Quaternion.Euler(0, 0, note.Paper ? -Note.PaperTilt * Mathf.Rad2Deg : 0));
        }

        public bool Owns(Collider2D body) => body == vinyl || body == sleeve;
    }
}
