using System;
using System.Collections.Generic;
using UnityEngine;

namespace RhythmCut
{
    public enum Control
    {
        Help, Options, Quit, Preview, Normal, Remix, Play, Back,
        Stage, Defaults, Save, Resume, Retry, Menu
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RhythmPanel : MonoBehaviour
    {
        [Serializable]
        public struct Binding
        {
            public Control action;
            public RhythmButton button;
        }

        [SerializeField] Page page;
        [SerializeField] Binding[] buttons;
        readonly Dictionary<Control, RectTransform> rects = new Dictionary<Control, RectTransform>();
        Control pressed;
        int pressedFrame = -1;
        public Page Page => page;
        public CanvasRenderer Surface { get; private set; }

        public void Initialize()
        {
            Surface = GetComponent<CanvasRenderer>();
            foreach (var item in buttons)
            {
                Control id = item.action;
                rects.Add(id, (RectTransform)item.button.transform);
                item.button.onClick.AddListener(() =>
                {
                    pressed = id;
                    pressedFrame = Time.frameCount;
                });
            }
        }

        public bool Take(Control id)
        {
            if (pressedFrame != Time.frameCount || pressed != id) return false;
            pressedFrame = -1;
            return true;
        }

        // All button prefabs are anchored to their panel's center.
        public void Layout(Control id, out float x, out float y, out float width, out float height)
        {
            RectTransform t = rects[id];
            x = 800 + t.anchoredPosition.x;
            y = 450 - t.anchoredPosition.y;
            width = t.rect.width;
            height = t.rect.height;
        }
    }
}
