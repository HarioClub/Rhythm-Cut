using UnityEngine;
using static RhythmCut.Ink;

namespace RhythmCut
{
    public sealed partial class UIManager
    {
        string normalScore = "0", remixScore = "0";
        string normalCount, remixCount;
        float changeTime;
        public void Preview()
        {
            changeTime = clock;
            normalScore = ResultPrint.FormatScore(game.NormalBest);
            remixScore = ResultPrint.FormatScore(game.RemixBest);
            if (normalCount == null && map != null)
            {
                normalCount = "NORMAL   /   " + Setlist.Arrange(map).Count + " NOTES";
                remixCount = "REMIX   /   " + Setlist.Arrange(map, true).Count + " NOTES";
            }
        }
        bool Over(float x,float y,float w,float h)
        {
            return inFrame && Mathf.Abs(pointer.X-x)<w/2 && Mathf.Abs(pointer.Y-y)<h/2;
        }
        bool Click(Control id)
        {
            if (!panel.Take(id)) return false;
            pressed = false;
            sound.Confirm(.32f);
            return true;
        }

        bool MenuButton(Control id, string title, bool primary=false, bool icon=false)
        {
            panel.Layout(id, out float x, out float y, out float width, out float height);
            height -= 4; // additional lower shadow in the original hit area
            bool hover=Over(x,y,width,height);
            Color32 bg=primary ? (hover?Hex(0xD54727):Coral) : (hover?Mint:Paper);
            float lift=hover?3:0;
            hud.Round(x,y+4,width,height,14,Navy);
            hud.Round(x,y-lift,width,height,14,Navy);
            hud.Round(x,y-lift,width-5,height-5,12,bg);
            float textX=icon?x+18:x;
            hud.Text(title,textX,y-lift,primary?27:22,primary?Paper:Navy);
            if (icon)
            {
                float ix=x-hud.Measure(title,27)/2-15;
                hud.Tri(new Point2(ix-8,y-lift-12),new Point2(ix-8,y-lift+12),new Point2(ix+11,y-lift),Paper);
            }
            return Click(id);
        }
        void DrawMiniDisc(float x,float y,float radius,Color32 label)
        {
            hud.Dot(x,y,radius,Navy);
            hud.Ring(x,y,radius*.75f,1.5f,Fade(Paper,.65f),.24f,-2.8f);
            hud.Ring(x,y,radius*.75f,1.5f,Fade(Paper,.65f),.24f,.31f);
            hud.Dot(x,y,radius*.4f,label);
            hud.Dot(x,y,radius*.12f,Paper);
        }
        void Meter(float x,float y,float width,float height,Color32 color,float t,int bars)
        {
            for(int i=0;i<bars;i++)
            {
                float v=.18f+.72f*Mathf.Abs(Mathf.Sin(t*5+i*.84f)*Mathf.Cos(t*2-i*.291f));
                hud.Box(x+(i+.5f)*width/bars,y,width/bars*.54f,height*v,color);
            }
        }
        void PaintJacket()
        {
            float drift=Mathf.Sin(clock*1.24f);
            float slide=Mathf.Exp(-9*(clock-changeTime));
            float spin=(float)(clock*Bpm/310);
            Color32 accent=Accents[0];
            stage.Dot(398,467,305,Fade(accent,.23f));
            stage.Ring(398,467,333,2,Fade(Navy,.14f),.29f,3.2f);
            stage.Ring(398,467,345,2,Fade(Navy,.12f),.18f,3.4f);
            stage.Star(731,211+drift*8,33,Coral,drift*.14f);
            stage.Star(686,194-drift*7,12,Navy);
            stage.Star(789,670+drift*9,30,Teal,.12f);
            stage.Star(86,654-drift*7,16,Coral,.17f);
            float discX=557-slide*120;
            stage.Dot(discX+7,464,223,Fade(Navy,.2f));
            stage.Image(RecordArt[0],discX,451,472,472,spin);
            stage.Ring(discX,451,223,2,Navy);
            float angle=-.105f+.014f*drift;
            float sleeveY=455+drift*6+slide*21;
            stage.Box(352, sleeveY + 15, 472, 472, Fade(Navy, .18f), angle);
            stage.Box(343, sleeveY + 6, 470, 470, Navy, angle);
            stage.Box(339, sleeveY, 470, 470, Navy, angle);
            stage.Image("album", 339, sleeveY, 465, 465, angle);
        }
        void PaintBrand()
        {
            hud.Image("logo", 307, 80, 504, 80);
            hud.Box(800, 146, 1460, 2, Navy);
        }

        void PaintTrack()
        {
            panel.Layout(Control.Preview, out float x, out float y, out float w, out float h);
            hud.Text("곡 선택", 869, 207, 32, Navy, 0);
            hud.Text("01 TRACK", 1523, 208, 17, Grey, 1, true, 1.6f);
            bool ready = map != null;
            bool hover = ready && Over(x, y, w, h);
            if (ready && Click(Control.Preview)) sound.TogglePreview();
            hud.Round(x, y + 5, w, h, 17, Coral);
            hud.Round(x, y, w, h, 17, hover ? Teal : Navy);
            float left = x - w / 2, right = x + w / 2;
            hud.Image("album", left + 70, y, 86, 86);
            hud.Text(sound.TrackTitle, left + 138, y - 16, 32, Paper, 0);
            hud.Text(sound.TrackArtist, left + 140, y + 22, 19, Mint, 0);
            if (!ready)
            {
                hud.Text("불러오는 중", right - 47, y, 20, Paper, 1);
                return;
            }
            int t = Mathf.RoundToInt((float)map.Length);
            hud.Text((t / 60) + ":" + (t % 60).ToString("D2"), right - 249, y, 22, Paper);
            hud.Box(right - 190, y, 2, 48, Fade(Paper, .28f));
            hud.Text("미리보기", right - 162, y, 18, Paper, 0);
            float icon = right - 55;
            hud.Dot(icon, y, 23, hover ? Paper : Mint);
            if (sound.IsPlaying)
            {
                hud.Box(icon - 5, y, 5, 19, Navy);
                hud.Box(icon + 5, y, 5, 19, Navy);
            }
            else
                hud.Tri(new Point2(icon - 6, y - 11), new Point2(icon - 6, y + 11),
                        new Point2(icon + 11, y), Navy);
        }

        void PaintDifficulty(bool alternate)
        {
            panel.Layout(alternate ? Control.Remix : Control.Normal, out float x, out float y,
                         out float width, out float height);
            bool chosen = remix == alternate;
            Color32 accent = alternate ? Lilac : Mint;
            bool hover = Over(x, y, width, height);
            hud.Round(x, y + (chosen ? 4 : 1), width, height, 15, Navy);
            hud.Round(x, y, width, height, 15, Navy);
            hud.Round(x, y, width - 5, height - 5, 13, chosen ? accent : hover ? Cream : Paper);
            DrawMiniDisc(x - 112, y - 30, 19, chosen ? Paper : accent);
            hud.Text(alternate ? "REMIX" : "NORMAL", x - 76, y - 30, 23, Navy, 0, true, 1.2f);
            if (chosen) hud.Star(x + 113, y - 30, 14, Navy, .15f);
            hud.Box(x, y + 3, 261, 2, Fade(Navy, .17f));
            hud.Text("최고 점수", x - 130, y + 36, 18, Grey, 0);
            hud.Text(alternate ? remixScore : normalScore, x + 130, y + 35, 24, Navy, 1);
        }

        void PaintMenu()
        {
            PaintJacket();
            PaintBrand();
            if (MenuButton(Control.Help, "플레이 방법")) flow.Switch(Page.Help);
            if (MenuButton(Control.Options, "설정")) flow.Switch(Page.Options);
            if (MenuButton(Control.Quit, "종료")) Quit();

            PaintTrack();
            hud.Text("난이도", 869, 438, 29, Navy, 0);
            hud.Text("TAB", 1522, 439, 17, Grey, 1, true, 1.4f);
            if (Click(Control.Normal) && remix) flow.ToggleMode();
            else if (Click(Control.Remix) && !remix) flow.ToggleMode();
            PaintDifficulty(false);
            PaintDifficulty(true);
            if (map != null) hud.Text(remix ? remixCount : normalCount, 1196, 691, 17, Teal, .5f, true, 1.6f);
            if (map == null)
            {
                panel.Layout(Control.Play, out float x, out float y, out float w, out float h);
                hud.Round(x, y, w, h - 4, 14, Grey);
                hud.Text("불러오는 중", x, y, 25, Paper);
            }
            else if (MenuButton(Control.Play, "플레이", true, true)) flow.PlaySong();

            DrawMiniDisc(117, 795, 23, Accents[0]);
            hud.Text(sound.TrackTitle, 160, 794, 25, Navy, 0);
            Meter(316, 795, 314, 41, Teal, sound.IsPlaying ? clock : 0, 48);
            hud.Text(Bpm + " BPM", 776, 795, 18, Navy, 1, true, 1);
        }

        void Sheet(string english,string title,float w,float h)
        {
            stage.Dot(311,452,300,Fade(Mint,.38f));
            stage.Image("Mint",284,430,487,487,clock*.25f);
            stage.Image("Apricot",1348,560,560,560,-clock*.32f);
            stage.Star(1416,169,59,Coral,clock*.1f);
            stage.Star(173,750,41,Teal);
            hud.Round(811,464,w,h,28,Fade(Navy,.23f));
            hud.Round(800,450,w,h,28,Navy);
            hud.Round(800,450,w-7,h-7,25,Paper);
            float top=450-h/2;
            hud.Text(english,800,top+49,17,Teal,.5f,true,3);
            hud.Text(title,800,top+98,39,Navy);
            hud.Box(800,top+145,w-108,2,Fade(Navy,.28f));
        }
        static readonly string[] HelpTitles = { "민트색 고리에 맞춰 베기", "꺾쇠 방향으로 베기", "커버와 음반을 두 박에 베기" };
        static readonly string[] HelpLines = {
            "고리와 음반이 맞으면 클릭 없이 가로지르세요.",
            "반대로 통과하면 꺾쇠 방향으로 다시 베세요.",
            "종이를 자르고 다음 박에 같은 자리를 다시 통과하세요."
        };
        void PaintHelp()
        {
            Sheet("HOW TO PLAY","플레이 방법",992,738);
            for(int i=0;i<3;i++)
            {
                float y=312+i*130;
                hud.Image(RecordArt[i],456,y,94,94,clock*.43f);
                if (i==0)
                {
                    float phase=1-Mathf.Repeat(clock*.86f,1);
                    hud.Ring(456,y,48+18*phase,phase<.21f?8:3,phase<.21f?Mint:Teal);
                }
                if (i==1) hud.Image("guide",456,y,145,30,-.53f);
                if (i==2) hud.Image("cover",442,y,91,91,-.12f);
                hud.Text(HelpTitles[i],574,y-20,25,Navy,0);
                hud.Text(HelpLines[i],574,y+21,20,Grey,0);
            }
            hud.Text("ESC   일시 정지        /        TAB   난이도 변경",800,674,18,Teal);
            if (MenuButton(Control.Back, "돌아가기",true)) flow.Switch(Page.Menu);
        }
        static void Quit()
        {
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
            #else
            Application.Quit();
            #endif
        }
    }
}
