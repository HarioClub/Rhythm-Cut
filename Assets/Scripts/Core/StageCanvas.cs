using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace RhythmCut
{
    // Cream paper, deep blue vinyl and bright screen-printed accents.
    // Large cut-paper shapes share a single ink atlas and a fixed 16:9 stage.
    // The guide and the vinyl share a center but have independent rotations.
    public static class Ink
    {
        public static readonly Color32 Navy = Hex(0x192E3D), Paper = Hex(0xFFF8E9), Coral = Hex(0xEF603D);
        public static readonly Color32 Gold = Hex(0xFFCB63), Mint = Hex(0x93E2C2), Lilac = Hex(0xC8B2FC);
        public static readonly Color32 Teal = Hex(0x17665B), Grey = Hex(0x506668), Cream = Hex(0xF7ECD5);
        public static readonly Color32[] Accents = { Hex(0xFF9266), Mint, Lilac, Gold };
        public static Color32 Hex(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }
        public static Color32 Fade(Color32 color, float amount)
        {
            color.a = (byte)Mathf.RoundToInt(color.a * Mathf.Clamp01(amount));
            return color;
        }
    }

    public sealed class StageCanvas : IDisposable
    {
        public struct Tile
        {
            public float U, V, W, H, Width, Height, Advance;
            public Vector2 At(float x, float y) { return new Vector2(U + x * W, V - y * H); }
        }
        const float Page = 4096;
        readonly List<Vector3> vertices = new List<Vector3>(8192);
        readonly List<Vector2> uvs = new List<Vector2>(8192);
        readonly List<Color32> colors = new List<Color32>(8192);
        readonly List<int> triangles = new List<int>(12288);
        readonly Mesh mesh;
        readonly Material material;
        readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();
        readonly Dictionary<int, Tile> glyphs = new Dictionary<int, Tile>();
        readonly Tile dot;
        readonly Point2[] square = { new Point2(-1,-1), new Point2(1,-1), new Point2(1,1), new Point2(-1,1) };
        readonly Point2[] part = new Point2[6];

        readonly bool forUI;

        public StageCanvas(MeshFilter playfield = null)
        {
            forUI = playfield == null;
            mesh = new Mesh { name = forUI ? "Screen artwork" : "Playfield" };
            mesh.MarkDynamic();
            material = new Material(Resources.Load<Shader>("RecordPrint"));
            material.mainTexture = Resources.Load<Texture2D>("Print");
            if (!forUI)
            {
                playfield.sharedMesh = mesh;
                playfield.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            foreach (string line in Resources.Load<TextAsset>("TypeMap").text.Split('\n'))
            {
                string[] p = line.Trim().Split(' ');
                if (p.Length != 6) continue;
                float width = int.Parse(p[3]), height = int.Parse(p[4]);
                Tile tile = new Tile {
                    U = (int.Parse(p[1]) + .5f) / Page, V = 1 - (int.Parse(p[2]) + .5f) / Page,
                    W = (width - 1) / Page, H = (height - 1) / Page,
                    Width = width, Height = height, Advance = float.Parse(p[5], CultureInfo.InvariantCulture)
                };
                int code;
                if (int.TryParse(p[0].Substring(1), out code)) glyphs[code + (p[0][0] == 'b' ? 65536 : 0)] = tile;
                else tiles[p[0]] = tile;
            }
            dot = tiles["white"];
        }

        public static Vector3 World(Point2 p) { return new Vector3((p.X - 800) * .01f, (450 - p.Y) * .01f, 0); }
        public void Begin()
        {
            vertices.Clear();
            colors.Clear();
            uvs.Clear();
            triangles.Clear();
        }
        public void Flush(CanvasRenderer surface = null)
        {
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, forUI ? new Vector3(2000, 1400, 2) : new Vector3(20, 14, 2));
            if (forUI)
            {
                surface.SetMaterial(material, material.mainTexture);
                surface.SetMesh(mesh);
            }
        }
        public void Dispose()
        {
            UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(mesh);
        }
        void Vertex(Point2 v, Vector2 uv, Color32 c)
        {
            vertices.Add(forUI ? new Vector3(v.X - 800, 450 - v.Y, 0) : World(v)); uvs.Add(uv); colors.Add(c);
        }
        void Face(int a, int b, int c)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
        }
        void Quad(Tile tile, Point2 a, Point2 b, Point2 c, Point2 d, Color32 color)
        {
            int first = vertices.Count;
            Vertex(a, tile.At(0, 0), color); Vertex(b, tile.At(1, 0), color);
            Vertex(c, tile.At(1, 1), color); Vertex(d, tile.At(0, 1), color);
            Face(first, first + 1, first + 2); Face(first, first + 2, first + 3);
        }
        void Stamp(Tile tile, float x, float y, float w, float h, Color32 tint, float rotation = 0)
        {
            Point2 center = new Point2(x, y);
            Point2 axis = Point2.Polar(rotation);
            Point2 u = axis * (.5f * w), v = axis.Normal * (.5f * h);
            Quad(tile, center-u-v, center+u-v, center+u+v, center-u+v, tint);
        }
        public void Image(string id, float x, float y, float w, float h, float angle=0, float alpha=1)
        {
            Stamp(tiles[id], x, y, w, h, Ink.Fade(Color.white, alpha), angle);
        }
        public void Box(float x, float y, float w, float h, Color32 color, float angle=0)
        {
            Stamp(dot, x, y, w, h, color, angle);
        }
        public void Dot(float x, float y, float r, Color32 color)
        {
            Stamp(tiles["disk"], x, y, r*2, r*2, color);
        }
        public void Star(float x, float y, float r, Color32 color, float angle=0)
        {
            Stamp(tiles["star"], x, y, r*2, r*2, color, angle);
        }
        public void Line(Point2 a, Point2 b, float width, Color32 color)
        {
            Point2 n = (b-a).Unit.Normal * (width*.5f);
            Quad(dot, a-n, b-n, b+n, a+n, color);
        }
        public void Tri(Point2 a, Point2 b, Point2 c, Color32 color)
        {
            int first=vertices.Count;
            Vector2 uv=dot.At(.5f,.5f);
            Vertex(a,uv,color); Vertex(b,uv,color); Vertex(c,uv,color);
            Face(first,first+1,first+2);
        }
        public void Round(float x, float y, float w, float h, float radius, Color32 color)
        {
            float r = Mathf.Min(radius, Mathf.Min(w,h)*.5f);
            if (r < 1) { Box(x,y,w,h,color); return; }
            float dx = w*.5f-r, dy = h*.5f-r;
            Box(x,y,w-2*r,h,color);
            if (dy > 0)
            {
                Box(x-dx-r/2,y,r,2*dy,color); Box(x+dx+r/2,y,r,2*dy,color);
            }
            for (int i=0;i<4;++i)
            {
                Point2 pivot = new Point2(x + (i==0 || i==3 ? dx : -dx), y + (i<2 ? dy : -dy));
                float start = i*Mathf.PI*.5f;
                Point2 prev = pivot + Point2.Polar(start)*r;
                for (int j=1;j<=9;j++)
                {
                    Point2 next=pivot+Point2.Polar(start+j*Mathf.PI/18)*r;
                    Tri(pivot,prev,next,color);
                    prev=next;
                }
            }
        }
        public void Ring(float x, float y, float radius, float width, Color32 color, float fraction=1, float angle=-1.5707963f)
        {
            if (fraction<=0) return;
            var p = new Point2(x,y);
            int count = Mathf.Max(6, Mathf.CeilToInt(Mathf.Clamp(radius*.94f,36,192)*fraction));
            Point2 prev=Point2.Polar(angle);
            float inner = radius-width*.5f, outer=radius+width*.5f;
            for (int i=1; i<=count; ++i)
            {
                Point2 dir = Point2.Polar(angle+2*Mathf.PI*fraction*i/count);
                Quad(dot,p+prev*inner,p+prev*outer,p+dir*outer,p+dir*inner,color);
                prev=dir;
            }
        }

        Tile Letter(char c, bool heavy)
        {
            Tile t;
            if (heavy && glyphs.TryGetValue(65536 + c,out t)) return t;
            return glyphs.TryGetValue(c,out t) ? t : glyphs[(int)'?'];
        }
        static float Em(char c,bool heavy)
        {
            if (heavy && c < 128 && (c<'a'||c>'z') && c!=':') return 80;
            return 104;
        }
        public float Measure(string message, float size, bool bold=false, float tracking=0)
        {
            float width = 0;
            foreach (char c in message) width += Letter(c,bold).Advance * size / Em(c,bold) + tracking;
            return width - tracking;
        }
        public void Text(string message, float x, float y, float size, Color32 color, float align=.5f, bool bold=false, float tracking=0)
        {
            if (align!=0) x -= Measure(message,size,bold,tracking) * align;
            foreach (char c in message)
            {
                Tile glyph = Letter(c,bold);
                float scale = size / Em(c,bold);
                float w=glyph.Width*scale,h=glyph.Height*scale;
                float mid = c>=0xac00 ? .755f : bold ? .731f : .56f;
                if (c != ' ') Stamp(glyph, x-6*scale+w/2, y-size*mid-4*scale+h/2, w,h,color);
                x+=glyph.Advance*scale+tracking;
            }
        }

        public void Slice(string id, Point2 origin, Point2 chordStart, Point2 normal, float halfWidth,
                          Point2 translation, float angle, float alpha, float phase=0)
        {
            Point2 localEntry = (chordStart-origin).Rotate(-phase) * (1/halfWidth);
            int count = CutGeometry.ClipSide(square,part,localEntry,normal.Rotate(-phase));
            angle += phase;
            Tile tile = tiles[id];
            int first = vertices.Count;
            Point2 x = Point2.Polar(angle)*halfWidth, y=x.Normal;
            for (int k=0;k<count;k++)
            {
                Point2 v=part[k];
                Vertex(origin + translation + x*v.X + y*v.Y, tile.At(.5f+v.X*.5f,.5f+v.Y*.5f), Ink.Fade(Color.white,alpha));
                if (k>=2) Face(first,first+k-1,first+k);
            }
        }
    }
}
