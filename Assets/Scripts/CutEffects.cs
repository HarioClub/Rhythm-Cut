using System.Collections.Generic;
using UnityEngine;
using static RhythmCut.Ink;

namespace RhythmCut
{
    // Hits render above the records. Rhythm accents and falling cut polygons
    // use particle simulation with the same ink atlas as the rest of the stage.
    public sealed class CutEffects : MonoBehaviour
    {
        [SerializeField] ParticleSystem chips, slash, pulse, rain;
        [SerializeField] Texture2D slashTexture, pulseTexture;
        [SerializeField, Range(0, 45)] int piecesPerHit = 12;
        [SerializeField, Range(.1f, 2)] float drift = 1;
        readonly List<Material> materials = new List<Material>();
        ParticleSystem.Particle[] drops;
        ParticleSystem rhythm;
        readonly ParticleSystem.Particle[] sparks = new ParticleSystem.Particle[128];
        Texture2D paperChip;

        void Awake()
        {
            paperChip = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            for (int i = 0; i < 64; ++i) paperChip.SetPixel(i % 8, i / 8, Color.white);
            paperChip.Apply(false, true);
            Prepare(chips, paperChip, 12, false);
            Prepare(slash, slashTexture, 11, false);
            Prepare(pulse, pulseTexture, 10, true);
            Prepare(rain, null, 0, false);
            var edge = new GameObject("Rhythm accents");
            edge.transform.SetParent(transform, false);
            rhythm = edge.AddComponent<ParticleSystem>();
            Prepare(rhythm, null, 0, false);
            var main = rhythm.main;
            main.maxParticles = sparks.Length;
        }

        void Prepare(ParticleSystem ps, Texture2D texture, int order, bool expand)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startSpeed = 0;
            main.startSize3D = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = 256;
            main.gravityModifier = ps == chips ? .58f : 0;
            var shape = ps.shape;
            shape.enabled = false;
            var emission = ps.emission;
            emission.enabled = false;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.enabled = texture != null;
            if (texture != null)
            {
                var curve = ps.sizeOverLifetime;
                curve.enabled = true;
                var keys = expand ? AnimationCurve.EaseInOut(0, .53f, 1, 1.32f) :
                           ps == chips ? AnimationCurve.EaseInOut(0, 1, 1, .35f) :
                           AnimationCurve.EaseInOut(0, .76f, 1, 1.16f);
                curve.size = new ParticleSystem.MinMaxCurve(1, keys);
                var tint = ps.colorOverLifetime;
                tint.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.92f, .37f), new GradientAlphaKey(0, 1) });
                tint.color = gradient;
                renderer.sortingOrder = order;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.maxParticleSize = 1;
                var ink = new Material(Resources.Load<Shader>("RecordPrint")) { mainTexture = texture };
                materials.Add(ink);
                renderer.sharedMaterial = ink;
            }
            ps.Play();
        }

        void Shavings(Point2 a, Point2 b, Color32 label, float intensity, bool paper)
        {
            Point2 chord = b - a;
            for (int i = 0; i < Mathf.RoundToInt(piecesPerHit * intensity); ++i)
            {
                Point2 v = chord.Unit.Normal * (Random.Range(1f, 3.4f) * (i % 2 == 0 ? -1 : 1))
                           + chord.Unit * Random.Range(-1.6f, 1.6f);
                float size = Random.Range(.04f, .089f) * (paper ? 1.8f : 1);
                Color32 color = i % 3 == 0 ? (paper ? Coral : Teal) : i % 3 == 1 ? label : Gold;
                chips.Emit(new ParticleSystem.EmitParams {
                    position = StageCanvas.World(a + chord * Random.value),
                    velocity = new Vector3(v.X, -v.Y, 0) * drift,
                    startColor = color, startSize3D = new Vector3(size * 1.8f, size * .7f, 1),
                    startLifetime = Random.Range(.23f, .49f), rotation = Random.Range(0, 180),
                    angularVelocity = Random.Range(-330, 330)
                }, 1);
            }
        }
        public void Burst(Judgement hit, float intensity)
        {
            if (intensity <= 0) return;
            Note n = hit.Note;
            Shavings(n.Entry, n.Exit, Accents[n.Label], intensity, n.Paper);
            if (hit.Combo < 8) return;
            Point2 chord = n.Exit - n.Entry;
            slash.Emit(new ParticleSystem.EmitParams {
                position = StageCanvas.World((n.Entry + n.Exit) * .5f - chord.Unit.Normal * 16),
                startColor = Fade(Color.white, intensity), startLifetime = .26f,
                startSize3D = new Vector3(chord.Length * .022f, .94f, 1),
                rotation = Mathf.Atan2(chord.Y, chord.X) * Mathf.Rad2Deg
            }, 1);
            if (hit.Combo < 16) return;
            float size = n.Radius * .037f;
            pulse.Emit(new ParticleSystem.EmitParams {
                position = StageCanvas.World(n.Center), startLifetime = .48f,
                startSize3D = new Vector3(size, size, 1), startColor = Fade(Color.white, intensity)
            }, 1);
        }

        public void ClearRhythm()
        {
            rhythm.Clear();
        }

        public void RhythmBurst(bool clap, bool full)
        {
            int count = clap ? (full ? 13 : 8) : (full ? 5 : 3);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < count; i++)
                {
                    float x = 800 + side * (clap ? Random.Range(600, 727) : Random.Range(705, 758));
                    float y = clap ? Random.Range(791, 853) : Random.Range(220, 685);
                    int shape = clap && i % 3 != 0 ? 2 : i % 2;
                    float speed = Random.Range(.76f, 2.05f);
                    float size = Random.Range(.07f, .15f) * (shape == 0 ? 1.5f : 1);
                    rhythm.Emit(new ParticleSystem.EmitParams {
                        position = StageCanvas.World(new Point2(x, y)),
                        velocity = new Vector3(-side * speed, clap ? Random.Range(1.5f, 3.6f) : Random.Range(-1, 1), 0),
                        startLifetime = Random.Range(.26f, .4f),
                        startSize3D = new Vector3(size, size, 1),
                        startColor = i % 3 == 0 ? Coral : i % 3 == 1 ? Teal : Gold,
                        rotation = Random.Range(0, 180),
                        angularVelocity = Random.Range(-280, 280),
                        randomSeed = (uint)(1 + shape + i * 3 + (side > 0 ? 48 : 0))
                    }, 1);
                }
            }
        }

        public void DrawRhythm(StageCanvas canvas, float amount)
        {
            int count = rhythm.GetParticles(sparks);
            for (int i = 0; i < count; i++)
            {
                ParticleSystem.Particle p = sparks[i];
                float x = 800 + p.position.x * 100;
                float y = 450 - p.position.y * 100;
                float size = p.startSize * 100;
                float angle = p.rotation * Mathf.Deg2Rad;
                Color32 ink = Fade(p.startColor, amount * Mathf.Clamp01(p.remainingLifetime / .18f));
                switch ((p.randomSeed - 1) % 3)
                {
                    case 0: canvas.Star(x, y, size * .67f, ink, angle); break;
                    case 1: canvas.Dot(x, y, size * .37f, ink); break;
                    default: canvas.Box(x, y, size * 1.35f, size * .56f, ink, angle); break;
                }
            }
        }

        public void Rain(List<Note> pieces)
        {
            int count = pieces.Count * 2;
            if (count == 0) return;
            var main = rain.main;
            main.maxParticles = Mathf.Max(count, 256);
            drops = new ParticleSystem.Particle[count];
            // Each seed identifies a real slice and one of its two sides.
            for (int i = 0; i < count; ++i)
            {
                float speed = Random.Range(1.65f, 3.95f);
                float delay = Random.Range(0, Mathf.Max(.55f, count * .055f));
                rain.Emit(new ParticleSystem.EmitParams {
                    position = new Vector3(Random.Range(-8f, 8f), 4.9f + speed * delay, 0),
                    velocity = new Vector3(Random.Range(-.19f, .19f), -speed, 0),
                    startLifetime = delay + 10.6f / speed,
                    startSize = Random.Range(.45f, 1.03f), rotation = Random.Range(0, 360),
                    angularVelocity = Random.Range(50, 165) * (Random.value < .5f ? -1 : 1),
                    randomSeed = (uint)(i + 1)
                }, 1);
            }
        }
        public void DrawRain(StageCanvas target, List<Note> pieces, string[] art)
        {
            if (pieces.Count == 0 || drops == null) return;
            int count = rain.GetParticles(drops);
            for (int i = 0; i < count; ++i)
            {
                var p = drops[i];
                if (p.position.y > 5.15f) continue;
                int index = (int)p.randomSeed - 1;
                Note n = pieces[index / 2];
                float half = p.startSize * 50;
                Point2 pos = new Point2(800 + p.position.x * 100, 450 - p.position.y * 100);
                Point2 entry = pos + (n.Entry - n.Center) * (half * 242 / (256 * n.Radius));
                Point2 normal = (n.Exit - n.Entry).Unit.Normal * ((index & 1) == 0 ? 1 : -1);
                target.Slice(art[n.Label], pos, entry, normal, half, new Point2(),
                             p.rotation * Mathf.Deg2Rad, .69f, n.Phase);
            }
        }
        public void ResetBursts()
        {
            chips.Clear();
            slash.Clear();
            pulse.Clear();
            rain.Clear();
            ClearRhythm();
            drops = null;
        }
        void OnDestroy()
        {
            foreach (var m in materials) if (m) Destroy(m);
            if (paperChip) Destroy(paperChip);
        }
    }
}
