using UnityEngine;

public static partial class Art
{
    // Keep the grade visible even when a special look changes the fur.
    static readonly int[] DollCoats = {
        0x737B8C,0x148957,0x165AC7,0x8130CD,0xDB810E,0xDA206D };
    static readonly int[] DollGems = {
        0xFFD339,0x84EF73,0x83FAD3,0x83EFFF,0xFF6635,0xFF91CA,
        0xFFB950,0xC18AFF,0x4BEBCD,0xF58DF4,0x77EEFF,0xFFF39D };

    static void MagicDoll(Transform t,int k,int look,Color fur,Color light,float shine)
    {
        int region=Rules.RegionOf(k), rank=Rules.Tier(k);
        Color coat=C(DollCoats[rank]), gem=C(DollGems[region]), trim=C(TierCol[rank]),
            milk=C(0xFFF5DA), blush=C(0xFF91A0), ink=C(0x281B39), white=Color.white;
        if(look==5) gem=C(0xFF8DF2);
        void O(float x,float y,float z,float w,float h,float d,Color c,float a=0)
            => Ball(t,V(x,y,z),V(w,h,d),c,V(0,0,a),c==fur?shine:0);
        void Dot(float x,float y,float z,float d,Color c) => O(x,y,z,d,d,d,c);
        void Tile(float x,float y,float z,float w,float h,float d,Color c,float a=0)
            => Box(t,V(x,y,z),V(w,h,d),c,V(0,0,a));
        void StarAt(float x,float y,float z,float radius,Color c)
        {
            for(int j=0;j<5;j++){
                float a=j*72*Mathf.Deg2Rad;
                O(x+radius*.48f*Mathf.Sin(a),y+radius*.48f*Mathf.Cos(a),z,
                    radius*.65f,radius*1.35f,radius*.55f,c,-72*j);
            }
        }
        void Fluff(float width,float height,float size,Color c)
        {
            for(int j=-5;j<=5;j++){
                float a=j*.396f;
                Dot(width*Mathf.Sin(a),1.29f+height*Mathf.Cos(a),-.031f,size,c);
            }
        }
        void Halo(float y,float radius,Color c)
        {
            for(int j=0;j<18;j++){
                float a=j*Mathf.PI/9;
                Box(t,V(radius*Mathf.Cos(a),y,radius*Mathf.Sin(a)),V(.064f,.063f,radius*.38f),c,V(0,-20*j,0),.52f);
            }
        }
        bool beak=k is 0 or 3 or 6 or 12 or 18 or 26 or 41 or 45 or 58 or 77;
        bool ghost=k is 28 or 31 or 34 or 42 or 64;
        bool whale=k is 39 or 57 or 62;
        bool dragon=k is 11 or 15 or 19 or 35 or 47 or 56 or 61 or 65;
        bool wings=k is 18 or 23 or 26 or 29 or 45 or 46 or 47 or 58 or 59 or 64 or 65;
        bool bunny=k is 1 or 21 or 37 or 40 or 63;
        bool feline=k is 5 or 13 or 14 or 17 or 29 or 30 or 46 or 55 or 76;
        bool round=k is 4 or 14 or 20 or 54 or 66 or 70 or 75;
        // Bell-shaped travelling coat, mantle, brooch and boots.
        O(0,.48f,-.05f,1.02f,.91f,.86f,coat);
        O(0,.258f,-.055f,1.01f,.23f,.829f,trim);
        O(0,.49f,.241f,.627f,.64f,.35f,Color.Lerp(coat,trim,.32f));
        O(0,.778f,0,1.23f,.31f,1.017f,coat);
        O(0,.708f,0,1.18f,.132f,1.015f,trim);
        Tile(0,.697f,.514f,.215f,.215f,.083f,trim,45);
        Tile(0,.697f,.571f,.136f,.136f,.055f,gem,45);
        for(int s=-1;s<=1;s+=2)
        {
            if(!ghost) O(.224f*s,.134f,.115f,.34f,.268f,.441f,coat);
            O(.513f*s,.575f,.076f,.286f,.447f,.35f,coat,s*29);
            Dot(.6f*s,.495f,.247f,.266f,fur);
            if(wings) for(int j=0;j<3;j++)
                O((.792f-.049f*j)*s,.91f-.185f*j,-.381f,.878f-j*.098f,.265f,.216f,
                    j==1?gem:light,s*(38-j*16));
            if(whale || k is 32 or 33 or 69)
                O(s*.717f,.8f,-.12f,.597f,.274f,.261f,fur,s*28);
            if(ghost) for(int j=0;j<2;j++)
                O(s*(.136f+j*.24f),.233f,.07f,.26f,.403f-j*.09f,.421f,light,s*11);
        }
        // The coat and face have separate silhouettes even at icon size.
        O(0,1.303f,0,1.54f,1.21f,1.29f,fur);
        O(0,1.229f,.334f,1.335f,.932f,.793f,k==31?ink:light);
        for(int s=-1;s<=1;s+=2)
        {
            if(k==6 || k==12) O(.273f*s,1.298f,.584f,.591f,.607f,.205f,milk);
            if(k==6) O(.273f*s,1.298f,.65f,.452f,.451f,.108f,trim);
            if(k==8) Dot(.374f*s,1.704f,.128f,.441f,fur);
            float eyeX=(k==8?.374f:.256f)*s, y=k==8?1.727f:1.315f, z=k==8?.307f:.694f;
            O(eyeX,y,z,.221f,.265f,.101f,k==31?gem:ink);
            O(eyeX-.034f,y+.053f,z+.047f,.085f,.081f,.033f,white);
            O(eyeX+.043f,y-.054f,z+.047f,.049f,.04f,.022f,gem);
            Ball(t,V(.424f*s,1.145f,.642f),V(.223f,.098f,.061f),blush,V(10,s*27,0));
            if(bunny){
                O(.333f*s,1.98f,0,.295f,.964f,.257f,fur,-s*15);
                O(.341f*s,2.042f,.087f,.15f,.663f,.143f,blush,-s*15);
            }
            if(round){
                Dot(s*.541f,1.723f,.01f,.409f,fur);
                O(s*.558f,1.757f,.135f,.235f,.23f,.137f,blush);
            }
            if(feline || k==6){
                O(s*.491f,1.705f,.021f,.446f,.626f,.371f,fur,-24*s);
                O(s*.556f,1.82f,.152f,.208f,.317f,.113f,k==29?gem:blush,-24*s);
            }
            if(dragon || k==25 || k==7){
                O(s*.463f,1.778f,0,.218f,.578f,.211f,trim,-s*36);
                O(s*.598f,2.024f,0,.151f,.358f,.149f,milk,11*s);
                if(k==7) O(s*.728f,1.995f,0,.115f,.34f,.135f,trim,-s*49);
                for(int j=0;j<2;j++) O(.715f*s,1.489f-.203f*j,-.116f,.531f,.209f,.227f,gem,s*(33-j*18));
            }
            if(k is 2 or 22 or 44 or 71 or 38)
                O(.702f*s,1.389f,.022f,.309f,.727f,.314f,k==38?coat:fur,s*18);
            if(k is 36 or 68 or 75){
                Tile(.268f*s,1.962f,0,.059f,.516f,.065f,coat,-21*s);
                Dot(.361f*s,2.194f,0,.222f,gem);
            }
            if(whale || k==32) O(-.79f,1.052f+.12f*s,-.479f,.668f,.256f,.183f,light,s*34);
            if(k is 10 or 24 or 25 or 27 or 60 or 72 || dragon)
                O(s*.124f,1.09f,.719f,.33f,.21f,.207f,light);
        }
        if(beak) O(0,1.149f,.744f,k==41?.461f:.292f,.161f,.237f,C(0xFFB443));
        else if(k==66){
            O(0,1.157f,.734f,.362f,.211f,.145f,blush);
            for(int s=-1;s<=1;s+=2) Dot(.068f*s,1.162f,.803f,.054f,ink);
        }
        else if(k is 8 or 28 or 34 or 42 or 64) O(0,1.15f,.734f,.113f,.134f,.047f,ink);
        else O(0,1.157f,.737f,.128f,.093f,.078f,ink);

        // Signatures follow the existing species IDs, including the late-added fine tier.
        switch(k)
        {
            case 0: case 8: case 16:
                for(int s=-1;s<=1;s+=2) O(.104f*s,1.931f,0,.177f,.409f,.15f,k==16?trim:C(0x79CC54),-s*48);
                break;
            case 2: case 22: case 44: case 77:
                Fluff(.618f,.519f,.382f,fur);
                if(k==22) for(int j=0;j<3;j++) Dot(j*.254f-.244f,1.922f,0,.317f,C(Rainbow[j+2]));
                break;
            case 3: case 18: case 58:
                for(int j=-1;j<=1;j++) O(.218f*j,1.904f,0,.269f,.577f-.154f*j*j,.226f,j==0?C(0xFF5142):trim,-23*j);
                break;
            case 4: case 33: case 68:
                for(int j=0;j<12;j++){
                    float a=j*.429f;
                    Dot(.714f+.322f*Mathf.Sin(a),.912f-.456f*Mathf.Cos(a),-.511f,k==4?.489f:.324f,j%3==1?light:fur);
                }
                break;
            case 9: case 25: case 72:
                Fluff(.679f,.564f,.294f,k==72?milk:coat);
                if(k==25) Crystal(t,V(0,1.502f,.55f),.504f,V(-5,0,0),milk);
                break;
            case 10: case 24: case 27: case 60: case 67:
                for(int j=-3;j<=3;j++) Crystal(t,V(j*.196f,1.773f-j*j*.031f,0),.431f,V(0,0,-j*17),k==67?coat:gem);
                break;
            case 11: case 15: case 19: case 35: case 47: case 56: case 61: case 65:
                for(int j=0;j<6;j++) Dot(-.161f*j,.418f+.027f*j*j,-.47f-.055f*j,.467f-.038f*j,fur);
                Crystal(t,V(-.843f,1.044f,-.749f),.41f,V(0,0,21),gem);
                break;
            case 12: case 13: case 69:
                Tile(0,.683f,.502f,1.145f,.193f,.135f,C(0xEF5465));
                Tile(-.397f,.477f,.497f,.207f,.572f,.142f,C(0xEF5465),-19);
                break;
            case 14: case 55: case 76:
                for(int j=-1;j<=1;j++) O(j*.172f,1.688f,.454f,.097f,.242f,.123f,coat,-j*15);
                break;
            case 17: case 46: case 59:
                for(int j=-1;j<=1;j++) O(j*.621f,.781f,-.582f,.417f,1.299f,.454f,j==0?fur:gem,-53*j);
                break;
            case 20: case 21: case 23:
                for(int s=-1;s<=1;s+=2) O(s*.153f,1.802f,.4f,.368f,.249f,.211f,blush,s*24);
                Dot(0,1.8f,.47f,.222f,trim);
                if(k==23) Crystal(t,V(0,1.833f,.056f),.655f,V(12,0,0),gem);
                break;
            case 26: case 32: case 39: case 57: case 62:
                O(0,1.87f,-.025f,.239f,.642f,.379f,gem,-34);
                if(whale) Dot(-.23f,2.202f,-.026f,.159f,milk);
                break;
            case 28: case 30: case 70:
                O(0,1.756f,0,1.611f,.175f,1.249f,coat,-9);
                for(int j=0;j<5;j++) O(.036f*j,1.831f+.113f*j,0,.998f-.166f*j,.249f,.841f-.146f*j,coat,-11);
                StarAt(0,1.925f,.43f,.166f,trim);
                break;
            case 31: case 38: case 43: case 73:
                for(int j=0;j<3;j++) Tile(0,1.629f+.091f*j,.411f,1.19f-.128f*j,.129f,.385f,k==73?milk:coat,6-j*6);
                Tile(0,1.757f,.629f,.211f,.211f,.092f,gem,45);
                break;
            case 34: case 42: case 74:
                for(int j=-3;j<=3;j++) O(j*.248f,.461f,.263f,.195f,.762f,.201f,fur,j*12);
                if(k==74) for(int s=-1;s<=1;s+=2) for(int j=-1;j<=1;j+=2)
                    O(s*.886f+.094f*j,1.035f,.189f,.218f,.495f,.209f,fur,-j*27);
                break;
            case 36: case 37: case 63: case 75: Halo(1.786f,.838f,gem); break;
            case 40: case 41: case 64:
                for(int j=0;j<5;j++) Dot(.481f*Mathf.Sin(j*1.9f),1.77f+j*.071f,.122f,.185f+.061f*(j%3),light);
                break;
            case 45: Halo(2.074f,.437f,trim); break;
            case 54: Fluff(.724f,.568f,.473f,C(0xFF822F)); break;
        }
        // Region tools are offset to the side to keep the eyes unobstructed.
        if(rank==1)
        {
            // A leather-bound grimoire with coloured corners.
            Tile(.566f,.536f,.432f,.548f,.646f,.188f,coat,-11);
            Tile(.566f,.536f,.531f,.48f,.59f,.071f,milk,-11);
            Tile(.566f,.536f,.584f,.545f,.632f,.065f,coat,-11);
            Tile(.368f,.577f,.623f,.062f,.635f,.062f,trim,-11);
            StarAt(.602f,.53f,.645f,.158f,gem);
        }
        else if(rank==2 || k==31)
        {
            O(.637f,.549f,.421f,.742f,.852f,.217f,trim);
            O(.637f,.549f,.483f,.651f,.744f,.194f,coat);
            Tile(.637f,.549f,.602f,.299f,.299f,.101f,gem,45);
            Tile(.637f,.549f,.661f,.165f,.164f,.052f,milk,45);
        }
        else if(rank==4)
        {
            Tile(.761f,.572f,.371f,.092f,.672f,.113f,coat,-12);
            Tile(.806f,.799f,.389f,.566f,.107f,.159f,trim,-12);
            Tile(.908f,1.225f,.389f,.215f,.864f,.138f,light,-12);
            Tile(.991f,1.636f,.389f,.148f,.15f,.142f,light,33);
            Tile(.908f,1.225f,.467f,.056f,.733f,.05f,gem,-12);
            Dot(.806f,.799f,.481f,.173f,gem);
        }
        else DollWand();
        void DollWand()
        {
            float x=.895f;
            Tile(.798f,.688f,.382f,.093f,1.211f,.101f,trim,-10);
            Dot(.699f,.119f,.383f,.147f,gem);
            switch(region)
            {
                case 0: StarAt(x,1.324f,.387f,.258f,trim); break;
                case 1:
                    for(int j=0;j<3;j++) O(x+.142f*(j-1),1.324f,.4f,.183f,.436f,.143f,j==1?gem:coat,49*(1-j));
                    break;
                case 2: Dot(x,1.31f,.399f,.423f,coat); Dot(x,1.362f,.515f,.258f,gem); break;
                case 3: for(int j=0;j<3;j++) Tile(x,1.335f,.42f,.087f,.61f,.1f,gem,j*60); break;
                case 4: O(x,1.328f,.401f,.37f,.562f,.261f,gem,-15); O(x,1.254f,.512f,.202f,.32f,.147f,trim,14); break;
                case 5: for(int j=0;j<8;j++) Dot(x+.134f*Mathf.Sin(j*.785f),1.35f+.134f*Mathf.Cos(j*.785f),.41f,.193f,j%2==0?white:gem); break;
                case 6: Tile(x,1.294f,.4f,.655f,.358f,.323f,coat,-9); Tile(x,1.294f,.575f,.201f,.201f,.072f,trim,45); break;
                case 7: Dot(x,1.344f,.4f,.438f,milk); for(int s=-1;s<=1;s+=2) Dot(x+s*.087f,1.352f,.581f,.105f,ink); break;
                case 8: for(int j=-1;j<=1;j++) Tile(x+.161f*j,1.376f,.399f,.094f,.455f,.095f,trim,-j*16); Tile(x,1.205f,.401f,.38f,.102f,.102f,trim); break;
                case 9: Dot(x,1.367f,.401f,.398f,gem); O(x,1.367f,.408f,.661f,.091f,.482f,trim,24); break;
                case 10: for(int j=-1;j<=1;j++) Dot(x+.119f*j,1.346f+.082f*j,.427f,.309f,light); break;
                case 11: Crystal(t,V(x,1.129f,.4f),.526f,V(0,0,-10),gem); break;
            }
        }
        if(rank>=3) Tile(0,1.643f,.575f,.183f,.183f,.086f,trim,45);
        if(rank>=4) for(int j=-1;j<=1;j++)
            Crystal(t,V(j*.177f,1.719f,.427f),j==0?.445f:.322f,V(0,0,-23*j),trim);
        // A row of faceted pips is readable from either side and from above.
        for(int j=0;j<=rank;j++)
        {
            float offset=(j-rank*.5f)*.285f;
            Vector3 at=V(offset,2.634f,0);
            Box(t,at,V(.207f,.207f,.207f),ink,V(0,0,45));
            for(int s=-1;s<=1;s+=2)
                Box(t,at+V(0,0,s*.105f),V(.164f,.164f,.044f),trim,V(0,0,45),.54f);
            Box(t,at+V(0,.095f,0),V(.116f,.059f,.135f),trim,default,.54f);
        }
        if(rank==5)
            for(int s=-1;s<=1;s+=2)
                for(int j=0;j<3;j++)
                    O(s*(1.017f-.061f*j),1.152f-.23f*j,-.418f,.357f,1.072f-.137f*j,.197f,
                        j==1?milk:trim,-s*(36+13*j));
        if(look==3) for(int j=0;j<6;j++)
            O((j-2.5f)*.184f,.685f,.543f,.208f,.205f,.115f,C(Rainbow[j]));
    }
}
