using System.Collections.Generic;
using UnityEngine;

// Movable joints of a character. Arms and legs pivot at their top end.
public class Rig
{
    public Transform root, body, head;
    public Transform[] ears;
    public Transform pouch;
    public Transform[] arms = new Transform[0], legs = new Transform[0], aura = new Transform[0];
    public GameObject open, closed;
    public bool carrying;
    public float awake; // monsters: 0 asleep, 1 standing
}

// All models are built from rounded boxes and egg/ball shapes.
public static partial class Art
{
    static readonly Dictionary<(Color, float, float), Material> mats = new Dictionary<(Color, float, float), Material>();
    static readonly Dictionary<Vector3, Mesh> boxes = new Dictionary<Vector3, Mesh>();
    static readonly Dictionary<string, Mesh> joined = new Dictionary<string, Mesh>();
    static Mesh ball, egg;
    static Shader shader;

    public static readonly Color[] Ground = { C(0x86D04F), C(0x4FAE63), C(0x8A9A4C), C(0xE8F5FF), C(0x6D4640), C(0xFFB7D9), C(0xB9A45A), C(0x5B5278), C(0x3F86B5), C(0xA9A6C9), C(0xCFEAF2), C(0xDDF1FF) };
    static readonly Color[] Stone = { C(0x8E9AA8), C(0x6F8579), C(0x6E6A5A), C(0xA9D4EE), C(0x46343A), C(0xE27DB8), C(0x8C7350), C(0x4B4663), C(0x3C6E8F), C(0x6A6791), C(0xF3F7FA), C(0xBFD9F2) };
    static readonly Color[] Moss = { C(0x5FB03C), C(0x2F8A4C), C(0x66752F), C(0xFFFFFF), C(0xFF6A2A), C(0xFFF1B8), C(0x6F9F35), C(0x8D6BD1), C(0x39C5A9), C(0x7DE0E6), C(0x63C7F2), C(0xFFFFFF) };
    static readonly Color Dark = C(0x2A2230);

    public static Color C(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
    static Color Shade(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k));
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // ---------- shapes ----------
    static GameObject Make(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Vector3 euler, Color c, float glow, float tile)
    {
        var g = new GameObject("part", typeof(MeshFilter), typeof(MeshRenderer));
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.transform.localRotation = Quaternion.Euler(euler);
        g.GetComponent<MeshFilter>().sharedMesh = mesh;
        g.GetComponent<MeshRenderer>().sharedMaterial = Mat(c, glow, tile);
        return g;
    }

    static Material Mat(Color c, float glow, float tile)
    {
        if (!mats.TryGetValue((c, glow, tile), out var m))
        {
            if (!shader) shader = Resources.Load<Shader>("Toon");
            m = new Material(shader) { color = c };
            m.SetFloat("_Glow", glow);
            m.SetFloat("_Tile", tile);
            mats[(c, glow, tile)] = m;
        }
        return m;
    }

    // Joins parts into one mesh per glow/tile setting, with the part colours stored in the vertices. Cached by key.
    static void Join(Transform into, List<MeshFilter> parts, string key)
    {
        var groups = new Dictionary<(float, float), List<MeshFilter>>();
        foreach (var p in parts)
        {
            var m = p.GetComponent<MeshRenderer>().sharedMaterial;
            var k = (m.GetFloat("_Glow"), m.GetFloat("_Tile"));
            if (!groups.TryGetValue(k, out var list)) groups[k] = list = new List<MeshFilter>();
            list.Add(p);
        }
        foreach (var g in groups)
        {
            string id = key + g.Key;
            if (!joined.TryGetValue(id, out var mesh))
            {
                var ci = new CombineInstance[g.Value.Count];
                var colors = new List<Color>();
                for (int i = 0; i < ci.Length; i++)
                {
                    var p = g.Value[i];
                    ci[i] = new CombineInstance { mesh = p.sharedMesh, transform = into.worldToLocalMatrix * p.transform.localToWorldMatrix };
                    var c = p.GetComponent<MeshRenderer>().sharedMaterial.color;
                    for (int v = 0; v < p.sharedMesh.vertexCount; v++) colors.Add(c);
                }
                joined[id] = mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(ci, true, true);
                mesh.SetColors(colors);
            }
            Make(into, mesh, Vector3.zero, Vector3.one, Vector3.zero, Color.white, g.Key.Item1, g.Key.Item2);
        }
        foreach (var p in parts) Object.DestroyImmediate(p.gameObject);
    }

    // Characters: join within each joint so limbs can still move.
    static void JoinRig(Transform root, string key)
    {
        int n = 0;
        foreach (var j in root.GetComponentsInChildren<Transform>(true))
        {
            if (!j || j.GetComponent<MeshFilter>()) continue;
            var parts = new List<MeshFilter>();
            foreach (Transform c in j) if (c.TryGetComponent<MeshFilter>(out var f)) parts.Add(f);
            if (parts.Count > 0) Join(j, parts, key + "/" + n++);
        }
    }

    // Scenery: join everything below the root.
    public static void JoinAll(Transform root, string key) => Join(root, new List<MeshFilter>(root.GetComponentsInChildren<MeshFilter>()), key);

    public static GameObject Box(Transform p, Vector3 pos, Vector3 size, Color c, Vector3 euler = default, float glow = 0, float tile = 0)
    {
        size = V(Mathf.Round(size.x * 20) / 20, Mathf.Round(size.y * 20) / 20, Mathf.Round(size.z * 20) / 20); // share meshes
        size = Vector3.Max(size, Vector3.one * .05f);
        if (!boxes.TryGetValue(size, out var m)) boxes[size] = m = RoundedBox(size);
        return Make(p, m, pos, Vector3.one, euler, c, glow, tile);
    }

    public static GameObject Ball(Transform p, Vector3 pos, Vector3 size, Color c, Vector3 euler = default, float glow = 0)
    {
        if (!ball) ball = Sphere(0);
        return Make(p, ball, pos, size, euler, c, glow, 0);
    }

    static Mesh RoundedBox(Vector3 size)
    {
        float r = Mathf.Min(size.x, size.y, size.z, 1.6f) * .24f;
        Vector3 half = size / 2, inner = half - Vector3.one * r;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        float thin = Mathf.Min(size.x, size.y, size.z);
        if (thin < .13f) return FlatBox(half);
        int H = thin < .8f ? 2 : 3, S = H * 2; // points per rounded corner; small parts need fewer
        float D(int i) => Mathf.Tan((i < H ? i - H + 1 : i - H) * Mathf.PI / 4 / (H - 1));
        for (int face = 0; face < 6; face++)
        {
            int axis = face / 2, a = (axis + 1) % 3, b = (axis + 2) % 3, sign = face % 2 * 2 - 1, start = v.Count;
            for (int i = 0; i < S; i++)
                for (int j = 0; j < S; j++)
                {
                    Vector3 core = Vector3.zero, dir = Vector3.zero;
                    core[axis] = sign * inner[axis]; dir[axis] = 1 * sign;
                    core[a] = i < H ? -inner[a] : inner[a]; dir[a] = D(i);
                    core[b] = j < H ? -inner[b] : inner[b]; dir[b] = D(j);
                    dir.Normalize();
                    v.Add(core + dir * r); n.Add(dir);
                    if (i == S - 1 || j == S - 1) continue;
                    int q = start + i * S + j;
                    t.AddRange(sign > 0 ? new[] { q, q + S, q + S + 1, q, q + S + 1, q + 1 } : new[] { q, q + S + 1, q + S, q, q + 1, q + S + 1 });
                }
        }
        return Build(v, n, t);
    }

    // Thin feathers and leaves do not show rounded edges, so they get the cheapest box.
    // ---------- the winding road: see Curve.cginc ----------
    static Vector3 wave, wave2; // width, waves per metre, start
    static Vector4 curveAt;

    // New bends for every visit: two waves of random length, start and side.
    public static void NewCurve()
    {
        float R(float a, float b) => UnityEngine.Random.Range(a, b);
        wave = V(R(26, 32), Mathf.PI * 2 / R(210, 260), R(0, 6.28f));
        wave2 = V(R(5, 8), Mathf.PI * 2 / R(110, 150), R(0, 6.28f));
    }

    public static float CurveX(float z)
    {
        float r = Mathf.SmoothStep(0, 1, z / 80);
        return r * (wave.x * Mathf.Sin(z * wave.y + wave.z) + wave2.x * Mathf.Sin(z * wave2.y + wave2.z));
    }

    // The picture bends around this z, where everything keeps its place and direction.
    public static void Curve(float z, bool on = true)
    {
        curveAt = on ? new Vector4(z, CurveX(z), CurveX(z + .5f) - CurveX(z - .5f), 1) : Vector4.zero;
        Shader.SetGlobalVector("_Curve", on ? wave : Vector3.zero);
        Shader.SetGlobalVector("_Curve2", on ? wave2 : Vector3.zero);
        Shader.SetGlobalVector("_CurveAt", curveAt);
    }

    // Where a point is seen; the same as Bent in the shader.
    public static Vector3 Bent(Vector3 p)
    {
        float d = Mathf.Clamp(p.z - curveAt.x, -110, 110);
        if (curveAt.w > 0) p.x += CurveX(curveAt.x + d) - curveAt.y - curveAt.z * d;
        return p;
    }

    // Flat ground from pos on, cut into rows two metres long so that it can bend.
    public static GameObject Strip(Transform w, Vector3 pos, Vector3 size, Color c, float glow, float tile)
    {
        int rows = Mathf.CeilToInt(size.z / 2);
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= rows; i++)
        {
            for (int s = -1; s <= 1; s += 2) { v.Add(V(s * size.x / 2, 0, size.z * i / rows)); n.Add(Vector3.up); }
            if (i > 0) { int q = i * 2; t.AddRange(new[] { q - 2, q, q + 1, q - 2, q + 1, q - 1 }); }
        }
        return Make(w, Build(v, n, t), pos, Vector3.one, Vector3.zero, c, glow, tile);
    }

    static Mesh FlatBox(Vector3 half)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int f = 0; f < 6; f++)
        {
            int axis = f / 2, a = (axis + 1) % 3, b = (axis + 2) % 3, sign = f % 2 * 2 - 1, q = v.Count;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Vector3.zero, d = Vector3.zero;
                p[axis] = sign * half[axis]; d[axis] = sign;
                p[a] = (i < 2 ? -1 : 1) * half[a]; p[b] = (i % 2 == 0 ? -1 : 1) * half[b];
                v.Add(p); n.Add(d);
            }
            t.AddRange(sign > 0 ? new[] { q, q + 2, q + 3, q, q + 3, q + 1 } : new[] { q, q + 3, q + 2, q, q + 1, q + 3 });
        }
        return Build(v, n, t);
    }

    static Mesh Sphere(float taper)
    {
        const int Rings = 12, Seg = 18;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= Rings; i++)
            for (int j = 0; j <= Seg; j++)
            {
                float a = Mathf.PI * i / Rings, b = 2 * Mathf.PI * j / Seg;
                var d = V(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                float k = 1 - taper * d.y;
                v.Add(V(d.x * k, d.y, d.z * k) / 2); n.Add(d);
                if (i == Rings || j == Seg) continue;
                int q = i * (Seg + 1) + j;
                t.AddRange(new[] { q, q + 1, q + Seg + 1, q + 1, q + Seg + 2, q + Seg + 1 });
            }
        return Build(v, n, t);
    }

    static Mesh Build(List<Vector3> v, List<Vector3> n, List<int> t)
    {
        var m = new Mesh();
        m.SetVertices(v); m.SetNormals(n); m.SetColors(v.ConvertAll(_ => Color.white)); m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    static Transform Joint(Transform p, Vector3 pos)
    {
        var t = new GameObject("joint").transform;
        t.SetParent(p, false);
        t.localPosition = pos;
        return t;
    }

    static void Eye(Transform p, Vector3 pos, float s)
    {
        Ball(p, pos, V(.2f, .3f, .1f) * s, Dark);
        Ball(p, pos + V(.03f, .07f, .045f) * s, V(.08f, .1f, .04f) * s, Color.white, default, 1);
    }

    // ---------- children in animal hoodies: 0 dinosaur (player), 1 bear, 2 bunny, 3 frog ----------
    static readonly int[] Hood = { 0x35C2A1, 0xA9713F, 0xFF9EC4, 0x7BC943 };
    static readonly int[] Accent = { 0xFFB338, 0xF3D3A4, 0xFFFFFF, 0xFFE45C };

    public static Rig Kid(int style)
    {
        var root = new GameObject("Kid").transform;
        var r = new Rig { root = root, body = Joint(root, Vector3.zero) };
        Color hood = C(Hood[style]), accent = C(Accent[style]), skin = C(0xFFDDBE), hair = C(style == 2 ? 0x8A5230 : 0x3B2A2E);
        var b = r.body;
        Box(b, V(0, .85f, 0), V(.8f, .8f, .65f), hood);
        Ball(b, V(0, .85f, .2f), V(.6f, .65f, .4f), C(0xFFF6E4));
        r.legs = new[] { Joint(b, V(-.22f, .6f, 0)), Joint(b, V(.22f, .6f, 0)) };
        foreach (var l in r.legs) { Box(l, V(0, -.22f, 0), V(.32f, .5f, .35f), hood); Box(l, V(0, -.48f, .1f), V(.38f, .22f, .55f), accent); }
        r.arms = new[] { Joint(b, V(-.45f, 1.12f, 0)), Joint(b, V(.45f, 1.12f, 0)) };
        foreach (var a in r.arms) { Box(a, V(0, -.3f, 0), V(.27f, .65f, .3f), hood); Ball(a, V(0, -.65f, 0), V(.26f, .26f, .26f), skin); }

        var h = r.head = Joint(b, V(0, 1.75f, 0));
        Ball(h, V(0, .02f, -.05f), V(1.35f, 1.25f, 1.25f), hood);
        Ball(h, V(0, -.08f, .2f), V(1.08f, .92f, .92f), skin);
        for (int i = -2; i <= 2; i++) Box(h, V(i * .19f, .27f - Mathf.Abs(i) * .05f, .55f - Mathf.Abs(i) * .07f), V(.2f, .3f, .15f), hair, V(-20, i * 14, i * 8));
        for (int s = -1; s <= 1; s += 2)
        {
            Eye(h, V(.22f * s, -.08f, .63f), 1);
            Ball(h, V(.37f * s, -.25f, .56f), V(.17f, .1f, .08f), C(0xFF9C97));
            if (style == 1) { Ball(h, V(.45f * s, .55f, -.05f), V(.4f, .4f, .25f), hood); Ball(h, V(.45f * s, .55f, .06f), V(.22f, .22f, .12f), accent); }
            if (style == 2) { Box(h, V(.28f * s, .95f, -.05f), V(.25f, .9f, .2f), hood, V(0, 0, -10 * s)); Box(h, V(.28f * s, .95f, .03f), V(.12f, .65f, .12f), accent, V(0, 0, -10 * s)); }
            if (style == 3) { Ball(h, V(.35f * s, .58f, .15f), V(.42f, .42f, .4f), hood); Ball(h, V(.35f * s, .62f, .3f), V(.25f, .25f, .18f), Color.white); Ball(h, V(.35f * s, .62f, .38f), V(.12f, .14f, .06f), Dark); }
        }
        Box(h, V(0, -.3f, .62f), V(.16f, .06f, .06f), C(0xB8443F));
        if (style == 0)
        {
            for (int i = 0; i < 4; i++) Box(h, V(0, .66f - i * .17f, -.12f - i * .17f), V(.14f, .32f, .32f), accent, V(45, 0, 0));
            Box(b, V(0, .6f, -.55f), V(.35f, .32f, .7f), hood, V(-20, 0, 0));
            Box(b, V(0, .8f, -.95f), V(.22f, .22f, .5f), hood, V(20, 0, 0));
        }
        else Ball(b, V(0, .65f, -.38f), V(.35f, .35f, .35f), accent);
        JoinRig(root, "kid" + style);
        return r;
    }

    // ---------- eggs: better rarity means a bigger, fancier egg ----------
    static readonly int[] EggCol = { 0xFFF3DC, 0x57CC6A, 0x4FB4FF, 0xFF3030, 0x9A3DFF, 0xFFD21E };
    static readonly int[] EggSpot = { 0x8FD16A, 0xE2FFC8, 0xC8F0FF, 0xFFC9A8, 0xF3BFFF, 0xFFFBD6 };
    public static readonly int[] EggLight = { 0xF4F1E6, 0x7FE08A, 0x7CC6FF, 0xFF5A4D, 0xB46BFF, 0xFFE93B }; // light and name of an egg
    public static readonly int[] TierCol = { 0xF4F1E6, 0x7FE08A, 0x7CC6FF, 0xD39BFF, 0xFFD23B, 0xFF86B4 }; // names and light of each grade
    public static float EggSize(int id) => 1.1f + Rules.Tier(id) * .28f;

    public static GameObject Egg(int id, Transform parent, Vector3 pos)
    {
        int rare = Rules.Tier(id), biome = Rules.RegionOf(id); // eggs exist only for region friends
        var root = Joint(parent, pos);
        if (!egg) egg = Sphere(.2f);
        Vector3 size = V(1.15f, 1.5f, 1.15f);
        Make(root, egg, V(0, .75f, 0), size, Vector3.zero, C(EggCol[rare]), rare >= 3 ? .65f : rare == 2 ? .45f : 0, 0);
        Dress(root, id, 0);
        JoinRig(root, "egg" + id);
        if (rare >= 3) EggGlow(root, rare);
        root.localScale = Vector3.one * EggSize(id);
        return root.gameObject;
    }

    // Spots, studs and stones of an egg: all of them (0), or those above (1) or below (-1) the line where it breaks.
    static void Dress(Transform root, int id, int part)
    {
        int rare = Rules.Tier(id), biome = Rules.RegionOf(id);
        Color spot = rare == 0 ? Moss[biome] : C(EggSpot[rare]);
        for (int i = 0; i < 14; i++)
        {
            float y = 1 - (i + .5f) / 7, a = i * 2.4f;
            if (part != 0 && y > BreakAt(a) != part > 0) continue;
            Vector3 p = OnEgg(a, y), mid = V(0, .75f, 0);
            var face = Quaternion.LookRotation((p - mid).normalized).eulerAngles;
            float s = .16f + i % 3 * .07f;
            if (rare >= 4 && i % 2 == 0) Box(root, p, V(.18f, .18f, .5f), spot, face + V(0, 0, 45), .8f);
            else Ball(root, p, V(s, s, .06f), spot, face, rare > 1 ? 1 : 0);
        }
        if (part > 0) return;
        if (rare == 5) for (int i = 0; i < 10; i++) Box(root, V(Mathf.Cos(i * .628f) * .95f, .8f + Mathf.Sin(i * .628f) * .22f, Mathf.Sin(i * .628f) * .95f), V(.15f, .15f, .15f), C(EggLight[5]), V(45, i * 36, 45), 1);
        if (rare >= 4) for (int i = 0; i < 7; i++) Box(root, V(Mathf.Cos(i * .9f) * .5f, .25f, Mathf.Sin(i * .9f) * .5f), V(.35f, .4f, .2f), Stone[biome], V(0, -i * 51 + 90, 20));
    }

    // ---------- a breaking egg ----------
    // The shell breaks along an uneven line around its middle. Both halves are cut along the same line, so closed they look whole.
    public const float BreakY = .765f; // height of the line in an egg of size 1
    const int Teeth = 18;
    static Vector2[] teeth; // angle and height (-1..1) of every corner of the line

    static Vector2 Tooth(int i)
    {
        if (teeth == null)
        {
            teeth = new Vector2[Teeth];
            var rnd = new System.Random(11);
            for (int k = 0; k < Teeth; k++) teeth[k] = new Vector2((k + (float)rnd.NextDouble() * .7f - .35f) * Mathf.PI * 2 / Teeth, .02f + (k % 2 == 0 ? 1 : -1) * (.03f + (float)rnd.NextDouble() * .1f));
        }
        int turn = Mathf.FloorToInt(i / (float)Teeth);
        return teeth[i - turn * Teeth] + new Vector2(turn * Mathf.PI * 2, 0);
    }

    static float BreakAt(float a)
    {
        a = Mathf.Repeat(a, Mathf.PI * 2);
        for (int i = -1; i <= Teeth; i++)
        {
            Vector2 l = Tooth(i), r = Tooth(i + 1);
            if (a >= l.x && a <= r.x) return Mathf.Lerp(l.y, r.y, (a - l.x) / (r.x - l.x));
        }
        return 0;
    }

    // A point on the egg by its angle and height from -1 to 1.
    static Vector3 OnEgg(float a, float y, float size = 1)
    {
        float k = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)) * (1 - .2f * y) * .575f * size;
        return V(Mathf.Cos(a) * k, .75f + y * .75f * size, Mathf.Sin(a) * k);
    }

    static readonly Mesh[] halves = new Mesh[4]; // bottom outside, bottom inside, top outside, top inside
    static void CutEgg()
    {
        const int Rows = 8, Cols = Teeth * 2;
        for (int half = 0; half < 2; half++)
        {
            float pole = half == 1 ? 0 : Mathf.PI;
            for (int side = 0; side < 2; side++)
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
                void Tri(int a, int b, int c)
                {
                    bool turned = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a] + n[b] + n[c]) < 0;
                    t.Add(a); t.Add(turned ? c : b); t.Add(turned ? b : c);
                }
                for (int i = 0; i <= Cols; i++)
                {
                    Vector2 l = Tooth(i / 2), e = i % 2 == 0 ? l : (l + Tooth(i / 2 + 1)) / 2;
                    float from = Mathf.Acos(e.y);
                    for (int r = 0; r <= Rows; r++)
                    {
                        float tilt = Mathf.Lerp(from, pole, r / (float)Rows);
                        v.Add(OnEgg(e.x, Mathf.Cos(tilt), side == 0 ? 1 : .94f));
                        n.Add(V(Mathf.Sin(tilt) * Mathf.Cos(e.x), Mathf.Cos(tilt), Mathf.Sin(tilt) * Mathf.Sin(e.x)) * (side == 0 ? 1 : -1));
                    }
                }
                for (int i = 0; i < Cols; i++)
                    for (int r = 0; r < Rows; r++)
                    {
                        int q = i * (Rows + 1) + r;
                        Tri(q, q + 1, q + Rows + 1); Tri(q + 1, q + Rows + 2, q + Rows + 1);
                    }
                if (side == 1) // the broken edge shows how thick the shell is
                    for (int i = 0; i <= Cols; i++)
                    {
                        Vector2 l = Tooth(i / 2), e = i % 2 == 0 ? l : (l + Tooth(i / 2 + 1)) / 2;
                        int q = v.Count;
                        v.Add(OnEgg(e.x, e.y)); v.Add(OnEgg(e.x, e.y, .94f));
                        n.Add(half == 1 ? Vector3.down : Vector3.up); n.Add(n[q]);
                        if (i > 0) { Tri(q - 2, q - 1, q); Tri(q - 1, q + 1, q); }
                    }
                halves[half * 2 + side] = Build(v, n, t);
            }
        }
    }

    // One half of a shell. The upper one turns around the middle of its broken edge, the lower one around its foot.
    public static Transform Shell(int id, bool top)
    {
        if (!halves[0]) CutEgg();
        int rare = Rules.Tier(id), h = top ? 2 : 0;
        var root = Joint(null, Vector3.zero);
        var body = Joint(root, V(0, top ? -BreakY : 0, 0));
        Make(body, halves[h], Vector3.zero, Vector3.one, Vector3.zero, C(EggCol[rare]), rare >= 3 ? .65f : rare == 2 ? .45f : 0, 0);
        Make(body, halves[h + 1], Vector3.zero, Vector3.one, Vector3.zero, C(0xFFF4DF), .25f, 0);
        Dress(body, id, top ? 1 : -1);
        if (!top && rare >= 3) EggGlow(root, rare);
        root.localScale = Vector3.one * EggSize(id);
        return root;
    }

    // The next piece of the crack: hairlines that start in front, where the camera is, and run around both sides.
    public static void Crack(Transform shell, int step, int steps)
    {
        for (int i = 0; i < Teeth; i++)
        {
            Vector2 l = Tooth(i), r = Tooth(i + 1);
            float far = Mathf.Abs(Mathf.DeltaAngle((l.x + r.x) / 2 * Mathf.Rad2Deg, -90)) / 180;
            if (Mathf.Min((int)(far * steps), steps - 1) != step) continue;
            Vector2 m = (l + r) / 2;
            Hairline(shell, l, m, .02f); Hairline(shell, m, r, .02f);
            float up = i % 2 == 0 ? 1 : -1, lean = i % 3 - 1; // a side crack with a kink runs off from the corner
            Vector2 a = l + new Vector2(.05f + lean * .06f, up * .1f), b = a + new Vector2(-lean * .09f, up * (.05f + i % 4 * .04f));
            Hairline(shell, l, a, .014f); Hairline(shell, a, b, .009f);
        }
    }

    static Mesh brick;
    static void Hairline(Transform shell, Vector2 from, Vector2 to, float width)
    {
        if (!brick) brick = FlatBox(Vector3.one / 2);
        Vector3 a = OnEgg(from.x, from.y), b = OnEgg(to.x, to.y);
        var g = Make(shell, brick, (a + b) / 2, V(width, width, (b - a).magnitude + width / 2), Quaternion.LookRotation(b - a).eulerAngles, C(0x3B2A20), 0, 0);
        g.name = "crack";
    }

    // A splinter of the shell.
    public static Transform Chip(int id, float size)
    {
        if (!brick) brick = FlatBox(Vector3.one / 2);
        var root = Joint(null, Vector3.zero);
        Make(root, brick, Vector3.zero, V(size, size * .14f, size * .7f), Vector3.zero, C(EggCol[Rules.Tier(id)]), 0, 0);
        Make(root, brick, V(size * .2f, -size * .12f, size * .1f), V(size * .8f, size * .14f, size * .6f), V(0, 35, 0), C(0xFFF4DF), 0, 0);
        return root;
    }

    // Soft light behind the egg in the colour of its grade; larger and with more rays for every grade.
    static readonly Material[] glows = new Material[6];
    static Mesh square;
    static void EggGlow(Transform egg, int rare)
    {
        if (!square) square = new Mesh { vertices = new[] { V(-.5f, -.5f, 0), V(-.5f, .5f, 0), V(.5f, .5f, 0), V(.5f, -.5f, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, bounds = new Bounds(Vector3.zero, Vector3.one * 1.5f) };
        if (!glows[rare]) { glows[rare] = new Material(Resources.Load<Shader>("Glow")) { color = C(EggLight[rare]) }; glows[rare].SetFloat("_Rays", 4 + rare * 2); }
        var g = Make(egg, square, V(0, .8f, 0), Vector3.one * (2.6f + rare * .3f), Vector3.zero, Color.white, 0, 0);
        var r = g.GetComponent<MeshRenderer>();
        g.name = "glow";
        r.sharedMaterial = glows[rare];
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Rain or snow for the whole width: a block of pieces, Fall wide and FallTop high, that Game stacks and lowers. kind: 0 gold, 1 rainbow, 5 snow
    public const float FallLong = 60, FallTop = 14;
    public static Transform Falling(int kind, float halfW)
    {
        var t = Joint(null, Vector3.zero);
        var rnd = new System.Random(kind + 1);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        for (int i = 0; i < 240; i++)
        {
            Color c = kind == 5 ? Color.white : kind == 0 ? C(i % 3 == 0 ? 0xFFF0A0 : 0xFFD23B) : Color.HSVToRGB(i % 7 / 7f, .6f, 1);
            Vector3 size = kind == 5 ? Vector3.one * (i % 3 == 0 ? .3f : .2f) : V(.12f, .6f, .12f);
            Box(t, V(R(-halfW, halfW), R(0, FallTop), R(0, FallLong)), size, c, kind == 5 ? V(R(0, 90), R(0, 90), 0) : default, kind == 5 ? .8f : .6f);
        }
        JoinAll(t, "fall" + kind);
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }

    // ---------- giant guardians: rooster captain, mushroom bear, swamp crocodile, yeti, lava dragon ----------
    static readonly int[] CoatA = { 0xFFF3D9, 0x4A2C20, 0x2E6B3C, 0xF6FBFF, 0x35202B, 0xFF7DBB, 0x6B7F3A, 0xE9E6FF, 0x7A3FA0, 0x63D06B, 0xF7FAFC, 0xFFFFFF };
    static readonly int[] CoatB = { 0xF2B23E, 0x9A5F38, 0x8CC84B, 0x9CC9EC, 0x8E2A2E, 0xFFC2E2, 0xC98B3C, 0xA99BE8, 0xE56AA0, 0x2F9C86, 0xB9D9E8, 0xBFDcFF };
    static readonly int[] GlowCol = { 0xFFD23B, 0x7BFFB0, 0xC6FF4A, 0x6FE9FF, 0xFF7A1F, 0xFFF27A, 0xFF9B3D, 0x9DFFEA, 0x66F0FF, 0xE07BFF, 0x4FC3FF, 0xFFE14D };
    static readonly Color Gold = C(0xFFC02E), Ivory = C(0xFFF3D6);

    // Covers an ellipsoid with overlapping feathers, fur tufts or scales that point backwards.
    static void Coat(Transform t, Vector3 c, Vector3 r, int n, Vector3 plate, float flare, float mess, Color a, Color b, System.Random rnd)
    {
        for (int i = 0; i < n; i++)
        {
            float y = 1 - 2 * (i + .5f) / n, k = Mathf.Sqrt(1 - y * y), w = i * 2.39996f;
            if (y < -.75f) continue;
            var d = V(Mathf.Cos(w) * k, y, Mathf.Sin(w) * k);
            var normal = V(d.x / r.x, d.y / r.y, d.z / r.z).normalized;
            var back = Vector3.ProjectOnPlane(V(0, -.45f, -1), normal);
            if (back.sqrMagnitude < .02f) back = Vector3.ProjectOnPlane(Vector3.down, normal);
            float m() => ((float)rnd.NextDouble() - .5f) * 2 * mess;
            var q = Quaternion.LookRotation(back, normal) * Quaternion.Euler(-flare + m() * 12, m() * 28, m() * 14);
            float size = 1 + m() * .3f;
            var col = Color.Lerp(a, b, Mathf.Clamp01(.45f - y * .35f + ((float)rnd.NextDouble() - .5f) * .6f));
            Box(t, c + Vector3.Scale(d, r), plate * size, col, q.eulerAngles);
        }
    }

    // A chain of glowing pieces along a wavy line, used for markings and cracks.
    static void Mark(Transform t, Vector3 from, Vector3 to, Vector3 wave, int n, float width, Color c)
    {
        Vector3 prev = from;
        for (int i = 1; i <= n; i++)
        {
            float k = i / (float)n;
            var p = Vector3.Lerp(from, to, k) + wave * (i % 2 == 0 ? 1 : -1) * (i == n ? 0 : 1);
            var d = p - prev;
            Box(t, (p + prev) / 2, V(width * (1.2f - k * .6f), width * .7f, d.magnitude + .08f), c, Quaternion.LookRotation(d).eulerAngles, 1);
            prev = p;
        }
    }

    static void Flower(Transform t, Vector3 p, float s, Color c)
    {
        for (int i = 0; i < 5; i++) { float a = i * 1.257f; Ball(t, p + V(Mathf.Cos(a) * .22f, .05f, Mathf.Sin(a) * .22f) * s, V(.28f, .1f, .28f) * s, c); }
        Ball(t, p + V(0, .09f, 0) * s, V(.2f, .14f, .2f) * s, C(0xFFE45C), default, .6f);
    }

    static void Crystal(Transform t, Vector3 p, float h, Vector3 euler, Color c)
    {
        var up = Quaternion.Euler(euler) * Vector3.up;
        Box(t, p + up * h * .35f, V(h * .28f, h * .8f, h * .28f), c, euler, .55f);
        Box(t, p + up * h * .8f, V(h * .17f, h * .35f, h * .17f), Color.Lerp(c, Color.white, .5f), euler, .8f);
    }

    public static Rig Monster(int b)
    {
        var root = new GameObject("Monster").transform;
        var r = new Rig { root = root, body = Joint(root, Vector3.zero) };
        Color a = C(CoatA[b]), a2 = C(CoatB[b]), glow = C(GlowCol[b]), deep = Shade(Color.Lerp(a, a2, .4f), .75f), pale = Color.Lerp(a2, Color.white, .45f);
        var rnd = new System.Random(b + 3);
        float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x);
        var t = r.body;
        bool scales = b == 2 || b == 4 || b == 6, bird = b == 0;
        Vector3 plate = bird ? V(.62f, .12f, 1.05f) : scales ? V(.62f, .16f, .68f) : V(.4f, .2f, .95f);
        float flare = bird ? 16 : scales ? 13 : 24, mess = bird ? .35f : scales ? .15f : 1;

        // torso: solid core with a dense coat over chest, middle and hips
        Ball(t, V(0, .15f, 1.3f), V(4.5f, 3.7f, 4), deep);
        Ball(t, V(0, 0, -1.4f), V(4, 3.2f, 4), deep);
        Coat(t, V(0, .2f, 1.4f), V(2.25f, 1.9f, 1.95f), 150, plate, flare, mess, a, a2, rnd);
        Coat(t, V(0, .1f, -.2f), V(2.05f, 1.65f, 2), 90, plate, flare, mess, a, a2, rnd);
        Coat(t, V(0, 0, -1.7f), V(2, 1.6f, 1.8f), 120, plate, flare, mess, a, a2, rnd);

        // legs with thigh, shin, toes, claws and an ornate cuff
        int legs = bird ? 2 : 4;
        r.legs = new Transform[legs];
        for (int i = 0; i < legs; i++)
        {
            bool front = i < 2;
            float big = b == 3 && front ? 1.3f : 1;
            var l = r.legs[i] = Joint(t, V(i % 2 == 0 ? -1.65f : 1.65f, -.55f, bird ? .1f : front ? 1.9f : -1.8f));
            var skin = bird ? C(0xF59A23) : b == 3 ? C(0x7FB3DC) : pale;
            Ball(l, V(0, -.35f, 0), V(1.9f, 2.1f, 2) * big, deep);
            Coat(l, V(0, -.35f, 0), V(.95f, 1.05f, 1) * big, 46, plate * .8f, flare, mess, a, a2, rnd);
            Box(l, V(0, -1.5f, .05f), V(.85f, 1.3f, .9f) * big, bird ? skin : Color.Lerp(a, a2, .5f));
            if (!bird) Coat(l, V(0, -1.4f, .05f), V(.5f, .75f, .52f) * big, 22, plate * .6f, flare, mess, a, a2, rnd);
            Box(l, V(0, -1.75f, .05f), V(1.05f, .24f, 1.1f) * big, Gold);
            Ball(l, V(0, -1.75f, .6f * big), V(.3f, .3f, .2f), glow, default, 1);
            Box(l, V(0, -2.2f, .3f), V(1.25f, .5f, 1.4f) * big, skin);
            for (int k = -1; k <= 1; k++)
            {
                Box(l, V(k * .45f, -2.24f, 1.2f) * big, V(.4f, .42f, .85f) * big, Shade(skin, 1.08f), V(0, k * 14, 0));
                Box(l, V(k * .56f, -2.3f, 1.72f) * big, V(.2f, .24f, .5f) * big, Ivory, V(16, k * 14, 0));
            }
            if (bird) Box(l, V(0, -2.2f, -.7f), V(.3f, .3f, .8f), skin);
        }

        // head
        var h = r.head = Joint(t, V(0, .4f, 3.2f));
        Ball(h, V(0, .1f, .6f), V(3.1f, 2.7f, 2.9f), deep);
        Coat(h, V(0, .15f, .3f), V(1.6f, 1.4f, 1.35f), 90, plate * .75f, flare, mess, a, a2, rnd);
        Box(h, V(0, .15f, 1.45f), V(2.3f, 1.7f, 1.1f), b == 3 ? C(0x6FA9D6) : Color.Lerp(a, a2, .3f));
        float snout = b == 6 ? 2 : b >= 7 ? .6f : b == 2 ? 2.9f : b == 4 ? 1.8f : b == 3 ? .55f : 1.15f;
        Color nose = bird ? C(0xFFA21F) : b == 3 ? C(0x8FC3E8) : pale;
        for (int i = 0; i < 3; i++) // tapered muzzle
            Box(h, V(0, -.22f - i * .06f, 1.8f + snout * (i + .5f) / 3), V(1.75f - i * (bird ? .5f : .2f), .85f - i * .12f, snout / 3 + .25f), Shade(nose, 1 + i * .05f));
        Box(h, V(0, -.86f, 1.65f + snout * .45f), V(1.4f, .28f, snout + .3f), bird ? C(0xE07F12) : Shade(nose, .8f), V(7, 0, 0));
        Box(h, V(0, -.68f, 1.75f + snout * .4f), V(.85f, .14f, snout * .8f), C(0xE8556B), V(5, 0, 0)); // tongue
        for (int s = -1; s <= 1; s += 2)
        {
            Ball(h, V(.32f * s, -.02f, 1.9f + snout), V(.28f, .2f, .16f), Dark);
            if (!bird) for (int k = 0; k < (b == 2 ? 6 : 3); k++)
            {
                float z = 1.95f + snout * (k + .2f) / (b == 2 ? 6 : 3);
                Box(h, V(.74f * s, -.66f, z), V(.16f, k == 0 ? .55f : .34f, .16f), Ivory, V(0, 0, 6 * s));
                Box(h, V(.6f * s, -.72f, z + .15f), V(.12f, .3f, .12f), Ivory);
            }
            if (b == 1 || b == 4 || b == 5) { Box(h, V(1.15f * s, 1.45f, .3f), V(.95f, .95f, .4f), a2, V(0, 0, 45)); Box(h, V(1.15f * s, 1.42f, .5f), V(.6f, .6f, .16f), C(0xE59A8A), V(0, 0, 45)); }
            if (!bird) Coat(h, V(1.25f * s, -.35f, .9f), V(.45f, .6f, .5f), 18, plate * .6f, flare + 10, mess, a, a2, rnd); // cheeks
        }

        // tail
        if (!bird)
        {
            int n = scales ? 8 : 3;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n, z = -3 - i * .8f, x = Mathf.Sin(i * .55f) * .8f, w = (1 - k * .75f) * (scales ? .95f : .8f);
                Ball(t, V(x, -.35f - k * .5f, z), V(2, 1.8f, 1.8f) * w, deep);
                Coat(t, V(x, -.35f - k * .5f, z), V(1, .9f, .8f) * w, 26, plate * (.45f + w * .4f), flare, mess, a, a2, rnd);
                if (scales) Crystal(t, V(x, -.35f - k * .5f + .8f * w, z), 1.1f * w, V(-35, 0, 0), glow);
            }
            if (b == 4) Crystal(t, V(.2f, -.7f, -9.2f), 1.8f, V(-80, 0, 0), glow);
        }

        if (b == 0) Rooster(t, h, a2, glow, rnd);
        if (b == 1) MushroomBear(t, h, glow, rnd);
        if (b == 2) Crocodile(t, h, glow, rnd);
        if (b == 3) Yeti(t, h, glow, rnd);
        if (b == 4) Dragon(t, h, glow, rnd);
        if (b > 4) FarGuardian(b, t, h, a2, glow, rnd);

        // eyes
        r.open = Joint(h, Vector3.zero).gameObject;
        r.closed = Joint(h, Vector3.zero).gameObject;
        for (int s = -1; s <= 1; s += 2)
        {
            var o = r.open.transform;
            Ball(o, V(.72f * s, .5f, 1.98f), V(.85f, .72f, .28f), Dark);
            Ball(o, V(.72f * s, .5f, 2.04f), V(.7f, .58f, .26f), Color.white, default, .9f);
            Ball(o, V(.66f * s, .47f, 2.13f), V(.42f, .46f, .16f), glow, default, 1);
            Ball(o, V(.65f * s, .46f, 2.2f), V(.15f, .38f, .08f), Dark);
            Ball(o, V(.73f * s, .6f, 2.22f), V(.12f, .12f, .06f), Color.white, default, 1);
            Box(o, V(.78f * s, .95f, 2.05f), V(1.15f, .3f, .45f), Shade(deep, .7f), V(0, 0, 20 * s));
            Box(r.closed.transform, V(.72f * s, .42f, 2.02f), V(.8f, .1f, .12f), Dark, V(0, 0, 9 * s));
            for (int k = -1; k <= 1; k++) Box(r.closed.transform, V((.72f + k * .25f) * s, .33f, 2.05f), V(.06f, .18f, .08f), Dark, V(0, 0, k * 18 * s));
            Box(r.closed.transform, V(.76f * s, .85f, 2.02f), V(1, .24f, .38f), Shade(deep, .7f), V(0, 0, 6 * s));
        }

        // glowing bits that circle the body
        r.aura = new[] { Joint(root, Vector3.zero), Joint(root, Vector3.zero) };
        for (int i = 0; i < 34; i++)
        {
            float w = i * 2.4f, d = R(3.4f, 5.4f), s = R(.1f, .3f);
            var p = V(Mathf.Cos(w) * d, R(.5f, 6), Mathf.Sin(w) * d);
            if (b == 1 || b == 2) Ball(r.aura[i % 2], p, V(s, s, s), glow, default, 1);
            else Box(r.aura[i % 2], p, bird ? V(s, .05f, s * 2.4f) : V(s, s * (b == 4 ? 1 : 2), s), i % 3 == 0 ? Color.Lerp(glow, Color.white, .5f) : glow, V(R(0, 90), R(0, 180), 45), 1);
        }
        JoinRig(root, "monster" + b);
        Pose(r, 0);
        return r;
    }

    static void Rooster(Transform t, Transform h, Color gold, Color glow, System.Random rnd)
    {
        Color red = C(0xE5322D), teal = C(0x138A84), navy = C(0x27408B);
        for (int i = 0; i < 6; i++) // comb
        {
            float k = i / 5f;
            Ball(h, V(0, 1.55f + Mathf.Sin(k * 3.1f) * .45f, 1.7f - i * .5f), V(.42f, 1.15f + (i % 2) * .4f, .75f), Shade(red, 1 - i * .04f), V(-18 * i + 20, 0, 0));
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Ball(h, V(.35f * s, -1.35f, 2.1f), V(.5f, 1, .4f), red, V(0, 0, 8 * s)); // wattles
            for (int row = 0; row < 3; row++) // folded wings: three rows of feathers
                for (int i = 0; i < 7; i++)
                    Box(t, V((2.35f + row * .16f) * s, .95f - row * .5f - i * .09f, 1.3f - i * .55f - row * .25f), V(.16f, .85f, 1.7f), row == 0 ? (i % 2 == 0 ? gold : C(0xFFD98A)) : row == 1 ? (i % 2 == 0 ? red : C(0xC2571E)) : (i % 2 == 0 ? teal : navy), V(22 + i * 2, 6 * s, 10 * s));
        }
        Color[] fan = { teal, red, gold, navy, C(0x37B7A5) };
        for (int layer = 0; layer < 2; layer++)
            for (int i = -4; i <= 4; i++) // tail fan, each plume bends over
            {
                float x = i * .3f, tilt = -i * 13, len = 1.25f - Mathf.Abs(i) * .07f - layer * .2f;
                Vector3 p = V(x, .9f, -2.7f + layer * .45f);
                for (int k = 0; k < 5; k++)
                {
                    float bend = -25 - k * 20;
                    var q = Quaternion.Euler(0, 0, tilt) * Quaternion.Euler(bend, 0, 0);
                    var step = q * Vector3.up * len;
                    Box(t, p + step / 2, V(.55f - k * .05f, len * 1.15f, .16f), k == 4 ? glow : Shade(fan[(i + 4 + layer * 2) % 5], 1 + k * .07f), q.eulerAngles, k == 4 ? .7f : 0);
                    p += step;
                }
            }
        for (int i = 0; i < 11; i++) // captain's golden collar
        {
            float w = Mathf.PI * (i / 10f) + Mathf.PI;
            Box(t, V(Mathf.Cos(w) * 1.75f, .35f + Mathf.Sin(w) * 1.55f, 3), V(.62f, .62f, .35f), Gold, V(0, 0, w * 57.3f + 45));
        }
        Ball(t, V(0, -1.35f, 3.25f), V(1.1f, 1.1f, .35f), Gold);
        for (int i = 0; i < 4; i++) Box(t, V(0, -1.35f, 3.42f), V(.9f, .16f, .1f), red, V(0, 0, i * 45), .4f);
    }

    static void MushroomBear(Transform t, Transform h, Color glow, System.Random rnd)
    {
        for (int i = 0; i < 13; i++) // mushroom garden on the back
        {
            float w = i * 2.4f, d = Mathf.Sqrt(i / 13f) * 1.7f, s = i % 4 == 0 ? 1.35f : .55f + i % 3 * .2f;
            var p = V(Mathf.Cos(w) * d, 1.95f - d * d * .22f, -.4f + Mathf.Sin(w) * d * 1.5f);
            var cap = i % 3 == 0 ? C(0xF0483E) : i % 3 == 1 ? C(0xA45BEB) : C(0x35C9C0);
            Box(t, p + V(0, .3f * s, 0), V(.32f, .9f, .32f) * s, C(0xFFF0D8));
            Ball(t, p + V(0, .85f * s, 0), V(1.5f, .85f, 1.5f) * s, cap);
            Ball(t, p + V(0, .62f * s, 0), V(1.25f, .3f, 1.25f) * s, C(0xFFE3C2));
            for (int k = 0; k < 6; k++) Ball(t, p + V(Mathf.Cos(k * 1.05f) * .45f, 1.1f, Mathf.Sin(k * 1.05f) * .45f) * s, V(.26f, .14f, .26f) * s, Color.white, default, .4f);
        }
        for (int i = 0; i < 22; i++) // moss and flowers
        {
            float w = i * .9f; var p = V(Mathf.Sin(w) * 1.9f, 1.15f + Mathf.Cos(w * 2) * .4f, -2.6f + i * .24f);
            Ball(t, p, V(.9f, .4f, .9f), i % 2 == 0 ? C(0x5FB03C) : C(0x3E8F3A));
            if (i % 3 == 0) Flower(t, p + V(0, .22f, 0), 1.2f, i % 2 == 0 ? C(0xFF8FC0) : C(0xFFFFFF));
        }
        for (int i = -3; i <= 3; i++) // leaf crown
        {
            Box(h, V(i * .42f, 1.5f - Mathf.Abs(i) * .1f, .95f), V(.5f, .9f, .14f), i % 2 == 0 ? C(0x57B947) : C(0x2F8A4C), V(-12, 0, -i * 14));
            if (i % 2 != 0) Flower(h, V(i * .42f, 1.35f, 1.15f), 1.3f, C(0xFFC4E1));
        }
        Mark(h, V(0, 1.1f, 2.02f), V(0, .35f, 2.05f), V(.12f, 0, 0), 4, .16f, glow);
        for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++) Mark(t, V(2.45f * s, .9f - k * .55f, 2.4f - k * .2f), V(2.3f * s, .5f - k * .5f, .6f), V(0, .13f, 0), 6, .17f, glow);
    }

    static void Crocodile(Transform t, Transform h, Color glow, System.Random rnd)
    {
        for (int row = -1; row <= 1; row++) // armoured ridge
            for (int i = 0; i < 9; i++)
            {
                float s = row == 0 ? 1.15f : .75f;
                Box(t, V(row * 1.05f, 2 - Mathf.Abs(row) * .4f, 2.6f - i * .65f), V(.4f, .95f, .8f) * s, i % 2 == 0 ? C(0xD8B13A) : C(0x9C7A22), V(-42, 0, -row * 25));
                if (row == 0) Ball(t, V(0, 2.3f, 2.4f - i * .65f), V(.26f, .26f, .26f), glow, default, 1);
            }
        for (int s = -1; s <= 1; s += 2)
        {
            for (int i = 0; i < 6; i++) Box(h, V(.55f * s, .25f, 2.1f + i * .42f), V(.28f, .32f, .34f), C(0x4E8F4A), V(0, 0, 45));
            Ball(h, V(.72f * s, .95f, 1.6f), V(1, .8f, .9f), C(0x5FA04A));
            for (int k = 0; k < 4; k++) Mark(t, V(2.35f * s, 1 - k * .1f, 2.3f - k * 1.2f), V(2.25f * s, -.7f, 2 - k * 1.2f), V(0, 0, .16f), 5, .18f, glow);
            for (int k = 0; k < 4; k++) Box(t, V((1.4f + k * .28f) * s, 1.5f - k * .4f, 2.8f), V(.22f, 1.5f, .5f), C(0x4FA84A), V(20, 0, (28 + k * 16) * s)); // reed ruff
        }
        for (int i = 0; i < 5; i++) // water lilies
        {
            var p = V(i % 2 == 0 ? .9f : -.9f, 1.85f, 1.8f - i * 1.1f);
            Ball(t, p, V(1.3f, .14f, 1.3f), C(0x2F9E57));
            Flower(t, p + V(0, .15f, 0), 2, i % 2 == 0 ? C(0xFF86C8) : C(0xFFF0FA));
        }
        for (int i = -2; i <= 2; i++) Box(h, V(i * .42f, 1.4f - Mathf.Abs(i) * .08f, .7f), V(.36f, .75f - Mathf.Abs(i) * .1f, .3f), Gold, V(-8, 0, -i * 10));
        Ball(h, V(0, 1.4f, .92f), V(.36f, .42f, .2f), C(0xFF4F9A), default, .9f);
    }

    static void Yeti(Transform t, Transform h, Color glow, System.Random rnd)
    {
        for (int i = 0; i < 17; i++) // crystal ridge
        {
            float x = (i % 3 - 1) * .95f;
            Crystal(t, V(x, 1.6f - Mathf.Abs(x) * .35f, 2.4f - i * .31f), i % 3 == 1 ? 2 : 1.2f, V(-18 + i % 4 * 6, i * 40, -x * 32), i % 2 == 0 ? glow : C(0x8FB8FF));
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 p = V(1.2f * s, .95f, .5f); // curled ice horns
            for (int k = 0; k < 7; k++)
            {
                var q = Quaternion.Euler(-10, 0, (-80 + k * 32) * s);
                var step = q * Vector3.up * (.62f - k * .05f);
                Box(h, p + step / 2, V(.62f - k * .07f, .72f - k * .05f, .62f - k * .07f), k % 2 == 0 ? C(0x3F6FA5) : C(0x5C93C9), q.eulerAngles);
                p += step;
            }
            Ball(h, p, V(.22f, .22f, .22f), glow, default, 1);
            for (int k = 0; k < 3; k++) Mark(t, V(2.45f * s, 1 - k * .5f, 2.4f), V(2.35f * s, .8f - k * .55f, .7f), V(0, .16f, 0), 5, .16f, glow);
            for (int k = 0; k < 5; k++) Box(h, V((.3f + k * .25f) * s, -1.35f + k * .1f, 1.7f - k * .1f), V(.24f, .95f - k * .08f, .24f), C(0xD9F3FF), V(0, 0, 5 * s), .3f); // icicle beard
        }
        for (int i = 0; i < 9; i++) { float w = Mathf.PI * (1 + i / 8f); Ball(t, V(Mathf.Cos(w) * 1.85f, .3f + Mathf.Sin(w) * 1.6f, 3), V(.55f, .55f, .55f), i % 2 == 0 ? Gold : C(0x4F86C6)); } // bead necklace
        Crystal(t, V(0, -1.9f, 3.25f), 1.1f, V(180, 0, 0), glow);
    }

    static void Dragon(Transform t, Transform h, Color glow, System.Random rnd)
    {
        Color bone = C(0x5A2A30), skin = C(0xB5342C), skin2 = C(0xE05A2A);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 elbow = V(3.4f * s, 3.6f, .2f), shoulder = V(1.5f * s, 1.3f, .8f); // wings: arm bone, five fingers, membrane strips
            Box(t, (elbow + shoulder) / 2, V(.5f, .5f, (elbow - shoulder).magnitude + .3f), bone, Quaternion.LookRotation(elbow - shoulder).eulerAngles);
            Crystal(t, elbow, 1, V(0, 0, -20 * s), glow);
            Vector3 last = Vector3.zero;
            for (int f = 0; f < 5; f++)
            {
                var tip = V((8.2f - f * 1.35f) * s, 4.6f - f * .85f, -.6f - f * 1.15f);
                Box(t, (elbow + tip) / 2, V(.26f, .26f, (tip - elbow).magnitude), bone, Quaternion.LookRotation(tip - elbow).eulerAngles);
                Box(t, tip, V(.2f, .2f, .7f), Ivory, Quaternion.LookRotation(tip - elbow).eulerAngles);
                if (f > 0) for (int k = 1; k <= 6; k++)
                {
                    Vector3 p0 = Vector3.Lerp(elbow, last, k / 6.5f), p1 = Vector3.Lerp(elbow, tip, k / 6.5f), d = p1 - p0;
                    if (d.sqrMagnitude > .01f) Box(t, (p0 + p1) / 2, V(1, .1f, d.magnitude + .1f), Color.Lerp(skin, skin2, k / 6f), Quaternion.LookRotation(d, Vector3.Cross(d, tip - elbow) * s).eulerAngles, k == 6 ? .5f : .12f);
                }
                last = tip;
            }
            for (int k = 0; k < 2; k++) // double horns
            {
                Vector3 p = V((.7f + k * .5f) * s, 1.1f - k * .35f, .2f);
                for (int n = 0; n < 5; n++)
                {
                    var q = Quaternion.Euler(-62 + n * 13, 0, -(14 + k * 22) * s);
                    var step = q * Vector3.up * (.68f - k * .14f);
                    Box(h, p + step / 2, V(.52f - n * .09f, .8f - k * .15f, .52f - n * .09f), n == 4 ? glow : Color.Lerp(C(0x2A1A20), Ivory, n / 5f), q.eulerAngles, n == 4 ? 1 : 0);
                    p += step;
                }
            }
            for (int k = 0; k < 5; k++) Mark(t, V(2.3f * s, 1.2f, 2.6f - k * 1.1f), V(2.25f * s, -.9f, 2.2f - k * 1.1f), V(0, 0, .22f), 6, .2f, k % 2 == 0 ? glow : C(0xFFC933));
            Mark(h, V(.95f * s, .2f, 1.7f), V(.75f * s, -.25f, 3.3f), V(0, .1f, 0), 5, .13f, glow);
        }
        for (int i = 0; i < 9; i++) Crystal(t, V(0, 1.75f, 2.6f - i * .68f), 1.5f - Mathf.Abs(i - 3) * .12f, V(-28, 0, 0), i % 2 == 0 ? glow : C(0xFFC933)); // fire spines
        for (int i = 0; i < 6; i++) Box(t, V(0, -.9f + i * .36f, 3.05f - Mathf.Abs(i - 2.5f) * .12f), V(1.9f - Mathf.Abs(i - 2) * .2f, .3f, .35f), i % 2 == 0 ? C(0xFFB347) : C(0xFF8A2B), V(-8, 0, 0), .5f); // molten chest plates
    }

    // Blends a monster between lying asleep (0) and standing (1).
    public static void Pose(Rig r, float k)
    {
        r.awake = k;
        r.open.SetActive(k > .1f);
        r.closed.SetActive(k <= .1f);
        float breathe = (1 - k) * Mathf.Sin(Time.time * 1.8f) * .1f;
        r.body.localPosition = V(0, Mathf.Lerp(1.45f, 3.1f, k) + breathe, 0);
        r.head.localPosition = V(0, Mathf.Lerp(-.25f, .5f, k) - breathe, 3.2f);
        for (int i = 0; i < r.aura.Length; i++)
        {
            r.aura[i].localRotation = Quaternion.Euler(0, Time.time * (i == 0 ? 22 : -15) * (1 + k), 0);
            r.aura[i].localPosition = V(0, Mathf.Sin(Time.time * 1.3f + i * 2) * .3f, 0);
        }
        for (int i = 0; i < r.legs.Length; i++)
            r.legs[i].localRotation = Quaternion.Euler(Mathf.Lerp(i < 2 ? -82 : 60, Mathf.Sin(Time.time * 11 + (i % 3 == 0 ? 0 : Mathf.PI)) * 32, k), Mathf.Lerp(i % 2 == 0 ? -22 : 22, 0, k), 0);
    }

    // ---------- scenery ----------
    public static void Nest(Transform w, Vector3 p)
    {
        Ball(w, p + V(0, .05f, 0), V(3, .5f, 3), C(0xB9813F));
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8;
            Box(w, p + V(Mathf.Cos(a) * 1.4f, .25f + i % 2 * .18f, Mathf.Sin(a) * 1.4f), V(.3f, .3f, .95f), i % 3 == 0 ? C(0xE8BE62) : C(0xC98F45), V(i % 2 * 14 - 7, -a * 57.3f, i % 3 * 8));
        }
    }

    public static void Zone(Transform w, int b, float z, float len, float halfW)
    {
        var rnd = new System.Random(b * 31 + 7 + (int)z);
        float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
        Strip(w, V(0, 0, z), V(halfW * 2 + 60, 1, len), Ground[b], 0, 1);
        Strip(w, V(0, .03f, z), V(13, 1, len), Color.Lerp(Ground[b], C(b == 3 || b > 9 ? 0x9DB4CC : 0xF2D79A), .6f), 0, 1); // the road shows the bends
        for (int s = -1; s <= 1; s += 2)
        {
            for (int i = 0; i * 7.4f < len - 5; i++) Ruin(w, b, V(s * (halfW + 8.5f + i % 2 * 1.5f), 0, z + 4 + i * 7.4f), s, 2 + (i * 5 + b + (s + 1)) % 4, rnd);
            for (int i = 0; i * 3.6f < len - 3; i++) Bush(w, b, V(s * (halfW + 1.4f + R(0, 2.2f)), 0, z + 2 + i * 3.6f), R(.7f, 1.25f), rnd);
            for (int i = 0; i * 7.5f < len - 4; i++) Tree(w, b, V(s * (halfW + R(1.8f, 3.5f)), 0, z + 3 + i * 7.5f + R(0, 2)), R(.85f, 1.25f), rnd);
        }
        for (int i = 0; i < len * 2.2f; i++) // blocky grass, thicker near the edges
        {
            float x = R(-1, 1); x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), .55f) * (halfW + 3);
            var p = V(x, 0, z + R(1, len - 1));
            var tint = b == 4 ? Stone[4] : b > 6 ? Color.Lerp(Ground[b], Moss[b], .6f) : b == 3 ? C(0xBFE6F8) : Moss[b];
            float s = R(.8f, 1.6f);
            for (int k = 0; k < 5; k++) Box(w, p + V((k - 2) * .2f, .28f - Mathf.Abs(k - 2) * .05f, k % 2 * .22f) * s, V(.18f, .75f - Mathf.Abs(k - 2) * .16f, .18f) * s, Shade(tint, .82f + k % 3 * .16f), V(k % 2 * 12 - 6, i * 40, (2 - k) * 9));
            if (i % 5 == 0 && Green(b)) Flower(w, p + V(.6f, .25f, 0), 1.5f, C(i % 10 == 0 ? 0xFF7FA8 : i % 15 == 0 ? 0xFFFFFF : 0xFFE45C));
        }
    }

    // Brick tower with broken top, ledges, hanging vines and a glowing carved stone.
    static void Ruin(Transform w, int b, Vector3 p, int side, int floors, System.Random rnd)
    {
        float R(float x, float y) => x + (float)rnd.NextDouble() * (y - x);
        Box(w, p + V(side * .6f, floors * 1.1f, 0), V(3.6f, floors * 2.2f, 6.6f), Shade(Stone[b], .62f)); // dark core shows as mortar
        for (int y = 0; y < floors * 2; y++)
            for (int k = 0; k < 5; k++)
            {
                if (y == floors * 2 - 1 && rnd.Next(3) == 0) continue; // broken top
                float z = (k - 2) * 1.42f + (y % 2 == 0 ? .3f : -.3f);
                Box(w, p + V(-side * (1.25f + R(0, .16f)), .55f + y * 1.1f, z), V(.7f, 1, 1.32f), Shade(Stone[b], R(.82f, 1.18f)), V(R(-2, 2), R(-3, 3), 0));
                if (k == 0) for (int x = 0; x < 2; x++) Box(w, p + V(side * (x * 1.5f - .3f), .55f + y * 1.1f, -3.3f), V(1.4f, 1, .5f), Shade(Stone[b], R(.82f, 1.15f)));
            }
        float top = floors * 2.2f;
        for (int k = 0; k < 6; k++) Box(w, p + V(R(-1.4f, 1.2f), top + .12f, (k - 2.5f) * 1.15f), V(R(1.6f, 2.8f), R(.3f, .6f), 1.5f), Shade(Moss[b], R(.85f, 1.12f)), V(0, R(-20, 20), 0), b == 4 ? .8f : 0);
        for (int k = 0; k < 5; k++) // vines (icicles, lava drips) hang in links with leaves
        {
            float z = R(-3, 3), x = -side * 1.75f; int n = rnd.Next(2, 3 + floors);
            for (int q = 0; q < n; q++)
            {
                Box(w, p + V(x, top - .3f - q * .62f, z + (q % 2 - .5f) * .14f), V(.14f, .7f, .16f), Shade(Moss[b], .72f), V(0, 0, q % 2 * 8 - 4), b == 4 ? .9f : 0);
                if (Green(b)) for (int l = -1; l <= 1; l += 2) Box(w, p + V(x - side * .08f, top - .4f - q * .62f, z + l * .22f), V(.08f, .26f, .32f), Shade(Moss[b], R(.85f, 1.2f)), V(l * 35, 0, 0));
            }
        }
        if (floors > 2) // carved rune
        {
            float y = top * .55f; Color glow = C(GlowCol[b]);
            Box(w, p + V(-side * 1.72f, y, 0), V(.3f, 1.9f, 1.9f), Shade(Stone[b], 1.25f));
            Box(w, p + V(-side * 1.88f, y, 0), V(.12f, .9f, .9f), glow, V(45, 0, 0), .9f);
            Box(w, p + V(-side * 1.93f, y, 0), V(.12f, .4f, .4f), Shade(Stone[b], .7f), V(45, 0, 0));
        }
        for (int k = 0; k < 3; k++) Box(w, p + V(-side * R(2.2f, 3.4f), .3f, R(-3, 3)), V(R(.6f, 1.2f), R(.4f, .8f), R(.6f, 1.2f)), Shade(Stone[b], R(.8f, 1.1f)), V(R(-15, 15), R(0, 90), R(-15, 15))); // rubble
    }

    // Broad-leaved plant (ice shards in the snow, ember rocks at the volcano).
    static void Bush(Transform w, int b, Vector3 p, float s, System.Random rnd)
    {
        int turn = rnd.Next(60);
        if (!Green(b) && b > 4) { for (int i = 0; i < 4; i++) Crystal(w, p + V(i % 2 * .5f, 0, i * .3f) * s, (1.7f - i * .3f) * s, V(i * 12 - 18, i * 40, 16 - i * 11), i % 2 == 0 ? C(GlowCol[b]) : Moss[b]); return; }
        if (b == 3) { for (int i = 0; i < 4; i++) Crystal(w, p + V(i % 2 * .5f, 0, i * .3f) * s, (1.8f - i * .3f) * s, V(i * 12 - 18, i * 40, 16 - i * 11), C(i % 2 == 0 ? 0x9FE6FF : 0xBFD4FF)); return; }
        if (b == 4) { for (int i = 0; i < 3; i++) Box(w, p + V(i * .6f - .6f, .4f, i % 2 * .5f) * s, V(1, .9f, 1) * s, Shade(Stone[4], .8f + i * .2f), V(i * 20, i * 35, 10)); Box(w, p + V(0, .75f, .2f) * s, V(.7f, .25f, .7f) * s, Moss[4], V(8, 30, 0), 1); return; }
        for (int i = 0; i < 9; i++)
        {
            var q = Quaternion.Euler(0, turn + i * 40, 0);
            Vector3 at = p + V(0, .1f, 0);
            for (int k = 0; k < 4; k++)
            {
                var step = q * Quaternion.Euler(-68 + k * 30, 0, 0) * Vector3.forward * .55f * s;
                Box(w, at + step / 2, V((k == 3 ? .24f : .42f + (k == 1 ? .1f : 0)) * s, .08f, .66f * s), Shade(Moss[b], (i % 2 == 0 ? .8f : 1) + k * .09f), Quaternion.LookRotation(step).eulerAngles);
                at += step;
            }
        }
        if (rnd.Next(3) == 0) Flower(w, p + V(0, .95f * s, 0), 2.2f * s, C(rnd.Next(2) == 0 ? 0xFF6FA5 : 0xFFFFFF));
    }

    // Puffy clouds and far mesas that travel with the camera.
    public static Transform Sky()
    {
        var w = new GameObject("Sky").transform;
        for (int i = 0; i < 11; i++)
        {
            var p = V((i - 5) * 17 + i % 3 * 4, 17 + i * 7 % 5 * 3.2f, 88 + i % 2 * 6);
            for (int k = 0; k < 6; k++) Box(w, p + V((k - 2.5f) * 2.3f, Mathf.Sin(k * 1.25f) * 1.3f, k % 2), V(4.2f, 2.2f + k % 3 * .7f, 2.4f), k % 2 == 0 ? Color.white : C(0xF1F8FF), default, 1);
        }
        for (int s = 1; s < 4; s++) // the view can turn, so clouds stand on every side
            for (int i = 0; i < 66; i++) { var c = Object.Instantiate(w.GetChild(i), w); c.SetPositionAndRotation(Quaternion.Euler(0, s * 90, 0) * c.position, Quaternion.Euler(0, s * 90, 0)); }
        JoinAll(w, "sky");
        foreach (var r in w.GetComponentsInChildren<MeshRenderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sharedMaterial = new Material(r.sharedMaterial);
            r.sharedMaterial.SetFloat("_Fog", 0);
        }
        return w;
    }

    public static void Tree(Transform w, int b, Vector3 p, float s, System.Random rnd)
    {
        var t = Joint(w, p);
        t.localRotation = Quaternion.Euler(0, rnd.Next(360), 0);
        Color bark = C(0x9A6A3F);
        if (b > 4 && b != 6) FarTree(t, b, rnd);
        else if (b == 0 || b == 6) // palm
        {
            for (int i = 0; i < 6; i++) Box(t, V(i * i * .035f, .5f + i * .9f, 0), V(.75f - i * .05f, 1, .75f - i * .05f), Shade(bark, i % 2 == 0 ? 1 : 1.15f), V(0, 0, -i * 3));
            for (int i = 0; i < 8; i++)
            {
                var leaf = Joint(t, V(.9f, 5.5f, 0)); leaf.localRotation = Quaternion.Euler(0, i * 45, 0);
                for (int k = 0; k < 3; k++) Box(leaf, V(0, .15f - k * k * .28f, .7f + k * 1), V(.9f - k * .2f, .16f, 1.25f), C(i % 2 == 0 ? 0x3FA83A : 0x5CC044), V(5 + k * 20, 0, 0));
            }
            Ball(t, V(.6f, 5.1f, .3f), V(.5f, .5f, .5f), C(0x7A4A25));
        }
        else if (b == 1) // giant mushroom
        {
            Box(t, V(0, 1.6f, 0), V(.9f, 3.4f, .9f), C(0xFFF0D8));
            Ball(t, V(0, 3.5f, 0), V(4.2f, 2.2f, 4.2f), rnd.Next(2) == 0 ? C(0xE8504A) : C(0x9B62E0));
            for (int i = 0; i < 6; i++) Ball(t, V(Mathf.Cos(i) * 1.3f, 4.2f, Mathf.Sin(i) * 1.3f), V(.6f, .3f, .6f), Color.white);
        }
        else if (b == 2)
        {
            Box(t, V(0, 2, 0), V(.8f, 4.2f, .8f), C(0x6B4F3A));
            for (int i = 0; i < 7; i++) { Box(t, V(Mathf.Cos(i * .9f) * 1.2f, 4.2f + i % 2 * .6f, Mathf.Sin(i * .9f) * 1.2f), V(1.9f, 1.2f, 1.9f), C(i % 2 == 0 ? 0x5F7A35 : 0x748F3F), V(0, i * 50, 0)); Box(t, V(Mathf.Cos(i * .9f) * 1.8f, 3, Mathf.Sin(i * .9f) * 1.8f), V(.15f, 1.8f, .15f), C(0x8DA84A)); }
        }
        else if (b == 3) // snowy pine
        {
            Box(t, V(0, .6f, 0), V(.7f, 1.4f, .7f), bark);
            for (int i = 0; i < 4; i++) { Box(t, V(0, 1.5f + i * 1.1f, 0), V(3.4f - i * .75f, .9f, 3.4f - i * .75f), C(0x3F8F86), V(0, i * 22, 0)); Box(t, V(0, 1.95f + i * 1.1f, 0), V(3.1f - i * .75f, .3f, 3.1f - i * .75f), Color.white, V(0, i * 22, 0)); }
        }
        else // lava rock
        {
            Box(t, V(0, 1, 0), V(2.6f, 2.4f, 2.4f), Stone[4], V(0, 0, 6));
            Box(t, V(.3f, 2.6f, 0), V(1.7f, 1.6f, 1.6f), Shade(Stone[4], 1.2f), V(0, 30, -8));
            Box(t, V(.3f, 3.45f, 0), V(1.1f, .25f, 1.1f), Moss[4], V(0, 30, -8), 1);
            Box(t, V(-.6f, 1.2f, 1.2f), V(.25f, 1.6f, .15f), Moss[4], V(0, 0, 20), 1);
        }
        t.localScale = Vector3.one * s;
    }

    public static void Home(Transform w)
    {
        Box(w, V(0, -1, -40), V(128, 2, 80), C(0xF6DFA4), default, 0, 1);
        Box(w, V(0, -.02f, -.4f), V(72, .2f, .8f), Color.white);
        for (int s = -1; s <= 1; s += 2)
        {
            for (int i = 0; i < 24; i++) { Box(w, V(s * 36, .8f, -2 - i * 2.4f), V(.5f, 1.8f, .5f), C(0xB97B45)); Box(w, V(s * 36, 1, -3.2f - i * 2.4f), V(.25f, .3f, 2.2f), C(0xD79A5C)); }
            for (int i = 0; i < 9; i++) Tree(w, 0, V(s * (39 + i % 2 * 3), 0, -3 - i * 6), 1.1f, new System.Random(i));
            Box(w, V(s * 34.5f, 2.5f, -.4f), V(1.1f, 5, 1.1f), C(0xF7F1E6)); // start arch posts
            Ball(w, V(s * 34.5f, 5.5f, -.4f), V(1.8f, 1.8f, 1.8f), C(0xFFB338));
        }
    }

    public static void Treadmill(Transform w, Vector3 p)
    {
        Box(w, p + V(0, .2f, 0), V(3.2f, .4f, 4.6f), C(0x3E8BF0));
        Box(w, p + V(0, .38f, 0), V(2.3f, .15f, 4.2f), C(0x2F3345));
        for (int i = 0; i < 6; i++) Box(w, p + V(0, .45f, -1.75f + i * .7f), V(2.2f, .05f, .12f), C(0x565D78));
        for (int s = -1; s <= 1; s += 2)
        {
            Box(w, p + V(1.4f * s, 1.3f, 2), V(.25f, 2.2f, .25f), Color.white);
            Box(w, p + V(1.4f * s, 1.5f, 1.2f), V(.22f, .22f, 1.8f), C(0xFFB338));
        }
        Box(w, p + V(0, 2.45f, 2), V(3.1f, .9f, .35f), C(0xFFB338));
        Box(w, p + V(0, 2.45f, 1.8f), V(2.6f, .6f, .1f), C(0x35C24F), default, .8f);
    }

    public static GameObject Gate(Transform w, float z, float halfW)
    {
        var g = Joint(w, V(0, 0, z));
        for (int i = 0; i <= halfW; i++) Box(g, V((i - halfW / 2) * 2, 1.4f + i % 3 * .15f, 0), V(1.8f, 2.9f, .5f), C(i % 2 == 0 ? 0xB97B45 : 0xA56A38), V(0, 0, i % 3 - 1));
        Box(g, V(0, 2, -.35f), V(halfW * 2 + 1, .4f, .3f), C(0x7E4F2B));
        Box(g, V(0, .8f, -.35f), V(halfW * 2 + 1, .4f, .3f), C(0x7E4F2B));
        JoinRig(g, "gate");
        return g.gameObject;
    }
}
