using UnityEngine;

// Friends, far regions, furniture, houses and effects.
public static partial class Art
{
    static bool Green(int b) => b < 3 || b == 6;

    // ---------- friends ----------
    // b beak, l long ears, p pointed ears, h horns, w wings, t tail, f fin, s stripes, r rocket, u flame, o floating, g antennae
    static readonly string[] Look = {
        "bw", "l", "l", "bwt", "pt", "pt", "bpw", "ht", "", "t", "ht", "hwt", "bw", "pt", "pt", "hwt", "t", "pt", "bwt", "hwt",
        "p", "l", "h", "hwt", "t", "ht", "bw", "htf", "o", "opw", "pts", "ohw", "ft", "tf", "og", "hwtf",
        "g", "lg", "pgt", "ftw", "l", "bw", "og", "hf", "h", "bw", "ptw", "hwt",
        "bwht", "wsg", "tr", "ptf", "hwtu", "bwu",
        "ptw", "ptw", "hftw", "fow", "bwtu", "hptw", "htgw", "howt", "fogw", "lgw", "gow", "hwtu",
        "", "s", "g", "f", "u", "pt", "t", "so", "gf", "gp", "pt", "bw" };
    static readonly int[] PetCol = {
        0xFFE14D, 0xE9DDD2, 0xFFFFFF, 0xFFB81F, 0xC67C40, 0xF27A30, 0x9C7650, 0x9BCB6B, 0x5CC24A, 0x4C9A73,
        0x9A63D1, 0x3F9F6F, 0x43557A, 0xE8F4FF, 0xC9D3E0, 0x6FD0F5, 0xE0703A, 0xFF4B2B, 0xFF8A1F, 0xD02C20,
        0xFF6FA8, 0xFFC1E0, 0xBFE3FF, 0xFFF0FA, 0x8CC152, 0xB08A4A, 0x9A7FD0, 0x6E8F3C, 0xF3F0FF, 0x6A5A9A, 0xF08A2C, 0x8FA0C8,
        0x4FB6F0, 0xFFB04A, 0xE58BE0, 0x2F7FD0, 0x7BE06A, 0xE6E2FF, 0xAEB9C8, 0x5B53B8, 0xFFFFFF, 0xBFEFE4, 0x8FD8F5, 0xFFD23B,
        0xF4FAFF, 0xFFE9A8, 0xA9E6D8, 0x7FB4FF,
        0x9CC94A, 0xD9D63A, 0x4FA97A, 0x7F9CC0, 0xFF9DB5, 0xFF6A2E,
        0xFFB347, 0x5FA8A0, 0x8A5BE0, 0x7FF0D8, 0xFF3D4F, 0xFFA8DC, 0x4FD0A0, 0x4B3F8F, 0xFFDDEB, 0x6A55F0, 0xA8F0FF, 0x4F86FF,
        0xFFB3C6, 0x9A7B5E, 0xC9A86A, 0xDDE9F2, 0x8A4B3A, 0x8A5A3C, 0xE8D9A0, 0xE8DFC8, 0xFF6A4A, 0xF2C48A, 0xA8E6FF, 0xFFD9E8 };
    static readonly int[] Rainbow = { 0xFF5A5A, 0xFFA63D, 0xFFE94D, 0x62D96B, 0x4FB4FF, 0xA66BFF };

    // look: 0 plain, 1 golden, 2 diamond, 3 rainbow, 4 giant, 5 cosmic
    public static Transform Pet(int kind, int look, float size)
    {
        var t = new GameObject(Rules.PetName[kind]).transform;
        Color c = C(PetCol[kind]);
        if (look == 1) c = Color.Lerp(c, C(0xFFC51E), .85f);
        if (look == 2) c = Color.Lerp(c, C(0xBDF3FF), .8f);
        if (look == 5) c = Color.Lerp(c, C(0x3A1F8C), .8f);
        Color accent = look == 5 ? C(0xFF7BEA) : look == 2 ? Color.white : C(0xFFA033), light = Color.Lerp(c, Color.white, .6f);
        float shine = look == 1 || look == 2 ? .25f : 0;
        int tier = Rules.Tier(kind);
        shine = Mathf.Max(shine, tier * .05f);
        bool doll = !Rules.Fused(kind);
        if (doll) MagicDoll(t, kind, look, c, light, shine);
        else FusionModel(t, kind, look, c, light, accent, shine);
        PetEffects(t, kind, look, tier, doll);
        JoinRig(t, "pet" + kind + "_" + look);
        t.localScale = Vector3.one * size * (look == 4 ? 1.7f : 1);
        return t;
    }

    static void FusionModel(Transform t, int kind, int look, Color c, Color light, Color accent, float shine)
    {
        string f = Look[kind];
        bool floats = f.Contains("o");
        Box(t, V(0, .5f, -.1f), V(.85f, .7f, .95f), c, default, shine);
        Ball(t, V(0, .48f, .25f), V(.6f, .55f, .3f), light);
        Box(t, V(0, 1.2f, .15f), V(1.15f, .95f, .95f), c, default, shine);
        Ball(t, V(0, 1, .56f), V(.6f, .4f, .25f), light);
        for (int s = -1; s <= 1; s += 2)
        {
            Eye(t, V(.3f * s, 1.25f, .62f), 1);
            Ball(t, V(.43f * s, 1.03f, .6f), V(.2f, .12f, .08f), C(0xFF9C97));
            if (floats) for (int k = 0; k < 2; k++) Ball(t, V(.24f * s, .1f - k * .12f, .25f - k * .5f), V(.36f, .4f, .4f), light);
            else for (int k = 0; k < 2; k++) Box(t, V(.25f * s, .12f, .25f - k * .6f), V(.28f, .26f, .35f), accent);
            if (f.Contains("l")) { Box(t, V(.28f * s, 2, .1f), V(.25f, .85f, .2f), c, V(0, 0, -8 * s)); Box(t, V(.28f * s, 2, .2f), V(.1f, .6f, .1f), C(0xFFB3C1), V(0, 0, -8 * s)); }
            if (f.Contains("p")) Box(t, V(.38f * s, 1.68f, .1f), V(.35f, .35f, .2f), c, V(0, 0, 45));
            if (f.Contains("h")) { Box(t, V(.33f * s, 1.8f, .05f), V(.17f, .4f, .17f), C(0xFFF0C8), V(0, 0, -18 * s)); Box(t, V(.42f * s, 2.05f, .05f), V(.12f, .3f, .15f), C(0xFFF0C8), V(0, 0, 12 * s)); }
            if (f.Contains("w")) { Box(t, V(.65f * s, .75f, -.15f), V(.6f, .14f, .55f), light, V(0, 0, 28 * s)); Box(t, V(.95f * s, .95f, -.25f), V(.4f, .14f, .35f), c, V(0, 0, 40 * s)); }
            if (f.Contains("g")) { Box(t, V(.25f * s, 1.9f, .15f), V(.07f, .55f, .07f), Dark, V(0, 0, -14 * s)); Ball(t, V(.33f * s, 2.2f, .15f), V(.22f, .22f, .22f), C(0xFFE45C), default, 1); }
            if (f.Contains("f")) Box(t, V(.5f * s, .5f, 0), V(.45f, .12f, .4f), light, V(0, 0, -25 * s));
        }
        if (f.Contains("b")) Box(t, V(0, 1.08f, .72f), V(.32f, .18f, .3f), accent); else Ball(t, V(0, 1.1f, .7f), V(.16f, .11f, .1f), Dark);
        if (f.Contains("t")) { Box(t, V(0, .65f, -.75f), V(.28f, .28f, .6f), c, V(25, 0, 0)); Box(t, V(0, .95f, -1.02f), V(.22f, .4f, .22f), light); }
        if (f.Contains("f")) Box(t, V(0, 1.85f, -.05f), V(.16f, .6f, .55f), light, V(-30, 0, 0));
        if (f.Contains("s")) for (int i = 0; i < 2; i++) Box(t, V(0, .5f, -.3f + i * .4f), V(.9f, .74f, .16f), Dark);
        if (f.Contains("r"))
        {
            Ball(t, V(0, .85f, -.25f), V(1.1f, .6f, 1.1f), C(0x2F7A52));
            for (int s = -1; s <= 1; s += 2) { Box(t, V(.62f * s, .75f, -.35f), V(.35f, .35f, .9f), Color.white); Box(t, V(.62f * s, .75f, .15f), V(.25f, .25f, .25f), C(0xE8483F)); Ball(t, V(.62f * s, .75f, -.95f), V(.3f, .3f, .55f), C(0xFFB02E), default, 1); }
        }
        if (f.Contains("u")) for (int i = 0; i < 4; i++) Box(t, V((i - 1.5f) * .22f, 1.9f + i % 2 * .15f, .05f), V(.2f, .5f, .2f), C(i % 2 == 0 ? 0xFF5A1F : 0xFFC933), V(0, 0, (1.5f - i) * 14), 1);
        if (kind == 52) { Box(t, V(0, 1.08f, .72f), V(.42f, .28f, .2f), C(0xFF7F9E)); }
        if (look == 4) for (int i = -1; i <= 1; i++) Box(t, V(i * .25f, 1.85f + (i == 0 ? .12f : 0), .3f), V(.18f, .6f, .18f), C(0xFFD93B), V(0, 0, -i * 15), .7f);
    }

    static void PetEffects(Transform t, int kind, int look, int tier, bool doll)
    {
        if (tier > 0) // every grade adds light: sparks, ground ring, gems, halo, rays
        {
            Color glow = C(TierCol[tier]);
            var orbit = Joint(t, Vector3.zero); orbit.gameObject.AddComponent<Spin>();
            for (int i = 0, n = 2 + tier * 2; i < n; i++) {
                float a = i * 6.283f / n;
                float y = doll ? .26f + i % 3 * .24f : .5f + i % 3 * .45f;
                Box(orbit, V(Mathf.Cos(a) * 1.15f, y, Mathf.Sin(a) * 1.15f), Vector3.one * (doll ? .096f : .1f + tier * .02f), i % 2 == 0 ? glow : Color.Lerp(glow, Color.white, .7f), V(45, i * 40, 45), 1);
            }
            if (tier > 1) for (int i = 0; i < 16; i++) Box(orbit, V(Mathf.Cos(i * .3927f) * 1.05f, .05f, Mathf.Sin(i * .3927f) * 1.05f), V(.3f, .05f, .1f), glow, V(0, 90 - i * 22.5f, 0), 1);
            if (tier > 2) for (int i = 0; i < 4; i++) Crystal(orbit, V(Mathf.Cos(i * 1.571f) * 1.2f, .1f, Mathf.Sin(i * 1.571f) * 1.2f), .6f, V(0, i * 90, 0), glow);
            if (tier > 3) for (int i = 0; i < 14; i++) {
                if(doll && i>=8) continue;
                var ray = V(Mathf.Cos(i * .449f) * 1.05f, 1.35f + Mathf.Sin(i * .449f) * 1.05f, -.5f);
                if(doll) Ball(t,ray,V(.079f,tier==5?.33f:.174f,.073f),i%2==0?glow:Color.white,V(0,0,i*25.7f-90),.55f);
                else Box(t,ray,V(.14f,.24f,.1f),glow,V(0,0,i*25.7f-90),1);
            }
            if (tier > 4)
            {
                Box(t, V(0, .55f, .44f), V(.2f, .2f, .12f), glow, V(0, 0, 45), 1);
                for (int i = 0; i < 6; i++) Box(orbit, V(Mathf.Cos(i * 1.047f) * 1.3f, doll ? .25f : .7f, Mathf.Sin(i * 1.047f) * 1.3f), V(.05f, doll ? .5f : 1.4f, .05f), C(Rainbow[i]), default, 1);
            }
        }
        if (look == 1) for (int i = 0; i < 7; i++) Box(t, V(Mathf.Cos(i * .9f) * 1.05f, .5f + i * .25f, Mathf.Sin(i * .9f) * .95f), V(.14f, .14f, .14f), C(0xFFF6B0), V(45, 45, 0), 1);
        if (look == 2) for (int i = 0; i < 6; i++) Crystal(t, V(Mathf.Cos(i * 1.05f) * .5f, .75f + i % 2 * .75f, -.35f + Mathf.Sin(i * 1.05f) * .2f), .55f, V(-25, i * 60, Mathf.Cos(i * 1.05f) * -45), C(0x8FE9FF));
        if (look == 3 && !doll) for (int i = 0; i < 6; i++) { Box(t, V((i - 2.5f) * .2f, 1.2f, .13f), V(.2f, 1, .96f), C(Rainbow[i])); Box(t, V((i - 2.5f) * .15f, .5f, -.12f), V(.15f, .74f, .96f), C(Rainbow[i])); }
        if (look == 5)
        {
            for (int i = 0; i < 18; i++) Box(t, V(Mathf.Cos(i * .35f) * 1.25f, .95f + Mathf.Sin(i * .35f) * .25f, Mathf.Sin(i * .35f) * 1.25f), V(.32f, .06f, .2f), C(0xFFD98A), V(0, -i * 20 + 90, 0), .8f);
            Ball(t, V(1.25f, 1, .3f), V(.38f, .38f, .38f), C(0x66F0FF), default, .7f);
            for (int i = 0; i < 9; i++) Ball(t, V(Mathf.Cos(i * 2.4f) * .5f, .4f + i * .15f, i % 2 == 0 ? .64f : -.5f), V(.07f, .07f, .05f), Color.white, default, 1);
        }
    }

    // ---------- guardians of the far regions ----------
    static void FarGuardian(int b, Transform t, Transform h, Color coat, Color glow, System.Random rnd)
    {
        for (int i = 0; i < 9; i++) // ridge
        {
            float z = 2.5f - i * .65f; var p = V(0, 1.75f, z);
            if (b == 5) { Ball(t, p, V(1.3f, 1.2f, 1.1f), C(Rainbow[i % 6]), default, .25f); for (int k = 0; k < 4; k++) Box(t, p + V(Mathf.Cos(k * 1.6f) * .55f, .3f, Mathf.Sin(k * 1.6f) * .4f), V(.1f, .3f, .1f), Color.white, V(k * 40, 0, k * 50)); }
            if (b == 6) for (int s = -1; s <= 1; s += 2) Box(t, p + V(.5f * s, .35f, 0), V(.22f, 1.5f - Mathf.Abs(i - 3) * .13f, 1), i % 2 == 0 ? glow : C(0xB5482A), V(45, 0, -16 * s));
            if (b == 7) Box(t, p + V(0, .1f, 0), V(3.4f - i * .1f, .2f, .75f), i % 2 == 0 ? C(0x6B2FA0) : C(0x8E45C9), V(8, 0, i % 2 * 6 - 3));
            if (b == 9) Box(t, p, V(1.2f, .5f, .5f), i % 2 == 0 ? C(0x3A3F66) : glow, default, i % 2 == 0 ? 0 : .8f);
            if (b == 11) for (int k = -1; k <= 1; k++) Ball(t, p + V(k * 1.2f, -.1f - Mathf.Abs(k) * .4f, 0), V(2, 1.6f, 1.6f), k == 0 ? Color.white : C(0xE6F2FF), default, .25f);
        }
        for (int i = 0; i < 7; i++) // crown
        {
            float x = (i - 3) * .4f;
            Color c = b == 5 ? C(Rainbow[i % 6]) : b == 8 ? C(0xFF7C6B) : b == 11 ? glow : Gold;
            Box(h, V(x, 1.5f - Mathf.Abs(x) * .15f, .6f), V(.34f, i % 2 == 0 ? .95f : .6f, .34f), c, V(-8, 0, -x * 18), b == 11 ? .7f : 0);
            if (i % 2 == 0) Ball(h, V(x, 2.05f - Mathf.Abs(x) * .15f, .55f), V(.24f, .24f, .24f), glow, default, 1);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            for (int k = 0; k < 4; k++) Mark(t, V(2.4f * s, 1.1f - k * .5f, 2.3f), V(2.3f * s, .8f - k * .5f, -1.6f), V(0, .16f, 0), 9, .17f, k % 2 == 0 ? glow : Color.Lerp(glow, Color.white, .4f));
            if (b == 5) for (int k = 0; k < 7; k++) Box(h, V((1.2f + Mathf.Sin(k * .5f) * .7f) * s, 1.1f + k * .28f, .3f), V(.36f, .34f, .36f), k % 2 == 0 ? Color.white : C(0xFF3D6E), V(0, 0, -k * 12 * s)); // candy canes
            if (b == 7) for (int k = 0; k < 6; k++) { Box(t, V((2.5f + k % 2 * .1f) * s, -.4f - k * .32f, 2.6f), V(.34f, .22f, .34f), C(0x9AA3B8), V(0, k * 90, 0)); Ball(h, V(1.7f * s, .3f + k * .2f, -.6f - k * .35f), V(.7f, .7f, .7f) * (1 - k * .12f), glow, default, .8f); }
            if (b == 8) for (int a = 0; a < 3; a++) // tentacles
            {
                Vector3 p = V(1.8f * s, -.6f, 1.8f - a * 1.7f);
                for (int k = 0; k < 9; k++)
                {
                    var q = Quaternion.Euler(0, (70 + a * 18 + Mathf.Sin(k * .7f + a) * 35) * s, 0) * Quaternion.Euler(k < 3 ? 25 : -8 * (k - 3), 0, 0);
                    var step = q * Vector3.forward * .62f;
                    Ball(t, p, V(1.15f, 1.15f, 1.15f) * (1 - k * .085f), k % 2 == 0 ? coat : Shade(coat, .85f));
                    Ball(t, p + V(0, .42f * (1 - k * .085f), 0), V(.4f, .2f, .4f) * (1 - k * .07f), glow, default, .7f);
                    p += step;
                }
            }
            if (b == 9) { for (int k = 0; k < 5; k++) Box(h, V((.6f + k * .14f) * s, 1.5f + k * .42f, .1f), V(.16f, .5f, .16f), C(0x2F9C86), V(0, 0, -18 * s)); Ball(h, V(1.35f * s, 3.75f, .1f), V(.7f, .7f, .7f), glow, default, 1); }
            if (b == 10) { Box(h, V(1.3f * s, 1.7f, .2f), V(.2f, 1.5f, .2f), C(0xB57A45), V(0, 0, -22 * s)); Ball(h, V(1.6f * s, 2.5f, .2f), V(.95f, .6f, .95f), C(0xE5483F)); } // plungers
            if (b == 11) Mark(h, V(1.4f * s, .9f, .8f), V(2.7f * s, 2.6f, .4f), V(.25f * s, 0, 0), 5, .26f, glow);
        }
        if (b == 9) { for (int i = 0; i < 16; i++) Box(t, V(Mathf.Cos(i * .393f) * 3, .3f, Mathf.Sin(i * .393f) * 3), V(1.3f, .3f, .7f), i % 2 == 0 ? C(0xB9C4D8) : glow, V(0, 90 - i * 22.5f, 0), i % 2 == 0 ? 0 : .7f); Ball(h, V(0, .95f, 1.95f), V(.6f, .6f, .3f), Color.white); Ball(h, V(0, .95f, 2.1f), V(.3f, .32f, .16f), glow, default, 1); }
        if (b == 10) // a giant toilet on its back
        {
            Box(t, V(0, 2.2f, -.6f), V(2.2f, 1.2f, 2.4f), Color.white);
            for (int i = 0; i < 16; i++) Box(t, V(Mathf.Cos(i * .393f) * 1.35f, 2.95f, -.6f + Mathf.Sin(i * .393f) * 1.35f), V(.65f, .4f, .6f), i % 2 == 0 ? Color.white : C(0xE3EDF5), V(0, 90 - i * 22.5f, 0));
            Ball(t, V(0, 2.9f, -.6f), V(2.3f, .3f, 2.3f), glow, default, .8f);
            Box(t, V(0, 3.4f, -2.3f), V(2.6f, 2.4f, .9f), Color.white); Box(t, V(0, 4.7f, -2.3f), V(2.8f, .3f, 1.1f), C(0xD6E4EE)); Ball(t, V(.8f, 3.9f, -1.8f), V(.4f, .4f, .3f), Gold);
        }
        if (b == 5) { Ball(h, V(0, 2.4f, .4f), V(1, 1, 1), C(0xFF2F55), default, .3f); Box(h, V(.1f, 3.05f, .4f), V(.1f, .6f, .1f), C(0x3F8F36), V(0, 0, -15)); }
    }

    // ---------- trees of the far regions ----------
    static void FarTree(Transform t, int b, System.Random rnd)
    {
        Color glow = C(GlowCol[b]); int pick = rnd.Next(6);
        if (b == 5) { Box(t, V(0, 1.8f, 0), V(.35f, 3.6f, .35f), Color.white); for (int i = 0; i < 4; i++) Ball(t, V(0, 4.3f, -.05f * i), V(2.8f - i * .7f, 2.8f - i * .7f, .7f + i * .12f), i % 2 == 0 ? C(Rainbow[pick]) : Color.white); }
        if (b == 7) { for (int i = 0; i < 5; i++) Box(t, V(Mathf.Sin(i) * .2f, .6f + i, 0), V(.8f - i * .1f, 1.15f, .8f - i * .1f), C(0x3A3048), V(0, i * 30, i % 2 * 10 - 5)); for (int i = 0; i < 5; i++) Box(t, V(Mathf.Cos(i * 1.3f) * 1, 3.3f + i * .4f, Mathf.Sin(i * 1.3f) * .8f), V(.25f, 1.9f, .25f), C(0x4A3D5C), V(0, -i * 74, -58)); Ball(t, V(1.1f, 2.7f, .3f), V(.7f, .8f, .7f), C(0xFF9A2E), default, .8f); }
        if (b == 8) for (int i = 0; i < 7; i++) { var q = Quaternion.Euler(0, i * 51, 28 + i % 3 * 9); for (int k = 0; k < 4; k++) Ball(t, q * V(0, .5f + k * .85f, 0), V(.75f - k * .12f, 1.1f, .75f - k * .12f), C(i % 2 == 0 ? 0xFF7C6B : 0xFFB04A)); Ball(t, q * V(0, 3.6f, 0), V(.45f, .45f, .45f), glow, default, .6f); }
        if (b == 9) { Crystal(t, Vector3.zero, 4.2f, V(0, 20, 6), glow); Crystal(t, V(.9f, 0, .3f), 2.5f, V(0, 50, -20), C(0x66F0FF)); Ball(t, V(-.6f, 5.6f, 0), V(1.7f, 1.7f, 1.7f), C(Rainbow[pick])); for (int i = 0; i < 14; i++) Box(t, V(-.6f + Mathf.Cos(i * .45f) * 1.5f, 5.6f + Mathf.Cos(i * .45f) * .4f, Mathf.Sin(i * .45f) * 1.5f), V(.6f, .08f, .3f), C(0xFFE3A8), V(0, 90 - i * 25.7f, 0)); }
        if (b == 10) { for (int i = 0; i < 3 + pick % 2; i++) { Ball(t, V(i % 2 * .15f, .7f + i * 1.25f, 0), V(2.2f, .5f, 2.2f), C(0xD6E4EE)); Box(t, V(i % 2 * .15f, .65f + i * 1.25f, 0), V(1.9f, 1.15f, 1.9f), Color.white, V(0, i * 25, 0)); Box(t, V(i % 2 * .15f, 1.25f + i * 1.25f, 0), V(.7f, .1f, .7f), C(0xB98A5A), V(0, i * 25, 0)); } Box(t, V(1, .7f, .3f), V(.1f, 1.6f, 1.2f), Color.white, V(0, 0, 10)); }
        if (b == 11) for (int i = 0; i < 8; i++) Ball(t, V(Mathf.Cos(i * .8f) * 1.1f, .8f + i * .55f, Mathf.Sin(i * .8f) * 1.1f), V(2.3f, 1.6f, 2.3f) * (1 - i * .07f), i % 2 == 0 ? Color.white : C(0xEAF4FF), default, .3f);
    }

    // ---------- effects and field objects ----------
    static GameObject Done(Transform t, string key) { JoinRig(t, key); return t.gameObject; }

    public static GameObject Ring(Color c)
    {
        var t = Joint(null, Vector3.zero);
        for (int i = 0; i < 48; i++) Box(t, V(Mathf.Cos(i * .1309f), 0, Mathf.Sin(i * .1309f)), V(.14f, .15f, .06f), c, V(0, 90 - i * 7.5f, 0), .9f);
        return Done(t, "ring" + c);
    }

    public static GameObject Disc(Color c, float glow)
    {
        var t = Joint(null, Vector3.zero);
        Ball(t, Vector3.zero, V(2, .1f, 2), c, default, glow);
        return Done(t, "disc" + c + glow);
    }

    public static GameObject Slab(Color c, float glow)
    {
        var t = Joint(null, Vector3.zero);
        Make(t, FlatBox(V(.5f, .5f, .5f)), Vector3.zero, Vector3.one, Vector3.zero, c, glow, 0);
        return Done(t, "slab" + c + glow);
    }

    public static GameObject Bit(Color c, bool round)
    {
        var t = Joint(null, Vector3.zero);
        if (round) Ball(t, Vector3.zero, Vector3.one, c, default, .8f); else Box(t, Vector3.zero, Vector3.one, c, V(45, 45, 0), .9f);
        return Done(t, "bit" + c + round);
    }

    public static GameObject Stone2(int b) // stepping stone or cloud
    {
        var t = Joint(null, Vector3.zero);
        if (b == 11) for (int i = 0; i < 6; i++) Ball(t, V(Mathf.Cos(i * 1.05f) * 1.2f, 0, Mathf.Sin(i * 1.05f) * 1), V(2, .8f, 2), i % 2 == 0 ? Color.white : C(0xEAF4FF), default, .4f);
        else { Ball(t, Vector3.zero, V(4, .6f, 3.6f), Stone[b]); Ball(t, V(0, .15f, 0), V(3.4f, .5f, 3), Moss[b]); }
        return Done(t, "step" + b);
    }

    public static GameObject Banana()
    {
        var t = Joint(null, Vector3.zero);
        for (int i = 0; i < 4; i++) { Box(t, Quaternion.Euler(0, i * 90, 0) * V(0, .12f, .5f), V(.35f, .12f, .9f), C(0xFFE03A), V(12, i * 90, 0)); }
        Box(t, V(0, .35f, 0), V(.28f, .6f, .28f), C(0xFFF3B0)); Box(t, V(0, .7f, 0), V(.16f, .2f, .16f), C(0x6B4A20));
        return Done(t, "banana");
    }

    public static GameObject Carton()
    {
        var t = Joint(null, Vector3.zero);
        Box(t, V(0, 1.35f, 0), V(2.3f, 2.7f, 2.3f), C(0xC99355)); Box(t, V(0, 1.35f, 1.12f), V(.4f, 2.7f, .1f), C(0xE8C590)); Box(t, V(0, 2.7f, 0), V(2.5f, .15f, 2.5f), C(0xB57F42));
        for (int s = -1; s <= 1; s += 2) Ball(t, V(.4f * s, 1.7f, 1.18f), V(.35f, .22f, .06f), Dark);
        return Done(t, "carton");
    }

    public static GameObject Balloon()
    {
        var t = Joint(null, Vector3.zero);
        for (int i = 0; i < 3; i++) { Ball(t, V((i - 1) * .8f, 5 + i % 2 * .6f, 0), V(1.2f, 1.5f, 1.2f), C(Rainbow[i * 2]), default, .2f); Box(t, V((i - 1) * .4f, 3.5f, 0), V(.05f, 2.2f, .05f), Color.white, V(0, 0, -(i - 1) * 20)); }
        return Done(t, "balloon");
    }

    public static GameObject Pad()
    {
        var t = Joint(null, Vector3.zero);
        Ball(t, V(0, .3f, 0), V(3.6f, 1, 3.6f), C(0xFF5FA2), default, .3f); Ball(t, V(0, .62f, 0), V(2.6f, .6f, 2.6f), C(0xFFC2E2), default, .4f);
        return Done(t, "pad");
    }

    public static GameObject Hideout()
    {
        var t = Joint(null, Vector3.zero); var rnd = new System.Random(5);
        for (int i = 0; i < 26; i++) Box(t, V(Mathf.Cos(i * 2.4f) * Mathf.Sqrt(i) * .5f, 1, Mathf.Sin(i * 2.4f) * Mathf.Sqrt(i) * .5f), V(.3f, 2.3f, .1f), Shade(C(0x3E9C4F), .8f + i % 4 * .12f), V(i % 3 * 8 - 8, i * 40, i % 5 * 7 - 14));
        return Done(t, "hideout");
    }

    public static GameObject Wall(float halfW, float door)
    {
        var t = Joint(null, Vector3.zero);
        for (float x = -halfW - 1; x < halfW + 1; x += 1.9f)
            for (int y = 0; y < 3; y++) if (Mathf.Abs(x - door) > 2.4f || y == 2) Box(t, V(x + y % 2 * .5f, .8f + y * 1.5f, 0), V(1.8f, 1.4f, 1), Shade(Stone[7], .85f + (y * 3 + (int)x & 3) * .08f));
        JoinAll(t, "wall" + door);
        return t.gameObject;
    }

    public static GameObject Door(bool open)
    {
        var t = Joint(null, Vector3.zero);
        if (!open) for (int y = 0; y < 2; y++) for (int i = 0; i < 3; i++) Box(t, V((i - 1) * 1.65f, .8f + y * 1.5f, 0), V(1.6f, 1.4f, 1), Shade(Stone[7], .9f + i * .05f));
        else for (int s = -1; s <= 1; s += 2) { Box(t, V(2.3f * s, 1.5f, 0), V(.5f, 3, 1.2f), Gold); Ball(t, V(2.3f * s, 3.3f, 0), V(.7f, .7f, .7f), C(GlowCol[7]), default, 1); }
        return Done(t, "door" + open);
    }

    public static GameObject Prints(bool giant)
    {
        var t = Joint(null, Vector3.zero);
        Ball(t, V(0, .04f, 0), V(1, .08f, 1.2f), C(giant ? 0x3A2A4A : 0xFFF2A8), default, giant ? 0 : .8f);
        for (int i = -1; i <= 1; i++) Ball(t, V(i * .42f, .04f, .85f - Mathf.Abs(i) * .15f), V(.36f, .08f, .5f), C(giant ? 0x3A2A4A : 0xFFF2A8), default, giant ? 0 : .8f);
        return Done(t, "prints" + giant);
    }

    public static GameObject Star(Color c)
    {
        var t = Joint(null, Vector3.zero);
        for (int i = 0; i < 5; i++) Box(t, Quaternion.Euler(0, 0, i * 72) * V(0, .45f, 0), V(.42f, .95f, .3f), c, V(0, 0, i * 72), 1);
        return Done(t, "star" + c);
    }

    public static void SeeThrough(GameObject g)
    {
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterial = new Material(r.sharedMaterial); r.sharedMaterial.SetFloat("_Fade", 1); }
    }

    // ---------- base ----------
    public static GameObject Board()
    {
        var t = Joint(null, Vector3.zero);
        for (int s = -1; s <= 1; s += 2) Box(t, V(1.3f * s, 1.2f, 0), V(.3f, 2.4f, .3f), C(0x9A6A3F));
        Box(t, V(0, 2, 0), V(3.2f, 1.9f, .3f), C(0xD9A766)); Box(t, V(0, 2, -.17f), V(2.6f, 1.4f, .1f), C(0xFFF3D6));
        Ball(t, V(0, 1.85f, -.24f), V(.6f, .7f, .1f), C(0x6B3FA0)); for (int i = -1; i <= 1; i++) Ball(t, V(i * .3f, 2.35f, -.24f), V(.24f, .32f, .1f), C(0x6B3FA0));
        Box(t, V(0, 3.1f, 0), V(3.6f, .3f, .9f), C(0xE8483F));
        return Done(t, "board");
    }

    public static GameObject Lab()
    {
        var t = Joint(null, Vector3.zero);
        Box(t, V(0, .3f, 0), V(4, .6f, 3), C(0x5B6BB5));
        for (int s = -1; s <= 1; s += 2) { Ball(t, V(1.2f * s, 1.6f, 0), V(1.4f, 2.1f, 1.4f), C(s < 0 ? 0x7BFFB0 : 0xFF8FD0), default, .5f); Box(t, V(1.2f * s, .75f, 0), V(1.5f, .4f, 1.5f), Gold); Box(t, V(1.2f * s, 2.7f, 0), V(1, .3f, 1), Gold); }
        Ball(t, V(0, 1.1f, .2f), V(1, 1, 1), C(0xFFE45C), default, 1); Box(t, V(0, 2.9f, 0), V(2.4f, .2f, .2f), C(0xB9C4D8));
        return Done(t, "lab");
    }

    public static GameObject Shop()
    {
        var t = Joint(null, Vector3.zero);
        Box(t, V(0, .8f, 0), V(4.4f, 1.6f, 1.8f), C(0xB97B45)); Box(t, V(0, 1.7f, 0), V(4.8f, .25f, 2.2f), C(0xFFF3D6));
        for (int s = -1; s <= 1; s += 2) Box(t, V(2.1f * s, 2.8f, 0), V(.25f, 2.2f, .25f), Color.white);
        for (int i = 0; i < 7; i++) Box(t, V((i - 3) * .75f, 4, .3f), V(.75f, .3f, 2.8f), i % 2 == 0 ? C(0xFF5F7E) : Color.white, V(16, 0, 0));
        for (int i = 0; i < 3; i++) Ball(t, V((i - 1) * 1.3f, 2.2f, 0), V(.85f, .8f, .85f), C(Hood[i]));
        Ball(t, V(0, 4.9f, 0), V(1, 1, .3f), C(0xFFD23B), default, .5f);
        return Done(t, "shop");
    }

    static readonly int[] Paint = { 0xE8483F, 0x3E8BF0, 0x35C24F, 0xFFC02E, 0xA45BEB, 0xFF8FC0 };
    public const int Paints = 6;

    public static GameObject House(int stage, int paint)
    {
        var t = Joint(null, Vector3.zero);
        Color c = C(Paint[paint]), wood = C(0xB97B45), cream = C(0xFFF3D6);
        void Roof(float y, float w, float d, int n) { for (int i = 0; i < n; i++) Box(t, V(0, y + i * .7f, 0), V(w - i * w / n, .8f, d), Shade(c, 1 - i % 2 * .12f)); }
        void Tower(float x, float z, float h2, float r) { for (int i = 0; i < h2; i++) Box(t, V(x, .75f + i * 1.5f, z), V(r, 1.55f, r), Shade(cream, i % 2 == 0 ? 1 : .92f)); for (int i = 0; i < 4; i++) Box(t, V(x, h2 * 1.5f + .3f + i * .7f, z), V(r * 1.25f - i * r * .3f, .75f, r * 1.25f - i * r * .3f), c); Box(t, V(x, h2 * 1.5f + 3.6f, z), V(.1f, 1.6f, .1f), wood); Box(t, V(x + .5f, h2 * 1.5f + 4, z), V(1, .6f, .1f), Gold); }
        if (stage == 0) for (int i = 0; i < 7; i++) Box(t, V(0, .4f + i * .8f, 0), V(7.5f - i * 1.05f, .85f, 6), i % 2 == 0 ? c : cream);
        if (stage == 1) { for (int i = 0; i < 5; i++) Box(t, V(0, .8f + i * 1.5f, 0), V(2.4f, 1.6f, 2.4f), Shade(wood, 1 - i % 2 * .1f), V(0, i * 12, 0)); Box(t, V(0, 6, 0), V(7, .5f, 6), wood); Box(t, V(0, 7.7f, 0), V(5, 3, 4.4f), cream); Roof(9.5f, 6.6f, 5.6f, 5); for (int i = 0; i < 8; i++) Ball(t, V(Mathf.Cos(i * .785f) * 4, 5 + i % 3, Mathf.Sin(i * .785f) * 3.4f), V(3.4f, 2.6f, 3.4f), C(i % 2 == 0 ? 0x4FAE4A : 0x6CC65A)); }
        if (stage == 2) { Box(t, V(0, 2.4f, 0), V(10, 4.8f, 7), c); Roof(5.2f, 11.4f, 7.8f, 5); Box(t, V(0, 1.8f, 3.5f), V(3.6f, 3.6f, .3f), cream); Box(t, V(0, 1.8f, 3.65f), V(.4f, 4.4f, .2f), c, V(0, 0, 45)); Box(t, V(0, 1.8f, 3.65f), V(.4f, 4.4f, .2f), c, V(0, 0, -45)); for (int i = 0; i < 4; i++) Ball(t, V(-7 + i * .9f, .8f, 2 - i % 2), V(1.8f, 1.6f, 1.8f), C(0xE8BE62)); }
        if (stage >= 3 && stage <= 5)
        {
            float up = stage == 5 ? 4 : 0;
            if (stage == 4) { Ball(t, V(0, -.2f, 0), V(26, 1.6f, 16), C(0x4FB4FF)); Ball(t, V(0, .2f, 0), V(21, 1.8f, 12), C(0xF6DFA4)); }
            if (stage == 5) for (int i = 0; i < 12; i++) Ball(t, V(Mathf.Cos(i * .52f) * 8, 2 + i % 3 * .6f, Mathf.Sin(i * .52f) * 4.5f), V(6, 3.4f, 5), i % 2 == 0 ? Color.white : C(0xEAF4FF), default, .3f);
            var keep = t; t = Joint(keep, V(0, up, 0));
            Box(t, V(0, 2.6f, 0), V(9, 5.2f, 5), cream); for (int i = 0; i < 6; i++) Box(t, V(-4 + i * 1.6f, 5.6f, 2.2f), V(.9f, 1, .7f), cream);
            Tower(-5.5f, 0, 5, 2.8f); Tower(5.5f, 0, 5, 2.8f); Tower(0, -1, 6, 3.2f);
            Box(t, V(0, 1.6f, 2.5f), V(2.6f, 3.2f, .4f), wood); Ball(t, V(.8f, 1.6f, 2.75f), V(.3f, .3f, .2f), Gold);
            t = keep;
        }
        if (stage == 6) { Ball(t, V(0, 5, 0), V(11, 11, 11), c, default, .2f); for (int i = 0; i < 9; i++) Ball(t, V(Mathf.Cos(i * 2.4f) * 4.2f, 5 + Mathf.Sin(i * 1.7f) * 3.4f, 3.4f), V(2, 2, 1), Shade(c, .8f)); for (int i = 0; i < 40; i++) Box(t, V(Mathf.Cos(i * .157f) * 9, 5 + Mathf.Cos(i * .157f) * 2, Mathf.Sin(i * .157f) * 9), V(1.6f, .2f, 1.6f), i % 2 == 0 ? Gold : cream, V(0, 90 - i * 9, 0), .4f); Box(t, V(0, 1.2f, 5), V(2.2f, 2.4f, 1), cream); }
        return Done(t, "house" + stage + "_" + paint);
    }

    public static readonly string[] DecoName = { "화분", "깃발", "램프", "벤치", "분수", "그네", "부화기", "트로피", "병아리상", "나뭇잎 깃발", "별 조각" };

    public static GameObject Furniture(int type, int paint)
    {
        var t = Joint(null, Vector3.zero);
        Color c = C(Paint[paint]), wood = C(0xB97B45), cream = C(0xFFF3D6);
        switch (type)
        {
            case 0: Box(t, V(0, .45f, 0), V(1.1f, .9f, 1.1f), c); for (int i = 0; i < 5; i++) Box(t, V(Mathf.Cos(i * 1.26f) * .3f, 1.3f, Mathf.Sin(i * 1.26f) * .3f), V(.16f, 1.1f, .3f), C(0x4FAE4A), V(Mathf.Sin(i * 1.26f) * 25, 0, -Mathf.Cos(i * 1.26f) * 25)); Flower(t, V(0, 1.75f, 0), 2, C(0xFF7FA8)); break;
            case 1: case 9: Box(t, V(0, 2, 0), V(.2f, 4, .2f), wood); Ball(t, V(0, 4.1f, 0), V(.4f, .4f, .4f), Gold); for (int i = 0; i < 4; i++) Box(t, V(.35f + i * .45f, 3.3f + Mathf.Sin(i) * .1f, 0), V(.5f, (type == 9 ? 1.6f - Mathf.Abs(i - 1.5f) * .5f : 1.3f), .14f), type == 9 ? C(0x57B947) : i % 2 == 0 ? c : cream); break;
            case 2: Box(t, V(0, 1.4f, 0), V(.25f, 2.8f, .25f), C(0x3A3F55)); Ball(t, V(0, 3.1f, 0), V(1, 1, 1), C(0xFFF0A8), default, 1); Box(t, V(0, 3.7f, 0), V(1, .2f, 1), c); break;
            case 3: Box(t, V(0, .7f, 0), V(2.6f, .25f, 1), c); Box(t, V(0, 1.35f, -.45f), V(2.6f, .8f, .2f), c); for (int s = -1; s <= 1; s += 2) Box(t, V(s, .3f, 0), V(.25f, .6f, .8f), wood); break;
            case 4: Ball(t, V(0, .3f, 0), V(3.6f, 1, 3.6f), C(0xC9D3E0)); Ball(t, V(0, .55f, 0), V(3, .7f, 3), C(0x5CC8FF), default, .5f); Box(t, V(0, 1.2f, 0), V(.5f, 1.8f, .5f), C(0xC9D3E0)); Ball(t, V(0, 2.1f, 0), V(1.7f, .5f, 1.7f), c); for (int i = 0; i < 6; i++) Ball(t, V(Mathf.Cos(i * 1.05f) * .8f, 1.7f, Mathf.Sin(i * 1.05f) * .8f), V(.2f, 1, .2f), C(0xA8E6FF), default, .7f); break;
            case 5: for (int s = -1; s <= 1; s += 2) { Box(t, V(1.4f * s, 1.5f, .5f), V(.2f, 3.2f, .2f), c, V(-16, 0, 0)); Box(t, V(1.4f * s, 1.5f, -.5f), V(.2f, 3.2f, .2f), c, V(16, 0, 0)); Box(t, V(.5f * s, 2, 0), V(.08f, 2, .08f), wood); } Box(t, V(0, 3, 0), V(3.2f, .22f, .22f), c); Box(t, V(0, 1, 0), V(1.3f, .15f, .6f), wood); break;
            case 6: Box(t, V(0, .5f, 0), V(2.2f, 1, 1.8f), c); Ball(t, V(0, 1.3f, 0), V(2, 1.8f, 1.6f), C(0xCFF3FF), default, .3f); Ball(t, V(0, 1.2f, .5f), V(.7f, .9f, .7f), C(0xFFF3DC)); Ball(t, V(.8f, .6f, .9f), V(.25f, .25f, .15f), C(0x6BF07F), default, 1); break;
            case 7: Box(t, V(0, .4f, 0), V(1.4f, .8f, 1.4f), C(0x5B4A6B)); Box(t, V(0, 1.1f, 0), V(.3f, .7f, .3f), Gold); Ball(t, V(0, 2, 0), V(1.5f, 1.5f, 1.5f), Gold, default, .2f); for (int s = -1; s <= 1; s += 2) Ball(t, V(.8f * s, 2.1f, 0), V(.6f, .8f, .2f), Gold); break;
            case 8: Box(t, V(0, .3f, 0), V(1.6f, .6f, 1.6f), C(0xC9D3E0)); Ball(t, V(0, 1.2f, 0), V(1.3f, 1.3f, 1.3f), C(0xFFE14D)); Ball(t, V(0, 2.1f, .1f), V(1, 1, 1), C(0xFFE14D)); Box(t, V(0, 2, .65f), V(.3f, .2f, .3f), C(0xFFA033)); for (int s = -1; s <= 1; s += 2) Eye(t, V(.25f * s, 2.25f, .55f), .8f); break;
            default: Crystal(t, V(0, 0, 0), 2.6f, V(0, 20, 6), C(0xE07BFF)); Crystal(t, V(.6f, 0, .2f), 1.6f, V(0, 50, -20), C(0x66F0FF)); break;
        }
        return Done(t, "deco" + type + "_" + paint);
    }
}

public class Spin : MonoBehaviour { void Update() => transform.Rotate(0, 50 * Time.deltaTime, 0); }
