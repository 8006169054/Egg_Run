using System.Collections.Generic;
using UnityEngine;

// Regions and their obstacles, the weather, and the giant egg mission.
public partial class Game
{
    class Raft { public Transform t; public int b; public float x, z, phase, moved; }
    class Spot { public Transform warn, hit; public Vector3 pos; public float t; public int style; }

    // Obstacles sit between BandA and BandB, counted from Shift units into the region.
    const float Shift = 22;
    static readonly float[] BandA = { 0, 0, 12, 8, 17, 17, 8, 0, 9, 14, 2, 13 }, BandB = { 0, 0, 25, 27, 20.5f, 22, 27, 0, 27, 22, 34, 25 };
    static readonly Vector3[] Hides = { new Vector3(-9, 0, 34), new Vector3(9, 0, 46), new Vector3(-24, 0, 50), new Vector3(23, 0, 30) }; // from the start of the forest
    static readonly Vector3 LeafFlag = new Vector3(-31, 0, 114);
    static readonly Vector2[] Doors = { new Vector2(-17.9f, 9), new Vector2(16.3f, 23) }; // x, z in the castle
    static readonly Color[] SkyOf = { C(0x8FD3F5), C(0x8AD0E0), C(0xA9C9A0), C(0xBFE2F7), C(0xE0A07A), C(0xFFD0E8), C(0xCFE0A0), C(0x4A3F73), C(0x4FA6CF), C(0x2A2458), C(0xB6EAF0), C(0xA9DBFF) };
    static readonly float[] DimOf = { 0, .05f, .05f, 0, .08f, 0, 0, .4f, .12f, .15f, 0, 0 };

    readonly List<Raft> rafts = new List<Raft>();
    readonly List<Spot> spots = new List<Spot>();
    readonly GameObject[] doors = new GameObject[2];
    readonly bool[] doorOpen = new bool[2];
    readonly List<Vector3> trunks = new List<Vector3>(); // trees inside the field, solid for the player
    Transform peel, torch, swirl;
    float spotTimer, dim;
    Color skyColor = C(0x8FD3F5);
    int hinted = -1;

    static readonly string[] Hint = { "", "풀숲에 숨으면 곰 아저씨가 못 찾아요. 발자국도 따라가 봐요!", "움직이는 징검다리를 밟으면 빨라요", "얼음은 미끄러워요. 미리 방향을 돌려요!", "빨간 원이 보이면 피해요. 용암은 점프!",
        "젤리 발판을 밟으면 높이 뛰어요", "발자국 그림자 밖으로!", "벽 가까이 가서 숨은 문을 찾아요", "왼쪽 물살은 앞으로, 오른쪽 물살은 집으로!", "우주에서는 높이 뛰어요. 분화구를 넘어요!", "소용돌이 반대쪽으로 달려요!", "움직이는 구름을 갈아타요. 점프도 좋아요!" };

    // ---------- building ----------
    void ShowZones()
    {
        float z = player.position.z;
        for (int b = 0; b < Rules.Regions; b++) // hide what the fog covers, build a region when it is first needed
        {
            float ahead = b * ZoneLen - z;
            bool near = ahead < 66 && ahead > -ZoneLen - 66;
            if (near && !zones[b]) BuildZone(b);
            if (!zones[b]) continue;
            zones[b].SetActive(near);
            if (!near) { guards[b].t.gameObject.SetActive(false); continue; }
            for (int i = 0; i < 2; i++) zones[b].transform.GetChild(i).gameObject.SetActive(ahead + i * 60 < 66 && ahead + i * 60 > -126);
            guards[b].t.gameObject.SetActive(guards[b].chasing || Mathf.Abs(ahead + GuardZ) < 74);
        }
        int here = z < 2 || heist > 0 ? -1 : Region(z);
        if (here > 0 && here != hinted) { hinted = here; Say(Hint[here]); }
    }

    void BuildZone(int b)
    {
        float z = b * ZoneLen;
        var w = new GameObject("Zone").transform;
        zones[b] = w.gameObject;
        for (int i = 0; i < 2; i++) // two halves, so the far one can be hidden
        {
            var half = new GameObject("Half").transform;
            half.SetParent(w);
            Art.Zone(half, b, z + i * 60, 60, HalfW);
            var rnd = new System.Random(b * 7 + i);
            if (i == 0) foreach (float x in new[] { -28f, -20, 20, 28 }) Grow(half, b, new Vector3(x, 0, z + 9 + rnd.Next(8)), rnd);
            else foreach (float x in new[] { -30f, -22, 22, 30 }) Grow(half, b, new Vector3(x, 0, z + 61 + rnd.Next(5)), rnd);
            Art.JoinAll(half, "zone" + b + "_" + i);
        }
        var mine = new List<Nest>();
        var nestRoot = new GameObject("Nests").transform;
        nestRoot.SetParent(w);
        foreach (var s in NestSpots)
        {
            var n = new Nest { biome = b, pos = new Vector3(s.x, 0, z + GuardZ + s.y) };
            Art.Nest(nestRoot, n.pos);
            mine.Add(n);
        }
        Art.JoinAll(nestRoot, "nests" + b);
        foreach (var n in mine) { nests.Add(n); FillNest(n); }
        guards[b] = MakeGuard(b, new Vector3(0, 0, z + GuardZ), 1.45f + Mathf.Min(b, 7) * .05f);
        Obstacles(b, z + Shift, w);
    }

    void Grow(Transform w, int b, Vector3 at, System.Random rnd)
    {
        Art.Tree(w, b, at, 1.2f, rnd);
        trunks.Add(at);
    }

    static Guard MakeGuard(int b, Vector3 at, float scale)
    {
        var rig = Art.Monster(b);
        rig.root.localScale = Vector3.one * scale;
        rig.root.SetPositionAndRotation(at, Quaternion.Euler(0, 180, 0));
        return new Guard { rig = rig, t = rig.root, home = at, scale = scale };
    }

    static Transform Put(GameObject g, Transform parent, Vector3 at, Vector3 scale)
    {
        g.transform.SetParent(parent);
        g.transform.position = at; g.transform.localScale = scale;
        return g.transform;
    }

    void Band(Transform w, float z, float a, float b, int color, float glow) =>
        Put(Art.Slab(C(color), glow), w, new Vector3(0, .04f, z + (a + b) / 2), new Vector3(HalfW * 2 + 1, .12f, b - a));

    void Obstacles(int b, float z, Transform w)
    {
        float a = BandA[b], e = BandB[b];
        switch (b)
        {
            case 1:
                foreach (var h in Hides) Put(Art.Hideout(), w, h + Vector3.forward * (z - Shift), Vector3.one * 1.25f);
                for (int i = 0; i < 20; i++) Put(Art.Prints(false), w, new Vector3(Mathf.Lerp(-10, LeafFlag.x, i / 10f) - (i % 2) * .7f, .02f, z + 16 + i * 3.9f), Vector3.one * .6f);
                Put(Art.Furniture(9, 2), w, LeafFlag + Vector3.forward * (z - Shift), Vector3.one * 1.2f);
                break;
            case 2: Band(w, z, a, e, 0x4F7F3A, .35f); Rafts(b, w, z, a, 3, 1); break;
            case 3: Band(w, z, a, e, 0xA8E4FF, .45f); break;
            case 4: Band(w, z, a, e, 0xFF5A1F, 1); break;
            case 5:
                Band(w, z, a, e, 0xFF5FA2, .5f);
                foreach (float x in new[] { -27f, -18, -9, 0, 9, 18, 27 }) { Put(Art.Pad(), w, new Vector3(x, 0, z + a - 3.5f), Vector3.one); Put(Art.Pad(), w, new Vector3(x, 0, z + e + 3.5f), Vector3.one); }
                break;
            case 7:
                for (int i = 0; i < 2; i++)
                {
                    Put(Art.Wall(HalfW, Doors[i].x), w, new Vector3(0, 0, z + Doors[i].y), Vector3.one);
                    doors[i] = Put(Art.Door(false), w, new Vector3(Doors[i].x, 0, z + Doors[i].y), Vector3.one).gameObject;
                }
                torch = Put(Art.Disc(C(0xFFF2A8), 1), w, Vector3.zero, new Vector3(2.4f, .3f, 2.4f));
                Art.SeeThrough(torch.gameObject);
                break;
            case 8:
                Put(Art.Slab(C(0x2F9BD8), .4f), w, new Vector3(-19, .04f, z + 18), new Vector3(31, .12f, e - a));
                Put(Art.Slab(C(0x39C5A9), .4f), w, new Vector3(19, .04f, z + 18), new Vector3(31, .12f, e - a));
                break;
            case 9: Band(w, z, a, e, 0x3A3560, .1f); for (int i = 0; i < 9; i++) Put(Art.Disc(C(0x241F45), 0), w, new Vector3((i - 4) * 7.5f, .1f, z + 18), new Vector3(3, 1, 3)); break;
            case 10:
                swirl = new GameObject("Whirl").transform;
                swirl.SetParent(w); swirl.position = new Vector3(0, .05f, z + 18);
                Put(Art.Disc(C(0x4FC3FF), .5f), swirl, swirl.position, new Vector3(9, 1, 9));
                for (int i = 0; i < 20; i++) { float r = 8.4f - i * .38f; Put(Art.Slab(Color.white, .8f), swirl, swirl.position + new Vector3(Mathf.Cos(i * .6f) * r, .09f, Mathf.Sin(i * .6f) * r), new Vector3(1.4f, .06f, .4f)).localRotation = Quaternion.Euler(0, 90 - i * 34, 0); }
                Put(Art.Disc(C(0x1B4F86), 0), swirl, swirl.position + Vector3.up * .1f, new Vector3(1.6f, 1, 1.6f));
                swirl.localScale = new Vector3(1.75f, 1, 1.75f);
                break;
            case 11: Band(w, z, a, e, 0x5FB4F5, .9f); Rafts(b, w, z, a - .4f, 3, 1.6f); break;
        }
    }

    void Rafts(int b, Transform w, float z, float a, int rows, float size)
    {
        for (int r = 0; r < rows; r++)
            for (int i = 0; i < 7; i++)
            {
                var f = new Raft { b = b, x = (i - 3) * 10.5f, z = z + a + 2.4f + r * 4.1f, phase = r * 1.9f };
                f.t = Put(Art.Stone2(b), w, new Vector3(f.x, .12f, f.z), Vector3.one * size);
                rafts.Add(f);
            }
    }

    // ---------- walking on it ----------
    float Gravity(Vector3 at) => heist == 0 && at.z > 0 && Region(at.z) == 9 ? 11 : 30;

    bool InBand(Vector3 at, out int b)
    {
        b = Region(at.z);
        float z = at.z - b * ZoneLen - Shift;
        return heist == 0 && at.z > 0 && z > BandA[b] && z < BandB[b];
    }

    // Guardians wade as slowly as the player does, so obstacles never decide a chase on their own.
    float GuardSlow(Vector3 at) => InBand(at, out int b) && (b == 2 || b == 5 || b == 9) ? .6f : 1;

    // Returns the push of the ground (rafts, currents, whirlpool) and changes speed and grip.
    Vector3 Ground(Vector3 at, float dt, ref float slow, ref float slip)
    {
        if (Frozen && at.z > 0) slip = 2;
        bool band = InBand(at, out int b);
        if (heist > 0 || at.z <= 0) return Vector3.zero;
        float z = at.z - b * ZoneLen - Shift;
        if (b == 5 && py <= .2f && (Mathf.Abs(z - 13.5f) < 1.7f || Mathf.Abs(z - 25.5f) < 1.7f) && Mathf.Abs(at.x - Mathf.Round(at.x / 9) * 9) < 1.7f && Mathf.Abs(at.x) < 29)
        {
            vy = 16; py = .21f;
            sound.PlayOneShot(sBoing);
        }
        if (!band || py > .3f) return Vector3.zero;
        switch (b)
        {
            case 2:
            case 11:
                foreach (var f in rafts) if (f.b == b && Dist(f.t.position, at) < (b == 11 ? 4.2f : 2.7f)) return Vector3.right * f.moved;
                if (b == 2) { slow = .6f; return Vector3.zero; }
                float back = carried >= 0 ? BandB[b] + 1 : BandA[b] - 1; // clouds carry a falling child back to the edge
                Trip("폭신! 구름이 받쳐 줬어요");
                hurtSafe = Mathf.Max(hurtSafe, .1f);
                Burst(at, Color.white, 10, 5);
                return new Vector3(0, 0, (b * ZoneLen + Shift + back - at.z) / dt);
            case 3: slip = 1.8f; break;
            case 4: Trip("앗 뜨거워! 용암은 점프로 넘어요"); slow = .8f; break;
            case 5: slow = .6f; break;
            case 8: return Mathf.Abs(at.x) < 3.5f ? Vector3.zero : new Vector3(0, 0, at.x < 0 ? 9 : -9);
            case 9: slow = .6f; break;
            case 10:
                Vector3 to = new Vector3(0, 0, b * ZoneLen + Shift + 18) - at;
                float d = to.magnitude;
                if (d > 15.7f) break;
                if (d < 2.6f) { Trip("빙글빙글~ 소용돌이에서 튕겨 나왔어요"); vy = 14; py = .31f; return Vector3.zero; }
                return to / d * 9 + new Vector3(-to.z, 0, to.x) / d * 7;
        }
        return Vector3.zero;
    }

    // The ghost castle: walls stop the child until a hidden door is found.
    Vector3 Walls(Vector3 from, Vector3 to)
    {
        if (heist > 0) return to;
        to = Fence(from, to);
        foreach (var t in trunks)
        {
            float d = Dist(to, t);
            if (d < 1.5f && d > .01f) to = t + Flat(to - t) * (1.5f / d);
        }
        if (floating > 0) return to;
        for (int i = 0; i < 2; i++)
        {
            float z = 7 * ZoneLen + Shift + Doors[i].y;
            if (doorOpen[i] && Mathf.Abs(to.x - Doors[i].x) < 2.1f) continue;
            if (from.z <= z && to.z > z - 1) to.z = Mathf.Min(to.z, z - 1);
            else if (from.z > z && to.z < z + 1) to.z = Mathf.Max(to.z, z + 1);
        }
        return to;
    }

    bool Hidden(int b, Guard g)
    {
        if (b != 1 || Dist(g.t.position, player.position) < 9) return false;
        foreach (var h in Hides)
            if (Dist(h + Vector3.forward * ZoneLen, player.position) < 2.6f) { Say("쉿! 풀숲에 숨어서 곰 아저씨가 돌아갔어요"); return true; }
        return false;
    }

    void UpdateField(float dt)
    {
        foreach (var f in rafts)
        {
            float x = f.x + Mathf.Sin(Time.time * .8f + f.phase) * 3.6f;
            f.moved = dt > 0 ? (x - f.t.position.x) / dt : 0;
            if (Mathf.Abs(f.moved) > 6) f.moved = 0; // just became visible again
            f.t.position = new Vector3(x, .12f, f.z);
        }
        if (swirl) swirl.Rotate(0, -90 * dt, 0);
        Vector3 me = player.position;
        int b = Region(me.z);
        float lz = me.z - b * ZoneLen - Shift;
        bool field = me.z > 0 && heist == 0 && caught < 0;

        if (field && b == 7)
        {
            torch.position = Flat(me) + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 3 + Vector3.up * .08f;
            for (int i = 0; i < 2; i++)
            {
                var at = new Vector3(Doors[i].x, 0, 7 * ZoneLen + Shift + Doors[i].y);
                if (doorOpen[i] || Dist(at, me) > 9) continue;
                doorOpen[i] = true;
                Destroy(doors[i]);
                Put(Art.Door(true), zones[7].transform, at, Vector3.one);
                Burst(at + Vector3.up * 2, C(0x9DFFEA), 14, 6);
                sound.PlayOneShot(sHatch);
                Say("숨은 문을 찾았다!");
            }
        }
        if (field && b == 1 && Dist(me, LeafFlag + Vector3.forward * ZoneLen) < 2.5f && !save.gifts.Contains(2))
        {
            save.gifts.Add(2); Persist();
            Burst(me + Vector3.up * 2, C(0x57B947), 14, 6);
            sound.PlayOneShot(sHatch);
            Say("비밀 길 발견! 기지용 나뭇잎 깃발을 받았어요");
        }
        if (field && b == 8 && lz > 9 && lz < 27 && Random.value < .4f)
        {
            float x = Random.Range(4f, 30f) * (Random.value < .5f ? -1 : 1);
            Bit(new Vector3(x, .3f, 8 * ZoneLen + Shift + Random.Range(10f, 26f)), Color.white, new Vector3(0, 0, x < 0 ? 9 : -9), .8f, .25f, true);
        }

        // warned strikes: flames, footsteps, tentacles
        bool erupt = Erupting && field;
        if ((spotTimer -= dt) <= 0 && field && (erupt || (b == 4 || b == 6 || b == 8) && lz > 6 && lz < 29))
        {
            spotTimer = .9f;
            Vector2 r = Random.insideUnitCircle * 5;
            Strike(new Vector3(Mathf.Clamp(me.x + r.x, -HalfW, HalfW), 0, me.z + r.y), erupt ? 4 : b);
        }
        for (int i = spots.Count - 1; i >= 0; i--)
        {
            var s = spots[i];
            float was = s.t;
            s.t += dt;
            if (s.t < 1.3f) { s.warn.localScale = new Vector3(1, 1, 1) * (.6f + s.t * 1.2f); continue; }
            if (was < 1.3f)
            {
                s.hit.gameObject.SetActive(true);
                if (Dist(player.position, s.pos) < 2.2f && py < 1.2f) Trip(s.style == 4 ? "앗 뜨거워!" : s.style == 6 ? "쿵! 발자국 그림자를 피해요" : "문어 다리에 톡!");
            }
            float k = s.t - 1.3f;
            s.hit.position = s.pos + Vector3.up * (s.style == 6 ? Mathf.Max(0, 6 - k * 40) + 1 : Mathf.Sin(Mathf.Clamp01(k / .7f) * Mathf.PI) * 2.5f - .5f);
            if (k < .7f) continue;
            Destroy(s.warn.gameObject); Destroy(s.hit.gameObject);
            spots.RemoveAt(i);
        }
        if (peel && Dist(peel.position, me) > 70) { Destroy(peel.gameObject); peel = null; }
    }

    void Strike(Vector3 at, int style)
    {
        var warn = Put(style == 6 ? Art.Prints(true) : Art.Disc(C(style == 4 ? 0xFF3B1F : 0x7A3FA0), .8f), null, at + Vector3.up * .12f, Vector3.one);
        var hit = Put(style == 6 ? Art.Slab(C(0x6B7F3A), 0) : Art.Bit(C(style == 4 ? 0xFF8A1F : 0xE56AA0), true), null, at, style == 6 ? new Vector3(3, 2, 4) : new Vector3(1.7f, 5, 1.7f));
        hit.gameObject.SetActive(false);
        spots.Add(new Spot { warn = warn, hit = hit, pos = at, style = style });
    }

    // ---------- weather ----------
    const float EventEvery = 300, EventLength = 60;
    static readonly string[] EventName = { "황금비", "무지개 축제", "보름달", "운석 충돌", "화산 폭발", "빙하기", "수호자 낮잠", "병아리 대탈출" };
    static readonly string[] EventHelp = { "별이 뜬 둥지에 황금 알이 있어요!", "별이 뜬 둥지에 무지개 알이 있어요!", "빛나는 발자국을 따라가요", "운석 자국에 우주 알이 있어요!", "빨간 원을 피해 달려요!", "온 땅이 꽁꽁! 미끄러지니 조심해요", "수호자가 깊이 잠들었어요!", "달아나는 병아리 세 마리를 잡아요!" };
    static readonly int[] EventTint = { 0xFFE08A, 0xFFC7EC, 0x2B3470, 0x5A3F7A, 0xD98060, 0xCDEBFF, 0xB9A8E8, 0xFFEFA0 };

    readonly List<Transform> props = new List<Transform>(); // event decorations
    readonly List<Transform> chicks = new List<Transform>();
    Nest gift;
    Transform giftStar;
    int ev = -1, evNext = -1, evBiome;
    float evLeft;

    bool Napping => ev == 6 && heist == 0;
    bool Erupting => ev == 4;
    bool Frozen => ev == 5 && heist == 0;

    void UpdateEvent(float dt)
    {
        if (ev < 0)
        {
            if (!save.metFirst || heist > 0 || caught >= 0) return;
            save.eventClock += dt;
            if (evNext < 0 && save.eventClock > EventEvery - 5) { evNext = Random.Range(0, EventName.Length); sound.PlayOneShot(sPick); }
            if (save.eventClock >= EventEvery) StartEvent(evNext < 0 ? 0 : evNext);
            return;
        }
        if (heist > 0) return;
        float was = evLeft;
        evLeft -= dt;
        LowerSky();
        if (ev == 6 && was > 5 && evLeft <= 5) Say("곧 깨어나요! 화살표를 따라 기지로 돌아가요");
        if (giftStar)
        {
            giftStar.position = gift.pos + Vector3.up * (4.5f + Mathf.Sin(Time.time * 3) * .4f);
            giftStar.Rotate(0, 120 * dt, 0);
            if (gift.egg < 0) ClearGift();
        }
        for (int i = chicks.Count - 1; i >= 0; i--)
        {
            var t = chicks[i];
            Vector3 d = Flat(t.position - player.position);
            float a = Time.time * 1.3f + i * 2;
            Vector3 v = (d.magnitude < 8 ? d.normalized * 6.5f : Vector3.zero) + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a * .7f)) * 2.5f;
            Vector3 p = Flat(t.position) + v * dt;
            p.x = Mathf.Clamp(p.x, -22, 22); p.z = Mathf.Clamp(p.z, evBiome * ZoneLen + 5, evBiome * ZoneLen + 56);
            t.SetPositionAndRotation(p + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 12 + i)) * .6f, Quaternion.LookRotation(v));
            if (Dist(p, player.position) > 1.6f) continue;
            Burst(p + Vector3.up, C(0xFFE14D), 10, 5);
            Destroy(t.gameObject); chicks.RemoveAt(i);
            sound.PlayOneShot(sPick);
            if (chicks.Count > 0) { Say($"잡았다! 병아리 {chicks.Count}마리 남았어요"); continue; }
            if (!save.gifts.Contains(1)) { save.gifts.Add(1); Say("모두 찾았다! 기지용 병아리상을 받았어요"); }
            else { double c = Mathf.Max(30, (float)Rules.TotalIncome(save) * 30); save.coins += c; Say($"모두 찾았다! {Num(c)} 코인을 받았어요"); }
            Persist();
            evLeft = Mathf.Min(evLeft, 3);
        }
        if (evLeft <= 0) EndEvent();
    }

    void StartEvent(int e)
    {
        ev = e; evNext = -1; evLeft = EventLength; save.eventClock = 0;
        evBiome = Mathf.Min(Region(player.position.z), save.biomes - 1);
        if (!zones[evBiome]) BuildZone(evBiome);
        sound.PlayOneShot(sHatch);
        float z = evBiome * ZoneLen;
        if (e < 4)
        {
            int kind = Rules.KindOf(evBiome, Rules.RollRarity(Random.value, evBiome));
            if (e == 2) kind = save.biomes > 7 ? 29 : save.biomes > 1 ? 6 : 1; // bat, owl or rabbit
            gift = new Nest { biome = evBiome, egg = kind, look = e == 0 ? 1 : e == 1 ? 3 : e == 3 ? 5 : -1, pos = new Vector3(Random.value < .5f ? -14 : 14, 0, z + 66) };
            var home = new GameObject("Gift").transform;
            if (e == 3) { Put(Art.Disc(C(0x2A2035), 0), home, gift.pos + Vector3.up * .1f, new Vector3(3, 1, 3)); for (int i = 0; i < 7; i++) Put(Art.Bit(C(0xE07BFF), false), home, gift.pos + new Vector3(Mathf.Cos(i * .9f) * 2.7f, .3f, Mathf.Sin(i * .9f) * 2.7f), Vector3.one * .7f); }
            else { Art.Nest(home, gift.pos); Art.JoinAll(home, "gift" + builds++); }
            props.Add(home);
            gift.eggGo = Art.Egg(kind, home, gift.pos + Vector3.up * .2f);
            giftStar = Art.Star(C(0xFFE45C)).transform;
            nests.Add(gift);
            if (e >= 2) for (int i = 0; i < 16; i++) props.Add(Put(Art.Prints(false), null, new Vector3(Mathf.Lerp(0, gift.pos.x, i / 15f) + (i % 2 - .5f), .1f, Mathf.Lerp(z + 3, gift.pos.z - 3, i / 15f)), Vector3.one * .7f));
        }
        if (e == 5) { props.Add(Art.Strip(null, new Vector3(0, .07f, 0), new Vector3(HalfW * 2 + 30, 1, save.biomes * ZoneLen), C(0xBFEFFF), .4f, 0).transform); }
        if (e < 2 || e == 5) { for (int i = 0; i < 6; i++) falls.Add(Art.Falling(e, HalfW + 4)); LowerSky(); }
        if (e == 6) foreach (var g in guards) if (g != null) g.chasing = false;
        if (e == 7) for (int i = 0; i < 3; i++) { var c = Art.Pet(0, 0, .8f); c.position = new Vector3((i - 1) * 8, 0, z + 16 + i * 3); chicks.Add(c); }
    }

    // The blocks stand in rows of the world around the player, two high, and sink; the lower one starts again on top.
    readonly List<Transform> falls = new List<Transform>();
    void LowerSky()
    {
        float down = Time.time * (ev == 5 ? 4 : 11) % Art.FallTop, row = Mathf.Floor(player.position.z / Art.FallLong);
        for (int i = 0; i < falls.Count; i++)
            falls[i].position = new Vector3(ev == 5 ? Mathf.Sin(Time.time * .8f) * .8f : 0, i / 3 * Art.FallTop - down, (row - 1 + i % 3) * Art.FallLong);
    }

    void ClearGift()
    {
        nests.Remove(gift);
        if (gift.eggGo) Destroy(gift.eggGo);
        Destroy(giftStar.gameObject);
        gift = null; giftStar = null;
    }

    void EndEvent()
    {
        if (gift != null) ClearGift();
        foreach (var p in props) if (p) Destroy(p.gameObject);
        foreach (var c in chicks) Destroy(c.gameObject);
        foreach (var f in falls) Destroy(f.gameObject);
        props.Clear(); chicks.Clear(); falls.Clear();
        ev = -1;
        if (caught < 0) Say("날씨가 다시 맑아졌어요");
    }

    void Mood(float k)
    {
        int b = Region(player.position.z);
        bool home = player.position.z < 0;
        Color c = home ? save.planetSky && Rules.Stage(save) == 6 ? C(0x3A2F7A) : SkyOf[0] : SkyOf[heist > 0 ? heistBiome : b];
        float d = home ? 0 : DimOf[heist > 0 ? heistBiome : b];
        if (ev >= 0 && heist == 0) { c = Color.Lerp(c, C(EventTint[ev]), .75f); if (ev == 2) d = Mathf.Max(d, .3f); }
        skyColor = Color.Lerp(skyColor, c, k);
        dim = Mathf.Lerp(dim, d, k);
        cam.backgroundColor = skyColor;
        Shader.SetGlobalVector("_SkyCol", skyColor);
        Shader.SetGlobalFloat("_Dim", dim);
    }

    // ---------- the giant egg ----------
    const float HeistRest = 180; // seconds before the footprints come back. ponytail: restarting the app skips it
    int heist, heistBiome; // 0 none, 1 sneaking in, 2 carrying
    float heistReady, waveTimer, waveR = -1;
    bool waveHinted;
    Guard giant;
    GameObject arena, giantEgg;
    Transform wave;
    Vector3 waveAt;

    void StartHeist()
    {
        panel = "";
        heistBiome = save.biomes - 1;
        heist = 1;
        arena = new GameObject("Arena");
        Art.Zone(arena.transform, heistBiome, ArenaZ, ArenaLen, HalfW);
        Art.JoinAll(arena.transform, "arena" + heistBiome);
        giant = MakeGuard(heistBiome, new Vector3(0, 0, ArenaZ + 62), 2.3f);
        wave = Art.Ring(C(0xFFE45C)).transform;
        wave.gameObject.SetActive(false);
        ResetHeist();
        Say("원이 오면 점프! 거대 알까지 가 봐요");
    }

    void ResetHeist()
    {
        panel = "";
        heist = 1; waveTimer = 3; waveR = -1;
        wave.gameObject.SetActive(false);
        if (giantEgg) Destroy(giantEgg);
        giantEgg = Art.Egg(heistBiome * 4 + 3, null, new Vector3(0, 0, ArenaZ + 45));
        giantEgg.transform.localScale = Vector3.one * 4;
        giant.t.SetPositionAndRotation(giant.home, Quaternion.Euler(0, 180, 0));
        giant.stop = giant.lured = 0;
        player.position = new Vector3(0, 0, ArenaZ + 4);
        yaw = 0; vel = Vector3.zero; py = vy = 0;
        Mood(1);
    }

    void LeaveHeist()
    {
        panel = "";
        heist = 0;
        Destroy(arena); Destroy(giant.t.gameObject); Destroy(wave.gameObject); if (giantEgg) Destroy(giantEgg);
        giant = null;
        player.position = new Vector3(0, 0, -5); yaw = 180; vel = Vector3.zero; py = vy = 0;
        Mood(1);
    }

    void UpdateHeist(float dt)
    {
        if (heist == 0) return;
        Animate(giant, dt, true);
        if (caught >= 0) return;
        Vector3 me = player.position;

        // a stomp every few seconds sends out a ring
        waveTimer -= dt;
        if (waveTimer < .8f && waveTimer > 0) giant.rig.legs[0].localRotation = Quaternion.Euler(-70, 0, 0);
        if (waveTimer <= 0)
        {
            waveTimer = 3.9f; waveR = 1; waveAt = Flat(giant.t.position); shake = .3f;
            sound.PlayOneShot(sRoar);
            if (!waveHinted) { waveHinted = true; Say("원이 오면 점프!"); }
        }
        if (waveR > 0)
        {
            float was = waveR, d = Dist(waveAt, me);
            waveR += 22 * dt;
            wave.gameObject.SetActive(waveR < 80);
            wave.position = waveAt + Vector3.up * .3f;
            wave.localScale = new Vector3(waveR, 3, waveR);
            if (d >= was && d < waveR && py < .5f) Trip("쿵! 다음에는 원이 올 때 점프해요");
        }

        if (heist == 1)
        {
            if (Dist(me, giantEgg.transform.position) > 3.5f) return;
            heist = 2; giant.wake = 1.2f;
            giantEgg.transform.SetParent(player);
            giantEgg.transform.localPosition = Vector3.up * 2.3f;
            giantEgg.transform.localScale = Vector3.one * 2.8f;
            Art.SeeThrough(giantEgg);
            carried = heistBiome * 4 + 3;
            carriedGo = giantEgg; giantEgg = null;
            sound.PlayOneShot(sPick);
            Say("거대 알이다! 출구까지 달려요!");
            return;
        }
        Chase(giant, PlayerSpeed * .7f, dt, 7);
        if (caught >= 0 || me.z > ArenaZ + 3) return;
        Drop();
        LeaveHeist();
        heistReady = Time.time + HeistRest;
        save.heistWins++; save.returns++;
        Settled(Rules.AddEgg(save, Rules.KindOf(heistBiome, Rules.RollRarity(Random.value, heistBiome)), 4));
        if (panel == "") Say($"작전 성공! 거대한 펫이 {Rules.TimeText(Rules.HatchSeconds(save.eggs[save.eggs.Count - 1].kind))} 뒤에 태어나요");
    }
}
