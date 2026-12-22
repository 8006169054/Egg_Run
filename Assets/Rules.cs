using System;
using System.Collections.Generic;

[Serializable] public class Pet { public int id, kind, look; public string name = ""; public long hatchAt; public int nest; public bool IsEgg => hatchAt > 0; } // hatchAt: clock time in seconds, 0 once hatched
[Serializable] public class Deco { public int type, x, z, rot, color; }

[Serializable]
public class Save
{
    public double coins, train;
    public int speedLv, biomes = 1;
    public bool seenIntro, metFirst, quietFart;
    public List<int> pets = new List<int>(); // first version's format, converted by Rules.Upgrade
    public List<Pet> friends = new List<Pet>();
    public List<Pet> eggs = new List<Pet>(); // in the nests
    public int moreNests; // bought ones
    public List<Pet> pending = new List<Pet>(); // at most one egg waiting for a free nest
    public int nextId = 1, companion = -1;
    public List<int> dex = new List<int>(); // kind * 6 + look
    public int goal = -1, hatched, stamps, returns, heistWins, tool = -1;
    public List<int> gifts = new List<int>(); // one-time rewards: 1 chick statue, 2 leaf flag
    public List<Deco> deco = new List<Deco>();
    public int wallColor;
    public bool planetSky;
    public float eventClock;
    public int hero = 1; // everyone starts as the dinosaur explorer
    public List<int> heroes = new List<int>(); // owned characters; number 0 is always free
}

// Game balance. Tune the numbers here.
public static class Rules
{
    public const int Regions = 12, FusionStart = Regions * 4, MythStart = FusionStart + 6, FineStart = MythStart + Regions, Kinds = FineStart + Regions;
    public static readonly string[] Biome = { "햇살 농장", "속삭임 숲", "꿀꺽 늪", "꽁꽁 설원", "불꽃 화산", "사탕 왕국", "공룡 시대", "유령의 성", "심해 왕국", "우주 행성", "변기 행성", "하늘 왕국" };
    public static readonly string[] Guard = { "꼬꼬 대장", "곰 아저씨", "악어 할멈", "설인", "화산 드래곤", "젤리 괴물", "거대 공룡", "유령 왕", "거대 문어", "외계인", "변기 괴물", "구름 거인" };
    public static readonly float[] GuardSpeed = { 7, 11, 14, 17.5f, 21, 24, 27, 30, 33, 36, 39, 42 };
    // A better egg makes its guardian faster: by this share of its speed, but never more than the cap, so every egg stays winnable.
    static readonly float[] AngryShare = { 0, .03f, .06f, .1f, .15f, .2f }, AngryCap = { 0, .5f, 1, 2, 3, 4 };
    public static float ChaseSpeed(int region, int tier) => GuardSpeed[region] + Math.Min(GuardSpeed[region] * AngryShare[tier], AngryCap[tier]);
    public static readonly double[] GateCost = { 0, 150, 2500, 40000, 6e5, 8e6, 1e8, 1.2e9, 1.5e10, 2e11, 2.5e12, 3e13 };
    public static readonly double[] BaseIncome = { 1, 6, 35, 200, 1200, 7000, 4e4, 2.2e5, 1.2e6, 7e6, 4e7, 2.2e8 };
    public static readonly string[] Rarity = { "일반", "고급", "희귀", "영웅", "전설", "신화" };
    public static readonly double[] RarityMult = { 1, 2, 3, 10, 40, 150 };
    static readonly double[] RarityChance = { .80, .10, .05, .03, .015, .005 }; // first region
    const double RegionLuck = .1; // each further region adds a tenth to every chance above the plain egg
    public static readonly string[] Look = { "일반", "황금", "다이아몬드", "무지개", "거대", "우주" };
    public static readonly double[] LookMult = { 1, 2, 4, 8, 12, 20 };
    static readonly double[] LookChance = { .70, .15, .08, .04, .02, .01 };
    static readonly double[] FusionIncome = { 60, 300, 1500, 8000, 4e4, 2e5 };
    public static readonly string[] PetName = {
        "병아리", "토끼", "아기 양", "임금님 닭", "다람쥐", "여우", "부엉이", "숲의 사슴",
        "개구리", "거북이", "보라 악어", "늪의 용", "펭귄", "북극여우", "눈표범", "얼음 용",
        "도마뱀", "불꽃 여우", "불사조", "용암 용", "젤리곰", "사탕 토끼", "솜사탕 양", "사탕 유니콘",
        "아기 공룡", "뿔공룡", "익룡", "티라노왕", "꼬마 유령", "박쥐", "호박 고양이", "유령 기사",
        "물고기", "해마", "해파리", "바다 용", "외계 콩", "달토끼", "로봇 강아지", "별 고래",
        "휴지 토끼", "비누 오리", "변기 문어", "반짝 변기왕", "구름 양", "참새 천사", "바람 여우", "하늘 용",
        "치킨사우루스", "개굴벌", "로켓거북이", "야옹상어", "꿀꿀드래곤", "불타는 펭귄",
        "해님 사자", "달빛 늑대", "보랏빛 이무기", "오로라 고래", "별똥 봉황", "솜사탕 페가수스",
        "번개 공룡", "달그림자 용", "진주 고래", "은하 토끼", "거품 요정", "천둥 용",
        "아기 돼지", "고슴도치", "달팽이", "아기 물범", "불씨 두더지", "초코 강아지",
        "알껍데기 공룡", "꼬마 미라", "빨간 꽃게", "우주 햄스터", "칫솔 고양이", "솜털 새" };

    // Kinds: four for every region, then the fused ones, then one mythic and one fine for every region. Saves keep the number.
    public static bool Fused(int kind) => kind >= FusionStart && kind < MythStart;
    static readonly int[] OldTier = { 0, 2, 3, 4 }; // grades of the first four of a region
    public static int Tier(int kind) => kind >= FineStart ? 1 : kind >= MythStart ? 5 : Fused(kind) ? 4 : OldTier[kind % 4];
    public static int RegionOf(int kind) => kind >= FineStart ? kind - FineStart : kind >= MythStart ? kind - MythStart : kind / 4; // not for fused ones
    public static int KindOf(int region, int tier) => tier == 5 ? MythStart + region : tier == 1 ? FineStart + region : region * 4 + Math.Max(0, tier - 1);

    // ---------- speed ----------
    public static float Speed(int lv) => 8f + 0.5f * lv;
    public static int SpeedCap(Save s) => 36 + 6 * Math.Max(0, s.biomes - 5); // grows with every region past the volcano
    public static double SpeedCost(int lv) => Math.Floor(15 * Math.Pow(1.35, lv));
    public static double TrainCost(int lv) => Math.Floor(SpeedCost(lv) / 2); // half the price of buying the level, when no signal is missed

    // Training is like fishing: every second costs coins, and only a tap at the right moment fills a step of the gauge.
    public const int TrainSteps = 5;
    public const double TrainGreat = .1; // chance that a hit counts twice
    public static double TrainRate(int lv) => TrainCost(lv) / 25; // coins a second; a level takes about 25 seconds without a miss
    public static bool PayTraining(Save s)
    {
        if (s.speedLv >= SpeedCap(s) || s.coins < TrainRate(s.speedLv)) return false;
        s.coins -= TrainRate(s.speedLv);
        return true;
    }

    // Returns true when the hit earns a speed level.
    public static bool TrainHit(Save s, bool great)
    {
        if (s.speedLv >= SpeedCap(s)) return false;
        s.train += great ? 2 : 1;
        if (s.train < TrainSteps) return false;
        s.train = 0;
        s.speedLv++;
        return true;
    }

    // ---------- friends ----------
    public static double Income(int kind, int look) => (Fused(kind) ? FusionIncome[kind - FusionStart] : BaseIncome[RegionOf(kind)] * RarityMult[Tier(kind)]) * LookMult[look];
    public static double Income(Pet p) => Income(p.kind, p.look);
    public static double SellPrice(Pet p) => (p.IsEgg ? Income(p.kind, 0) : Income(p)) * 30; // an egg keeps its look a secret
    public static string Title(int kind, int look) => look == 0 ? PetName[kind] : Look[look] + " " + PetName[kind];
    public static string Title(Pet p) => string.IsNullOrEmpty(p.name) ? Title(p.kind, p.look) : p.name;
    // roll: 0..1
    public static double Chance(int tier, int region) => tier == 0 ? 1 - (1 - RarityChance[0]) * (1 + RegionLuck * region) : RarityChance[tier] * (1 + RegionLuck * region);
    public static int RollRarity(double roll, int region)
    {
        for (int t = 0; t < 5; t++) if ((roll -= Chance(t, region)) < 0) return t;
        return 5;
    }
    public static int RollLook(double roll)
    {
        for (int i = 0; i < LookChance.Length; i++) if ((roll -= LookChance[i]) < 0) return i;
        return 0;
    }

    // Only the pet that walks along earns coins.
    public static double TotalIncome(Save s)
    {
        var p = s.friends.Find(f => f.id == s.companion);
        return p == null ? 0 : Income(p);
    }

    // Somebody always walks along: the best earner, until the player picks another. True when that changed.
    public static bool Lead(Save s)
    {
        if (s.friends.Count == 0 || s.friends.Exists(f => f.id == s.companion)) return false;
        var best = s.friends[0];
        foreach (var f in s.friends) if (Income(f) > Income(best)) best = f;
        s.companion = best.id;
        return true;
    }

    public static bool Knows(Save s, int kind) { for (int l = 0; l < 6; l++) if (s.dex.Contains(kind * 6 + l)) return true; return false; }
    public static bool Discover(Save s, int kind, int look)
    {
        int key = kind * 6 + look;
        if (s.dex.Contains(key)) return false;
        s.dex.Add(key);
        return true;
    }

    // Base stages open with the number of different friends found in the first five regions.
    static readonly int[] StageNeed = { 0, 2, 4, 6, 9, 13, 18 };
    static readonly int[] StageSlots = { 12, 12, 16, 16, 20, 20, 24 };
    public static readonly string[] StageName = { "텐트", "나무집", "동물 농장", "성", "나만의 섬", "공중 요새", "나만의 행성" };
    public static int BaseKinds(Save s) { int n = 0; for (int k = 0; k < Kinds; k++) if (!Fused(k) && RegionOf(k) < 5 && Knows(s, k)) n++; return n; }
    public static int Stage(Save s) { int n = BaseKinds(s), st = 0; while (st < 6 && n >= StageNeed[st + 1]) st++; return st; }
    public static int NextStageNeed(Save s) => Stage(s) < 6 ? StageNeed[Stage(s) + 1] : 0;
    public static int Slots(Save s) => StageSlots[Stage(s)];

    // Puts a hatched pet in the yard. Returns its place in the list, or -1 when the yard is full.
    public static int AddFriend(Save s, int kind, int look)
    {
        if (s.friends.Count >= Slots(s)) return -1;
        s.friends.Add(new Pet { id = s.nextId++, kind = kind, look = look });
        return s.friends.Count - 1;
    }

    // ---------- nests: five to begin with, more from the shop ----------
    public const int MoreNestsMax = 10;
    public static int Nests(Save s) => 5 + s.moreNests;
    public static double NestCost(Save s) => 100 * Math.Pow(3, s.moreNests);
    public static bool BuyNest(Save s)
    {
        if (s.moreNests >= MoreNestsMax || s.coins < NestCost(s)) return false;
        s.coins -= NestCost(s);
        s.moreNests++;
        Settle(s);
        return true;
    }
    static bool Lay(Save s, Pet egg) // into the first free nest
    {
        for (int n = 0; n < Nests(s); n++)
            if (!s.eggs.Exists(e => e.nest == n)) { egg.nest = n; s.eggs.Add(egg); return true; }
        return false;
    }

    // The egg becomes a pet of the yard. Returns its place in the list, or -1 while the yard is full.
    public static int Hatch(Save s, int egg)
    {
        if (egg < 0 || egg >= s.eggs.Count || s.friends.Count >= Slots(s)) return -1;
        var p = s.eggs[egg];
        s.eggs.RemoveAt(egg);
        p.hatchAt = 0;
        s.friends.Add(p);
        Settle(s);
        return s.friends.Count - 1;
    }

    // An egg carried home: its look is decided once, here. Every tenth one earns a stamp.
    public static int BringEgg(Save s, int kind, int look)
    {
        s.returns++;
        if (++s.hatched % 10 == 0) s.stamps++;
        return AddEgg(s, kind, look);
    }

    // ---------- hatching: by the clock, so it goes on while the game is closed ----------
    public static long ClockShift; // tests only
    public static long Now() => DateTimeOffset.UtcNow.ToUnixTimeSeconds() + ClockShift;
    public static int HatchSeconds(int kind) => 300 << Tier(kind); // five minutes, twice as long for every grade
    public static long HatchLeft(Pet p) => Math.Max(0, p.hatchAt - Now());
    public static int AddEgg(Save s, int kind, int look)
    {
        var p = new Pet { id = s.nextId++, kind = kind, look = look, hatchAt = Now() + (s.metFirst ? HatchSeconds(kind) : 3) }; // the very first one opens at once
        if (Lay(s, p)) return s.eggs.Count - 1;
        s.pending.Add(p);
        return -1;
    }
    // Opening an egg at once: twice its price, less as its time runs down.
    public static double RushCost(Pet egg) => Math.Max(1, Math.Ceiling(SellPrice(egg) * 2 * HatchLeft(egg) / HatchSeconds(egg.kind)));
    public static bool Rush(Save s, Pet egg)
    {
        if (HatchLeft(egg) <= 0 || s.friends.Count >= Slots(s) || s.coins < RushCost(egg)) return false;
        s.coins -= RushCost(egg);
        egg.hatchAt = Now();
        return true;
    }
    public static string TimeText(long s) => s >= 3600 ? $"{s / 3600}시간" + (s / 60 % 60 > 0 ? $" {s / 60 % 60}분" : "") : s >= 60 ? $"{s / 60}분" + (s % 60 > 0 ? $" {s % 60}초" : "") : $"{s}초";

    // Sells an egg from its nest (or the waiting one with index -1). The waiting egg takes the free nest.
    public static double Sell(Save s, int index)
    {
        if (s.pending.Count == 0) return 0;
        var newcomer = s.pending[0];
        var sold = index < 0 ? newcomer : s.eggs[index];
        s.pending.Clear();
        if (index >= 0) { newcomer.nest = sold.nest; s.eggs[index] = newcomer; }
        double price = SellPrice(sold);
        s.coins += price;
        return price;
    }

    public static string Grade(int kind) => Fused(kind) ? "합성" : Rarity[Tier(kind)];

    // Sells any friend from the shop. The picture book keeps it. Later friends move up one place.
    public static double SellAt(Save s, int index)
    {
        if (index < 0 || index >= s.friends.Count) return 0;
        var sold = s.friends[index];
        s.friends.RemoveAt(index);
        if (s.companion == sold.id) s.companion = -1;
        double price = SellPrice(sold);
        s.coins += price;
        return price;
    }

    // Now and then an egg opens one grade above its colour. roll: 0..1
    public const double LuckyHatch = .02;
    public static bool Lucky(Pet p, double roll)
    {
        if (roll >= LuckyHatch || Fused(p.kind) || Tier(p.kind) >= 5) return false;
        p.kind = KindOf(RegionOf(p.kind), Tier(p.kind) + 1);
        return true;
    }

    // ---------- merging two pets of one grade ----------
    public static readonly double[] MergeUp = { .7, .6, .5, .4, .25 }; // chance of the next grade
    public static bool CanMerge(Save s, int a, int b) => a != b && a >= 0 && b >= 0 && a < s.friends.Count && b < s.friends.Count
        && CanMerge(s, s.friends[a]) && CanMerge(s, s.friends[b]) && Tier(s.friends[a].kind) == Tier(s.friends[b].kind);
    public static bool CanMerge(Save s, Pet p) => !Fused(p.kind) && Tier(p.kind) < 5 && p.id != s.companion;

    // Both pets go; one of the same or the next grade comes, never from a nearer region or with a plainer look. Rolls: 0..1.
    public static int Merge(Save s, int a, int b, double up, double where)
    {
        if (!CanMerge(s, a, b)) return -1;
        Pet p = s.friends[a], q = s.friends[b];
        int tier = Tier(p.kind), region = Math.Max(RegionOf(p.kind), RegionOf(q.kind));
        if (up < MergeUp[tier]) tier++;
        if (region + 1 < s.biomes && where < .5) region++;
        s.friends.Remove(p); s.friends.Remove(q);
        return AddFriend(s, KindOf(region, tier), Math.Max(p.look, q.look));
    }

    // Moves the waiting egg into a nest that has become free.
    public static bool Settle(Save s)
    {
        if (s.pending.Count == 0 || !Lay(s, s.pending[0])) return false;
        s.pending.Clear();
        return true;
    }

    public static bool CanStamp(Save s, int kind) => s.stamps > 0 && s.friends.Count < Slots(s) && Knows(s, kind);
    public static int UseStamp(Save s, int kind, int look)
    {
        s.stamps--;
        Discover(s, kind, look);
        return AddFriend(s, kind, look);
    }

    // ---------- fusion lab ----------
    public static readonly string[] Material = { "닭", "공룡", "개구리", "벌", "거북이", "로켓", "고양이", "상어", "돼지", "드래곤", "펭귄", "용암" }; // pairs: 0+1, 2+3, ...
    static readonly int[][] MaterialKinds = { new[] { 0, 3 }, new[] { 24, 25, 27 }, new[] { 8 }, new int[0], new[] { 9 }, new int[0], new[] { 30 }, new int[0], new int[0], new[] { 11, 15, 19 }, new[] { 12 }, new int[0] };
    static readonly int[] MaterialReturns = { 2, 2, 5, 5, 9, 9, 14, 14, 20, 20, 27, 27 }; // or this many eggs brought home
    public static int MaterialNeed(int m) => MaterialReturns[m];
    public static bool HasMaterial(Save s, int m)
    {
        if (s.returns >= MaterialReturns[m]) return true;
        foreach (int k in MaterialKinds[m]) if (Knows(s, k)) return true;
        return false;
    }
    public static int Fuse(int a, int b) => a >= 0 && b >= 0 && a != b && a / 2 == b / 2 ? FusionStart + a / 2 : -1;

    // ---------- character shop ----------
    // To add a character: append its name, price and series here, then its model in Heroes.cs. Never reorder: saves keep the number.
    public static readonly string[] HeroName = { "우사기", "공룡 탐험가", "곰돌이", "토끼 모자", "개구리",
        "수달 방울이", "날다람쥐 밤비", "꿀벌 콩이", "바다표범 소금이", "여우 단풍이",
        "치이카와", "하치와레", "랏코", "모몽가", "시사", "쿠리만쥬", "세이렌", "후루혼야", "장수풍뎅이" };
    public static readonly double[] HeroCost = { 0, 0, 500, 3000, 2e4, 250, 750, 1500, 5000, 10000,
        100, 250, 500, 750, 1500, 2500, 5000, 7500, 10000 };
    public static readonly string[] Series = { "먼작귀", "탐험가 옷장", "숲속 친구들" };
    public static readonly int[] HeroSeries = { 0, 1, 1, 1, 1, 2, 2, 2, 2, 2,
        0, 0, 0, 0, 0, 0, 0, 0, 0 };
    public static bool HasHero(Save s, int i) => i == 0 || s.heroes.Contains(i);

    // Buys the character if needed and puts it on. Returns false when there are not enough coins.
    public static bool PickHero(Save s, int i)
    {
        if (!HasHero(s, i))
        {
            if (s.coins < HeroCost[i]) return false;
            s.coins -= HeroCost[i];
            s.heroes.Add(i);
        }
        s.hero = i;
        return true;
    }

    // ---------- saves ----------
    public static void Upgrade(Save s)
    {
        foreach (int k in s.pets) { s.friends.Add(new Pet { id = s.nextId++, kind = k }); s.hatched++; s.returns++; s.metFirst = true; }
        s.pets.Clear();
        s.train = Math.Max(0, Math.Min(TrainSteps - 1, Math.Floor(s.train))); // it used to count seconds
        if (!s.heroes.Contains(1)) { s.heroes.Add(1); if (s.hero == 0) s.hero = 1; } // once: older saves began as number 0
        if (s.hero < 0 || s.hero >= HeroName.Length || !HasHero(s, s.hero)) s.hero = 1;
        // older saves kept eggs among the pets, and a pet could be waiting
        var moved = s.friends.FindAll(p => p.IsEgg);
        s.friends.RemoveAll(p => p.IsEgg);
        s.friends.AddRange(s.pending.FindAll(p => !p.IsEgg));
        s.pending.RemoveAll(p => !p.IsEgg);
        foreach (var p in moved)
        {
            if (Lay(s, p)) continue;
            if (s.moreNests < MoreNestsMax) { s.moreNests++; Lay(s, p); } // nobody loses an egg
            else { p.hatchAt = 0; s.friends.Add(p); }
        }
        foreach (var p in s.friends) Discover(s, p.kind, p.look);
        foreach (var list in new[] { s.eggs, s.pending })
            foreach (var p in list) p.hatchAt = Math.Min(p.hatchAt, Now() + HatchSeconds(p.kind)); // the device clock was set back
    }

    public static void SelfCheck()
    {
        void Ok(bool b, string m) { if (!b) throw new Exception("SelfCheck: " + m); }
        Ok(PetName.Length == Kinds && Guard.Length == Regions && GuardSpeed.Length == Regions && GateCost.Length == Regions && BaseIncome.Length == Regions, "tables");
        Ok(RollRarity(0, 0) == 0 && RollRarity(.79, 0) == 0 && RollRarity(.85, 0) == 1 && RollRarity(.93, 0) == 2 && RollRarity(.97, 0) == 3 && RollRarity(.99, 0) == 4 && RollRarity(.997, 0) == 5 && RollRarity(.9999999, 11) == 5, "rarity");
        for (int b = 0; b < Regions; b++)
        {
            double sum = 0;
            for (int t = 0; t < 6; t++)
            {
                sum += Chance(t, b);
                Ok(Tier(KindOf(b, t)) == t && RegionOf(KindOf(b, t)) == b && !Fused(KindOf(b, t)), "kind numbers");
                if (b > 0) Ok(t == 0 ? Chance(0, b) < Chance(0, b - 1) && Chance(0, b) > .5 : Chance(t, b) > Chance(t, b - 1), "further regions are luckier");
            }
            Ok(Math.Abs(sum - 1) < 1e-9, "chances add up");
        }
        Ok(Income(MythStart, 0) == 150 && Income(MythStart + 1, 0) == 900 && Income(FineStart, 0) == 2 && Income(FusionStart, 0) == 60 && HatchSeconds(0) == 300 && HatchSeconds(FineStart) == 600 && HatchSeconds(3) == 4800 && HatchSeconds(MythStart) == 9600 && Grade(FusionStart) == "합성" && Grade(MythStart) == "신화" && Grade(FineStart) == "고급" && Grade(1) == "희귀" && Grade(2) == "영웅" && Grade(3) == "전설", "grades");
        var egg = new Pet { kind = 4, look = 1 };
        Ok(!Lucky(egg, .02) && egg.kind == 4 && Lucky(egg, .019) && egg.kind == FineStart + 1 && egg.look == 1, "lucky hatch goes up one grade");
        for (int t = 2; t < 6; t++) Ok(Lucky(egg, 0) && Tier(egg.kind) == t && RegionOf(egg.kind) == 1, "lucky in every grade");
        Ok(!Lucky(egg, 0) && !Lucky(new Pet { kind = FusionStart }, 0), "nothing above mythic");
        var g = new Save { biomes = 2 };
        AddFriend(g, 0, 0); AddFriend(g, 0, 3); AddFriend(g, 1, 0); AddFriend(g, MythStart, 0); AddFriend(g, MythStart, 0);
        Ok(!CanMerge(g, 0, 0) && !CanMerge(g, 0, 2) && !CanMerge(g, 3, 4) && Merge(g, 0, 2, 0, 0) == -1 && g.friends.Count == 5, "only two of one grade merge");
        Ok(Merge(g, 1, 0, .69, .9) == 3 && g.friends.Count == 4 && g.friends[3].kind == FineStart && g.friends[3].look == 3, "merging up keeps the better look");
        AddFriend(g, FineStart, 0);
        Ok(Merge(g, 3, 4, .61, .1) == 3 && g.friends[3].kind == FineStart + 1, "a failed merge keeps the grade");
        AddFriend(g, FineStart, 0); g.companion = g.friends[4].id;
        Ok(!CanMerge(g, 3, 4), "the companion is safe");
        Ok(RollLook(0) == 0 && RollLook(.8) == 1 && RollLook(.9) == 2 && RollLook(.95) == 3 && RollLook(.98) == 4 && RollLook(.995) == 5, "looks");
        Ok(Income(0, 1) == 2 && Income(1, 0) == 3, "income");

        var s = new Save();
        for (int i = 0; i < 5; i++) Ok(BringEgg(s, 0, 0) == i, "five nests");
        Ok(TotalIncome(s) == 0 && s.friends.Count == 0 && HatchLeft(s.eggs[0]) <= 3, "eggs earn nothing and the first ones open at once");
        Ok(BringEgg(s, 0, 1) == -1 && s.pending.Count == 1 && s.eggs.Count == 5, "a sixth egg waits");
        Ok(!BuyNest(s) && s.moreNests == 0, "no coins, no nest");
        s.coins = 450; Ok(BuyNest(s) && s.coins == 350 && Nests(s) == 6 && s.eggs.Count == 6 && s.pending.Count == 0 && s.eggs[5].nest == 5, "a bought nest takes the waiting egg");
        Ok(BuyNest(s) && s.coins == 50 && !BuyNest(s) && Nests(s) == 7, "each nest costs three times more");
        Ok(Hatch(s, 1) == 0 && s.eggs.Count == 5 && !s.friends[0].IsEgg && BringEgg(s, 0, 0) == 5 && s.eggs[5].nest == 1, "a hatched egg frees its nest");
        Hatch(s, 0);
        for (int i = 0; i < 3; i++) BringEgg(s, 0, 0);
        Ok(s.stamps == 1 && s.hatched == 10 && s.eggs.Count == 7 && s.pending.Count == 1, "tenth egg gives a stamp");
        s.eggs[2].look = 3; Ok(Sell(s, 2) == 30 && s.coins == 80 && s.eggs.Count == 7 && s.pending.Count == 0 && s.eggs.TrueForAll(p => s.eggs.FindAll(q => q.nest == p.nest).Count == 1), "the waiting egg takes the sold one's nest");
        Ok(Sell(s, 0) == 0 && s.coins == 80, "nothing to sell twice");
        while (AddFriend(s, 0, 0) >= 0) { }
        Ok(s.friends.Count == 12 && TotalIncome(s) == 0 && Lead(s) && !Lead(s) && TotalIncome(s) == Income(s.friends[0]) && Hatch(s, 0) == -1 && s.eggs.Count == 7, "a full yard keeps the egg closed");
        var e = new Save { metFirst = true };
        AddEgg(e, 3, 1);
        Ok(HatchLeft(e.eggs[0]) > 4790 && SellPrice(e.eggs[0]) == 1200 && TimeText(28799) == "7시간 59분" && TimeText(61) == "1분 1초", "a legend takes 80 minutes");
        ClockShift = -100000; Upgrade(e); Ok(HatchLeft(e.eggs[0]) <= 4800 && !Knows(e, 3), "clock set back, book still empty");
        ClockShift = 0; Ok(HatchLeft(e.eggs[0]) == 0 && e.eggs[0].IsEgg, "time passes while closed");
        var q = new Save { metFirst = true, coins = 70 };
        AddEgg(q, 0, 0); AddEgg(q, 3, 0);
        Ok(RushCost(q.eggs[0]) >= 59 && RushCost(q.eggs[0]) <= 60 && !Rush(q, q.eggs[1]) && Rush(q, q.eggs[0]) && q.coins <= 11 && q.coins >= 10 && HatchLeft(q.eggs[0]) == 0 && !Rush(q, q.eggs[0]), "coins open an egg once");
        q.eggs[1].hatchAt = Now() + 48; Ok(RushCost(q.eggs[1]) <= 24, "nearly ready is nearly free");
        var was = new Save { metFirst = true };
        for (int i = 0; i < 7; i++) was.friends.Add(new Pet { id = 50 + i, hatchAt = Now() + 99 });
        was.friends.Add(new Pet { id = 60, kind = 1 }); was.pending.Add(new Pet { id = 61, kind = 2 });
        Upgrade(was); Upgrade(was);
        Ok(was.eggs.Count == 7 && Nests(was) == 7 && was.friends.Count == 2 && was.pending.Count == 0 && Lead(was) && was.companion == 61 && TotalIncome(was) == 10, "eggs of an older save move to nests");
        Discover(s, 0, 0);
        Ok(!CanStamp(s, 0), "no stamp when the yard is full");
        s.friends.RemoveAt(11);
        Ok(CanStamp(s, 0) && !CanStamp(s, 5), "stamp needs a known kind");
        UseStamp(s, 0, 5);
        Ok(s.stamps == 0 && s.hatched == 10 && s.friends.Count == 12 && s.dex.Contains(5), "stamp used once and not counted as an egg");
        for (int k = 0; k < 4; k++) Discover(s, k, 0);
        Ok(Stage(s) == 2 && Slots(s) == 16 && Hatch(s, 0) == 12, "a bigger yard lets the next egg open");

        var old = new Save();
        old.pets.AddRange(new[] { 0, 5 });
        Upgrade(old); Upgrade(old);
        Ok(old.friends.Count == 2 && old.pets.Count == 0 && old.dex.Count == 2 && Lead(old) && TotalIncome(old) == 18, "old save converts once");

        Ok(Fuse(0, 1) == FusionStart && Fuse(1, 0) == FusionStart && Fuse(0, 0) == -1 && Fuse(1, 2) == -1 && Fuse(10, 11) == MythStart - 1, "fusion pairs");
        var m = new Save();
        for (int k = 0; k < 4; k++) { AddFriend(m, k, 0); Discover(m, k, 0); }
        m.companion = m.friends[1].id;
        Ok(SellPrice(m.friends[0]) == 30 && SellPrice(m.friends[1]) == 90 && SellPrice(m.friends[2]) == 300 && SellPrice(m.friends[3]) == 1200, "price follows the grade");
        Ok(SellAt(m, 1) == 90 && m.coins == 90 && m.friends.Count == 3 && m.friends[1].kind == 2 && m.companion == -1 && Knows(m, 1), "sold once, the book remembers");
        Ok(SellAt(m, 3) == 0 && SellAt(m, -1) == 0 && m.coins == 90, "nothing there to sell");

        var h = new Save { coins = 150 };
        Ok(HeroCost.Length == HeroName.Length && HeroSeries.Length == HeroName.Length && Array.TrueForAll(HeroSeries, x => x >= 0 && x < Series.Length) && !PickHero(h, 2) && h.hero == 1 && h.coins == 150, "too poor to buy");
        Ok(PickHero(h, 10) && h.hero == 10 && h.coins == 50, "buying pays once and dresses up");
        Ok(PickHero(h, 0) && PickHero(h, 10) && h.coins == 50 && h.heroes.Count == 1, "changing back is free");
        var before = new Save { hero = 0 }; Upgrade(before); Ok(before.hero == 1 && HasHero(before, 1), "older saves start as the dinosaur too");
        PickHero(before, 0); Upgrade(before); Ok(before.hero == 0, "a chosen character stays");

        var r = new Save();
        Ok(!HasMaterial(r, 0), "no material yet"); r.returns = 2; Ok(HasMaterial(r, 0) && HasMaterial(r, 1) && !HasMaterial(r, 3), "first task");
        Ok(!PayTraining(r) && r.coins == 0, "no training without coins");
        r.coins = 100; for (int i = 0; i < 25; i++) Ok(PayTraining(r), "paid by the second"); Ok(Math.Abs(r.coins - 93) < 1e-6 && r.train == 0 && r.speedLv == 0, "running alone fills nothing");
        for (int i = 0; i < 4; i++) Ok(!TrainHit(r, false) && r.train == i + 1, "one hit, one step");
        Ok(TrainHit(r, false) && r.speedLv == 1 && r.train == 0, "five steps, one level");
        Ok(!TrainHit(r, true) && r.train == 2 && !TrainHit(r, true) && TrainHit(r, true) && r.speedLv == 2 && r.train == 0, "a great hit counts twice");
        r.coins = 1e12; r.speedLv = 36; Ok(!PayTraining(r) && !TrainHit(r, true) && r.speedLv == 36 && r.coins == 1e12, "training stops at the cap and takes no coins");
        var gauge = new Save { train = 7.5 }; Upgrade(gauge); Ok(gauge.train == 4, "an older gauge still fits");
        for (int b = 0; b < Regions; b++) { r.biomes = b + 1; for (int t = 0; t < 6; t++) Ok(Speed(SpeedCap(r)) > ChaseSpeed(b, t) && (t == 0 ? ChaseSpeed(b, 0) == GuardSpeed[b] : ChaseSpeed(b, t) > ChaseSpeed(b, t - 1)), "guard " + b + " is faster for better eggs, yet escapable"); }
    }
}
