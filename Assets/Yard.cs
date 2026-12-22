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

    // ---------- hatching: only when the player taps a ready egg ----------
    // The egg rises to the middle of the picture. Something pecks from inside, the egg rocks and hairlines spread; the top is pushed
    // open, tips over the edge and falls; the pet looks out, looks around and hops up while the rest of the shell drops away.
    static readonly Vector3 Stage = new Vector3(0, 9, -14); // the place in the air where that is shown
    const float ZoomTime = .9f, BurstTime = 4.5f, OutTime = 3.1f;
    static readonly float[] Pecks = { .1f, .85f, 1.4f, 1.9f, 2.25f, 2.55f, 2.8f, 3 }; // seconds after the camera has arrived
    bool born; // the open window shows a pet that has just come out
    Transform shellTop, shell, shellGlow;
    int pecked, shellKind; float tipSide;
    Vector3 shellAt, eyeFrom; Quaternion lookFrom;

    bool Ripe(Pet e) => Rules.HatchLeft(e) <= 0;

    void WakeEgg(Pet e)
    {
        int i = save.eggs.IndexOf(e);
        if (i < 0 || !Ripe(e) || panel != "" || caught >= 0 || heist > 0) return;
        if (save.friends.Count >= Rules.Slots(save)) { Say("울타리가 꽉 찼어요. 펫을 보내거나 합성해 주세요!"); return; }
        SyncYard();
        shellAt = NestPos(e.nest); shellKind = e.kind; pecked = 0; tipSide = Random.value < .5f ? -1 : 1;
        shell = Art.Shell(e.kind, false); shellTop = Art.Shell(e.kind, true); // closed they look like the egg
        shellGlow = shell.Find("glow");
        eggGos[e.id].SetActive(false);
        eyeFrom = cam.transform.position; lookFrom = cam.transform.rotation;
        focus = i; toastUntil = 0; cardUntil = 0;
        Open("crack");
        Tip(0, 0);
    }

    // Puts both halves in place: the whole egg leans by rock, the top is open by tip degrees around one end of its edge.
    void Tip(float rock, float tip)
    {
        float size = Art.EggSize(shellKind);
        var lean = Quaternion.Euler(rock * .35f, 0, rock);
        var open = Quaternion.Euler(0, 0, -tipSide * tip);
        Vector3 hinge = new Vector3(tipSide * .56f, Art.BreakY, 0) * size;
        shell.SetPositionAndRotation(shellAt, lean);
        shellTop.SetPositionAndRotation(shellAt + lean * (hinge + open * new Vector3(-tipSide * .56f * size, 0, 0)), lean * open);
    }

    void DropChips(int n, float speed)
    {
        float size = Art.EggSize(shellKind);
        for (int i = 0; i < n; i++)
        {
            float a = Random.Range(-2.6f, -.5f); // the side the camera sees
            var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var chip = Art.Chip(shellKind, Random.Range(.05f, .12f) * size);
            chip.SetPositionAndRotation(shellAt + (way * .6f + Vector3.up * Art.BreakY) * size, Random.rotation);
            chip.gameObject.AddComponent<ShellPiece>().Throw(way * Random.Range(.3f, 1) * speed + Vector3.up * Random.Range(.2f, 1) * speed, Random.insideUnitSphere * 500, 6);
        }
    }

    void UpdateCrack()
    {
        float size = Art.EggSize(shellKind), up = Mathf.SmoothStep(0, 1, panelTime / ZoomTime), t = panelTime - ZoomTime;
        shellAt = Vector3.Lerp(NestPos(save.eggs[focus].nest), Stage, up);
        Vector3 mid = Stage + Vector3.up * .8f * size, eye = mid + new Vector3(0, .6f, -2.9f) * size;
        cam.transform.position = Vector3.Lerp(eyeFrom, eye, up);
        cam.transform.rotation = Quaternion.Slerp(lookFrom, Quaternion.LookRotation(mid - eye), up);
        while (pecked < Pecks.Length && t >= Pecks[pecked])
        {
            Art.Crack(shell, pecked++, Pecks.Length);
            if (pecked > 2) DropChips(1 + pecked / 4, 1.2f);
            sound.PlayOneShot(sPick, .25f + pecked * .05f);
        }
        // every peck makes the egg rock once, and it swings out like a heavy thing on a round foot
        float since = pecked > 0 ? t - Pecks[pecked - 1] : 0, rock = (2 + pecked * .6f) * Mathf.Exp(-5 * since) * Mathf.Sin(since * 19) * (pecked % 2 == 0 ? 1 : -1);
        float push = Mathf.Clamp01((t - 3.05f) / (BurstTime - ZoomTime - 3.05f)); // two tries to lift the top
        Tip(pecked > 0 ? rock : 0, push * 3 + Mathf.Abs(Mathf.Sin(push * Mathf.PI * 2)) * 5);
        if (panelTime < BurstTime) return;
        foreach (Transform c in shell) if (c.name == "crack") Destroy(c.gameObject);
        DropChips(9, 2.2f);
        save.metFirst = true;
        focus = OpenEgg(focus);
        cardUntil = 0;
        Open("meet");
        born = true;
        UpdateBorn(herd[save.friends[focus].id]);
        Persist();
    }

    void UpdateBorn(Walker w)
    {
        float t = panelTime, size = Art.EggSize(shellKind);
        // the top: pushed over its edge, then it turns over and falls out of the picture
        const float Over = .5f;
        if (t < Over) Tip(0, 3 + 72 * (t / Over) * (t / Over));
        else
        {
            float f = Mathf.Min(t - Over, 2);
            shellTop.SetPositionAndRotation(shellAt + new Vector3(tipSide * (.415f + 1.1f * f) * size, 1.306f * size - 7 * f * f, 0), Quaternion.Euler(-40 * f, 0, -tipSide * (75 + 260 * f)));
        }
        if (shellGlow) { shellGlow.localScale *= Mathf.Exp(-4 * Time.deltaTime); if (t > 1) Destroy(shellGlow.gameObject); }

        // the pet: as large as the egg has room for; it has its own size again after the window
        float big = 1.25f * WorldPetScale * 1.15f * size;
        float rise = Mathf.SmoothStep(0, 1, (t - .25f) / .7f), hop = Mathf.Clamp01((t - 2.15f) / .5f);
        float curled = Mathf.Lerp(Mathf.Lerp(.55f, .8f, rise), 1, hop); // it fits into the shell and stretches when it comes out
        float look = t > 1.05f && t < 1.95f ? Mathf.Sin((t - 1.05f) / .9f * Mathf.PI * 2) * 38 : 0;
        Vector3 inside = new Vector3(0, Mathf.Lerp(.28f, .36f, rise) * size, 0), front = new Vector3(0, .5f * size, 0);
        Vector3 at = shellAt + Vector3.Lerp(inside, front, hop) + Vector3.up * (4 * hop * (1 - hop) * .35f + Mathf.Sin(t * 2.5f) * .03f * hop) * size;
        float crouch = t < 2.15f ? Mathf.Clamp01((t - 1.95f) / .2f) * .16f : -.08f * Mathf.Sin(hop * Mathf.PI);
        w.t.gameObject.SetActive(true);
        w.t.localScale = new Vector3(1 + crouch * .5f, 1 - crouch, 1 + crouch * .5f) * big * curled;
        w.t.SetPositionAndRotation(at, Quaternion.Euler(0, 180 + look, 0));
        // the lower half is kicked away and drops
        float drop = Mathf.Clamp(t - 2.2f, 0, 2);
        shell.SetPositionAndRotation(shellAt + new Vector3(-tipSide * .5f * drop, -7 * drop * drop, 0), Quaternion.Euler(30 * drop, 0, tipSide * 80 * drop));

        Vector3 mid = shellAt + Vector3.up * .8f * size, eye = mid + new Vector3(0, .6f, -2.9f) * size;
        float zoom = big / 1.25f, near = Mathf.SmoothStep(0, 1, (t - 2.2f) / .85f);
        Vector3 petAt = shellAt + front, petEye = petAt + new Vector3(0, 2.2f, -7.5f) * zoom;
        cam.transform.position = Vector3.Lerp(eye, petEye, near);
        cam.transform.rotation = Quaternion.Slerp(Quaternion.LookRotation(mid - eye), Quaternion.LookRotation(petAt + Vector3.up * .1f * zoom - petEye), near);
    }

    void Settle()
    {
        born = false;
        Destroy(shell.gameObject); Destroy(shellTop.gameObject);
        if (focus < save.friends.Count) Place(focus, PenMid);
        vel = Vector3.zero;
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

// A splinter of a broken egg: flies, bounces a little, lies still and shrinks away. It goes on while a window is open.
public class ShellPiece : MonoBehaviour
{
    Vector3 v, turn; float life;
    public void Throw(Vector3 speed, Vector3 spin, float seconds) { v = speed; turn = spin; life = seconds; }
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if ((life -= dt) <= 0) { Destroy(gameObject); return; }
        if (life < .4f) transform.localScale *= 1 - 5 * dt;
        if (v == Vector3.zero) return;
        v += Vector3.down * 14 * dt;
        transform.position += v * dt;
        transform.Rotate(turn * dt);
        if (transform.position.y > .04f || v.y > 0) return;
        transform.position = new Vector3(transform.position.x, .04f, transform.position.z);
        if (v.y < -1.5f) { v = new Vector3(v.x * .5f, -v.y * .3f, v.z * .5f); turn *= .5f; }
        else { v = Vector3.zero; transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0); }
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
