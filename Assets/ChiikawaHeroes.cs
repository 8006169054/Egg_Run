using UnityEngine;

public static partial class Art
{
    // IDs 10–18 follow the shop save order. Local +Z faces the viewer.
    static Rig ChiikawaHero(int id)
    {
        var r = new Rig { root = new GameObject(Rules.HeroName[id]).transform,
            arms = new Transform[2], legs = new Transform[2], ears = new Transform[2] };
        var b = r.body = Joint(r.root, Vector3.zero);
        var h = r.head = Joint(b,V(0,1.48f,0));
        Color white = C(0xFFFCFA), ink = C(0x361D21), rose = C(0xFFADB9),
            blue = C(0x82A7BC), ice = C(0xBDE7FF), orange = C(0xFF884E),
            red = C(0xE24947), brown = C(0x996B54), coral = C(0xFF9696);
        Color fur = id switch { 12 or 14 => C(0xFFF1D2), 15 => C(0xFFDEB6),
            17 => C(0xFFF3E5), 18 => brown, _ => white };
        void Oval(Transform p,float x,float y,float z,float w,float height,float depth,Color c,float tilt=0)
            => Ball(p,V(x,y,z),V(w,height,depth),c,V(0,0,tilt));
        void Line(Transform p,Vector3 a,Vector3 end,float size,Color c)
        {
            var d=end-a;
            Ball(p,(a+end)/2,V(size,d.magnitude+size*.75f,size),c,Quaternion.FromToRotation(Vector3.up,d).eulerAngles);
        }
        Oval(b,0,.69f,0,1.31f,1.12f,1.08f,fur);
        Oval(h,0,0,0,1.83f,1.43f,1.53f,id==16 ? ink : fur);
        bool mask = id==16 || id==18;
        if(mask) Oval(h,0,-.054f,.202f,1.59f,1.25f,1.31f,white);
        Vector3 Face(float x,float y,float lift=.009f)
        {
            float u=x/(mask?.795f:.915f), v=(y+(mask?.054f:0))/(mask?.625f:.715f);
            return V(x,y,(mask?.202f:0)+(mask?.655f:.765f)*Mathf.Sqrt(Mathf.Max(0,1-u*u-v*v))+lift);
        }
        void Mark(float x,float y,float xx,float yy,float width,Color c)
            => Line(h,Face(x,y),Face(xx,yy),width,c);
        for(int i=0;i<2;i++)
        {
            int s=2*i-1;
            var leg=r.legs[i]=Joint(b,V(.22f*s,.35f,0));
            if(id!=16) Oval(leg,0,-.135f,.04f,.25f,.43f,.31f,id==12?ink:fur);
            var arm=r.arms[i]=Joint(b,V(.555f*s,.88f,0));
            Oval(arm,0,-.165f,0,.22f,.52f,.26f,fur);
            if(id==10)
            {
                arm.localPosition=V(.52f*s,.8f,.22f);
                Oval(arm,0,-.467f,0,.174f,.203f,.185f,white);
            }
            var ear=r.ears[i]=Joint(h,V(s*.515f,.477f,0));

            float x=s*.267f;
            var eye=Face(x,.014f);
            if(id==13)
            {
                Mark(x-.103f,0,x,.044f,.038f,ink);
                Mark(x,.044f,x+.103f,0,.038f,ink);
            }
            else
            {
                float size=id==15?.16f:id==16?.247f:.204f;
                Ball(h,eye,V(size,id==12?.152f:size*1.05f,.097f),ink);
                Ball(h,eye+V(-.024f,.028f,.049f),V(.082f,.075f,.019f),white);
                Ball(h,eye+V(.036f,-.037f,.045f),V(.04f,.033f,.014f),white);
            }
            if(id!=16)
            {
                Ball(h,Face(.508f*s,-.141f),V(.34f,.214f,.071f),rose,V(12,36*s,0));
                for(int j=-1;j<=1;j++)
                    Ball(h,Face(.508f*s+j*.066f,-.141f,.045f),V(.025f,.099f,.028f),ink,V(12,s*36,-19));
            }
            else for(int j=0;j<2;j++) Mark(.4f*s,-.13f-j*.086f,.56f*s,-.16f-j*.086f,.029f,ink);
            if(id==14)
            {
                Ball(h,Face(x,.24f),V(.163f,.158f,.09f),orange);
                Mark(x,.19f,x+s*.146f,.26f,.073f,orange);
            }
            else if(id!=15) Mark(.213f*s,.238f,.306f*s,id==12?.307f:.197f,.032f,ink);
            Mark(0,-.122f,.056f*s,-.17f,.041f,ink);
            Mark(.056f*s,-.17f,.116f*s,-.14f,.04f,ink);

            switch(id)
            {
                case 10:
                    Oval(ear,0,.14f,0,.274f,.271f,.24f,white);
                    Oval(b,.112f*s,.651f,.535f,.317f,.51f,.174f,coral,-35*s);
                    break;
                case 11:
                case 14:
                    Color tip=id==11?blue:fur;
                    Oval(ear,.051f*s,.117f,0,.411f,.532f,.319f,tip,-26*s);
                    Oval(ear,.119f*s,.239f,0,.252f,.34f,.236f,tip,-26*s);
                    if(id==11)
                        Oval(h,.324f*s,.482f,.159f,.962f,.527f,.807f,blue,-10*s);
                    else for(int j=-2;j<=2;j++)
                    {
                        float a=j*.485f;
                        Oval(h,.874f*s*Mathf.Cos(a),.69f*Mathf.Sin(a),-.12f,.476f,.438f,.528f,orange);
                        Oval(h,.89f*s*Mathf.Cos(a),.69f*Mathf.Sin(a),.086f,.189f,.165f,.103f,C(0xEA6439));
                    }
                    break;
                case 12:
                    Oval(h,.857f*s,.056f,0,.205f,.124f,.15f,ink);
                    break;
                case 13:
                    Oval(ear,s*.231f,.004f,0,.668f,.416f,.27f,white,-14*s);
                    Oval(ear,s*.277f,.013f,.114f,.352f,.221f,.104f,ice,-14*s);
                    for(int j=0;j<3;j++) Mark(.708f*s,.01f-j*.102f,.806f*s,-.046f-j*.102f,.03f,ink);
                    break;
                case 15:
                    Oval(ear,s*.174f,-.041f,0,.227f,.107f,.126f,fur,15*s);
                    break;
                case 16:
                    for(int j=-1;j<=1;j++)
                        Oval(ear,j*.124f,.095f-j*j*.054f,0,.223f,.271f,.217f,ink);
                    Oval(ear,0,.061f,.103f,.242f,.169f,.064f,red);
                    break;
                case 17:
                    for(int j=-1;j<=1;j+=2)
                        Oval(ear,.115f*s+.107f*j,.186f,0,.28f,.54f,.235f,coral,-j*23-s*17);
                    Line(h,V(.198f*s,.642f,0),V(.255f*s,.811f,0),.024f,ink);
                    break;
                case 18:
                    Oval(b,.19f*s,.68f,-.417f,.619f,.962f,.366f,C(0x704638),s*13);
                    break;
            }
        }
        if(id==14 || id==16 || id==17)
        {
            Ball(h,Face(0,-.239f),V(.169f,.237f,.077f),ink);
            Ball(h,Face(0,-.275f,.048f),V(.126f,.124f,.041f),rose);
        }
        else Mark(-.031f,-.239f,.031f,-.239f,.026f,ink);

        var prop=r.pouch=Joint(b,V(0,.576f,-.432f));
        switch(id)
        {
            case 10:
                Oval(prop,0,0,0,.32f,.32f,.33f,white);
                break;
            case 11:
                Oval(prop,0,0,-.249f,.167f,.179f,.703f,blue);
                var fork=Joint(b,V(.705f,.649f,.556f));
                fork.localRotation=Quaternion.Euler(0,0,-19);
                Line(fork,V(0,-.41f,0),V(0,.46f,0),.079f,blue);
                for(int s=-1;s<=1;s+=2)
                {
                    Line(fork,V(0,.42f,0),V(.175f*s,.583f,0),.092f,blue);
                    Line(fork,V(.175f*s,.56f,0),V(.185f*s,.96f,0),.083f,blue);
                    for(int j=0;j<3;j++) Box(fork,V(.23f*s,.614f+j*.124f,0),V(.091f,.091f,.065f),white,V(0,0,45));
                }
                break;
            case 12:
                Mark(.323f,.14f,.579f,.395f,.052f,brown);
                Mark(.382f,.354f,.506f,.19f,.044f,brown);
                for(int j=-5;j<=5;j++)
                    Line(h,V(j*.119f,.69f-j*j*.0069f,0),V(j*.128f,.751f-j*j*.007f,0),.027f,ink);
                Oval(b,0,.961f,0,1.635f,.293f,1.265f,white);
                Oval(b,0,.892f,.612f,.268f,.106f,.086f,ink);
                prop.localPosition=V(0,.951f,-.385f);
                for(int j=0;j<6;j++) Oval(prop,0,-.115f*j,-.053f*j,1.23f+.073f*j,.249f,.171f,white);
                Box(b,V(.205f,.793f,-.793f),V(.126f,1.57f,.126f),brown,V(0,0,-41));
                Box(b,V(.621f,1.272f,-.799f),V(.414f,.082f,.166f),C(0xFFCA69),V(0,0,-41));
                break;
            case 13:
                Ball(h,Face(0,.014f),V(.176f,.164f,.112f),ice);
                for(int j=0;j<=16;j++)
                {
                    float a=j*.226f;
                    Oval(prop,-.51f*Mathf.Sin(a),.524f*(1-Mathf.Cos(a)),-.269f-.027f*j,
                        .43f,.47f,.501f,j%4==1?C(0x97CDEB):ice);
                }
                break;
            case 14:
                for(int j=0;j<5;j++) Oval(prop,-.123f*j,.028f*j*j,-.112f*j,.336f,.352f,.33f,orange);
                break;
            case 15:
                Oval(h,0,.504f,0,1.376f,.474f,1.242f,brown);
                prop.SetParent(h,false);
                prop.localPosition=V(0,.642f,.126f);
                Oval(prop,0,.078f,0,.831f,.267f,.763f,C(0x36565E));
                Oval(prop,0,.013f,.029f,.819f,.07f,.763f,C(0xFFD36E));
                Oval(prop,0,-.036f,.287f,.728f,.066f,.445f,ink);
                Oval(prop,0,.081f,.371f,.116f,.114f,.045f,C(0xFFD36E));
                for(int j=0;j<36;j++)
                {
                    float a=j*Mathf.PI/18;
                    Oval(b,.609f*Mathf.Cos(a),.69f+.192f*Mathf.Cos(a),.54f*Mathf.Sin(a),.134f,.061f,.121f,red);
                }
                Box(b,V(-.498f,.509f,.405f),V(.41f,.309f,.183f),red);
                Box(b,V(-.498f,.551f,.501f),V(.188f,.05f,.05f),white);
                Box(b,V(-.498f,.493f,.501f),V(.05f,.137f,.05f),white);
                break;
            case 16:
                Oval(h,0,.342f,.714f,.279f,.669f,.226f,ink);
                Oval(b,0,.403f,0,1.415f,.799f,1.14f,red);
                Oval(b,0,.621f,0,1.425f,.207f,1.183f,coral);
                for(int j=0;j<14;j++)
                {
                    float a=j*Mathf.PI/7;
                    Oval(b,.617f*Mathf.Cos(a),.474f,.492f*Mathf.Sin(a),.272f,.274f,.214f,C(0xF65F57));
                }
                prop.localPosition=V(-.567f,.302f,-.154f);
                Oval(prop,-.239f,.129f,0,.623f,.247f,.264f,red,-27);
                Oval(prop,-.198f,.281f,0,.256f,.548f,.256f,red,28);
                break;
            case 17:
                for(int j=-1;j<=1;j++) Oval(prop,.16f*j,0,-.116f,.228f,.407f,.217f,coral,-28*j);
                break;
            case 18:
                prop.SetParent(h,false);
                prop.localPosition=V(0,.578f,0);
                Oval(prop,0,.126f,0,.377f,.506f,.361f,brown);
                for(int s=-1;s<=1;s+=2) Oval(prop,s*.194f,.301f,0,.481f,.241f,.26f,brown,s*16);
                break;
        }
        JoinRig(r.root,"chiikawa-"+id);
        PoseChiikawa(id,r,0,0);
        return r;
    }

    static void PoseChiikawa(int id,Rig r,float degrees,float time)
    {
        float stride=degrees/48f, hop=stride*stride, idle=Mathf.Sin(time*3);
        r.body.localPosition=Vector3.up*(.009f*idle+hop*(id==17?.135f:.083f));
        r.head.localRotation=Quaternion.Euler(0,0,(id==14?7:3)*stride+(id==10?4:0));
        for(int i=0;i<2;i++)
        {
            int s=2*i-1;
            r.ears[i].localRotation=Quaternion.Euler(r.carrying?-34:-12*hop,0,s*(3*idle+6*hop));
            if(!r.carrying)
            {
                float spread=id==14 || id==17 ? 67 : 32;
                r.arms[i].localRotation=Quaternion.Euler(s*degrees,0,s*spread);
                if(id==10) r.arms[i].localRotation=Quaternion.FromToRotation(Vector3.down,V(-s*.289f,-.159f,.368f));
                if(id==11 && i==1) r.arms[i].localRotation=Quaternion.Euler(-54,0,19);
            }
        }
        r.pouch.localRotation=id switch
        {
            12 => Quaternion.Euler(14+29*hop+3*idle,0,4*stride),
            15 or 18 => Quaternion.Euler(r.carrying?-65:-6*hop,0,2*stride),
            16 => Quaternion.Euler(0,22*stride,12*idle+16*stride),
            _ => Quaternion.Euler(6*hop,19*stride+5*idle,6*stride)
        };
    }
}
