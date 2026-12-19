using UnityEngine;
using UnityEngine.InputSystem;

namespace RhythmCut
{
    // Process uGUI presses after the EventSystem. Gameplay always follows the DSP clock.
    [DefaultExecutionOrder(100)]
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] AudioManager sound;
        [SerializeField] NoteManager notes;
        [SerializeField] EffectManager effects;
        [SerializeField] UIManager ui;
        [SerializeField] Camera stageCamera;
        RhythmCutGame game;
        int oldWidth, oldHeight;
        public Page CurrentPage => game.Page;

        void Start()
        {
            Application.targetFrameRate = 144;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 4;
            game = new RhythmCutGame();
            sound.Initialize();
            effects.Initialize(sound);
            notes.Initialize(stageCamera);
            ui.Initialize(this, game, sound, notes, effects);
            notes.Cut += OnCut;
            notes.Moved += ui.AddTrail;
            notes.PointerReset += ui.ResetTrail;
            sound.Pulse += effects.StagePulse;
            sound.LoadSong(OnTrackLoaded);
            Resize();
            Switch(Page.Menu);
        }

        void OnTrackLoaded(Beatmap map, bool practice)
        {
            game.SelectTrack(map, practice);
            Preview();
        }

        void Preview()
        {
            ui.Preview();
#if UNITY_WEBGL && !UNITY_EDITOR
            if (webStarted) sound.Preview();
#else
            sound.Preview();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        bool webStarted;
        [UnityEngine.Scripting.Preserve]
        public void StartWebPreview()
        {
            webStarted = true;
            if (game != null && CurrentPage == Page.Menu && game.Map != null) Preview();
        }
#endif

        void Resize()
        {
            oldWidth = Screen.width;
            oldHeight = Screen.height;
            float fit = Screen.width / (float)Mathf.Max(1, Screen.height) / (16f / 9f);
            stageCamera.rect = fit > 1 ? new Rect((1 - 1 / fit) / 2, 0, 1 / fit, 1)
                                       : new Rect(0, (1 - fit) / 2, 1, fit);
            stageCamera.orthographicSize = 4.5f;
            notes.ResetPointer();
        }

        void SaveSettings()
        {
            sound.SaveSettings();
            effects.SaveSettings();
            game.SaveSettings();
        }

        public void ToggleMode()
        {
            game.ToggleMode();
            SaveSettings();
        }

        internal void Switch(Page page)
        {
            if (CurrentPage == Page.Paused || CurrentPage == Page.Options) SaveSettings();
            game.Page = page;
            notes.SetGameplay(page == Page.Playing);
            ui.ResetInput();
            Cursor.visible = page != Page.Playing;
        }

        void EndPlayback()
        {
            sound.StopSound();
            Time.timeScale = 1;
            effects.ResetAll();
        }

        public void MainMenu()
        {
            EndPlayback();
            ui.ClearHits();
            notes.Clear();
            Switch(Page.Menu);
            Preview();
        }

        public void PlaySong()
        {
            if (game.Map == null) return;
            EndPlayback();
            ui.ClearHits();
            Switch(Page.Playing);
            notes.Begin(game.Map, game.Remix);
            sound.Begin(notes.Run);
            notes.SyncClock(sound.Playback);
        }

        public void Pause()
        {
            if (CurrentPage != Page.Playing) return;
            Switch(Page.Paused);
            sound.SetPaused(true);
            Time.timeScale = 0;
        }

        public void Resume()
        {
            if (CurrentPage != Page.Paused) return;
            Switch(Page.Playing);
            sound.SetPaused(false);
            Time.timeScale = 1;
        }

        void OnCut(Judgement hit)
        {
            ui.ShowVerdict(hit);
            sound.OnCut(hit);
            effects.OnCut(hit);
        }

        void FinishSong()
        {
            EndPlayback();
            Switch(Page.Results);
            ui.ShowResult();
            game.SaveBest(notes.Run.Score);
            effects.Rain(notes.Run.Pieces);
            sound.Confirm(.72f);
        }

        void OnApplicationFocus(bool active)
        {
            if (!active && game != null)
            {
                Pause();
                notes.ResetPointer();
            }
        }
        void KeyboardControls()
        {
            var k = Keyboard.current;
            if (k == null) return;
            bool esc = k.escapeKey.wasPressedThisFrame;
            if (CurrentPage == Page.Menu)
            {
                if (k.tabKey.wasPressedThisFrame) ToggleMode();
                if (k.hKey.wasPressedThisFrame) Switch(Page.Help);
            }
            else if ((CurrentPage == Page.Help || CurrentPage == Page.Options) && esc)
            {
                Switch(Page.Menu);
            }
            else if (CurrentPage == Page.Playing && (esc || k.pKey.wasPressedThisFrame)) Pause();
            else if (CurrentPage == Page.Paused && (esc || k.pKey.wasPressedThisFrame)) Resume();
        }

        void Update()
        {
            if (oldWidth != Screen.width || oldHeight != Screen.height) Resize();
            ui.AdvanceTime();
            KeyboardControls();
            if (CurrentPage == Page.Playing)
            {
                double playback = sound.Playback;
                notes.SyncClock(playback - game.OffsetMilliseconds * .001);
                sound.SyncClock(playback);
                effects.SetBeat(sound.MusicBeat);
            }
            notes.ReadPointer();
            if (CurrentPage == Page.Playing)
            {
                sound.UpdateRhythmAudio();
                effects.UpdateStage();
                if (notes.SongTime >= game.Map.Length) FinishSong();
            }
            ui.Paint();
        }

        void OnDestroy()
        {
            if (game == null) return;
            if (CurrentPage == Page.Paused || CurrentPage == Page.Options) SaveSettings();
            notes.Cut -= OnCut;
            notes.Moved -= ui.AddTrail;
            notes.PointerReset -= ui.ResetTrail;
            sound.Pulse -= effects.StagePulse;
            Cursor.visible = true;
            Time.timeScale = 1;
        }
    }
}
