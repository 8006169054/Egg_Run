using UnityEngine;

// The characters sold in the shop, in the order of Rules.HeroName and Rules.HeroCost.
public static partial class Art
{
    // The model stands on y = 0, looks along +z, is about 2.5 units tall and fills Rig: root, body, head, 2 arms, 2 legs.
    public static Rig Hero(int i)
    {
        switch (i)
        {
            case 0: return Usagi();
            case >= 10 and <= 18: return ChiikawaHero(i);
            case 5: case 6: case 7: case 8: case 9: return ForestHero(i);
            default: return Kid(i - 1); // dinosaur, bear, bunny, frog
        }
    }

    // Extra movement on top of the swinging arms and legs. degrees: the swing now, 0 when standing.
    public static void PoseHero(int i, Rig r, float degrees, float time)
    {
        switch (i)
        {
            case 0: PoseUsagi(r, degrees, time); break;
            case >= 10 and <= 18: PoseChiikawa(i, r, degrees, time); break;
            case 5: case 6: case 7: case 8: case 9: PoseForestHero(i, r, degrees, time); break;
            default:
                r.body.localPosition = Vector3.up * Mathf.Abs(degrees) * .004f;
                r.head.localRotation = Quaternion.identity; // RunCycle turns the head from here, so every pose must reset it
                break;
        }
    }
}
