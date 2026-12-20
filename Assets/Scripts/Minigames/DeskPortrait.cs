using UnityEngine;
using static ShiftDesk;

// A low-resolution portrait for profiles that still use the scene's blank silhouette.
internal sealed class DeskPortrait
{
    readonly Texture2D sheet;
    readonly Sprite[] frames=new Sprite[3];
    public DeskPortrait(string name)
    {
        int hash=17;
        foreach(char c in name??"")hash=unchecked(hash*31+c);
        var rng=new System.Random(hash);
        int ink=0x171d2a,hair=new[]{0x272033,0x553039,0x402733,0x9f6239,0x222e40}[rng.Next(5)];
        int coat=new[]{0xdd5147,0x007c86,0xea953a,0x6973b5,0x4476b4}[rng.Next(5)];
        int backdrop=new[]{0x295a70,0x563a60,0x27705c,0x574453}[rng.Next(4)];
        bool glasses=rng.Next(3)!=0;
        int fringe=rng.Next(3);
        sheet=new Texture2D(96,32,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        for(int f=0;f<3;f++)
        {
            void Fill(int x,int y,int w,int h,int color)
            {
                var tint=C(color);
                for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)sheet.SetPixel(f*32+i,31-j,tint);
            }
            Fill(0,0,32,32,backdrop);
            for(int k=0;k<32;k+=4)Fill(k,0,1,32,0x28414f);
            Fill(1,1,2,1,0x77bdbb);Fill(2,0,1,3,0x77bdbb);
            Fill(29,5,1,1,0xffde99);Fill(5,23,1,1,0xffde99);
            Fill(10,2,12,2,ink);Fill(7,4,18,3,ink);Fill(6,6,20,11,ink);
            Fill(7,7,18,10,hair);Fill(8,5,16,5,hair);Fill(11,3,10,4,hair);
            Fill(5,14,22,5,ink);Fill(6,15,20,3,0xce7351);Fill(8,12,16,10,ink);
            Fill(10,19,12,5,ink);Fill(12,22,8,6,ink);Fill(13,22,6,6,0xbb6548);
            Fill(9,10,14,10,0xf9b26e);Fill(10,19,12,2,0xf9b26e);Fill(11,21,10,1,0xe49460);
            Fill(9,10,2,8,0xe49460);Fill(21,10,2,8,0xe49460);Fill(10,8,12,3,0xf9b26e);
            if(fringe==0){Fill(7,6,10,4,hair);Fill(9,8,5,3,hair);}
            else if(fringe==1){Fill(16,6,7,4,hair);Fill(19,9,4,2,hair);}
            else {Fill(10,7,12,2,hair);Fill(14,8,3,3,hair);}
            Fill(10,5,5,1,0xa16754);Fill(10,11,4,1,ink);Fill(18,11,4,1,ink);
            for(int x=9;x<=17;x+=8)
            {
                if(glasses){Fill(x,12,6,5,ink);Fill(x+1,13,4,3,0xffd297);}
                Fill(x+2,14,2,f==2?1:2,ink);
                Fill(x+1,17,3,1,0xed8260);
            }
            if(glasses)Fill(15,13,2,1,ink);
            Fill(14,18,5,f==1?3:1,ink);
            if(f==1)Fill(15,20,3,1,0xf37463);
            else Fill(18,17,1,1,ink);
            Fill(7,25,18,7,ink);Fill(4,27,24,5,ink);Fill(3,29,26,3,ink);
            Fill(8,26,16,6,coat);Fill(5,28,22,4,coat);Fill(4,30,24,2,coat);
            Fill(12,25,8,2,0xffe4b7);Fill(14,27,4,2,0xffe4b7);Fill(15,29,2,3,ink);
        }
        sheet.Apply(false,true);
        for(int f=0;f<3;f++)frames[f]=Sprite.Create(sheet,new Rect(f*32,0,32,32),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
    }
    public Sprite Frame(bool talk)=>frames[GameLanguage.ReduceMotion?0:Time.time%3.53f<.13f?2:talk && Mathf.Sin(18*Time.time)>.14f?1:0];
    public void Dispose(){foreach(var frame in frames)Object.Destroy(frame);Object.Destroy(sheet);}
}
