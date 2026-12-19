using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace RhythmCut
{
    public sealed partial class NoteManager
    {
        struct MouseSample
        {
            public int Device;
            public Vector2 Position;
            public double Time;
        }
        readonly List<MouseSample> samples = new List<MouseSample>(128);
        bool previousMerging, listening, tracking;
        int deviceId;
        Point2 previous;
        double lastSample;

        void StartSampling()
        {
            previousMerging = InputSystem.settings.disableRedundantEventsMerging;
            InputSystem.settings.disableRedundantEventsMerging = true;
            InputSystem.onEvent += RecordMove;
            listening = true;
        }
        void StopSampling()
        {
            if (!listening) return;
            InputSystem.onEvent -= RecordMove;
            InputSystem.settings.disableRedundantEventsMerging = previousMerging;
        }
        void RecordMove(InputEventPtr input, InputDevice device)
        {
            if (!playing || !(device is Mouse mouse) || (!input.IsA<StateEvent>() && !input.IsA<DeltaStateEvent>())) return;
            if (mouse.position.ReadValueFromEvent(input, out Vector2 position))
                samples.Add(new MouseSample { Device = mouse.deviceId, Position = position, Time = input.time });
        }
        public void ResetPointer()
        {
            tracking = false;
            lastSample = double.NegativeInfinity;
            PointerReset?.Invoke();
            samples.Clear();
            if (Run != null) Run.BreakStroke();
        }

        public void ReadPointer()
        {
            var mouse = Mouse.current;
            bool gameplay = playing;
            if (mouse == null)
            {
                InFrame = Pressed = Held = false;
                Cursor.visible = true;
                ResetPointer();
                if (gameplay) Run.Tick(songTime, Pointer, false);
                return;
            }
            if (deviceId != mouse.deviceId)
            {
                ResetPointer();
                deviceId = mouse.deviceId;
            }
            var area = stageCamera.pixelRect;
            Vector2 screen = mouse.position.ReadValue();
            InFrame = area.Contains(screen);
            Pressed = mouse.leftButton.wasPressedThisFrame && InFrame;
            Held = mouse.leftButton.isPressed && InFrame;
            if (gameplay)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                // Match input timestamps to the audio clock, preserving bends in
                // the path even when several mouse reports arrive in one frame.
                for (int i = 0; i < samples.Count; ++i)
                {
                    MouseSample s = samples[i];
                    if (s.Device != deviceId) continue;
                    double stamp = songTime - Math.Max(0, now - s.Time);
                    stamp = Math.Min(songTime, Math.Max(lastSample, stamp));
                    Sample(area, s.Position, stamp);
                }
                Sample(area, screen, songTime);
            }
            else Pointer = ToStage(area, screen);
            Cursor.visible = !gameplay || !InFrame;
            samples.Clear();
        }
        static Point2 ToStage(Rect area, Vector2 screen)
        {
            return new Point2((screen.x - area.xMin) * 1600 / Mathf.Max(1, area.width),
                              (area.yMax - screen.y) * 900 / Mathf.Max(1, area.height));
        }
        void Sample(Rect area, Vector2 screen, double time)
        {
            Pointer = ToStage(area, screen);
            bool inside = area.Contains(screen);
            bool moved = tracking && (Pointer - previous).Length > .01f;
            colliders.Sync(Run, lastSample, time);
            if (moved) colliders.Scan(previous, Pointer);
            Run.Tick(time, Pointer, inside || tracking);
            if (!inside && tracking) Run.BreakStroke();
            if (moved && inside) Moved?.Invoke(previous, Pointer);
            previous = Pointer;
            tracking = inside;
            lastSample = time;
        }
    }
}
