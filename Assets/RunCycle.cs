using UnityEngine;

// One cycle is a left and a right step. Longer strides keep sprinting legible.
public struct RunCycle
{
    public float Phase { get; private set; }
    float swing, air;

    public void Advance(float speed, bool airborne, float dt)
    {
        float groundSpeed = airborne ? 0 : speed;
        float strideLength = 1.95f + .19f * groundSpeed;
        Phase = Mathf.Repeat(Phase + 2 * Mathf.PI * groundSpeed * dt / strideLength, 2 * Mathf.PI);
        float target = 66 * groundSpeed / (groundSpeed + 3.5f);
        swing = Mathf.Lerp(swing, target, 1 - Mathf.Exp(-21 * dt));
        air = Mathf.Lerp(air, airborne ? 1 : 0, 1 - Mathf.Exp(-23 * dt));
    }

    public void Pose(int id, Rig r, float time)
    {
        float wave = Mathf.Sin(Phase), transfer = Mathf.Cos(Phase);
        float amount = swing / 60;
        float degrees = wave * swing;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1 : -1;
            // Tuck the trailing foot during recovery, keep the planted foot straight.
            float recovery = Mathf.Max(0, -side * transfer);
            float leg = side * degrees + 24 * amount * recovery * recovery;
            r.legs[i].localRotation = Quaternion.Euler(leg + air * (side * 37 + 9), 0, 0);
            r.arms[i].localRotation = r.carrying
                ? Quaternion.Euler(-172, 0, side * 12)
                : Quaternion.Euler(-side * degrees, 0, -side * 14);
        }
        Art.PoseHero(id, r, degrees, time);
        // Let the shoulders follow the hips, preserving props and the raised egg grip.
        if (!r.carrying)
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                if (id == 10 || (id == 11 && i == 1)) continue;
                r.arms[i].localRotation = Quaternion.Euler(side * transfer * amount * 9, 0, -side * air * 31)
                    * r.arms[i].localRotation;
            }
        r.body.localPosition += new Vector3(-.042f * transfer * amount, 0, .061f * amount);
        r.head.localRotation *= Quaternion.Euler(4 * amount, -4 * transfer * amount, 0);
    }
}
