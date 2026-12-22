using UnityEngine;

public static partial class Art
{
    // Stable shop IDs. The two secondary joints animate different parts per species.
    static Rig ForestHero(int id)
    {
        var root = new GameObject(Rules.HeroName[id]).transform;
        var r = new Rig { root = root, arms = new Transform[2], legs = new Transform[2],
            aura = new Transform[2] };
        var b = r.body = Joint(root, Vector3.zero);
        var h = r.head = Joint(b, V(0,1.52f,0));
        Color fur = C(id == 5 ? 0xAC6543 : id == 6 ? 0x8060AB : id == 7 ? 0xFFBD28 :
                      id == 8 ? 0xACDEEF : 0xF56B36);
        Color trim = C(id == 5 ? 0x24BDA6 : id == 6 ? 0xFFAF4A : id == 7 ? 0x553528 :
                       id == 8 ? 0x305EAC : 0x36896B);
        Color milk = C(0xFFF3D9);
        Ball(b,V(0,.73f,0),V(1.05f,1.06f,.91f),fur);
        Ball(b,V(0,.67f,.23f),V(.82f,.85f,.55f),milk);
        Ball(h,Vector3.zero,V(1.54f,1.3f,1.32f),fur);
        Ball(b,V(0,1.02f,0),V(1.13f,.24f,1.01f),trim);
        Ball(b,V(0,.93f,.49f),V(.2f,.2f,.12f),C(0xFFDA59));
        for(int i=0;i<2;i++)
        {
            int s = 2*i-1;
            var leg = r.legs[i] = Joint(b,V(.22f*s,.46f,0));
            Ball(leg,V(0,-.18f,.02f),V(.31f,.5f,.33f),fur);
            Ball(leg,V(0,-.34f,.085f),V(.37f,.24f,.49f),trim);
            var arm = r.arms[i] = Joint(b,V(.51f*s,.94f,0));
            Ball(arm,V(0,-.24f,0),V(.255f,.64f,id==8 ? .43f : .3f),fur);
            Ball(arm,V(0,-.48f,0),V(.26f,.21f,.29f),milk);
            Eye(h,V(.27f*s,.015f,.614f),id==6 ? 1.16f : .85f);
            Ball(h,V(.459f*s,-.136f,.505f),V(.22f,.115f,.065f),C(0xFF9290),V(12,s*31,0));
            Ball(h,V(.101f*s,-.185f,.611f),V(.273f,.216f,.162f),milk);
            Transform joint;
            switch(id)
            {
                case 5: // Otter, shell clasp and whiskers
                    joint = Joint(h,V(.61f*s,.34f,0));
                    Ball(joint,Vector3.zero,V(.39f,.39f,.24f),fur);
                    Ball(joint,V(.035f*s,.025f,.09f),V(.24f,.24f,.09f),trim);
                    for(int j=0;j<2;j++)
                        Ball(h,V(.32f*s,-.205f-.065f*j,.61f),V(.28f,.027f,.03f),Dark,V(0,s*20,-s*j*14));
                    Ball(b,V(.096f*s,.91f,.511f),V(.126f,.24f,.11f),C(0xFFCB78),V(0,0,-s*35));
                    break;
                case 6: // Gliding membranes and curled plume
                    joint = Joint(b,V(.44f*s,.88f,-.2f));
                    Ball(joint,V(.21f*s,-.19f,0),V(.69f,.77f,.15f),C(0xC7A1E9),V(0,0,-s*38));
                    Ball(h,V(.485f*s,.485f,0),V(.37f,.46f,.28f),fur,V(0,0,-s*22));
                    Ball(h,V(.5f*s,.512f,.1f),V(.21f,.28f,.12f),milk);
                    break;
                case 7: // Honeybee
                    joint = Joint(b,V(.21f*s,.89f,-.39f));
                    Ball(joint,V(.38f*s,.16f,0),V(.99f,.49f,.16f),C(0xA1E7F9),V(0,0,s*29));
                    Ball(joint,V(.29f*s,-.19f,0),V(.7f,.4f,.15f),C(0xD9FAFF),V(0,0,-s*32));
                    Ball(h,V(.28f*s,.681f,0),V(.063f,.45f,.065f),trim,V(0,0,-s*23));
                    Ball(h,V(.37f*s,.89f,0),Vector3.one*.19f,trim);
                    break;
                case 8: // Seal with a sailor cap and split tail
                    joint = Joint(b,V(.11f*s,.42f,-.32f));
                    Ball(joint,V(.17f*s,0,-.27f),V(.36f,.17f,.74f),fur,V(0,-s*33,0));
                    for(int j=0;j<3;j++)
                        Ball(h,V(s*.63f,.12f-j*.12f,-.37f),Vector3.one*.155f,trim);
                    break;
                default: // Fox
                    joint = Joint(h,V(.44f*s,.35f,0));
                    for(int j=0;j<5;j++)
                        Ball(joint,V(.023f*s*j,.095f*j,0),V(.49f-j*.094f,.3f,.32f-j*.045f),j>=3 ? Dark : fur);
                    Ball(joint,V(.045f*s,.14f,.115f),V(.22f,.32f,.13f),milk,V(0,0,-s*15));
                    Ball(h,V(.39f*s,-.31f,.399f),V(.59f,.28f,.25f),milk,V(0,s*29,s*21));
                    break;
            }
            r.aura[i]=joint;
        }
        Ball(h,V(0,-.119f,.705f),V(.154f,.103f,.084f),Dark);
        if(id==8)
        {
            Ball(h,V(0,.572f,0),V(.92f,.24f,.85f),trim);
            Ball(h,V(0,.688f,0),V(.98f,.25f,.91f),Color.white);
            Ball(h,V(0,.81f,0),Vector3.one*.18f,C(0xF44D54));
        }
        if(id==7)
            for(int j=0;j<2;j++) Ball(b,V(0,.55f+j*.236f,0),V(1.08f,.14f,1.035f),trim);
        if(id==5 || id==6 || id==9)
        {
            var tail = r.pouch = Joint(b,V(0,.49f,-.32f));
            float width = id==5 ? .28f : .57f;
            Ball(tail,V(0,0,-.42f),V(width,width,1.08f),fur);
            if(id!=5) Ball(tail,V(0,.03f,-.81f),V(width*.88f,width*.88f,.59f),milk);
        }
        JoinRig(root,"forestHero"+id);
        PoseForestHero(id,r,0,0);
        return r;
    }

    static void PoseForestHero(int id, Rig r, float degrees, float time)
    {
        float step = degrees/48f, bounce = step*step, breath = Mathf.Sin(time*3);
        r.body.localPosition = Vector3.up*(.1f*bounce+.009f*breath);
        r.head.localRotation = Quaternion.Euler(0,0,-step*3);
        if(r.pouch) r.pouch.localRotation = Quaternion.Euler((id==5 ? 0 : 40)+9*bounce,21*step+6*breath,0);
        for(int i=0;i<2;i++)
        {
            int s = i*2-1;
            r.aura[i].localRotation = id==7 ? Quaternion.Euler(0,s*(28+26*Mathf.Sin(time*24)),0)
                : id==8 ? Quaternion.Euler(14*step*s,0,0)
                : Quaternion.Euler(r.carrying ? -32 : -16*bounce,0,s*(breath*4+step*8));
        }
    }
}
