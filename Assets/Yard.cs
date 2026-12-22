using System.Collections.Generic;
using UnityEngine;

// The base in two parts: nests for eggs in the middle, and a fenced yard where hatched pets walk about.
public partial class Game
{
    const float PenL = -34, PenR = -11.5f, PenN = -3.5f, PenS = -27, GateN = -14, GateS = -18.5f;
    static readonly Vector3 PenMid = new Vector3((PenL + PenR) / 2, 0, (PenN + PenS) / 2);

    class Walker { public Transform t; public Vector3 pos, goal; public float wait, turn = 180, showUntil; }
    readonly Dictionary<int, Walker> herd = new Dictionary<int, Walker>(); // by pet id
    readonly Dictionary<int, GameObject> eggGos = new Dictionary<int, GameObject>();

    static Vector3 NestPos(int i) => new Vector3((i % 5 - 2) * 4.2f, .3f, -9 - i / 5 * 4.5f);
    static bool InPen(Vector3 p) => p.x > PenL - 1 && p.x < PenR && p.z < PenN && p.z > PenS;
    static Vector3 PenSpot() => new Vector3(Random.Range(PenL + 1.8f, PenR - 1.8f), 0, Random.Range(PenS + 1.8f, PenN - 1.8f));

    // Navigation stays on the ground plane while the model floats above the fence.
    Walker Place(int i, Vector3 at)
    {
        var p = save.friends[i];
        if (herd.TryGetValue(p.id, out var w)) Destroy(w.t.gameObject);
        herd[p.id] = w = new Walker { t = Art.Pet(p.kind, p.look, 1.25f * WorldPetScale), pos = Flat(at), goal = PenSpot(), wait = Random.Range(.8f, 2.5f) };
        w.t.SetPositionAndRotation(w.pos + PetHover, Quaternion.Euler(0, 180, 0)); // face the camera
        w.t.gameObject.SetActive(p.id != save.companion);
        return w;
    }

    void ShowFriend(int i) => Place(i, PenSpot());

    // Makes what stands in the base match the save.
    void SyncYard()
    {
        foreach (var e in save.eggs) if (!eggGos.ContainsKey(e.id)) eggGos[e.id] = Art.Egg(e.kind, null, NestPos(e.nest));
        if (eggGos.Count > save.eggs.Count)
            foreach (int id in new List<int>(eggGos.Keys)) if (!save.eggs.Exists(e => e.id == id)) { Destroy(eggGos[id]); eggGos.Remove(id); }
        for (int i = 0; i < save.friends.Count; i++) if (!herd.ContainsKey(save.friends[i].id)) ShowFriend(i);
        if (herd.Count > save.friends.Count)
            foreach (int id in new List<int>(herd.Keys)) if (!save.friends.Exists(f => f.id == id)) { Destroy(herd[id].t.gameObject); herd.Remove(id); }
    }

    // Hatching happens only when the player taps a ready egg: it rises to the middle of the picture,
    // cracks slowly, bursts, and the pet comes out. Stage is the place in the air where that is shown.
    static readonly Vector3 Stage = new Vector3(0, 9, -14);
    const float RiseTime = .9f, BurstTime = 4.2f, OutTime = 1.5f;
    readonly Dictionary<int, int> cracks = new Dictionary<int, int>();
    bool born; // the open window shows a pet that has just come out
    Vector3 riseFrom, eyeFrom; Quaternion lookFrom;

    bool Ripe(Pet e) => Rules.HatchLeft(e) <= 0;

    void WakeEgg(Pet e)
    {
        int i = save.eggs.IndexOf(e);
        if (i < 0 || !Ripe(e) || panel != "" || caught >= 0 || heist > 0) return;
        if (save.friends.Count >= Rules.Slots(save)) { Say("울타리가 꽉 찼어요. 펫을 보내거나 합성해 주세요!"); return; }
        SyncYard();
        riseFrom = NestPos(e.nest); eyeFrom = cam.transform.position; lookFrom = cam.transform.rotation;
        focus = i; toastUntil = 0; cardUntil = 0;
        Open("crack");
    }

    // How far the camera stands so that something this tall fills a bit more than half the picture.
    static Vector3 StageEye(float tall) => new Vector3(0, tall * .12f, -tall * 1.7f);

    void UpdateCrack()
    {
        var e = save.eggs[focus]; var t = eggGos[e.id].transform;
        float tall = Art.EggSize(e.kind) * 1.5f, up = Mathf.SmoothStep(0, 1, panelTime / RiseTime);
        float shake = Mathf.Clamp01((panelTime - RiseTime) / (BurstTime - RiseTime));
        // it shakes in fits, a little harder each time, and stands still in between
        float fit = Mathf.Max(0, Mathf.Sin((panelTime - RiseTime) * Mathf.PI * 2 / 1.1f)) * (panelTime > RiseTime ? 1 : 0);
        if (shake > .85f) fit = 1;
        t.position = Vector3.Lerp(riseFrom, Stage, up) + Vector3.right * (Mathf.Sin(Time.time * 55) * .05f * fit * shake * tall);
        t.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 34) * (3 + 11 * shake) * fit);
        Vector3 mid = Stage + Vector3.up * tall / 2, eye = mid + StageEye(tall) * (1 - .12f * shake);
        cam.transform.position = Vector3.Lerp(eyeFrom, eye, up);
        cam.transform.rotation = Quaternion.Slerp(lookFrom, Quaternion.LookRotation(mid - eye), up);
        if (panelTime > RiseTime) CrackTo(e, 1 + (int)(shake * Art.CrackSteps));
        if (panelTime < BurstTime) return;
        save.metFirst = true;
        focus = OpenEgg(focus);
        cardUntil = 0;
        Open("meet");
        born = true;
        Persist();
    }

    // The pet grows out of the shell while the camera moves up to it.
    void UpdateBorn(Walker w)
    {
        float full = 1.25f * WorldPetScale, k = Mathf.Clamp01(panelTime / OutTime), grow = 1 - Mathf.Pow(1 - k, 3);
        float hop = Mathf.Sin(k * Mathf.PI) * .2f;
        Vector3 mid = Stage + Vector3.up * .5f;
        w.t.gameObject.SetActive(true);
        w.t.localScale = Vector3.one * full * Mathf.Lerp(.15f, 1, grow);
        w.t.SetPositionAndRotation(mid + Vector3.up * hop, Quaternion.Euler(0, 180 + (1 - grow) * 720, 0));
        Vector3 near = new Vector3(0, 2.2f, -7.5f) * WorldPetScale, far = StageEye(2.6f);
        cam.transform.position = mid + Vector3.Lerp(far, near, Mathf.SmoothStep(0, 1, k));
        cam.transform.LookAt(mid + Vector3.up * .1f * WorldPetScale);
    }

    void Settle()
    {
        born = false;
        if (focus < save.friends.Count) Place(focus, PenMid);
        vel = Vector3.zero;
    }

    void CrackTo(Pet e, int count)
    {
        cracks.TryGetValue(e.id, out int n);
        for (; n < Mathf.Min(count, Art.CrackSteps); n++) { Art.Crack(eggGos[e.id].transform, n); sound.PlayOneShot(sPick, .5f); }
        cracks[e.id] = n;
    }

    // The top flies off, the bottom drops away, splinters all around.
    void Shatter(Pet e, Vector3 at)
    {
        if (eggGos.TryGetValue(e.id, out var go)) { Destroy(go); eggGos.Remove(e.id); }
        cracks.Remove(e.id);
        float side = Random.value < .5f ? -1 : 1;
        Art.Shell(e.kind, true, at).gameObject.AddComponent<ShellPiece>().Throw(new Vector3(side * 3, 8, 3), new Vector3(200, 60, side * -260), 1.6f);
        Art.Shell(e.kind, false, at).gameObject.AddComponent<ShellPiece>().Throw(new Vector3(side * -1.5f, 1, 2), new Vector3(60, 0, side * 90), 1.6f);
        for (int i = 0; i < 3; i++) Burst(at + Vector3.up * (.5f + i * .6f), i == 1 ? Color.white : Art.EggColor(e.kind), 12, 7);
    }

    void UpdateYard(float dt)
    {
        SyncYard();
        foreach (var e in save.eggs) // a ready egg waits for the player and wiggles
            eggGos[e.id].transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 18) * (Ripe(e) ? 8 : 2));
        if (Rules.Lead(save)) { RefreshBuddy(); Persist(); } // the first pet, or after the last one was sold
        if (player.position.z > 45) return; // nobody is looking
        foreach (var p in save.friends)
        {
            var w = herd[p.id];
            if (p.id == save.companion) continue;
            float left = w.showUntil - Time.time;
            Vector3 off = Vector3.zero;
            if (left > 0 && Rules.Fused(p.kind)) Debut(p.kind - Rules.FusionStart, left, w.pos + PetHover, ref off, ref w.turn);
            else if ((w.wait -= dt) > 0)
            {
                Vector3 look = player.position - w.pos;
                if (look.sqrMagnitude < 20) w.turn = Mathf.LerpAngle(w.turn, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 6 * dt); // says hello
            }
            else
            {
                Vector3 d = w.goal - w.pos; bool home = InPen(w.pos);
                w.pos = Vector3.MoveTowards(w.pos, w.goal, (home ? 2.4f : 8) * dt);
                w.turn = Mathf.LerpAngle(w.turn, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 8 * dt);
                if (d.sqrMagnitude < .1f) { w.wait = Random.Range(1f, 4.5f); w.goal = PenSpot(); }
            }
            if (InPen(w.pos))
            {
                foreach (var o in herd.Values) // pets keep out of each other
                {
                    Vector3 gap = w.pos - o.pos; float m = gap.magnitude;
                    if (o != w && m < 2 && m > .01f) w.pos += gap / m * (2 - m) * Mathf.Min(1, 3 * dt);
                }
                w.pos.x = Mathf.Clamp(w.pos.x, PenL + 1.2f, PenR - 1.2f); w.pos.z = Mathf.Clamp(w.pos.z, PenS + 1.2f, PenN - 1.2f);
            }
            w.t.SetPositionAndRotation(w.pos + PetHover + off, Quaternion.Euler(0, w.turn, 0));
            Glitter(w.t.position, Rules.Tier(p.kind));
        }
    }

    // The fence stops the player except at the gate; jumping over is allowed.
    Vector3 Fence(Vector3 from, Vector3 to)
    {
        if (py > .9f || InPen(from) == InPen(to)) return to;
        bool gate = to.z < GateN && to.z > GateS && from.z < GateN && from.z > GateS;
        if (gate) return to;
        var a = new Vector3(to.x, to.y, from.z); if (InPen(a) == InPen(from)) return a;
        var b = new Vector3(from.x, to.y, to.z); if (InPen(b) == InPen(from)) return b;
        return from;
    }

    Pet NearEgg()
    {
        Pet best = null; float d = 2.3f;
        foreach (var e in save.eggs) { float m = Dist(player.position, NestPos(e.nest)); if (m < d) { d = m; best = e; } }
        return best;
    }

    void RushEgg(Pet egg)
    {
        double cost = Rules.RushCost(egg);
        if (save.friends.Count >= Rules.Slots(save)) { Say("울타리가 꽉 찼어요. 펫을 보내거나 합성해 주세요!"); return; }
        if (save.coins < cost) { sound.PlayOneShot(sCaught); Say($"{Num(System.Math.Ceiling(cost - save.coins))} 코인만 더 모으면 돼요!"); return; }
        if (confirm != 1000 + egg.id) { confirm = 1000 + egg.id; return; } // first tap asks, second tap pays
        confirm = -2;
        if (Rules.Rush(save, egg)) { sound.PlayOneShot(sBuy); WakeEgg(egg); }
    }

    void BuyNest()
    {
        if (save.moreNests >= Rules.MoreNestsMax) return;
        double cost = Rules.NestCost(save);
        if (save.coins < cost) { sound.PlayOneShot(sCaught); Say($"{Num(System.Math.Ceiling(cost - save.coins))} 코인만 더 모으면 돼요!"); return; }
        if (confirm != 77) { confirm = 77; return; } // first tap asks, second tap buys
        confirm = -2;
        Rules.BuyNest(save);
        RefreshBase();
        sound.PlayOneShot(sBuy);
        Say($"알 둥지가 {Rules.Nests(save)}개가 됐어요!");
        Persist();
    }
}

// A piece of a broken egg: flies, falls, lies still and shrinks away. It goes on while a window is open.
public class ShellPiece : MonoBehaviour
{
    Vector3 v, turn; float life; float floor;
    public void Throw(Vector3 speed, Vector3 spin, float seconds) { v = speed; turn = spin; life = seconds; floor = 0; }
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if ((life -= dt) <= 0) { Destroy(gameObject); return; }
        if (v != Vector3.zero) v += Vector3.down * 22 * dt;
        transform.position += v * dt;
        if (transform.position.y < floor) { transform.position = new Vector3(transform.position.x, floor, transform.position.z); v = Vector3.zero; turn = Vector3.zero; }
        transform.Rotate(turn * dt);
        if (life < .35f) transform.localScale *= 1 - 5 * dt;
    }
}

public static partial class Art
{
    public static void Pen(Transform w, float l, float r, float n, float s, float gateN, float gateS)
    {
        Color post = C(0xFFF8EC), rail = C(0xE9B878), leaf = C(0x58B947);
        Box(w, V((l + r) / 2, .02f, (n + s) / 2), V(r - l, .12f, n - s), C(0x8FD45E), default, 0, 1);
        void Row(float x0, float z0, float x1, float z1)
        {
            float len = Mathf.Abs(x1 - x0) + Mathf.Abs(z1 - z0); int k = Mathf.Max(1, Mathf.RoundToInt(len / 2)); bool wide = x0 != x1;
            for (int i = 0; i <= k; i++) { var p = V(Mathf.Lerp(x0, x1, i / (float)k), 0, Mathf.Lerp(z0, z1, i / (float)k)); Box(w, p + V(0, .65f, 0), V(.35f, 1.3f, .35f), post); Box(w, p + V(0, 1.35f, 0), V(.28f, .28f, .28f), post, V(45, 0, 45)); }
            for (int i = 0; i < 2; i++) Box(w, V((x0 + x1) / 2, .5f + i * .45f, (z0 + z1) / 2), wide ? V(len, .18f, .14f) : V(.14f, .18f, len), rail);
        }
        Row(l, n, r, n); Row(l, s, r, s); Row(l, s, l, n); Row(r, n, r, gateN); Row(r, gateS, r, s);
        foreach (float z in new[] { gateN, gateS }) { Box(w, V(r, 1.6f, z), V(.55f, 3.2f, .55f), C(0xB97B45)); Ball(w, V(r, 3.4f, z), V(.9f, .9f, .9f), C(0xFFB338)); }
        Box(w, V(r, 3.1f, (gateN + gateS) / 2), V(.35f, .7f, gateN - gateS), C(0xE8483F));
        // a pond, hay and bushes
        Ball(w, V(l + 5, .06f, s + 5), V(6.5f, .12f, 5), C(0xF3E2B0)); Ball(w, V(l + 5, .1f, s + 5), V(5.4f, .14f, 4), C(0x66CFF5), default, .3f);
        for (int i = 0; i < 3; i++) Box(w, V(r - 3 - i * 1.5f + (i == 2 ? 2.2f : 0), i == 2 ? 1.5f : .5f, s + 2), V(1.4f, 1, 1.1f), C(0xF2C94C), V(0, i * 7, 0));
        for (int i = 0; i < 9; i++) { var p = V(l + 2 + i * 2.5f, .3f, i % 2 == 0 ? n - 1 : s + 1); Ball(w, p, V(1.3f, .9f, 1), Shade(leaf, .9f + i % 3 * .1f)); Ball(w, p + V(.2f, .4f, .1f), V(.28f, .28f, .28f), C(i % 3 == 0 ? 0xFF86B4 : i % 3 == 1 ? 0xFFE45C : 0xFFFFFF)); }
        JoinAll(w, "pen");
    }
}
