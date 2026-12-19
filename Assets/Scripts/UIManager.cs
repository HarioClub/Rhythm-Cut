using UnityEngine;

namespace RhythmCut
{
    public sealed partial class UIManager : MonoBehaviour
    {
        [SerializeField] MeshFilter playfield;
        [SerializeField] Canvas canvas;
        [SerializeField] RhythmPanel[] panels;
        RhythmPanel panel;
        GameManager flow;
        AudioManager sound;
        NoteManager notes;
        EffectManager effects;
        RhythmCutGame game;
        StageCanvas stage, hud;
        float clock, anim;
        bool pressed;
        Point2 pointer => notes.Pointer;
        bool inFrame => notes.InFrame;
        Page CurrentPage => game.Page;
        Performance Run => notes.Run;
        Beatmap map => game.Map;
        double songTime => notes.SongTime;
        double beat => notes.Beat;
        bool rehearsal => game.Practice;
        bool remix => game.Remix;
        int Bpm => game.Bpm;

        public void Initialize(GameManager manager, RhythmCutGame session, AudioManager audio,
                               NoteManager input, EffectManager visuals)
        {
            flow = manager;
            game = session;
            sound = audio;
            notes = input;
            effects = visuals;
            stage = new StageCanvas(playfield);
            hud = new StageCanvas();
            canvas.vertexColorAlwaysGammaSpace = true;
            foreach (RhythmPanel screen in panels) screen.Initialize();
            SelectPanel(Page.Menu);
        }

        void SelectPanel(Page page)
        {
            if (panel != null && panel.Page == page) return;
            foreach (RhythmPanel screen in panels)
            {
                bool visible = screen.Page == page;
                screen.gameObject.SetActive(visible);
                if (visible) panel = screen;
            }
        }

        public void AdvanceTime()
        {
            clock += Time.unscaledDeltaTime;
            anim += Time.deltaTime;
        }

        public void ResetTrail() => trailCount = 0;
        public void ResetInput()
        {
            grab = -1;
            pressed = false;
        }

        public void ShowResult()
        {
            changeTime = clock;
            result = new ResultPrint(Run, game.Best, Bpm);
        }

        void OnDestroy()
        {
            stage?.Dispose();
            hud?.Dispose();
        }
    }
}
