using System;
using System.Collections.Generic;
using UnityEngine;

// The player, guardians, base and catching. Field.cs holds regions, events and the giant egg; Screens.cs the display.
public partial class Game : MonoBehaviour
{
    const float ZoneLen = 120, HalfW = 34, GuardZ = 88, ArenaZ = 3000, ArenaLen = 80, HomeEnd = -43;

    static readonly Vector3 Treadmill = new Vector3(15, 0, -11), Board = new Vector3(13, 0, -4.5f), Lab = new Vector3(24, 0, -19), Shop = new Vector3(24, 0, -9);

    // Nests huddle around the sleeping guardian (x, z offset from it).
    static readonly Vector2[] NestSpots = {
        new Vector2(-5, -13), new Vector2(5, -13), new Vector2(-12, -10), new Vector2(12, -10),
        new Vector2(-16, -3), new Vector2(16, -3), new Vector2(-16, 6), new Vector2(16, 6),
        new Vector2(-24, -9), new Vector2(24, -9), new Vector2(-25, 3), new Vector2(25, 3) };

    class Nest { public int biome, egg = -1, look = -1; public Vector3 pos; public GameObject eggGo; public float respawn; }
    class Guard { public Rig rig; public Transform t; public Vector3 home, lure; public float wake, stop, lured, joy, scale; public bool chasing; }

    static readonly string[] Story = {
        "옛날 옛적,\n알을 사랑하는 꼬마 탐험가가 살았어요.",
        "그런데 욕심쟁이 수호자들이\n온 세상의 알을 몽땅 숨겨 버렸답니다!",
        "살금살금 둥지에서 알을 되찾아 우리 기지로 데려오세요.\n따뜻하게 품으면 귀여운 펫이 태어나요!" };

    static readonly string[] ToolName = { "방귀 부스터", "바나나", "위장 상자", "자석", "풍선", "가짜 알", "스프링 펀치", "순간이동" };
    static readonly string[] ToolHelp = { "1초 동안 쌩!", "밟은 수호자가 멈춰요", "가만히 있으면 안 들켜요", "가까운 알을 당겨요", "둥둥 떠서 넘어가요", "수호자를 속여요", "수호자를 밀어내요", "빈손일 때 지역 입구로" };
    static readonly float[] ToolWait = { 8, 10, 12, 12, 12, 14, 12, 20 };

    readonly Dictionary<Transform, Rig> rigs = new Dictionary<Transform, Rig>();
    readonly List<Nest> nests = new List<Nest>();
    readonly Guard[] guards = new Guard[Rules.Regions];
    readonly GameObject[] zones = new GameObject[Rules.Regions];
    readonly List<(Rect r, Action a)> buttons = new List<(Rect, Action)>();
    readonly List<(Transform t, Vector3 v, float life)> bits = new List<(Transform, Vector3, float)>();

    Save save;
    Transform player, sky, buddy, stars;
    Camera cam;
    AudioSource sound;
    AudioClip sPick, sHatch, sCaught, sBuy, sJump, sFart, sBoing, sRoar;
    GameObject carriedGo, gate, baseGo, carton, balloon;
    int carried = -1, carriedLook = -1, carriedFrom = -1, story = -1, stageShown = -1, builds;
    float stun, saveTimer, toastUntil, py, vy, yaw, shake, spin, hurtSafe;
    float toolReady, boost, boxed, floating;
    Vector3 vel, focus3;
    string toast = "";
    int finger = -1, lookFinger = -1;
    Vector2 joyFrom, joyDir, lookLast;
    float camYaw, camPitch = 21;

    // an egg put down in the field: its guardian comes to fetch it
    Transform laid;
    Nest laidNest, carriedNest;
    int laidKind, laidLook, laidFrom;
    float laidTime;
    bool laidLeft, laidHeld; // the player has stepped away; the guardian has it

    // being caught
    float caught = -1;
    Vector3 caughtAt, homeAt;
    Guard catcher;
    Transform lostEgg;
    bool landed;

    static Color C(int rgb) => Art.C(rgb);
    float PlayerSpeed => Rules.Speed(save.speedLv);
    bool AtBase => player.position.z < 0;
    bool Training => stun <= 0 && caught < 0 && py <= 0 && joyDir.sqrMagnitude <= .01f && Dist(player.position, Treadmill) < 1.9f;
    float GuiScale => Screen.height / 720f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => new GameObject("Game").AddComponent<Game>();

    // ---------- setup ----------
    void Awake()
    {
        Art.NewCurve();
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        save = JsonUtility.FromJson<Save>(PlayerPrefs.GetString("save", "")) ?? new Save();
        Rules.Upgrade(save);
        if (save.friends.Count > 0) save.metFirst = true;
        if (!save.seenIntro) story = 0;

        cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.farClipPlane = 120;
        cam.fieldOfView = 54;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 45;
        QualitySettings.antiAliasing = Application.isMobilePlatform ? 2 : 4;
        if (Application.isMobilePlatform && Screen.height > 900) Screen.SetResolution(Screen.width * 900 / Screen.height, 900, true); // phones have more pixels than they can fill
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = Application.isMobilePlatform ? LightShadows.Hard : LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(52, 35, 0);
        sound = gameObject.AddComponent<AudioSource>();
        sPick = Tone(520, 780); sHatch = Tone(520, 660, 780, 1040); sCaught = Tone(300, 220, 150); sBuy = Tone(660, 990);
        sJump = Tone(420, 640); sFart = Tone(95, 70, 88, 60); sBoing = Tone(180, 420, 240, 520); sRoar = Tone(130, 160, 110, 90);

        var w = new GameObject("Home").transform;
        Art.Home(w);
        Art.Treadmill(w, Treadmill);
        Art.JoinAll(w, "home");
        Art.Board().transform.SetPositionAndRotation(Board, Quaternion.Euler(0, -20, 0));
        Art.Lab().transform.SetPositionAndRotation(Lab, Quaternion.Euler(0, -90, 0));
        Art.Shop().transform.SetPositionAndRotation(Shop, Quaternion.Euler(0, -90, 0));
        Art.Pen(new GameObject("Pen").transform, PenL, PenR, PenN, PenS, GateN, GateS);
        RefreshBase();
        RefreshGate();

        sky = Art.Sky();
        RefreshHero();
        carton = Art.Carton(); balloon = Art.Balloon();
        stars = new GameObject("Stars").transform;
        for (int i = 0; i < 5; i++)
        {
            var s = Art.Star(C(0xFFE45C)).transform;
            s.SetParent(stars, false);
            s.localPosition = new Vector3(Mathf.Cos(i * 1.257f), 0, Mathf.Sin(i * 1.257f)) * 1.1f;
            s.localScale = Vector3.one * .3f;
        }
        stars.gameObject.SetActive(false);
        SyncYard();
        RefreshBuddy();
        carton.SetActive(false); balloon.SetActive(false);
        ShowZones();
        Mood(1);
        MoveCamera(1);
    }

    // Nests, house and furniture follow the base stage, so they are rebuilt when it changes.
    void RefreshBase()
    {
        if (baseGo) Destroy(baseGo);
        stageShown = Rules.Stage(save);
        baseGo = new GameObject("Base");
        for (int i = 0; i < Rules.Nests(save); i++) Art.Nest(baseGo.transform, Flat(NestPos(i)));
        Art.JoinAll(baseGo.transform, "nests" + Rules.Nests(save));
        var house = Art.House(stageShown, save.wallColor);
        house.transform.SetParent(baseGo.transform);
        house.transform.position = new Vector3(0, 0, -51);
        foreach (var d in save.deco) PlaceDeco(d, baseGo.transform);
    }

    static GameObject PlaceDeco(Deco d, Transform parent)
    {
        var g = Art.Furniture(d.type, d.color);
        g.transform.SetParent(parent);
        g.transform.SetPositionAndRotation(new Vector3(d.x, 0, d.z), Quaternion.Euler(0, d.rot * 90, 0));
        return g;
    }

    // Puts the chosen character in the player's place.
    void RefreshHero()
    {
        Vector3 at = player ? player.position : new Vector3(0, 0, -5);
        if (player) { rigs.Remove(player); Destroy(player.gameObject); }
        var r = Art.Hero(save.hero);
        rigs[r.root] = r;
        player = r.root;
        player.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
    }

    void RefreshGate()
    {
        if (gate) Destroy(gate);
        if (save.biomes < Rules.Regions) gate = Art.Gate(null, save.biomes * ZoneLen, HalfW);
    }

    AudioClip Tone(params float[] notes)
    {
        const int rate = 22050, len = 2000;
        var d = new float[notes.Length * len];
        for (int i = 0; i < d.Length; i++)
            d[i] = Mathf.Sin(2 * Mathf.PI * notes[i / len] * i / rate) * .25f * (1 - i % len / (float)len);
        var clip = AudioClip.Create("tone", d.Length, 1, rate, false);
        clip.SetData(d, 0);
        return clip;
    }

    // ---------- game loop ----------
    void Update()
    {
        ReadInput();
        MakePortrait();
        float dt = Mathf.Min(Time.deltaTime, .05f);
        Mood(dt * 2);
        if (story >= 0) return;
        save.coins += Rules.TotalIncome(save) / 60 * dt; // earned by the minute
        saveTimer += dt;
        if (saveTimer > 5) Persist();
        UpdateBits(dt);
        if (UpdatePanel(dt)) return; // an open window holds the field still

        stun -= dt; hurtSafe -= dt; boost -= dt; boxed -= dt; floating -= dt;
        if (caught >= 0) UpdateCaught(dt); else MovePlayer(dt);
        carton.SetActive(boxed > 0);
        carton.transform.position = player.position;
        balloon.SetActive(floating > 0);
        balloon.transform.position = player.position;

        ShowZones();
        UpdateNests(dt);
        UpdateGuards(dt);
        UpdateLaid(dt);
        UpdateField(dt);
        UpdateEvent(dt);
        UpdateHeist(dt);
        rigs[player].carrying = carried >= 0;
        if (carried >= 0 && caught < 0 && heist == 0 && player.position.z < -2) Deposit();
        UpdateYard(dt);
        UpdateBuddy(dt);
        MoveCamera(1 - Mathf.Exp(-8 * dt));
    }

    void MovePlayer(float dt)
    {
        if (Training)
        {
            vel = Vector3.zero;
            player.SetPositionAndRotation(Treadmill + Vector3.up * .42f, Quaternion.Euler(0, 180, 0)); // face the camera
            yaw = 180;
            if (fallen >= 0) { UpdateFall(dt); return; }
            AnimateRun(CanTrain ? PlayerSpeed : 0, false, dt);
            if (CanTrain) UpdateTraining(dt);
            return;
        }
        if (cueLeft > 0) NextCue();
        if (fallen >= 0) { fallen = -1; stars.gameObject.SetActive(false); }
        if (joyDir.sqrMagnitude > .01f) boxed = 0;
        Vector3 from = player.position; from.y = 0;
        float slow = 1, slip = 0;
        Vector3 push = floating > 0 ? Vector3.zero : Ground(from, dt, ref slow, ref slip);
        Vector3 want = stun > 0 ? Vector3.zero : Quaternion.Euler(0, camYaw, 0) * new Vector3(joyDir.x, 0, joyDir.y) * PlayerSpeed * slow * (boost > 0 ? 1.6f : 1) * (heist == 2 ? .8f : 1);
        vel = slip > 0 && py <= 0 ? Vector3.Lerp(vel, want, 1 - Mathf.Exp(-slip * dt)) : want;
        Vector3 to = from + (vel + push) * dt;
        to.x = Mathf.Clamp(to.x, -HalfW, HalfW);
        to.z = heist > 0 ? Mathf.Clamp(to.z, ArenaZ + 1, ArenaZ + ArenaLen - 2) : Mathf.Clamp(to.z, HomeEnd, save.biomes * ZoneLen - 1);
        to = Walls(from, to);

        if (floating > 0) { py = Mathf.MoveTowards(py, 3, dt * 9); vy = 0; }
        else if (py > 0 || vy > 0)
        {
            vy -= Gravity(from) * dt;
            py += vy * dt;
            if (py <= 0) { py = 0; vy = 0; Burst(to, C(0xFFFFFF), 4, 2); }
        }

        bool moving = want.sqrMagnitude > .01f;
        if (moving) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-17 * dt));
        spin = Mathf.MoveTowards(spin, 0, dt * 620); // a tumble after tripping
        player.SetPositionAndRotation(to + Vector3.up * (py + Mathf.Sin(spin * Mathf.Deg2Rad * .5f) * .9f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(spin, 0, 0));
        // Measure ground progress after walls, excluding passive conveyor motion.
        float speed = moving && dt > 0 ? Mathf.Clamp(Vector3.Dot(to-from, vel.normalized)/dt, 0, vel.magnitude) : 0;
        AnimateRun(speed, py > 0 || floating > 0, dt);
        if (boost > 0 && UnityEngine.Random.value < .5f) Bit(player.position + Vector3.up * .5f, C(0xB9E86A), new Vector3(UnityEngine.Random.Range(-1f, 1f), 1, 0), .6f, .5f, true);
    }

    void Jump()
    {
        if (py > 0 || vy > 0 || stun > 0 || caught >= 0 || floating > 0 || panel != "") return;
        if (Training) { TapTraining(); return; }
        boxed = 0;
        vy = 11;
        sound.PlayOneShot(sJump);
    }

    // A stumble: never takes the egg away.
    void Trip(string why)
    {
        if (hurtSafe > 0 || caught >= 0 || floating > 0) return;
        hurtSafe = 2; stun = .6f; spin = 360; vel = Vector3.zero; boost = 0;
        shake = .25f;
        Burst(player.position + Vector3.up, C(0xFFE45C), 8, 5);
        sound.PlayOneShot(sBoing);
        Say(why);
    }

    void UpdateNests(float dt)
    {
        foreach (var n in nests)
            if (n.egg < 0 && (n.respawn -= dt) <= 0) FillNest(n);
    }

    // The egg in front of the player: only the button (F on a PC) picks it up, never walking over it.
    Nest NearNest()
    {
        if (carried >= 0 || stun > 0 || caught >= 0 || heist > 0 || panel != "") return null;
        Nest best = null; float d = 2.8f;
        foreach (var n in nests) { float m = Dist(player.position, n.pos); if (n.egg >= 0 && m < d) { d = m; best = n; } }
        return best;
    }

    void Steal() { var n = NearNest(); if (n != null) Take(n); }

    void Take(Nest n)
    {
        if (save.pending.Count > 0) { Say("기다리는 알의 둥지를 먼저 정해 주세요!"); return; }
        Carry(n.egg, n.look); carriedFrom = n.biome; carriedNest = n;
        Destroy(n.eggGo); n.egg = -1; n.respawn = 6;
        Wake(n.biome);
        Say($"{(carriedLook > 0 ? Rules.Look[carriedLook] : Rules.Rarity[Rules.Tier(carried)])} 알이다! 기지로 도망쳐!");
    }

    void Wake(int b)
    {
        var g = guards[b];
        if (g == null || g.chasing || Napping) return;
        g.chasing = true; g.wake = 1f;
    }

    void UpdateGuards(float dt)
    {
        for (int b = 0; b < guards.Length; b++)
        {
            var g = guards[b];
            if (g == null || !g.t.gameObject.activeSelf) { if (g != null) { if (laid && laidFrom == b) EggHome(); g.chasing = false; g.joy = 0; g.t.position = g.home; } continue; }
            bool fetching = laid && laidFrom == b;
            if (g.chasing && !fetching && (carried < 0 || carriedFrom != b || player.position.z < 0 || caught >= 0 || Hidden(b, g))) g.chasing = false;
            Animate(g, dt, g.chasing || fetching && !Napping || Dist(g.t.position, g.home) > .3f);
            if (g.joy > 0) continue;
            if (fetching) { if (!Napping) Fetch(g, Rules.GuardSpeed[b] * GuardSlow(g.t.position), dt); continue; }
            if (!g.chasing)
            {
                if (Dist(g.t.position, g.home) > .3f) Step(g.t, Vector3.MoveTowards(g.t.position, g.home, Rules.GuardSpeed[b] * dt));
                else { g.t.position = g.home; g.t.rotation = Quaternion.Euler(0, 180, 0); }
                continue;
            }
            Chase(g, Rules.ChaseSpeed(b, carried < 0 ? 0 : Rules.Tier(carried)) * GuardSlow(g.t.position), dt, 5.5f);
        }
    }

    // Standing up, roaring, and hopping with joy after a catch.
    void Animate(Guard g, float dt, bool up)
    {
        g.joy -= dt;
        Art.Pose(g.rig, Mathf.MoveTowards(g.rig.awake, up || g.joy > 0 ? 1 : 0, dt * 2));
        float hop = g.joy > 0 && g.joy < 2.2f ? Mathf.Abs(Mathf.Sin(g.joy * 7)) : 0, slam = g.joy > 2.2f ? Mathf.Sin((g.joy - 2.2f) / .6f * Mathf.PI) : 0;
        var p = g.t.position; p.y = hop * 1.6f; g.t.position = p;
        g.rig.body.localRotation = Quaternion.Euler(slam * 38, 0, hop * Mathf.Sin(g.joy * 7) * 7);
        g.t.localScale = new Vector3(1 - hop * .06f, 1 + hop * .1f - slam * .12f, 1 - hop * .06f) * g.scale;
    }

    void Chase(Guard g, float speed, float dt, float reach, Transform bait = null)
    {
        if ((g.wake -= dt) > 0 || (g.stop -= dt) > 0) return;
        if (peel && Dist(peel.position, g.t.position) < 3.5f)
        {
            Destroy(peel.gameObject); peel = null;
            g.stop = 1;
            Burst(g.t.position + Vector3.up * 5, C(0xFFE45C), 12, 6);
            sound.PlayOneShot(sBoing);
            Say("미끌! 바나나를 밟았다!");
            return;
        }
        if (boxed > 0 && !bait) return;
        g.lured -= dt;
        Vector3 at = bait ? bait.position : g.lured > 0 ? g.lure : player.position;
        if (Dist(g.t.position, at) > .5f) Step(g.t, Vector3.MoveTowards(g.t.position, new Vector3(at.x, 0, at.z), speed * dt));
        if (bait)
        {
            if (Dist(g.t.position, at) > reach) return;
            laidHeld = true;
            sound.PlayOneShot(sPick);
            Say("수호자가 알을 찾아서 둥지로 돌아가요");
        }
        else if (g.lured <= 0 && Dist(g.t.position, player.position) < reach) Catch(g);
    }

    // ---------- putting the egg down ----------
    bool CanLay => carried >= 0 && heist == 0 && !laid && caught < 0 && stun <= 0 && panel == "" && player.position.z > 3;

    void LayEgg()
    {
        if (!CanLay) return;
        laidKind = carried; laidLook = carriedLook; laidFrom = carriedFrom; laidNest = carriedNest;
        laidTime = 0; laidLeft = laidHeld = false;
        Vector3 at = Flat(player.position) + Quaternion.Euler(0, yaw, 0) * Vector3.back * 1.5f;
        at.x = Mathf.Clamp(at.x, -HalfW, HalfW);
        Drop();
        laid = Art.Egg(laidKind, null, at).transform;
        if (laidNest.egg < 0) laidNest.respawn = 1e9f; // its place stays free until the egg is home or stolen
        var g = guards[laidFrom];
        if (g != null && !Napping)
        {
            if (!g.chasing) g.wake = 1;
            g.chasing = true;
        }
        sound.PlayOneShot(sBoing);
        Say("알을 내려놨어요. 수호자가 알 쪽으로 가요!");
    }

    void UpdateLaid(float dt)
    {
        if (!laid) return;
        laidTime += dt;
        if (laidHeld) return; // Fetch carries it
        float squash = Mathf.Exp(-laidTime * 6) * Mathf.Cos(laidTime * 20) * .3f, size = Art.EggSize(laidKind);
        laid.localScale = new Vector3(1 + squash, 1 - squash, 1 + squash) * size;
        float d = Dist(player.position, laid.position);
        if (d > 2.6f) laidLeft = true;
        if (laidLeft && d < 1.8f && carried < 0 && caught < 0 && stun <= 0 && py < 1.5f)
        {
            int from = laidFrom; var nest = laidNest;
            if (nest.egg < 0) nest.respawn = 6;
            Destroy(laid.gameObject); laid = null;
            Carry(laidKind, laidLook); carriedFrom = from; carriedNest = nest;
            if (guards[from] != null && guards[from].chasing) guards[from].stop = Mathf.Max(guards[from].stop, .8f); // a moment to turn around
            Say("알을 다시 들었어요. 도망쳐!");
        }
        else if (laidTime > 45) EggHome(); // forgotten, or its guardian is napping
    }

    void Fetch(Guard g, float speed, float dt)
    {
        if (!laidHeld) { Chase(g, speed, dt, 4.5f * g.scale, laid); if (!laidHeld) return; }
        if (Dist(g.t.position, g.home) < .3f) { EggHome(); return; }
        Step(g.t, Vector3.MoveTowards(g.t.position, g.home, speed * dt));
        laid.SetPositionAndRotation(g.t.position + g.t.forward * (4.6f * g.scale) + Vector3.up * (3.2f * g.scale), g.t.rotation);
    }

    // The egg is back in its nest. A second egg taken meanwhile is noticed now.
    void EggHome()
    {
        Destroy(laid.gameObject); laid = null;
        if (laidNest.egg < 0 && nests.Contains(laidNest))
        {
            laidNest.egg = laidKind; laidNest.look = laidLook;
            laidNest.eggGo = Art.Egg(laidKind, zones[laidNest.biome].transform, laidNest.pos + Vector3.up * .2f);
        }
        var g = guards[laidFrom];
        if (g == null) return;
        g.chasing = false;
        if (carried >= 0 && carriedFrom == laidFrom) Wake(laidFrom);
    }

    // ---------- caught: squashed, tossed into the sky, dropped at the base, dizzy ----------
    void Catch(Guard g)
    {
        if (caught >= 0) return;
        caught = 0; landed = false; catcher = g;
        caughtAt = player.position; caughtAt.y = 0;
        homeAt = heist > 0 ? new Vector3(0, 0, ArenaZ + 4) : new Vector3(0, 0, -5);
        g.chasing = false; g.joy = 2.8f;
        Vector3 look = caughtAt - g.t.position; look.y = 0;
        if (look.sqrMagnitude < .01f) look = Vector3.back;
        g.t.rotation = Quaternion.LookRotation(look);
        g.t.position = caughtAt - look.normalized * 6.2f * g.scale; // leaves the squashed child in view
        boost = boxed = floating = 0; py = vy = spin = 0; vel = Vector3.zero; shake = .6f;
        if (carriedGo) // the egg pops out and hops back to its guardian
        {
            lostEgg = carriedGo.transform;
            lostEgg.SetParent(null, true);
            carriedGo = null;
        }
        carried = -1;
        sound.PlayOneShot(sRoar);
        sound.PlayOneShot(sCaught);
        Burst(caughtAt + Vector3.up, C(0xFFE45C), 16, 9);
        Burst(caughtAt + Vector3.up, Color.white, 10, 6);
    }

    void UpdateCaught(float dt)
    {
        float t = caught += dt;
        var r = rigs[player];
        Vector3 pos = homeAt, scale = Vector3.one, turn = new Vector3(0, 180, 0);
        float arms = 0, legs = 0;
        if (t < .55f) // flat as a pancake
        {
            float k = Mathf.Clamp01(t / .12f);
            pos = caughtAt;
            scale = new Vector3(1 + .7f * k, 1 - .72f * k, 1 + .7f * k);
            arms = -80;
        }
        else if (t < 1.35f) // whee
        {
            float k = (t - .55f) / .8f;
            pos = caughtAt + Vector3.up * (k * 24) + Vector3.back * (k * 5);
            scale = new Vector3(1 - .15f * (1 - k), 1 + .4f * (1 - k), 1 - .15f * (1 - k));
            turn = new Vector3(k * 1100, 180, k * 240);
            arms = Mathf.Sin(t * 40) * 80; legs = Mathf.Sin(t * 34) * 50;
            if (UnityEngine.Random.value < .5f) Bit(pos, C(0xFFE45C), Vector3.down * 2, .5f, .35f, false);
        }
        else if (t < 1.95f) // falling home
        {
            float k = (t - 1.35f) / .6f;
            pos = homeAt + Vector3.up * (18 * (1 - k * k));
            turn = new Vector3(180 + k * 540, 180, 0);
            arms = Mathf.Sin(t * 40) * 80; legs = Mathf.Sin(t * 34) * 50;
        }
        else
        {
            if (!landed)
            {
                landed = true; shake = .45f; camYaw = 0; camPitch = 21;
                sound.PlayOneShot(sBoing);
                Burst(homeAt, C(0xE8D8A8), 14, 6);
                Say(heist > 0 ? "쿵! 거대 수호자에게 잡혔어요" : $"쿵! {GuardName(catcher)}에게 잡혔어요. 속도를 올려 볼까요?");
            }
            float k = t - 1.95f; // bounce, then sit and sway under a ring of stars
            float b = Mathf.Exp(-k * 5) * Mathf.Cos(k * 22);
            pos = homeAt + Vector3.up * Mathf.Max(0, Mathf.Sin(k * 9) * (k < .35f ? 1.1f : 0));
            float sit = Mathf.Clamp01((k - .25f) * 6) * Mathf.Clamp01((1.75f - k) * 6);
            scale = new Vector3(1 + b * .45f, 1 - b * .45f, 1 + b * .45f);
            pos.y -= sit * .32f;
            turn = new Vector3(0, 180, Mathf.Sin(k * 7) * 11 * sit);
            legs = -82 * sit; arms = 20 * sit;
            r.head.localRotation = Quaternion.Euler(Mathf.Cos(k * 7) * 9 * sit, 0, Mathf.Sin(k * 7) * 16 * sit);
            stars.gameObject.SetActive(true);
            stars.SetPositionAndRotation(homeAt + Vector3.up * 2.75f, Quaternion.Euler(Mathf.Sin(k * 4) * 8, k * 260, 0));
        }
        player.SetPositionAndRotation(pos, Quaternion.Euler(turn));
        player.localScale = scale;
        for (int i = 0; i < 2; i++)
        {
            r.legs[i].localRotation = Quaternion.Euler(t > 1.95f ? legs : i == 0 ? legs : -legs, 0, 0);
            r.arms[i].localRotation = Quaternion.Euler(i == 0 ? arms : -arms, 0, (i == 0 ? -1 : 1) * (t < 1.95f ? 100 : 25));
        }
        if (lostEgg)
        {
            float k = Mathf.Clamp01(t / 1.3f);
            Vector3 to = catcher.t.position + catcher.t.right * 4;
            lostEgg.position = Vector3.Lerp(caughtAt + Vector3.up * 2, new Vector3(to.x, 0, to.z), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 7;
            lostEgg.rotation = Quaternion.Euler(k * 720, 0, 0);
        }
        if (t < 3.75f) return;
        caught = -1; stun = 0; yaw = 180;
        r.head.localRotation = Quaternion.identity;
        r.body.localPosition = Vector3.zero;
        player.localScale = Vector3.one;
        player.SetPositionAndRotation(homeAt, Quaternion.Euler(0, 180, 0));
        stars.gameObject.SetActive(false);
        if (lostEgg) Destroy(lostEgg.gameObject);
        lostEgg = null;
        if (heist > 0) panel = "again";
    }

    string GuardName(Guard g) { int b = Array.IndexOf(guards, g); return b < 0 ? "거대 수호자" : Rules.Guard[b]; }

    // ---------- toys ----------
    void UseTool()
    {
        int k = save.tool;
        if (k < 0 || Time.time < toolReady || stun > 0 || caught >= 0 || panel != "") return;
        var g = Chaser();
        switch (k)
        {
            case 0: boost = 1; if (!save.quietFart) sound.PlayOneShot(sFart); Burst(player.position + Vector3.up * .5f, C(0xB9E86A), 14, 4); break;
            case 1: if (peel) Destroy(peel.gameObject); peel = Art.Banana().transform; peel.position = Flat(player.position) - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.5f; peel.localScale = Vector3.one * 1.4f; break;
            case 2: boxed = 2; vel = Vector3.zero; break;
            case 3:
                Nest near = null;
                if (carried < 0 && heist == 0) foreach (var n in nests) if (n.egg >= 0 && n.biome < save.biomes && Dist(n.pos, player.position) < 14 && (near == null || Dist(n.pos, player.position) < Dist(near.pos, player.position))) near = n;
                if (near == null) { Say("빈손으로 알 가까이에서 써 보세요"); return; }
                for (int i = 0; i < 8; i++) Bit(Vector3.Lerp(near.pos, player.position, i / 8f) + Vector3.up, C(0x66F0FF), Vector3.up, .6f, .4f, true);
                Take(near);
                break;
            case 4: floating = 2; break;
            case 5:
            case 6:
                if (g == null || k == 6 && Dist(g.t.position, player.position) > 16) { Say("수호자가 쫓아올 때 써 보세요"); return; }
                if (k == 5) { g.lured = 2.5f; g.lure = Flat(player.position) + new Vector3(player.position.x > 0 ? -14 : 14, 0, 0); var e = Art.Egg(0, null, g.lure); Destroy(e, 2.5f); }
                else { Vector3 d = Flat(g.t.position - player.position).normalized; g.t.position += d * 12; g.stop = .7f; Burst(g.t.position + Vector3.up * 3, C(0xFF5FA2), 14, 8); sound.PlayOneShot(sBoing); }
                break;
            case 7:
                if (carried >= 0 || AtBase || heist > 0) { Say("탐험 중 빈손일 때만 쓸 수 있어요"); return; }
                Burst(player.position + Vector3.up, C(0xE07BFF), 12, 5);
                player.position = new Vector3(0, 0, Region(player.position.z) * ZoneLen + 2); vel = Vector3.zero; py = vy = 0;
                Burst(player.position + Vector3.up, C(0xE07BFF), 12, 5);
                break;
        }
        toolReady = Time.time + ToolWait[k];
        sound.PlayOneShot(sPick);
    }

    Guard Chaser()
    {
        if (heist == 2) return giant;
        foreach (var g in guards) if (g != null && g.chasing) return g;
        return null;
    }

    // ---------- friends at the base ----------
    // Sparks rising from a pet, more of them with every grade.
    void Glitter(Vector3 at, int tier)
    {
        if (UnityEngine.Random.value > tier * .45f * Time.deltaTime) return;
        Vector2 r = UnityEngine.Random.insideUnitCircle * (1.2f * WorldPetScale);
        Bit(at + new Vector3(r.x, .15f, r.y), C(Art.TierCol[tier]), Vector3.up * 1.2f, 1.1f, (.12f + tier * .025f) * WorldPetScale, false);
    }

    // First entrance of each fused friend.
    void Debut(int kind, float left, Vector3 at, ref Vector3 off, ref float turn)
    {
        float a = left * 3; bool puff = UnityEngine.Random.value < .35f;
        var circle = new Vector3(Mathf.Cos(a) * 2, 0, Mathf.Sin(a) * 2);
        switch (kind)
        {
            case 0: off = Vector3.up * Mathf.Abs(Mathf.Sin(left * 9)) * 1.3f; if (left > 3.9f && !sound.isPlaying) sound.PlayOneShot(sRoar); break;
            case 1: off = Vector3.up * (1.8f + Mathf.Sin(left * 5) * .4f); break;
            case 2: off = circle + Vector3.up; turn = -a * 57.3f; if (puff) Bit(at + off, C(0xFFE45C), Vector3.down, .7f, .4f, false); break;
            case 3: off = circle + Vector3.up * Mathf.Sin(left * 8) * .3f; turn = -a * 57.3f; if (puff) Bit(at + off, C(0x8FE3FF), Vector3.up, .5f, .3f, true); break;
            case 4: if (puff) for (int i = 0; i < 6; i++) Bit(at + new Vector3(Mathf.Cos(i) * .6f, 1.2f + Mathf.Sin(i) * .6f, -1), C(0xFF7A1F), Vector3.back * 4, .5f, .35f, true); break;
            case 5: off = Vector3.right * Mathf.Sin(a) * 2.5f; turn = Mathf.Cos(a) > 0 ? 90 : 270; if (puff) Bit(at + off, C(0xFF7A1F), Vector3.up * .5f, 1, .45f, false); break;
        }
    }

    // An egg opens by itself or by tapping: the only place where a lucky hatch can happen. Returns the pet's place in the list.
    int OpenEgg(int egg)
    {
        Vector3 at = NestPos(save.eggs[egg].nest);
        int i = Rules.Hatch(save, egg);
        if (i < 0) return i;
        var p = save.friends[i];
        bool lucky = Rules.Lucky(p, UnityEngine.Random.value);
        Born(i, at);
        if (lucky)
        {
            int tier = Rules.Tier(p.kind);
            if (panel == "crack") for (int k = 0; k < 40; k++) Bit(shellAt + Vector3.up * Art.EggSize(p.kind) * .8f, Color.HSVToRGB(k / 40f, .6f, 1), UnityEngine.Random.insideUnitSphere * 2.5f + Vector3.up * 3, 1.1f, .09f, k % 2 == 0); // small ones, the camera is close
            else for (int k = 0; k < 6; k++) Burst(at + Vector3.up * (1 + k * .3f), k % 2 == 0 ? C(Art.TierCol[tier]) : Color.HSVToRGB(k / 6f, .6f, 1), 10, 9);
            sound.PlayOneShot(sBuy);
            Say($"부화 대박! 한 등급 위 {Rules.Rarity[tier]} 펫이 태어났어요!");
        }
        Persist();
        return i;
    }

    // A new pet appears: from its egg, a stamp or merging.
    void Born(int i, Vector3 at)
    {
        var p = save.friends[i];
        Place(i, at);
        bool isNew = Rules.Discover(save, p.kind, p.look);
        if (panel != "crack") Burst(at + Vector3.up, C(0xFFF3DC), 14, 6);
        sound.PlayOneShot(sHatch);
        card = p; cardNew = isNew; cardUntil = Time.time + 5;
        Grow();
    }

    void Deposit()
    {
        int kind = carried, look = carriedLook >= 0 ? carriedLook : Rules.RollLook(UnityEngine.Random.value);
        Drop();
        Settled(Rules.BringEgg(save, kind, look));
        if (save.hatched % 10 == 0) Say("알 10개 달성! 무늬 도장 1개를 받았어요");
    }

    // Tells about an egg that was just brought, or opens the choice window when every nest is taken.
    void Settled(int i)
    {
        Persist();
        if (i < 0)
        {
            OpenFull();
            sound.PlayOneShot(sHatch);
            return;
        }
        sound.PlayOneShot(sPick);
        Say(save.metFirst ? $"성공! {Rules.TimeText(Rules.HatchSeconds(save.eggs[i].kind))} 뒤에 깨울 수 있어요" : "성공! 알을 품는 중...");
    }

    void Grow()
    {
        if (Rules.Stage(save) == stageShown) return;
        RefreshBase();
        sound.PlayOneShot(sHatch);
        Say($"기지가 자랐어요! 이제 {Rules.StageName[stageShown]}예요");
        Persist();
    }

    const float WorldPetScale = 1f / 3f;
    static readonly Vector3 PetHover = Vector3.up * 1.65f;
    int buddyTier;
    void RefreshBuddy()
    {
        if (buddy) Destroy(buddy.gameObject);
        buddy = null;
        for (int i = 0; i < save.friends.Count; i++)
        {
            bool walks = save.friends[i].id == save.companion;
            if (herd.TryGetValue(save.friends[i].id, out var w)) w.t.gameObject.SetActive(!walks);
            if (!walks) continue;
            buddyTier = Rules.Tier(save.friends[i].kind);
            buddy = Art.Pet(save.friends[i].kind, save.friends[i].look, WorldPetScale);
            buddy.position = Flat(player.position) + PetHover + new Vector3(1.8f, 0, -1.5f);
        }
    }

    void UpdateBuddy(float dt)
    {
        if (!buddy || caught >= 0 && caught < 2) return;
        Glitter(buddy.position, buddyTier);
        Vector3 me = Flat(player.position), at = Flat(buddy.position);
        if (Dist(me, at) > 40) at = me;
        Vector3 to = me - Quaternion.Euler(0, yaw, 0) * new Vector3(-1.2f, 0, 2.2f), next = Vector3.Lerp(at, to, 1 - Mathf.Exp(-6 * dt));
        Vector3 d = next - at;
        bool run = d.magnitude > .5f * dt;
        if (run) buddy.rotation = Quaternion.Slerp(buddy.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-13 * dt));
        buddy.position = next + PetHover;
    }

    void FillNest(Nest n)
    {
        n.egg = Rules.KindOf(n.biome, Rules.RollRarity(UnityEngine.Random.value, n.biome));
        n.look = -1;
        n.eggGo = Art.Egg(n.egg, zones[n.biome].transform, n.pos + Vector3.up * .2f);
    }

    void Carry(int egg, int look)
    {
        carried = egg; carriedLook = look;
        carriedGo = Art.Egg(egg, rigs[player].body, Vector3.up * 2.23f);
        sound.PlayOneShot(sPick);
    }

    void Drop() { carried = -1; if (carriedGo) Destroy(carriedGo); carriedGo = null; }

    // Seconds until the next signal, seconds left to answer it, seconds until the next payment.
    float cueIn = 3, cueLeft, payIn = 1;
    const float CueTime = 1.3f;
    bool CanTrain => save.speedLv < Rules.SpeedCap(save) && save.coins >= Rules.TrainRate(save.speedLv);
    void NextCue() { cueLeft = 0; cueIn = UnityEngine.Random.Range(3f, 6f); }

    // A missed signal: flat on the belt, a moment under the stars, up again and on with the run.
    float fallen = -1;
    void Fall(string why)
    {
        fallen = 0;
        NextCue();
        sound.PlayOneShot(sBoing);
        Say(why);
    }

    void UpdateFall(float dt)
    {
        float was = fallen, t = fallen += dt;
        float down = t < .3f ? t * t / .09f : 1 - Mathf.SmoothStep(0, 1, (t - 1.3f) / .5f);
        float flail = t < .3f ? 1 : 0, dizzy = Mathf.Clamp01((t - 1.7f) * 8) * Mathf.Clamp01((2.3f - t) * 8);
        var r = rigs[player];
        AnimateRun(0, false, dt);
        player.SetPositionAndRotation(player.position + Vector3.up * (.4f * down), Quaternion.Euler(0, 180, Mathf.Sin(t * 22) * 5 * dizzy) * Quaternion.Euler(86 * down, 0, 0));
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1 : -1;
            r.arms[i].localRotation = Quaternion.Euler(-165 * down + Mathf.Sin(t * 45 + i * 3) * 30 * flail, 0, side * 25 * down);
            r.legs[i].localRotation = Quaternion.Euler(-side * 28 * flail + Mathf.Max(0, Mathf.Sin(t * 9 + i * 3)) * 35 * down * (1 - flail), 0, side * 9 * down);
        }
        if (was < .3f && t >= .3f) { shake = .25f; Burst(player.position + Vector3.back * 1.5f, C(0xE8D8A8), 14, 5); }
        stars.gameObject.SetActive(t > .35f && t < 2.2f);
        stars.SetPositionAndRotation(Treadmill + new Vector3(0, Mathf.Lerp(3.2f, 1.6f, down), -2.2f * down), Quaternion.Euler(0, t * 260, 0));
        if (t < 2.3f) return;
        fallen = -1;
        stars.gameObject.SetActive(false);
    }

    void UpdateTraining(float dt)
    {
        if ((payIn -= dt) <= 0) { payIn += 1; Rules.PayTraining(save); }
        if (cueLeft > 0)
        {
            if ((cueLeft -= dt) > 0) return;
            Fall("놓쳤어요! 일어나서 다시 달려요");
        }
        else if ((cueIn -= dt) <= 0) { cueLeft = CueTime; sound.PlayOneShot(sPick); }
    }

    void TapTraining()
    {
        if (!CanTrain || fallen >= 0) return;
        if (cueLeft <= 0) { Fall("너무 빨라요! 신호가 뜨면 눌러요"); return; } // so tapping all the time does not help
        NextCue();
        bool great = UnityEngine.Random.value < Rules.TrainGreat, level = Rules.TrainHit(save, great);
        Burst(player.position + Vector3.up * 2, C(great ? 0xFFE14D : 0x6BF07F), great ? 24 : 12, 6);
        sound.PlayOneShot(level ? sHatch : sBuy);
        Say(level ? $"훈련 성공! 속도 {PlayerSpeed:0.#}" : great ? "대성공! 두 칸이 찼어요" : "성공! 한 칸이 찼어요");
        Persist();
    }

    void BuySpeed()
    {
        double cost = Rules.SpeedCost(save.speedLv);
        if (save.speedLv >= Rules.SpeedCap(save) || save.coins < cost) return;
        save.coins -= cost; save.speedLv++;
        sound.PlayOneShot(sBuy);
        Persist();
    }

    void BuyGate()
    {
        int b = save.biomes;
        if (b >= Rules.Regions || save.coins < Rules.GateCost[b]) return;
        save.coins -= Rules.GateCost[b]; save.biomes++;
        RefreshGate();
        sound.PlayOneShot(sHatch);
        Say($"{Rules.Biome[b]} 열림!");
        Persist();
    }

    void Persist()
    {
        saveTimer = 0;
        PlayerPrefs.SetString("save", JsonUtility.ToJson(save));
        PlayerPrefs.Save();
    }

    void OnApplicationPause(bool paused) { if (paused && save != null) Persist(); }
    void OnApplicationQuit() => Persist();

    // ---------- helpers ----------
    static float Dist(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    static int Region(float z) => Mathf.Clamp(Mathf.FloorToInt(z / ZoneLen), 0, Rules.Regions - 1);

    void Step(Transform t, Vector3 to)
    {
        Vector3 d = to - t.position; d.y = 0;
        if (d.sqrMagnitude > 1e-6f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(d), .25f);
        t.position = Flat(to);
    }

    RunCycle run;

    void AnimateRun(float speed, bool airborne, float dt)
    {
        run.Advance(speed, airborne, dt);
        run.Pose(save.hero, rigs[player], Time.time);
    }

    void Bit(Vector3 at, Color c, Vector3 v, float life, float size, bool round)
    {
        if (bits.Count > 150) return;
        var g = Art.Bit(c, round).transform;
        g.position = at; g.localScale = Vector3.one * size;
        bits.Add((g, v, life));
    }

    void Burst(Vector3 at, Color c, int n, float speed)
    {
        for (int i = 0; i < n; i++)
        {
            Vector3 v = UnityEngine.Random.onUnitSphere * speed; v.y = Mathf.Abs(v.y);
            Bit(at, c, v, .7f, .35f, i % 2 == 0);
        }
    }

    void UpdateBits(float dt)
    {
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var (t, v, life) = bits[i];
            if ((life -= dt) <= 0) { Destroy(t.gameObject); bits.RemoveAt(i); continue; }
            t.position += v * dt;
            t.Rotate(200 * dt, 160 * dt, 0);
            if (life < .3f) t.localScale *= 1 - 4 * dt;
            bits[i] = (t, v, life);
        }
    }

    // Runs after every camera move. Things that only seem to be in the picture must be drawn too, so look for them more widely.
    void LateUpdate()
    {
        Art.Curve(panel == "crack" || panel == "meet" || panel == "deco" ? 0 : focus3.z, heist == 0);
        cam.cullingMatrix = Matrix4x4.Perspective(cam.fieldOfView, cam.aspect * 1.7f, cam.nearClipPlane, cam.farClipPlane) * cam.worldToCameraMatrix;
    }

    void MoveCamera(float k)
    {
        Vector3 p = player.position; p.y = 0;
        if (caught >= 0 && caught < 1.35f) p = caughtAt + Vector3.up * Mathf.Max(0, caught - .55f) * 6;
        else if (caught >= 0) p = homeAt;
        if (Dist(focus3, p) > 60) k = 1; // a jump home, not a flight over every region
        focus3 = Vector3.Lerp(focus3, p, k); // follow the player smoothly, turn at once
        cam.transform.rotation = Quaternion.Euler(camPitch, camYaw, 0);
        Vector3 eye = focus3 + Vector3.up * 3.24f - cam.transform.forward * 16.07f;
        eye.y = Mathf.Max(eye.y, .8f);
        cam.transform.position = eye;
        if ((shake -= Time.deltaTime) > 0) cam.transform.position += UnityEngine.Random.insideUnitSphere * shake * .8f;
        sky.position = Flat(cam.transform.position);
    }

    void Say(string s) { toast = s; toastUntil = Time.time + 3; }

    static string Num(double n)
    {
        if (n >= 1e12) return (n / 1e12).ToString("0.#") + "조";
        if (n >= 1e8) return (n / 1e8).ToString("0.#") + "억";
        if (n >= 1e4) return (n / 1e4).ToString("0.#") + "만";
        return Math.Floor(n).ToString("0");
    }

    // ---------- input: floating joystick plus buttons that work with a second finger ----------
    void ReadInput()
    {
        joyDir = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        bool held = false, looking = false;
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began) Press(t.position, t.fingerId);
            if (t.fingerId == finger && t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) { held = true; Drag(t.position); }
            if (t.fingerId == lookFinger && t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) { looking = true; Look(t.position); }
        }
        if (Input.touchCount == 0)
        {
            if (Input.GetMouseButtonDown(1)) { lookFinger = 98; lookLast = Input.mousePosition; }
            if (lookFinger == 98 && Input.GetMouseButton(1) || lookFinger == 99 && Input.GetMouseButton(0)) { looking = true; Look(Input.mousePosition); }
            if (Input.GetMouseButtonDown(0)) Press(Input.mousePosition, 99);
            if (finger == 99 && Input.GetMouseButton(0)) { held = true; Drag(Input.mousePosition); }
        }
        if (!held) finger = -1;
        if (!looking) lookFinger = -1;
        joyDir = panel == "" ? Vector2.ClampMagnitude(joyDir, 1) : Vector2.zero;
        if (Input.GetKeyDown(KeyCode.Space)) Jump();
        if (Input.GetKeyDown(KeyCode.E)) UseTool();
        if (Input.GetKeyDown(KeyCode.F)) Steal();
        if (Input.GetKeyDown(KeyCode.Q)) LayEgg();
        if (Input.GetKeyDown(KeyCode.Escape)) Back();
    }

    void Press(Vector2 p, int id)
    {
        if (story >= 0 && panel == "")
        {
            if (++story >= Story.Length) { story = -1; save.seenIntro = true; Persist(); }
            return;
        }
        var g = new Vector2(p.x, Screen.height - p.y) / GuiScale;
        foreach (var b in buttons) if (b.r.Contains(g)) { b.a(); return; }
        if (panel == "crack") return;
        if (panel == "deco") { PickDeco(p); finger = id; return; }
        if (panel != "") return;
        if (Training) TapTraining();
        if (p.x > Screen.width * .5f) { if (lookFinger < 0) { lookFinger = id; lookLast = p; } } // right half turns the view, left half walks
        else if (finger < 0) { finger = id; joyFrom = p; }
    }

    void Look(Vector2 p)
    {
        Vector2 d = (p - lookLast) / GuiScale;
        lookLast = p;
        if (panel != "" || caught >= 0) return;
        camYaw = Mathf.Repeat(camYaw + d.x * .28f + 180, 360) - 180;
        camPitch = Mathf.Clamp(camPitch - d.y * .18f, 6, 60);
    }

    void Drag(Vector2 p)
    {
        if (panel == "deco") MoveDeco(p);
        else joyDir = (p - joyFrom) / (90 * GuiScale);
    }
}
