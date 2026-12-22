using UnityEngine;

public static partial class Art
{
    public static Rig Usagi()
    {
        var r = new Rig { root = new GameObject("Usagi").transform,
            arms = new Transform[2], legs = new Transform[2], ears = new Transform[2] };
        var b = r.body = Joint(r.root, Vector3.zero);
        var h = r.head = Joint(b, V(0, 1.57f, 0));
        Color fur = C(0xFFF0C4), pink = C(0xF9B4B8), ink = C(0x281916);
        Ball(b, V(0,.66f,0), V(1.21f,1.06f,1.02f), fur);
        Ball(b, V(0,.49f,-.49f), V(.36f,.34f,.34f), C(0xFFFAE6));
        Ball(h, Vector3.zero, V(1.84f,1.36f,1.48f), fur);

        // Follow the curved surface so the expression also reads in profile.
        Vector3 Face(float x, float y) => V(x,y,.74f*Mathf.Sqrt(1-x*x/.8464f-y*y/.4624f));
        void Stroke(Vector3 a, Vector3 end, float width)
        {
            var d = end-a;
            Ball(h,(a+end)*.5f,V(width,d.magnitude+width*.72f,width),ink,
                Quaternion.FromToRotation(Vector3.up,d).eulerAngles);
        }
        for (int i=0; i<2; i++)
        {
            int s = i*2-1;
            var ear = r.ears[i] = Joint(h,V(s*.15f,.56f,0));
            Ball(ear,V(0,.32f,0),V(.29f,.88f,.27f),fur);
            Ball(ear,V(s*.025f,.34f,.078f),V(.17f,.69f,.15f),pink);
            var leg = r.legs[i] = Joint(b,V(s*.235f,.36f,0));
            Ball(leg,V(0,-.15f,.04f),V(.29f,.42f,.36f),fur);
            var arm = r.arms[i] = Joint(b,V(s*.52f,.86f,0));
            Ball(arm,V(0,-.16f,0),V(.22f,.52f,.25f),fur);

            var eye = Face(s*.255f,.045f);
            Ball(h,eye,V(.21f,.218f,.105f),ink);
            Ball(h,eye+V(-.025f,.036f,.05f),V(.058f,.043f,.024f),Color.white);
            Ball(h,Face(s*.51f,-.13f),V(.335f,.23f,.09f),pink,V(11,s*29,0));
            for(int j=-1;j<=1;j++)
                Ball(h,Face(s*.51f+j*.08f,-.13f)+V(0,0,.046f),V(.033f,.105f,.034f),C(0x673738),V(10,s*28,-16));
            var prev = Face(s*.23f,.44f);
            for(int j=1;j<=9;j++)
            {
                float a = j*Mathf.PI/18;
                var next = Face(s*(.23f+.29f*Mathf.Sin(a)),.16f+.28f*Mathf.Cos(a));
                Stroke(prev,next,.046f);
                prev = next;
            }
            Stroke(Face(0,-.12f),Face(s*.04f,-.18f),.047f);
            Stroke(Face(s*.04f,-.18f),Face(s*.115f,-.15f),.047f);
        }
        Stroke(Face(.08f,-.17f), Face(.025f,-.26f),.044f);

        // Continuous cross-body strap, visible from the chase camera.
        for(int j=0;j<40;j++)
        {
            float a = j*Mathf.PI/20;
            Ball(b,V(.563f*Mathf.Cos(a),.66f+.202f*Mathf.Cos(a),.51f*Mathf.Sin(a)),
                V(.122f,.077f,.115f),C(0xE8DCC6));
        }
        var bag = r.pouch = Joint(b,V(-.49f,.57f,.305f));
        Color lemon = C(0xFFDD39);
        Ball(bag,V(0,-.08f,0),V(.31f,.31f,.155f),lemon);
        for(int j=0;j<5;j++)
        {
            var q = Quaternion.Euler(0,0,j*72);
            Ball(bag,V(0,-.08f,0)+q*V(0,.135f,0),V(.145f,.21f,.116f),lemon,q.eulerAngles);
        }
        Ball(bag,V(-.06f,-.05f,.075f),V(.049f,.049f,.023f),ink);
        JoinRig(r.root,"usagi");
        PoseUsagi(r,0,0);
        return r;
    }

    public static void PoseUsagi(Rig r, float degrees, float time)
    {
        float stride = degrees/48f, hop = stride*stride;
        r.body.localPosition = Vector3.up*(.087f*hop+.009f*Mathf.Sin(time*3));
        r.head.localRotation = Quaternion.Euler(0,0,-stride*3);
        r.pouch.localRotation = Quaternion.Euler(0,-28,12*stride-9);
        for(int i=0;i<2;i++)
        {
            int s = i*2-1;
            r.ears[i].localRotation = Quaternion.Euler(
                r.carrying ? -79+4*hop : -7-24*hop+3*Mathf.Sin(time*3+i),0,-s*(4+5*hop));
            if(!r.carrying) r.arms[i].localRotation = Quaternion.Euler(s*degrees,0,s*48);
        }
    }
}
