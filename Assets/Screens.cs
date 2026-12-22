using System.Collections.Generic;
using UnityEngine;

// The display: buttons, windows, picture book, laboratory and base decorating.
public partial class Game
{
    string panel = ""; // crack, meet, name, dex, kind, full, tools, shop, series, heroes, sell, merge, board, again, lab, deco, quit
    float panelTime, cardUntil;
    int focus, page, series, dexKind, victim, confirm, matA = -1, matB = -1, picked = -1;
    Pet card;
    bool cardNew, fromBook;
    TouchScreenKeyboard keyboard;
    string typed = "";
    List<Deco> draft;
    int draftWall;
    GameObject draftGo;
    GUIStyle style;

    static readonly string[] Names = { "몽실이", "반짝이", "뽀송이", "쪼꼬미", "구름이", "별이", "방울이", "해피" };
    static int[] RareCol => Art.TierCol;

    // ---------- small pictures of friends ----------
    readonly Dictionary<int, Texture2D> portraits = new Dictionary<int, Texture2D>();
    readonly Queue<int> wanted = new Queue<int>();
    Camera lens;

    Texture2D Portrait(int kind, int look) => Portrait(kind * 6 + look);

    Texture2D Portrait(int key) // characters use -1, -2, ...
    {
        if (portraits.TryGetValue(key, out var t)) return t;
        portraits[key] = null;
        wanted.Enqueue(key);
        return null;
    }

    void MakePortrait() // one a frame, so opening the book never stalls
    {
        if (wanted.Count == 0) return;
        int key = wanted.Dequeue();
        if (!lens)
        {
            lens = new GameObject("Lens", typeof(Camera)).GetComponent<Camera>();
            lens.enabled = false;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.clear;
            lens.fieldOfView = 26; lens.farClipPlane = 30;
        }
        var pet = key < 0 ? Art.Hero(-1 - key).root : Art.Pet(key / 6, key % 6, key % 6 == 4 ? .62f : 1);
        pet.SetPositionAndRotation(new Vector3(0, -500, 0), Quaternion.Euler(0, 158, 0));
        lens.transform.position = new Vector3(0, -498, -8.2f);
        lens.transform.LookAt(new Vector3(0, -498.85f, 0));
        var rt = RenderTexture.GetTemporary(160, 160, 24, RenderTextureFormat.ARGB32);
        Shader.SetGlobalFloat("_Dim", 0);
        Art.Curve(0, false); // LateUpdate bends the world again
        lens.targetTexture = rt;
        lens.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(160, 160, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, 160, 160), 0, 0);
        t.Apply(false, true);
        RenderTexture.active = null;
        lens.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        DestroyImmediate(pet.gameObject);
        portraits[key] = t;
    }

    void Picture(Rect r, int kind, int look, bool known)
    {
        var t = Portrait(kind, look);
        if (t) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true, 0, known ? Color.white : new Color(.06f, .08f, .18f, .75f), 0, 0);
    }

    // ---------- windows ----------
    // Returns true while a window is open.
    bool UpdatePanel(float dt)
    {
        if (panel == "") return false;
        panelTime += dt;
        if (panel == "crack")
        {
            UpdateCrack();
        }
        else if (panel == "meet" && focus < save.friends.Count && herd.TryGetValue(save.friends[focus].id, out var s) && !fromBook)
        {
            if (born) { UpdateBorn(s); return true; }
            Vector3 center = s.pos + PetHover;
            s.t.SetPositionAndRotation(center, Quaternion.Euler(0, 180, 0));
            float zoom = s.t.localScale.x / 1.25f;
            Aim(center + new Vector3(0, 2.2f, -7.5f) * zoom, center + Vector3.up * (.1f * zoom));
        }
        else if (panel == "deco") Aim(new Vector3(0, 47, -36), new Vector3(0, 0, -21));
        if (keyboard != null)
        {
            typed = keyboard.text;
            if (keyboard.status == TouchScreenKeyboard.Status.Done) Rename(typed);
            else if (keyboard.status != TouchScreenKeyboard.Status.Visible) keyboard = null;
        }
        else if (panel == "name" && !TouchScreenKeyboard.isSupported)
            foreach (char c in Input.inputString)
                if (c == '\b') typed = typed.Length > 0 ? typed.Substring(0, typed.Length - 1) : "";
                else if (c == '\n' || c == '\r') { Rename(typed); break; }
                else if (typed.Length < 8) typed += c;
        return true;
    }

    void Aim(Vector3 from, Vector3 at) { cam.transform.position = from; cam.transform.LookAt(at); }

    void Open(string p) { panel = p; panelTime = born && p == "meet" ? OutTime : 0; confirm = -2; } // back from naming: the pet is already out
    void Close() { if (born) Settle(); panel = ""; fromBook = false; keyboard = null; MoveCamera(1); }

    void Back()
    {
        if (panel == "kind") Open("dex");
        else if (panel == "series" || panel == "sell") Open("shop");
        else if (panel == "heroes") Open("series");
        else if (panel == "name") Open("meet");
        else if (panel == "deco") EndDeco(false);
        else if (panel == "again") LeaveHeist();
        else if (panel == "" && caught < 0) Open("quit");
        else if (panel != "crack") Close();
    }

    void Quit()
    {
        Persist();
        Application.Quit();
    }

    void OpenFull()
    {
        victim = 0;
        for (int i = 1; i < save.eggs.Count; i++) if (Rules.SellPrice(save.eggs[i]) < Rules.SellPrice(save.eggs[victim])) victim = i;
        Open("full");
    }

    void Rename(string s)
    {
        s = s.Trim();
        if (s.Length > 8) s = s.Substring(0, 8);
        save.friends[focus].name = s;
        keyboard = null;
        Persist();
        Open("meet");
    }

    void SellNow(int index)
    {
        if (confirm != index) { confirm = index; return; } // first tap asks, second tap sells
        double got = Rules.Sell(save, index);
        sound.PlayOneShot(sBuy);
        Say($"{Num(got)} 코인을 받았어요");
        Persist();
        Close();
    }

    void Stamp(int kind, int look)
    {
        if (!Rules.CanStamp(save, kind)) return;
        int i = Rules.UseStamp(save, kind, look);
        Close();
        Born(i, PenMid);
        Visit(i);
        Persist();
    }

    void PickHero(int i)
    {
        if (i == save.hero) return;
        bool had = Rules.HasHero(save, i);
        if (!had && save.coins < Rules.HeroCost[i]) { sound.PlayOneShot(sCaught); Say($"{Num(System.Math.Ceiling(Rules.HeroCost[i] - save.coins))} 코인만 더 모으면 돼요!"); return; }
        if (!had && confirm != i) { confirm = i; return; } // first tap asks, second tap buys
        Rules.PickHero(save, i);
        confirm = -2;
        RefreshHero();
        sound.PlayOneShot(had ? sPick : sHatch);
        Say(had ? $"{Rules.HeroName[i]} 변신!" : $"새 캐릭터 {Rules.HeroName[i]}! 바로 변신했어요");
        Persist();
    }

    void FuseNow()
    {
        int kind = Rules.Fuse(matA, matB);
        if (kind < 0 || Rules.Knows(save, kind)) return;
        if (save.friends.Count >= Rules.Slots(save)) { Say("울타리가 꽉 찼어요. 펫을 보내거나 합성해 주세요!"); return; }
        Rules.Discover(save, kind, 0);
        save.stamps++;
        int i = Rules.AddFriend(save, kind, 0);
        Close();
        Place(i, PenMid).showUntil = Time.time + 5;
        card = save.friends[i]; cardNew = true; cardUntil = Time.time + 6;
        sound.PlayOneShot(sHatch);
        Visit(i);
        Say("새 펫 탄생! 무늬 도장 1개도 받았어요");
        Persist();
    }

    // ---------- decorating ----------
    void StartDeco()
    {
        draft = new List<Deco>();
        foreach (var d in save.deco) draft.Add(new Deco { type = d.type, x = d.x, z = d.z, rot = d.rot, color = d.color });
        draftWall = save.wallColor;
        picked = -1;
        Open("deco");
        ShowDraft();
    }

    void ShowDraft()
    {
        if (draftGo) Destroy(draftGo);
        baseGo.SetActive(false);
        draftGo = new GameObject("Draft");
        for (int i = 0; i < Rules.Nests(save); i++) Put(Art.Disc(C(0xB9813F), 0), draftGo.transform, Flat(NestPos(i)) + Vector3.up * .1f, new Vector3(1.5f, 2, 1.5f));
        for (int x = -32; x <= 32; x += 4) Put(Art.Slab(Color.white, .6f), draftGo.transform, new Vector3(x, .03f, -23), new Vector3(.08f, .06f, 36));
        for (int z = -41; z <= -5; z += 4) Put(Art.Slab(Color.white, .6f), draftGo.transform, new Vector3(0, .03f, z), new Vector3(64, .06f, .08f));
        var house = Put(Art.House(Rules.Stage(save), draftWall), draftGo.transform, new Vector3(0, 0, -51), Vector3.one);
        for (int i = 0; i < draft.Count; i++)
        {
            PlaceDeco(draft[i], draftGo.transform);
            bool bad = Blocked(i);
            if (!bad && i != picked) continue;
            var at = new Vector3(draft[i].x, .15f, draft[i].z);
            Put(Art.Disc(C(bad ? 0xFF3B3B : 0x6BF07F), .6f), draftGo.transform, at, new Vector3(1.8f, 1, 1.8f));
            if (bad) for (int k = -2; k <= 2; k++) Put(Art.Slab(Color.white, .8f), draftGo.transform, at + new Vector3(k * .6f, .1f, 0), new Vector3(.18f, .08f, 2.6f)).rotation = Quaternion.Euler(0, 45, 0);
        }
    }

    bool Blocked(int i)
    {
        var d = draft[i];
        var p = new Vector3(d.x, 0, d.z);
        if (Mathf.Abs(d.x) < 5 && d.z > -7) return true; // the way out
        if (Dist(p, Treadmill) < 3.5f || Dist(p, Board) < 3.5f || Dist(p, Lab) < 3.5f || Dist(p, Shop) < 4) return true;
        for (int s = 0; s < Rules.Nests(save); s++) if (Dist(p, NestPos(s)) < 2.7f) return true;
        for (int j = 0; j < draft.Count; j++) if (j != i && Dist(p, new Vector3(draft[j].x, 0, draft[j].z)) < 2.7f) return true;
        return false;
    }

    bool OnGround(Vector2 screen, out Vector3 p)
    {
        var ray = cam.ScreenPointToRay(screen);
        p = ray.origin + ray.direction * (ray.origin.y / Mathf.Max(.01f, -ray.direction.y));
        return ray.direction.y < 0;
    }

    void PickDeco(Vector2 screen)
    {
        picked = -1;
        if (OnGround(screen, out var p))
            for (int i = 0; i < draft.Count; i++)
                if (Dist(p, new Vector3(draft[i].x, 0, draft[i].z)) < 2.2f) picked = i;
        ShowDraft();
    }

    void MoveDeco(Vector2 screen)
    {
        if (picked < 0 || !OnGround(screen, out var p)) return;
        int x = Mathf.Clamp(Mathf.RoundToInt(p.x / 2) * 2, -32, 32), z = Mathf.Clamp(Mathf.RoundToInt(p.z / 2) * 2, -40, -4);
        if (draft[picked].x == x && draft[picked].z == z) return;
        draft[picked].x = x; draft[picked].z = z;
        ShowDraft();
    }

    bool Owns(int type)
    {
        int st = Rules.Stage(save);
        return type < 5 || type == 5 && st >= 1 || type == 6 && st >= 2 || type == 7 && st >= 4 || type == 8 && save.gifts.Contains(1) || type == 9 && save.gifts.Contains(2) || type == 10 && save.heistWins > 0;
    }

    void AddDeco(int type)
    {
        if (!Owns(type) || draft.Count >= 30) return;
        draft.Add(new Deco { type = type, x = 0, z = -34 });
        picked = draft.Count - 1;
        ShowDraft();
    }

    void EndDeco(bool keep)
    {
        if (keep)
        {
            for (int i = 0; i < draft.Count; i++) if (Blocked(i)) { sound.PlayOneShot(sCaught); Say("빗금 친 가구를 옮겨 주세요"); return; }
            save.deco = draft; save.wallColor = draftWall;
            Persist();
            sound.PlayOneShot(sHatch);
        }
        Destroy(draftGo);
        RefreshBase();
        Close();
    }

    // ---------- drawing ----------
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
        GUI.matrix = Matrix4x4.Scale(Vector3.one * GuiScale);
        buttons.Clear();
        float W = Screen.width / GuiScale;
        float left = Screen.safeArea.xMin / GuiScale + 20, right = Screen.safeArea.xMax / GuiScale - 20;

        if (story >= 0 && panel == "")
        {
            Box(new Rect(0, 0, W, 720), new Color(.1f, .12f, .25f, .88f), 0);
            Text(new Rect(W / 2 - 450, 220, 900, 200), Story[story], 38, Color.white);
            Text(new Rect(W / 2 - 300, 520, 600, 60), "화면을 톡 눌러요", 26, C(0xFFC933));
            return;
        }
        if (panel == "") Field(W, left, right); else Window(W, left, right);
        if (Time.time < toastUntil)
        {
            float y = panel == "" ? 640 : 655, w = Mathf.Min(620, Width(toast, 20) + 48);
            Pill(new Rect(W / 2 - w / 2, y, w, 42));
            Plain(new Rect(W / 2 - w / 2, y, w, 42), toast, 20, Color.white);
        }
    }

    void Coins(float left)
    {
        float w = 74 + Width(Num(save.coins), 25);
        Pill(new Rect(left, 18, w, 42));
        Icon("coin", new Vector2(left + 24, 39), 28);
        Plain(new Rect(left + 44, 18, w - 56, 42), Num(save.coins), 25, Color.white, TextAnchor.MiddleLeft);
    }

    void Field(float W, float left, float right)
    {
        for (int b = 0; b < guards.Length; b++)
        {
            var g = guards[b];
            if (g == null || !g.t.gameObject.activeInHierarchy) continue;
            bool fast = PlayerSpeed > Rules.ChaseSpeed(b, carried >= 0 && carriedFrom == b ? Rules.Tier(carried) : 0);
            Label3D(g.t.position + Vector3.up * 11, Rules.Guard[b], fast ? C(0x9CF09C) : C(0xFF9A8A));
            if (g.rig.awake < .1f)
                for (int i = 0; i < 3; i++)
                    Label3D(g.t.position + new Vector3(4 + i * 1.3f, 7 + i * 1.3f + Mathf.Sin(Time.time * 2 + i) * .3f, -4), "Z", Napping ? C(0xE8C8FF) : C(0x8FE3FF), (Napping ? 36 : 26) + i * 10);
            if (g.stop > 0) Label3D(g.t.position + Vector3.up * 9, "어질어질", C(0xFFE45C), 28);
        }
        if (laid && !laidHeld) Label3D(laid.position + Vector3.up * 3, "내려놓은 알", C(0xFFE08A), 20);
        if (AtBase)
        {
            Label3D(Treadmill + new Vector3(0, 4, 2), "달리기 훈련", C(0xFFD23B), 24);
            Label3D(Shop + Vector3.up * 5.8f, "캐릭터 상점", C(0xFF9EC4), 24);
            if (save.metFirst) Label3D(Board + Vector3.up * 4.2f, "거대 알 작전", C(0xD39BFF), 24);
            Label3D(Lab + Vector3.up * 4.2f, "합성 연구소", C(0x7BFFB0), 22);
            foreach (var e in save.eggs) HatchTag(e);
            Label3D(new Vector3(PenR, 4.6f, (GateN + GateS) / 2), "펫 울타리", C(0x9CF09C), 24);
            foreach (var f in save.friends)
                if (f.id != save.companion && herd.TryGetValue(f.id, out var w) && Dist(player.position, w.pos) < 7) Label3D(w.t.position + Vector3.up * (2.9f * w.t.localScale.x), Rules.Title(f), C(RareCol[Rules.Tier(f.kind)]), 18);
        }
        if (Training)
        {
            bool top = save.speedLv >= Rules.SpeedCap(save);
            var r = new Rect(W / 2 - 210, 100, 420, 124);
            Pill(r);
            Text(new Rect(r.x, r.y + 6, 420, 44), top ? "최고 속도예요!" : $"속도 {PlayerSpeed:0.#} → {Rules.Speed(save.speedLv + 1):0.#}", 30, Color.white);
            for (int i = 0; i < Rules.TrainSteps; i++) Box(new Rect(r.x + 24 + i * 75, r.y + 54, 72, 28), C(top || i < save.train ? 0x6BF07F : 0x1B2340), 10);
            bool poor = !CanTrain;
            double rate = Rules.TrainRate(save.speedLv);
            if (cueLeft > 0 && !poor && fallen < 0)
            {
                float grow = Mathf.Sin(Time.time * 18) * 6;
                var c = new Rect(W / 2 - 150 - grow, 236 - grow, 300 + grow * 2, 84 + grow * 2);
                Box(c, C(0xFF8A3D), 30);
                Text(new Rect(c.x, c.y, c.width, c.height - 12), "지금이야! 눌러요!", 36, Color.white);
                Box(new Rect(W / 2 - 120, 300, 240 * cueLeft / CueTime, 8), Color.white, 4);
            }
            Text(new Rect(r.x, r.y + 86, 420, 38), top ? "더 먼 지역을 열면 또 훈련할 수 있어요" : poor ? "코인이 다 떨어졌어요. 코인을 모아 와요!" : $"1초에 {(rate < 100 ? rate.ToString("0.#") : Num(rate))} 코인 · 신호가 뜨면 눌러요", 20, C(poor && !top ? 0xFF9A8A : 0xFFE45C));
        }

        Coins(left);
        // top centre: weather or the way out
        string top2 = heist == 2 ? $"출구까지 {Mathf.Max(0, player.position.z - ArenaZ - 3):0}" : heist == 1 ? "거대 알에 살금살금 다가가요" : ev >= 0 ? $"{EventName[ev]} · {evLeft:0}초\n{EventHelp[ev]}" : evNext >= 0 ? $"곧 {EventName[evNext]}!" : "";
        if (top2 != "") { var r = new Rect(W / 2 - 180, 18, 360, 58); Pill(r); Plain(r, top2, 19, Color.white); }

        // the way home, because the view can turn
        if (heist == 0 && player.position.z > 4)
        {
            Vector2 c = new Vector2(right - 262, 39);
            float a = Mathf.Atan2(-player.position.x, -player.position.z) * Mathf.Rad2Deg - camYaw;
            Box(new Rect(c.x - 21, c.y - 21, 42, 42), carried >= 0 ? C(0x2FB67C) : Ink, 21);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(a, c * GuiScale);
            Plain(new Rect(c.x - 20, c.y - 22, 40, 40), "▲", 22, Color.white);
            GUI.matrix = m;
            Text(new Rect(c.x - 60, c.y + 22, 120, 24), $"기지 {player.position.z:0}", 16, Color.white);
        }

        if (heist == 0)
        {
            bool max = save.speedLv >= Rules.SpeedCap(save);
            double cost = Rules.SpeedCost(save.speedLv);
            Price(new Rect(right - 222, 18, 222, 42), "speed", $"속도 {PlayerSpeed:0.#}", max ? "최고" : Num(cost), !max && save.coins >= cost, BuySpeed);
            if (save.biomes < Rules.Regions)
            {
                double gateCost = Rules.GateCost[save.biomes];
                Price(new Rect(right - 222, 68, 222, 42), "lock", Rules.Biome[save.biomes], Num(gateCost), save.coins >= gateCost, BuyGate);
            }
            float mx = left; // a row of small round menu buttons
            void Menu(string icon, string label, System.Action a) { Tile(new Rect(mx, 72, 50, 50), icon, label, a); mx += 60; }
            Menu("book", "도감", () => { page = 0; Open("dex"); });
            if (AtBase && caught < 0)
            {
                if (carried < 0) Menu("shop", "상점", () => Open("shop"));
                if (save.friends.Count > 1) Menu("merge", "합성", OpenMerge);
                Menu("house", "꾸미기", StartDeco);
                if (save.returns > 0) Menu("toy", "장난감", () => Open("tools"));
            }
            if (save.pending.Count > 0) Menu("egg", "새 알", OpenFull);
            if (save.goal >= 0)
            {
                int k = save.goal / 6, l = save.goal % 6;
                Pill(new Rect(left, 178, 236, 54));
                Picture(new Rect(left + 8, 181, 48, 48), k, l, save.dex.Contains(save.goal));
                Plain(new Rect(left + 62, 182, 170, 24), Rules.Title(k, l), 17, C(0xFFE08A), TextAnchor.MiddleLeft);
                Plain(new Rect(left + 62, 205, 172, 22), save.dex.Contains(save.goal) ? "만났어요!" : (Rules.Fused(k) ? "합성 연구소" : Rules.Biome[Rules.RegionOf(k)]) + (save.stamps > 0 ? $" · 도장 {save.stamps}개" : $" · 도장까지 {10 - save.hatched % 10}알"), 14, Color.white, TextAnchor.MiddleLeft);
            }
            // what stands next to the player
            if (AtBase && caught < 0 && carried < 0)
            {
                string s = null; System.Action act = null;
                Pet near = NearEgg();
                if (save.metFirst && Dist(player.position, Board) < 4) { s = "거대 알 작전 보기"; act = () => Open("board"); }
                else if (Dist(player.position, Shop) < 4) { s = "캐릭터 상점 열기"; act = () => Open("shop"); }
                else if (Dist(player.position, Lab) < 4) { s = "합성 연구소 열기"; act = () => { matA = matB = -1; if (Rules.Stage(save) >= 3) Open("lab"); else OpenMerge(); }; }
                else if (near != null && Ripe(near)) { s = "알 깨우기"; act = () => WakeEgg(near); }
                else if (near != null) { s = $"{(confirm == 1000 + near.id ? "정말 열까요?" : "지금 부화")} {Num(Rules.RushCost(near))} 코인"; act = () => RushEgg(near); }
                else for (int i = 0; i < save.friends.Count; i++)
                    if (save.friends[i].id != save.companion && herd.TryGetValue(save.friends[i].id, out var w) && Dist(player.position, w.pos) < 2.4f) { int n = i; s = Rules.Title(save.friends[i]) + " 만나기"; act = () => { focus = n; Open("meet"); }; }
                if (s != null) Button(new Rect(W / 2 - 125, 530, 250, 48), s, true, act, 0x2FB67C, 21);
            }
        }
        if (card != null && Time.time < cardUntil)
        {
            var r = new Rect(left, 246, 250, 84);
            Pill(r);
            Picture(new Rect(r.x + 8, r.y + 6, 72, 72), card.kind, card.look, true);
            Plain(new Rect(r.x + 86, r.y + 8, 160, 28), Rules.Title(card), 18, card.look > 0 ? C(0xFFE08A) : Color.white, TextAnchor.MiddleLeft);
            Plain(new Rect(r.x + 86, r.y + 34, 160, 44), $"동행하면 분당 +{Num(Rules.Income(card))}" + (cardNew ? "\n새로 발견!" : ""), 15, C(0x9CF0B8), TextAnchor.MiddleLeft);
        }

        if (caught < 0)
        {
            Round(new Rect(right - 104, 596, 100, 100), "jump", "", py <= 0, Jump);
            if (save.tool >= 0)
            {
                float wait = toolReady - Time.time;
                Round(new Rect(right - 200, 614, 82, 82), wait > 0 ? "" : "toy", wait > 0 ? $"{Mathf.Ceil(wait):0}" : ToolName[save.tool], wait <= 0, UseTool);
            }
            if (NearNest() is Nest egg)
            {
                Label3D(egg.pos + Vector3.up * (1.6f + Art.EggSize(egg.egg) * 1.4f), Rules.Grade(egg.egg) + " 알", C(Art.EggLight[Rules.Tier(egg.egg)]), 24);
                Round(new Rect(right - 104, 484, 100, 100), "egg", "훔치기", true, Steal); // away from the put-down button, so a double tap does no harm
            }
            if (CanLay) Round(new Rect(right - 196, 522, 78, 78), "egg", "내려놓기", true, LayEgg);
            if (Mathf.Abs(camYaw) > 25) Button(new Rect(right - 104, 436, 100, 36), "정면 보기", true, () => { camYaw = 0; camPitch = 21; }, 0x33415F, 17);
        }
        if (finger >= 0)
        {
            var c = new Vector2(joyFrom.x, Screen.height - joyFrom.y) / GuiScale;
            var k = c + new Vector2(joyDir.x, -joyDir.y) * 90;
            Box(new Rect(c.x - 90, c.y - 90, 180, 180), new Color(1, 1, 1, .2f), 90);
            Box(new Rect(k.x - 40, k.y - 40, 80, 80), new Color(1, 1, 1, .6f), 40);
        }
    }

    void Window(float W, float left, float right)
    {
        float x = W / 2;
        if (panel == "crack")
        {
            var e = save.eggs[focus];
            Text(new Rect(x - 300, 44, 600, 80), panelTime < ZoomTime ? Rules.Grade(e.kind) + " 알" : panelTime < BurstTime - .9f ? "두근두근..." : "나온다!", 46, C(Art.EggLight[Rules.Tier(e.kind)]));
            return;
        }
        if (panel == "meet")
        {
            if (focus >= save.friends.Count) { Close(); return; }
            if (born && panelTime < OutTime) return; // first the pet, then its card
            var p = save.friends[focus];
            Card(new Rect(x - 300, 400, 600, 236), C(0x35518F));
            Text(new Rect(x - 300, 408, 600, 46), Rules.Title(p), 36, C(RareCol[Rules.Tier(p.kind)]));
            Text(new Rect(x - 300, 452, 600, 36), $"{Rules.Title(p.kind, p.look)} · 함께 걸으면 분당 +{Num(Rules.Income(p))} 코인", 23, Color.white);
            bool with = save.companion == p.id;
            Button(new Rect(x - 275, 500, 265, 60), "이름 짓기", true, () => { typed = p.name; Open("name"); }, 0x3E8BF0);
            Button(new Rect(x + 10, 500, 265, 60), with ? "함께 걷는 중" : "함께 걷기", !with, () => { save.companion = p.id; RefreshBuddy(); Persist(); Close(); Say($"{Rules.Title(p)}, 함께 걸어요!"); }, 0xFF8A3D);
            Button(new Rect(x - 160, 568, 320, 58), "탐험 계속", true, Close);
            return;
        }
        if (panel == "deco") { DecoWindow(W, left, right); return; }

        Box(new Rect(0, 0, W, 720), new Color(.06f, .09f, .2f, .72f), 0);
        var full = new Rect(x - 560, 30, 1120, 600);
        if (panel == "dex" || panel == "kind" || panel == "lab" || panel == "merge" || panel == "tools" || InShop) Card(full, C(0x2F4A8A));

        if (panel == "name")
        {
            Card(new Rect(x - 380, 130, 760, 440), C(0x35518F));
            Text(new Rect(x - 380, 140, 760, 50), "어떤 이름이 좋을까?", 34, C(0xFFE45C));
            for (int i = 0; i < Names.Length; i++) { string n = Names[i]; Button(new Rect(x - 350 + i % 4 * 178, 205 + i / 4 * 78, 166, 64), n, true, () => Rename(n), 0x3E8BF0); }
            Box(new Rect(x - 350, 372, 700, 62), C(0x1B2340), 16);
            Text(new Rect(x - 350, 372, 700, 62), typed == "" ? "직접 쓰기" : typed, 28, typed == "" ? C(0x9FB0D8) : Color.white);
            buttons.Add((new Rect(x - 350, 372, 700, 62), () => { if (TouchScreenKeyboard.isSupported) keyboard = TouchScreenKeyboard.Open(typed, TouchScreenKeyboardType.Default, false, false, false, false, "", 8); }));
            Button(new Rect(x - 350, 470, 340, 70), "이 이름으로", typed.Trim() != "", () => { if (typed.Trim() != "") Rename(typed); });
            Button(new Rect(x + 10, 470, 340, 70), "그냥 둘래요", true, () => Open("meet"), 0x8A93A8);
        }
        if (panel == "dex")
        {
            int pages = 7; // 0 the first five regions, 1-3 new regions, 4 fusion, 5 mythic, 6 fine
            int start = page == 0 ? 0 : page == 4 ? Rules.FusionStart : page == 5 ? Rules.MythStart : page == 6 ? Rules.FineStart : 20 + (page - 1) * 12;
            int count = page == 0 ? 20 : page == 4 ? 6 : page == 3 ? 4 : 12;
            int found = 0;
            for (int k = start * 6; k < (start + count) * 6; k++) if (save.dex.Contains(k)) found++;
            Text(new Rect(x - 540, 38, 700, 50), $"{(page == 0 ? "펫 도감" : page == 4 ? "합성 펫" : page == 5 ? "신화 펫" : page == 6 ? "고급 펫" : "새 지역 펫")}  {found}/{count * 6}", 34, C(0xFFE45C));
            Text(new Rect(x + 150, 38, 260, 50), $"무늬 도장 {save.stamps}개", 26, Color.white);
            int cols = page == 0 ? 7 : page == 3 ? 4 : page == 4 ? 3 : 4;
            float w = page == 0 ? 152 : 250, h = page == 0 ? 156 : page == 3 ? 300 : page == 4 ? 220 : 156;
            for (int i = 0; i < count; i++)
            {
                int k = start + i; bool known = Rules.Knows(save, k);
                var r = new Rect(x - cols * w / 2 + i % cols * w + 5, 96 + i / cols * h, w - 10, h - 10);
                Box(r, C(known ? 0x4A6BB8 : 0x243763), 16);
                Picture(new Rect(r.x, r.y + 2, r.width, r.height - 32), k, 0, known);
                if (known && !Rules.Fused(k))
                {
                    var badge = new Rect(r.x + 4, r.y + 4, 46, 24);
                    Box(badge, C(0x121B36), 8);
                    Plain(badge, Rules.Grade(k), 16, C(RareCol[Rules.Tier(k)]));
                }
                int n = 0; for (int l = 0; l < 6; l++) if (save.dex.Contains(k * 6 + l)) n++;
                Text(new Rect(r.x, r.yMax - 32, r.width, 30), known ? $"{Rules.PetName[k]} {n}/6" : "???", 17, C(Rules.Fused(k) ? 0x7BFFB0 : RareCol[Rules.Tier(k)]));
                buttons.Add((r, () => { dexKind = k; Open("kind"); }));
            }
            Button(new Rect(x - 540, 566, 150, 56), "◀ 이전", page > 0, () => page = Mathf.Max(0, page - 1), 0x3E8BF0);
            Button(new Rect(x - 380, 566, 150, 56), "다음 ▶", page < pages - 1, () => page = Mathf.Min(pages - 1, page + 1), 0x3E8BF0);
            Button(new Rect(x + 390, 38, 150, 50), "닫기", true, Close, 0xE8483F);
        }
        if (panel == "kind")
        {
            bool known = Rules.Knows(save, dexKind), fused = Rules.Fused(dexKind);
            Text(new Rect(x - 540, 38, 800, 50), known ? Rules.PetName[dexKind] : "아직 만나지 못한 펫", 34, C(0xFFE45C));
            Text(new Rect(x - 540, 84, 1080, 36), fused ? "합성 연구소에서 만날 수 있어요" : $"{Rules.Biome[Rules.RegionOf(dexKind)]}의 {Rules.Rarity[Rules.Tier(dexKind)]} 알에서 태어나요", 22, Color.white);
            for (int l = 0; l < 6; l++)
            {
                int look = l, key = dexKind * 6 + l; bool have = save.dex.Contains(key);
                var r = new Rect(x - 525 + l % 3 * 352, 126 + l / 3 * 246, 342, 238);
                Box(r, C(save.goal == key ? 0x7B5BE6 : have ? 0x4A6BB8 : 0x243763), 18);
                Picture(new Rect(r.x + 4, r.y + 8, 170, 170), dexKind, l, have);
                Text(new Rect(r.x + 170, r.y + 10, 168, 40), Rules.Look[l], 25, have ? C(0xFFE45C) : Color.white);
                Text(new Rect(r.x + 170, r.y + 52, 168, 110), have ? $"분당 +{Num(Rules.Income(dexKind, l))}" : "알 10개마다\n도장 1개\n원하는 모습!", 19, Color.white);
                Button(new Rect(r.x + 10, r.y + 180, 156, 48), save.goal == key ? "목표 풀기" : "목표로!", true, () => { save.goal = save.goal == key ? -1 : key; Persist(); }, 0x3E8BF0, 20);
                bool can = Rules.CanStamp(save, dexKind);
                Button(new Rect(r.x + 176, r.y + 180, 156, 48), confirm == look ? "정말 쓸까요?" : "도장 쓰기", can, () => { if (!Rules.CanStamp(save, dexKind)) return; if (confirm == look) Stamp(dexKind, look); else confirm = look; }, 0xFF8A3D, 20);
            }
            Button(new Rect(x + 390, 38, 150, 50), "뒤로", true, Back, 0xE8483F);
        }
        if (panel == "quit")
        {
            Card(new Rect(x - 290, 210, 580, 270), C(0x35518F));
            Text(new Rect(x - 290, 232, 580, 60), "게임을 끝낼까요?", 38, C(0xFFE45C));
            Text(new Rect(x - 290, 292, 580, 50), "지금까지 한 것은 저장돼요. 알은 계속 부화해요!", 22, Color.white);
            Button(new Rect(x - 265, 372, 255, 76), "계속하기", true, Close);
            Button(new Rect(x + 10, 372, 255, 76), "끝내기", true, Quit, 0xE8483F);
        }
        if (panel == "full")
        {
            if (save.pending.Count == 0) { Close(); return; }
            Card(new Rect(x - 480, 60, 960, 560), C(0x35518F));
            Text(new Rect(x - 480, 70, 960, 50), "알 둥지가 꽉 찼어요. 어떤 알을 보낼까요?", 34, C(0xFFE45C));
            var n = save.pending[0]; var o = save.eggs[victim];
            for (int s = 0; s < 2; s++)
            {
                var p = s == 0 ? n : o; int index = s == 0 ? -1 : victim;
                var r = new Rect(x - 460 + s * 470, 130, 450, 400);
                Box(r, C(0x4A6BB8), 18);
                Text(new Rect(r.x, r.y + 4, 450, 36), s == 0 ? "새로 온 알" : "둥지의 알", 22, C(0x9CF09C));
                Icon("egg", new Vector2(r.center.x, r.y + 141), 140);
                Text(new Rect(r.x, r.y + 246, 450, 36), Rules.Grade(p.kind) + " 알", 26, C(Art.EggLight[Rules.Tier(p.kind)]));
                Text(new Rect(r.x, r.y + 280, 450, 34), HatchText(p), 21, Color.white);
                Button(new Rect(r.x + 40, r.y + 322, 370, 66), confirm == index ? $"정말 보낼까요? +{Num(Rules.SellPrice(p))}" : $"보내기 +{Num(Rules.SellPrice(p))} 코인", true, () => SellNow(index), confirm == index ? 0xE8483F : 0xFF8A3D, 22);
                if (s == 0) continue;
                int all = save.eggs.Count;
                Button(new Rect(r.x + 10, r.y + 120, 70, 70), "◀", true, () => { victim = (victim + all - 1) % all; confirm = -2; }, 0x3E8BF0);
                Button(new Rect(r.x + 370, r.y + 120, 70, 70), "▶", true, () => { victim = (victim + 1) % all; confirm = -2; }, 0x3E8BF0);
            }
            Button(new Rect(x - 130, 548, 260, 60), "나중에 정하기", true, Close, 0x8A93A8);
        }
        if (panel == "tools")
        {
            Text(new Rect(x - 540, 38, 900, 50), "가져갈 장난감을 하나 골라요", 34, C(0xFFE45C));
            for (int i = 0; i < ToolName.Length; i++)
            {
                int k = i; var r = new Rect(x - 540 + i % 4 * 272, 110 + i / 4 * 190, 262, 176);
                Button(r, "", true, () => { save.tool = k; toolReady = Time.time; Persist(); Close(); Say(ToolName[k] + " 준비 완료!"); }, save.tool == k ? 0x35C24F : 0x4A6BB8);
                Text(new Rect(r.x, r.y + 14, 262, 50), ToolName[i], 28, C(0xFFE45C));
                Text(new Rect(r.x + 8, r.y + 66, 246, 60), ToolHelp[i], 19, Color.white);
                Text(new Rect(r.x, r.y + 130, 262, 34), $"다시 쓰기 {ToolWait[i]:0}초", 17, C(0xBFD0FF));
            }
            Button(new Rect(x - 540, 520, 330, 70), save.quietFart ? "방귀 소리 꺼짐" : "방귀 소리 켜짐", true, () => { save.quietFart = !save.quietFart; Persist(); }, 0x3E8BF0);
            Button(new Rect(x + 390, 38, 150, 50), "닫기", true, Close, 0xE8483F);
        }
        if (InShop) ShopWindow(x);
        if (panel == "board" || panel == "again")
        {
            bool again = panel == "again"; float wait = heistReady - Time.time;
            Card(new Rect(x - 380, 170, 760, 360), C(0x5B3F8F));
            Text(new Rect(x - 360, 184, 720, 60), again ? "아깝다! 다시 해 볼까요?" : "거대한 발자국을 발견했어요!", 38, C(0xFFE45C));
            Text(new Rect(x - 360, 250, 720, 130), again ? "잃어버린 펫이나 코인은 없어요.\n원이 오면 점프! 알을 들면 쉬지 말고 달려요." : wait > 0 ? $"거대 수호자가 알을 다시 품고 있어요.\n{wait:0}초 뒤에 갈 수 있어요." : "거대 수호자가 엄청 큰 알을 지키고 있어요.\n성공하면 거대한 펫이 태어나요!", 25, Color.white);
            Button(new Rect(x - 350, 410, 340, 84), again ? "다시 도전" : "도전!", again || wait <= 0, () => { if (again) ResetHeist(); else if (Time.time >= heistReady) { if (save.pending.Count > 0) OpenFull(); else StartHeist(); } });
            Button(new Rect(x + 10, 410, 340, 84), again ? "기지로" : "나중에", true, () => { if (again) LeaveHeist(); else Close(); }, 0x8A93A8);
        }
        if (panel == "lab") LabWindow(x);
        if (panel == "merge") MergeWindow(x);
    }

    // Shop > characters > series > the characters of that series.
    bool InShop => panel == "shop" || panel == "series" || panel == "heroes" || panel == "sell";

    void ShopWindow(float x)
    {
        Text(new Rect(x - 540, 38, 560, 50), panel == "shop" ? "상점" : panel == "sell" ? "상점 > 펫 팔기" : panel == "series" ? "상점 > 캐릭터" : "상점 > 캐릭터 > " + Rules.Series[series], 30, C(0xFFE45C));
        Text(new Rect(x + 30, 38, 330, 50), $"내 코인 {Num(save.coins)}", 24, C(0xFFD84D));
        if (panel == "shop")
        {
            ShopCard(x, 0, 5, "캐릭터", "코인으로 사서 변신해요", -1 - save.hero, () => Open("series"));
            ShopCard(x, 3, 5, "장난감", save.returns > 0 ? "하나를 골라 가져가요" : "알을 하나 데려오면 열려요", 0, () => { if (save.returns > 0) Open("tools"); });
            ShopCard(x, 4, 5, "꾸미기", "가구로 기지를 꾸며요", 1, StartDeco);
            bool most = save.moreNests >= Rules.MoreNestsMax;
            ShopCard(x, 1, 5, "알 둥지 늘리기", most ? $"둥지 {Rules.Nests(save)}개 · 가장 많아요!" : confirm == 77 ? $"정말 살까요? {Num(Rules.NestCost(save))} 코인" : $"{Rules.Nests(save)}개 → {Rules.Nests(save) + 1}개 · {Num(Rules.NestCost(save))} 코인", 0, BuyNest, "egg");
            ShopCard(x, 2, 5, "펫 팔기", save.friends.Count > 0 ? "펫을 보내고 코인 받기" : "알을 부화하면 열려요", save.friends.Count > 0 ? save.friends[0].kind * 6 + save.friends[0].look : 6, () => { if (save.friends.Count > 0) { page = 0; Open("sell"); } });
        }
        else if (panel == "sell") SellWindow(x);
        else if (panel == "series")
            for (int i = 0; i < Rules.Series.Length; i++)
            {
                int k = i, first = System.Array.IndexOf(Rules.HeroSeries, i), all = 0, own = 0;
                for (int h = 0; h < Rules.HeroSeries.Length; h++) if (Rules.HeroSeries[h] == i) { all++; if (Rules.HasHero(save, h)) own++; }
                if (first >= 0) ShopCard(x, i, Rules.Series.Length, Rules.Series[i], $"캐릭터 {all} · 가진 것 {own}", -1 - first, () => { series = k; page = 0; Open("heroes"); });
            }
        else
        {
            var list = new List<int>();
            for (int h = 0; h < Rules.HeroSeries.Length; h++) if (Rules.HeroSeries[h] == series) list.Add(h);
            for (int n = page * 10; n < Mathf.Min(list.Count, page * 10 + 10); n++)
            {
                int k = list[n], cell = n - page * 10; bool have = Rules.HasHero(save, k), on = save.hero == k, rich = save.coins >= Rules.HeroCost[k];
                var r = new Rect(x - 540 + cell % 5 * 217, 96 + cell / 5 * 232, 207, 224);
                Box(r, C(on ? 0x7B5BE6 : have ? 0x4A6BB8 : 0x243763), 18);
                var t = Portrait(-1 - k);
                if (t) GUI.DrawTexture(new Rect(r.x + 34, r.y + 2, 138, 138), t);
                Text(new Rect(r.x, r.y + 136, r.width, 34), Rules.HeroName[k], 22, C(0xFFE45C));
                Button(new Rect(r.x + 12, r.y + 172, r.width - 24, 42), on ? "입는 중" : have ? "변신!" : confirm == k ? "정말 살까요?" : Num(Rules.HeroCost[k]) + " 코인", !on && (have || rich), () => PickHero(k), have ? 0x35C24F : 0xFF8A3D, 20);
            }
            if (page > 0) Button(new Rect(x - 540, 568, 150, 54), "◀ 이전", true, () => page--, 0x3E8BF0);
            if (list.Count > page * 10 + 10) Button(new Rect(x - 380, 568, 150, 54), "다음 ▶", true, () => page++, 0x3E8BF0);
        }
        Button(new Rect(x + 390, 38, 150, 50), panel == "shop" ? "닫기" : "뒤로", true, Back, 0xE8483F);
    }

    void SellWindow(float x)
    {
        int count = save.friends.Count;
        page = Mathf.Clamp(page, 0, Mathf.Max(0, (count - 1) / 10));
        if (count == 0) Text(new Rect(x - 300, 280, 600, 60), "지금은 보낼 펫이 없어요", 28, Color.white);
        for (int n = page * 10; n < Mathf.Min(count, page * 10 + 10); n++)
        {
            int k = n, cell = n - page * 10; var p = save.friends[n];
            var r = new Rect(x - 540 + cell % 5 * 217, 96 + cell / 5 * 232, 207, 224);
            Box(r, C(p.id == save.companion ? 0x7B5BE6 : 0x4A6BB8), 18);
            Picture(new Rect(r.x + 44, r.y + 2, 118, 118), p.kind, p.look, true);
            Plain(new Rect(r.x + 4, r.y + 118, r.width - 8, 28), Rules.Title(p), 20, Color.white);
            Plain(new Rect(r.x + 4, r.y + 144, r.width - 8, 24), $"{Rules.Grade(p.kind)}{(p.look > 0 ? " · " + Rules.Look[p.look] : "")}{(p.id == save.companion ? " · 동행 중" : "")}", 16, C(RareCol[Rules.Tier(p.kind)]));
            Button(new Rect(r.x + 12, r.y + 172, r.width - 24, 42), confirm == k ? "정말 보낼까요?" : $"+{Num(Rules.SellPrice(p))} 코인", true, () => SellFriend(k), confirm == k ? 0xE8483F : 0xFF8A3D, 20);
        }
        if (page > 0) Button(new Rect(x - 540, 568, 150, 54), "◀ 이전", true, () => { page--; confirm = -2; }, 0x3E8BF0);
        if (count > page * 10 + 10) Button(new Rect(x - 380, 568, 150, 54), "다음 ▶", true, () => { page++; confirm = -2; }, 0x3E8BF0);
    }

    void SellFriend(int i)
    {
        if (i >= save.friends.Count) return;
        if (confirm != i) { confirm = i; return; } // first tap asks, second tap sells
        confirm = -2;
        string name = Rules.Title(save.friends[i]);
        double got = Rules.SellAt(save, i);
        RefreshBuddy();
        sound.PlayOneShot(sBuy);
        Say($"{name} 안녕! {Num(got)} 코인을 받았어요");
        Persist();
    }

    // Takes the player to a pet that has just appeared in the middle of the yard.
    void Visit(int i)
    {
        herd[save.friends[i].id].wait = 5;
        player.position = PenMid + new Vector3(0, 0, -4);
        vel = Vector3.zero; camYaw = 0; camPitch = 21;
    }

    // ---------- merging two pets ----------
    Pet mixA, mixB;
    void OpenMerge() { mixA = mixB = null; page = 0; Open("merge"); }

    void MergeWindow(float x)
    {
        Text(new Rect(x - 540, 38, 880, 50), "펫 합성 · 같은 등급 두 마리를 골라요", 30, C(0xFFE45C));
        Button(new Rect(x + 390, 38, 150, 50), "닫기", true, Close, 0xE8483F);
        var list = new List<Pet>();
        for (int i = 0; i < save.friends.Count; i++) if (Rules.CanMerge(save, save.friends[i])) list.Add(save.friends[i]);
        page = Mathf.Clamp(page, 0, Mathf.Max(0, (list.Count - 1) / 12));
        for (int n = page * 12; n < Mathf.Min(list.Count, page * 12 + 12); n++)
        {
            var p = list[n]; int cell = n - page * 12, tier = Rules.Tier(p.kind);
            bool on = p == mixA || p == mixB, fits = on || mixA == null || mixB == null && Rules.Tier(mixA.kind) == tier;
            var r = new Rect(x - 540 + cell % 6 * 181, 96 + cell / 6 * 164, 172, 156);
            Button(r, "", fits, () =>
            {
                confirm = -2;
                if (p == mixA) { mixA = mixB; mixB = null; } else if (p == mixB) mixB = null; else if (mixA == null) mixA = p; else mixB = p;
            }, on ? 0xFF8A3D : 0x4A6BB8);
            Picture(new Rect(r.x + 36, r.y + 2, 100, 100), p.kind, p.look, true);
            Plain(new Rect(r.x + 2, r.y + 100, r.width - 4, 26), Rules.Title(p), 18, Color.white);
            Plain(new Rect(r.x + 2, r.y + 125, r.width - 4, 24), Rules.Grade(p.kind), 16, on ? Color.white : C(RareCol[tier]));
        }
        if (list.Count < 2) Text(new Rect(x - 400, 300, 800, 80), "펫이 두 마리보다 적어요. 알을 더 데려와요!\n(동행 중인 펫, 신화 펫, 연구소 펫은 합성하지 않아요)", 22, Color.white);
        var box = new Rect(x - 540, 430, 1080, 126);
        Box(box, C(0x243763), 18);
        if (mixA == null) Text(box, "두 마리가 합쳐져 새 펫 한 마리가 태어나요", 24, Color.white);
        else
        {
            int tier = Rules.Tier(mixA.kind); int up = Mathf.RoundToInt((float)Rules.MergeUp[tier] * 100);
            Picture(new Rect(box.x + 20, box.y + 8, 110, 110), mixA.kind, mixA.look, true);
            Text(new Rect(box.x + 130, box.y, 50, 126), "+", 40, Color.white);
            if (mixB != null) Picture(new Rect(box.x + 180, box.y + 8, 110, 110), mixB.kind, mixB.look, true);
            else Text(new Rect(box.x + 180, box.y, 110, 126), "?", 50, Color.white);
            Text(new Rect(box.x + 310, box.y + 16, 440, 46), $"{up}% 확률로 {Rules.Rarity[tier + 1]} 펫!", 28, C(RareCol[tier + 1]));
            Text(new Rect(box.x + 310, box.y + 64, 440, 40), $"아니면 {Rules.Rarity[tier]} 펫 한 마리", 20, Color.white);
            Button(new Rect(box.xMax - 300, box.y + 28, 276, 70), confirm == 1 ? "정말 합칠까요?" : "합성하기", mixB != null, MergeNow, confirm == 1 ? 0xE8483F : 0x2FB67C, 26);
        }
        if (page > 0) Button(new Rect(x - 540, 568, 150, 54), "◀ 이전", true, () => page--, 0x3E8BF0);
        if (list.Count > page * 12 + 12) Button(new Rect(x - 380, 568, 150, 54), "다음 ▶", true, () => page++, 0x3E8BF0);
    }

    void MergeNow()
    {
        int a = save.friends.IndexOf(mixA), b = save.friends.IndexOf(mixB);
        if (!Rules.CanMerge(save, a, b)) return;
        if (confirm != 1) { confirm = 1; return; } // both pets go, so ask once more
        int was = Rules.Tier(mixA.kind);
        int i = Rules.Merge(save, a, b, Random.value, Random.value);
        mixA = mixB = null;
        Close();
        var p = save.friends[i]; int tier = Rules.Tier(p.kind);
        Born(i, PenMid);
        Burst(PenMid + Vector3.up, C(RareCol[tier]), 10 + tier * 8, 8);
        RefreshBuddy();
        Visit(i);
        Say(tier > was ? $"등급 업! {Rules.Rarity[tier]} 펫 {Rules.Title(p)}!" : $"{Rules.Rarity[tier]} 펫 {Rules.Title(p)}! 다음엔 등급이 오를지도 몰라요");
        Persist();
    }

    // One large card. picture: a Portrait number.
    void ShopCard(float x, int i, int of, string title, string line, int picture, System.Action open, string icon = null)
    {
        int cols = of == 5 ? 3 : Mathf.Clamp(of, 1, 4), rows = (of + cols - 1) / cols;
        float w = Mathf.Min(1080f / cols, 350), h = Mathf.Min(490f / rows, 420);
        var r = new Rect(x - cols * w / 2 + i % cols * w + 8, 110 + i / cols * h, w - 16, h - 14);
        Button(r, "", true, open, 0x4A6BB8);
        float size = Mathf.Min(r.width - 40, r.height - 110);
        var t = icon == null ? Portrait(picture) : null;
        if (icon != null) Icon(icon, new Vector2(r.center.x, r.y + 12 + size / 2), size * .7f);
        if (t) GUI.DrawTexture(new Rect(r.center.x - size / 2, r.y + 12, size, size), t);
        Text(new Rect(r.x, r.yMax - 98, r.width, 44), title, 30, C(0xFFE45C));
        Text(new Rect(r.x, r.yMax - 54, r.width, 40), line, 18, Color.white);
    }

    void LabWindow(float x)
    {
        Text(new Rect(x - 540, 38, 900, 50), "합성 연구소 · 재료 카드 두 장을 골라요", 32, C(0xFFE45C));
        for (int i = 0; i < Rules.Material.Length; i++)
        {
            int m = i; bool have = Rules.HasMaterial(save, m), on = matA == m || matB == m;
            var r = new Rect(x - 540 + i % 4 * 158, 108 + i / 4 * 152, 148, 142);
            Button(r, have ? Rules.Material[i] : $"{Rules.Material[i]}\n알 {Rules.MaterialNeed(i)}개\n귀환", have, () =>
            {
                if (!Rules.HasMaterial(save, m)) return;
                if (matA == m) matA = -1; else if (matB == m) matB = -1; else if (matA < 0) matA = m; else matB = m;
            }, on ? 0xFF8A3D : 0x3E8BF0, have ? 28 : 20);
        }
        var box = new Rect(x + 110, 108, 430, 446);
        Box(box, C(0x243763), 18);
        int kind = Rules.Fuse(matA, matB);
        if (kind >= 0)
        {
            bool met = Rules.Knows(save, kind);
            Picture(new Rect(box.x + 95, box.y + 10, 240, 240), kind, 0, true);
            Text(new Rect(box.x, box.y + 250, 430, 44), Rules.PetName[kind], 30, C(0xFFE45C));
            Text(new Rect(box.x, box.y + 294, 430, 50), met ? "이미 만난 펫이에요!\n다른 모습은 도감에서 도장으로 만나요" : $"분당 +{Num(Rules.Income(kind, 0))} · 첫 만남 선물: 도장 1개", 19, Color.white);
            if (!met) Button(new Rect(box.x + 65, box.y + 360, 300, 70), "만나기", true, FuseNow);
        }
        else if (matA >= 0 || matB >= 0)
        {
            int one = matA >= 0 ? matA : matB; bool both = matA >= 0 && matB >= 0;
            Picture(new Rect(box.x + 95, box.y + 20, 240, 240), Rules.FusionStart + one / 2, 0, false);
            Text(new Rect(box.x + 10, box.y + 270, 410, 120), both ? $"이 둘은 섞이지 않아요.\n{Rules.Material[one]}에 어울리는 짝을 찾아봐요!" : $"{Rules.Material[one]}의 짝은 누구일까?\n그림자를 잘 봐요!", 23, Color.white);
        }
        else Text(new Rect(box.x, box.y + 150, 430, 120), "카드를 골라도\n펫들은 그대로 있어요", 25, Color.white);
        Button(new Rect(x + 390, 38, 150, 50), "닫기", true, Close, 0xE8483F);
        Button(new Rect(x - 540, 566, 306, 56), "내 펫끼리 합성하기", true, OpenMerge, 0xFF8A3D);
    }

    void DecoWindow(float W, float left, float right)
    {
        Text(new Rect(W / 2 - 350, 12, 700, 40), "가구를 눌러 끌어다 놓아요", 26, C(0xFFE45C));
        int row = 0;
        for (int i = 0; i < Art.DecoName.Length; i++)
        {
            if (!Owns(i)) continue;
            int t = i;
            Button(new Rect(left + row % 2 * 134, 20 + row / 2 * 64, 126, 54), Art.DecoName[i], true, () => AddDeco(t), 0x3E8BF0, 19);
            row++;
        }
        int st = Rules.Stage(save);
        if (picked >= 0 && picked < draft.Count)
        {
            Button(new Rect(right - 170, 20, 170, 60), "돌리기", true, () => { draft[picked].rot = (draft[picked].rot + 1) % 4; ShowDraft(); }, 0x3E8BF0);
            Button(new Rect(right - 170, 92, 170, 60), "치우기", true, () => { draft.RemoveAt(picked); picked = -1; ShowDraft(); }, 0xE8483F);
            if (st >= 5) Button(new Rect(right - 170, 164, 170, 60), "색 바꾸기", true, () => { draft[picked].color = (draft[picked].color + 1) % Art.Paints; ShowDraft(); }, 0xA45BEB);
        }
        if (st >= 5) Button(new Rect(right - 170, 260, 170, 60), "집 색", true, () => { draftWall = (draftWall + 1) % Art.Paints; ShowDraft(); }, 0xA45BEB);
        if (st == 6) Button(new Rect(right - 170, 332, 170, 60), save.planetSky ? "밤하늘" : "파란 하늘", true, () => { save.planetSky = !save.planetSky; Persist(); }, 0x2B3A6B);
        Text(new Rect(right - 330, 470, 330, 60), $"{Rules.StageName[st]}" + (st < 6 ? $" · 다음 기지까지 펫 {Rules.NextStageNeed(save) - Rules.BaseKinds(save)}종" : ""), 19, Color.white);
        Button(new Rect(right - 170, 540, 170, 66), "저장", true, () => EndDeco(true));
        Button(new Rect(right - 350, 540, 170, 66), "취소", true, () => EndDeco(false), 0x8A93A8);
    }

    // ---------- pieces ----------
    void Box(Rect r, Color c, float radius) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radius);

    // One look for everything: translucent ink, small type, colour only where it means something.
    static readonly Color Ink = new Color(.10f, .14f, .24f, .66f);
    const float TypeScale = .84f;

    void Plain(Rect r, string s, int size, Color c, TextAnchor at = TextAnchor.MiddleCenter)
    {
        style.fontSize = Mathf.RoundToInt(size * TypeScale);
        style.alignment = at;
        style.normal.textColor = c;
        GUI.Label(r, s, style);
    }

    void Text(Rect r, string s, int size, Color c, TextAnchor at = TextAnchor.MiddleCenter) // with a soft shadow, for text on the scenery
    {
        Plain(new Rect(r.x + 1.2f, r.y + 1.6f, r.width, r.height), s, size, new Color(.06f, .09f, .18f, .95f * c.a), at);
        Plain(new Rect(r.x - .8f, r.y + .4f, r.width, r.height), s, size, new Color(.06f, .09f, .18f, .8f * c.a), at);
        Plain(r, s, size, c, at);
    }

    float Width(string s, int size)
    {
        style.fontSize = Mathf.RoundToInt(size * TypeScale);
        return style.CalcSize(new GUIContent(s)).x;
    }

    void Pill(Rect r) => Box(r, Ink, Mathf.Min(22, r.height / 2));

    void Card(Rect r, Color c)
    {
        Box(new Rect(r.x, r.y + 3, r.width, r.height), new Color(.04f, .06f, .14f, .35f), 18);
        Box(r, c, 18);
    }

    void Button(Rect r, string s, bool on, System.Action a, int color = 0x2FB67C, int size = 25)
    {
        Box(new Rect(r.x, r.y + 3, r.width, r.height), new Color(.04f, .06f, .14f, .3f), Mathf.Min(16, r.height / 2));
        Box(r, on ? C(color) : new Color(.45f, .50f, .62f, .75f), Mathf.Min(16, r.height / 2));
        if (s != "") Plain(r, s, size, on ? Color.white : new Color(1, 1, 1, .7f));
        buttons.Add((r, a));
    }

    // name on the left, price on the right; the price lights up when it can be paid
    void Price(Rect r, string icon, string name, string price, bool on, System.Action a)
    {
        Pill(r);
        Icon(icon, new Vector2(r.x + 23, r.center.y), 24);
        float w = Width(price, 18) + 24;
        Plain(new Rect(r.x + 42, r.y, r.width - w - 46, r.height), name, 18, Color.white, TextAnchor.MiddleLeft);
        Box(new Rect(r.xMax - w - 6, r.y + 6, w, r.height - 12), on ? C(0x2FB67C) : new Color(1, 1, 1, .13f), 15);
        Plain(new Rect(r.xMax - w - 6, r.y + 6, w, r.height - 12), price, 18, on ? Color.white : new Color(1, 1, 1, .65f));
        buttons.Add((r, a));
    }

    void Tile(Rect r, string icon, string label, System.Action a)
    {
        Box(r, Ink, 16);
        Icon(icon, r.center, 28);
        Text(new Rect(r.x - 10, r.yMax, r.width + 20, 22), label, 15, Color.white);
        buttons.Add((new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 26), a));
    }

    void Round(Rect r, string icon, string s, bool on, System.Action a)
    {
        Box(r, new Color(1, 1, 1, on ? .38f : .16f), r.width / 2);
        Box(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), Ink, r.width / 2 - 4);
        if (icon != "") Icon(icon, r.center - new Vector2(0, s == "" ? 0 : 9), r.width * .38f);
        if (s != "") Plain(icon == "" ? r : new Rect(r.x, r.center.y + 8, r.width, 24), s, icon == "" ? 26 : 14, Color.white);
        buttons.Add((r, a));
    }

    // Icons are drawn from rounded boxes, so they need no image files. d: size.
    void Icon(string name, Vector2 at, float d)
    {
        void B(float x, float y, float w, float h, int c, float round = .08f) => Box(new Rect(at.x + (x - w / 2) * d, at.y + (y - h / 2) * d, w * d, h * d), C(c), round * d);
        void Turn(float deg, System.Action draw) { var m = GUI.matrix; GUIUtility.RotateAroundPivot(deg, at * GuiScale); draw(); GUI.matrix = m; }
        switch (name)
        {
            case "coin": B(0, 0, 1, 1, 0xF2A72E, .5f); B(0, 0, .74f, .74f, 0xFFD45E, .37f); B(0, 0, .16f, .4f, 0xF2A72E); break;
            case "book": B(-.24f, 0, .46f, .8f, 0x6FC3FF); B(.24f, 0, .46f, .8f, 0x4AA3EA); B(-.24f, -.14f, .26f, .07f, 0xFFFFFF, .03f); B(-.24f, .04f, .26f, .07f, 0xFFFFFF, .03f); B(.24f, -.05f, .2f, .26f, 0xFFE08A, .1f); break;
            case "shop": B(0, .18f, .8f, .56f, 0xFFF1D6); B(0, .27f, .24f, .38f, 0xB57B4A, .04f); for (int i = 0; i < 4; i++) B(-.36f + i * .24f, -.24f, .24f, .36f, i % 2 == 0 ? 0xFF7C8E : 0xFFFFFF, .1f); break;
            case "house": Turn(45, () => B(-.1f, -.1f, .56f, .56f, 0xFF9A5C)); B(0, .22f, .62f, .46f, 0xFFF1D6, .05f); B(0, .3f, .18f, .3f, 0xB57B4A, .04f); break;
            case "toy": B(0, 0, .62f, .62f, 0xC79BFF, .1f); Turn(45, () => B(0, 0, .62f, .62f, 0xC79BFF, .1f)); B(0, 0, .34f, .34f, 0xFFFFFF, .17f); break;
            case "merge": B(-.24f, .16f, .44f, .44f, 0xFFE14D, .22f); B(.24f, .16f, .44f, .44f, 0x7CC6FF, .22f); Turn(45, () => B(-.18f, -.18f, .34f, .34f, 0xFF86B4, .06f)); break;
            case "egg": B(0, .04f, .66f, .84f, 0xFFF1D6, .33f); B(-.12f, -.08f, .16f, .16f, 0x8FD16A, .08f); B(.13f, .16f, .18f, .18f, 0x8FD16A, .09f); break;
            case "speed": for (int i = 0; i < 2; i++) { float x = i * .36f - .24f; Chevron(at + new Vector2(x * d, 0), d * .5f, 90, 0x7BE3B0); } break;
            case "lock": B(0, -.2f, .5f, .5f, 0xC9D3E6, .22f); B(0, -.16f, .26f, .34f, 0x2A3550, .12f); B(0, .18f, .74f, .56f, 0xFFC95C, .1f); B(0, .18f, .12f, .22f, 0x8A5A1E, .05f); break;
            case "jump": Chevron(at - new Vector2(0, d * .24f), d * .8f, 0, 0xFFFFFF); Chevron(at + new Vector2(0, d * .2f), d * .8f, 0, 0xBFD2FF); break;
        }
    }

    // An arrow head pointing up, turned by deg.
    void Chevron(Vector2 at, float d, float deg, int color)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(deg, at * GuiScale);
            var p = at + new Vector2(s * d * .21f, 0);
            GUIUtility.RotateAroundPivot(s * 45, GUI.matrix.MultiplyPoint(p));
            Box(new Rect(p.x - d * .36f, p.y - d * .1f, d * .72f, d * .2f), C(color), d * .1f);
            GUI.matrix = m;
        }
    }

    static string HatchText(Pet p) => Rules.HatchLeft(p) > 0 ? Rules.TimeText(Rules.HatchLeft(p)) + " 남음" : "톡! 눌러서 깨우기";

    // Time left above an egg, with a bar in the colour of its grade.
    void HatchTag(Pet egg)
    {
        Vector3 p = cam.WorldToScreenPoint(NestPos(egg.nest) + Vector3.up * 3.6f);
        if (p.z < 0 || p.z > 60) return;
        var r = new Rect(p.x / GuiScale - 75, (Screen.height - p.y) / GuiScale - 26, 150, 44);
        float done = Mathf.Clamp01(1 - (float)Rules.HatchLeft(egg) / Rules.HatchSeconds(egg.kind));
        if (Ripe(egg) && caught < 0)
        {
            float grow = Mathf.Sin(Time.time * 6) * 3; bool room = save.friends.Count < Rules.Slots(save);
            r = new Rect(r.x - 10 - grow, r.y - 4 - grow, r.width + 20 + grow * 2, r.height + grow * 2);
            Box(r, C(room ? 0xFF8A3D : 0x8A93A8), 20);
            Plain(r, room ? HatchText(egg) : "울타리가 꽉 찼어요", 19, Color.white);
            if (carried < 0) buttons.Add((new Rect(r.x, r.y, r.width, 170), () => WakeEgg(egg))); // the label and the egg under it
            return;
        }
        Pill(r);
        Plain(new Rect(r.x, r.y + 2, r.width, 26), Rules.HatchLeft(egg) <= 0 && save.friends.Count >= Rules.Slots(save) ? "울타리가 꽉 찼어요" : HatchText(egg), 16, Color.white);
        Box(new Rect(r.x + 16, r.y + 30, 118, 7), new Color(0, 0, 0, .5f), 3);
        if (done > .06f) Box(new Rect(r.x + 16, r.y + 30, 118 * done, 7), C(Art.EggLight[Rules.Tier(egg.kind)]), 3);
    }

    void Label3D(Vector3 world, string s, Color c, int size = 22)
    {
        Vector3 p = cam.WorldToScreenPoint(Art.Bent(world));
        if (p.z < 0 || p.z > 60) return;
        Text(new Rect(p.x / GuiScale - 150, (Screen.height - p.y) / GuiScale - 30, 300, 60), s, size, c);
    }
}
