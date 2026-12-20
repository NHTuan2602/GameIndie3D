using UnityEngine;
using TMPro;
using static FilmMesh;
using static GameLanguage;

// Service lifts at both ends connect the original floors to a walkable west wing.
public sealed partial class OfficeAnnex : MonoBehaviour
{
    public static readonly Vector3 Origin=V(-24,14,9);
    public static readonly Vector3 Lobby=V(53.43f,15.3f,6.44f);
    static readonly Vector3 Upper=V(41.45f,19.82f,10f);
    static readonly Vector3 Entry=V(2.5f,.96f,2.4f), Exit=V(29.4f,.96f,21.24f);
    readonly Vector3[] notes={V(6.4f,1,10.4f),V(25,1,5.8f),V(17,1,20.4f)};
    readonly Vector3[] path={V(17,0,4),V(17,0,16),V(28,0,16),V(28,0,3)};
    PlayerController hero;
    Transform zone;
    Material paint;
    TMP_Text caption;
    TMP_FontAsset font;
    FilmMesh b;
    StreetActor sentry,nam;
    Transform scanner;
    bool powerOff;
    float blindUntil;
    static readonly Vector3 breaker=V(14,1.1f,21);
    static readonly Vector3 locker=V(19.7f,1,12);
    bool hiding;
    Vector3 returnSpot;
    CharacterController Body=>hero.GetComponent<CharacterController>();
    int waypoint=1,read;
    float seen,next;
    bool inside;
    readonly Vector3 hatch=V(9,1,9.35f), landing=V(22.55f,.96f,9.35f);
    float sweep,lockout;
    TMP_Text signal;
    UnityEngine.UI.Image track;
    GameObject monitor;
    public bool DoorClear=>sweep>=2.3f;
    public static bool AtDoor(Vector3 p)=>p.x>7.95f && p.x<10 && Mathf.Abs(p.z-9.35f)<1.42f;
    static bool Available(GameManager gm)=>gm && (gm.survival.westNotes==7 ||
        (gm.currentDay==4 && gm.survival.extension07!=0));
    static float Window(GameManager gm)=>gm.currentDay==4?gm.survival.StoreWindow:1.3f;
    static bool Partner(GameManager gm)=>gm.currentDay==4 && gm.survival.HasPartner;

    internal bool InCover=>hiding;
    internal bool PowerCut=>Time.time<blindUntil;
    internal bool NamHere=>nam && nam.gameObject.activeSelf;
    public bool Inside=>inside;
    public int Intel=>read;
    const int steel=0x273a49,wood=0x996246,gold=0xfbb74e,mint=0x51e5c1;
    public void Setup(PlayerController player,RuntimeAnimatorController controller,TMP_FontAsset face)
    {
        hero=player;
        read=GameManager.instance?GameManager.instance.survival.westNotes:0;
        font=face;
        zone=transform;
        zone.position=Origin;
        paint=new Material(Resources.Load<Shader>("TGV/Film"));
        b=new FilmMesh();
        Block(V(16,-.14f,12),V(32,.28f,24),0x405356);
        Block(V(16,3.93f,12),V(32,.2f,24),0x1c2c39);
        for(int k=0;k<2;k++)
        {
            Block(V(16,1.95f,24*k),V(32,3.9f,.22f),steel);
            Block(V(32*k,1.95f,12),V(.22f,3.9f,24),steel);
            for(int j=1;j<=7;j++)
            {
                var p=V(32*k,2.14f,j*3);
                b.Box(0x11233a,p,V(.249f,1.87f,2.63f));
                for(int l=0;l<6;l++)
                {
                    float y=.53f+.117f*((j+2*l)%6);
                    b.Box(0x28344e,p+V(0,-.9f+y*.5f,l*.407f-1),V(.266f,y,.39f));
                    b.Box(l%3==0?gold:mint,p+V(0,-1+y,l*.407f-1),V(.276f,.082f,.166f));
                }
            }
        }
        for(int i=1;i<32;i++)b.Box(0x34464b,V(i,.002f,12),V(.022f,.005f,24));
        for(int i=1;i<24;i++)b.Box(0x34464b,V(16,.002f,i),V(32,.005f,.022f));
        for(int i=2;i<32;i+=5)
        for(int j=3;j<24;j+=6)b.Box(0xf7e2a3,V(i,3.8f,j),V(2.65f,.056f,.265f),default,0);
        foreach(int x in new[]{10,21})
        {
            foreach(var z in new[]{2,10,20})
            {
                float depth=z==2?4:z==10?6:5;
                Block(V(x,1.42f,z),V(.26f,2.84f,depth),0x466064);
                b.Box(gold,V(x,2.86f,z),V(.29f,.08f,depth));
            }
        }
        for(int j=0;j<3;j++)for(int i=0;i<2;i++)
        {
            float x=4+i*3.25f,z=7+j*4;
            Block(V(x,.45f,z),V(2.48f,.9f,1),wood);
            b.Box(0xc89767,V(x,.93f,z),V(2.57f,.075f,1.08f));
            b.Box(steel,V(x,1.32f,z),V(.99f,.63f,.08f));
            b.Box(0x0b252d,V(x,1.35f,z-.05f),V(.91f,.51f,.03f));
            for(int q=0;q<4;q++)b.Box(i==0?mint:gold,V(x-.21f,1.21f+q*.079f,z-.073f),V(.27f+.088f*((j+q)%3),.029f,.026f));
            b.Box(steel,V(x,.98f,z-.32f),V(.79f,.056f,.21f));
            b.Box(steel,V(x,.47f,z-1.1f),V(.58f,.14f,.58f));
            b.Rod(steel,V(x,0,z-1.1f),V(x,.48f,z-1.1f),.05f);
            b.Box(steel,V(x,.79f,z-1.42f),V(.58f,.83f,.09f));
        }
        for(int i=0;i<4;i++)
        {
            float x=i<2?13:24,z=i%2==0?7:12;
            Block(V(x,1.3f,z),V(3.7f,2.6f,.95f),steel);
            for(int row=0;row<4;row++)for(int j=0;j<8;j++){
                var a=V(x-1.55f+j*.44f,.36f+row*.59f,z);
                b.Box((i+row+j)%3==0?0x86876c:wood,a,V(.4f,.51f,1.06f));
                b.Box(0xf7ecce,a+V(0,.04f,0),V(.24f,.13f,1.08f));
            }
        }
        Block(V(16,1,22),V(5,2,1.4f),steel);
        for(int i=0;i<6;i++)b.Box(i%2==0?mint:gold,V(14.15f+i*.72f,1.6f,21.25f),V(.45f,.11f,.19f));
        for(int i=0;i<2;i++)
        {
            float x=i==0?2.5f:29.4f,z=i==0?.162f:23.838f;
            b.Box(0x526b75,V(x,1.42f,z),V(2.47f,2.84f,.12f));
            b.Box(steel,V(x,1.4f,z),V(.044f,2.8f,.134f));
            b.Box(mint,V(x,2.9f,z),V(2.64f,.074f,.24f));
        }
        foreach(var loc in notes){
            b.Box(gold,loc+V(0,.3f,0),V(.15f,.15f,.15f),V(0,0,45),0);
            b.Box(gold,loc+V(0,.63f,0),V(.11f,.37f,.11f),default,0);
        }
        Sign(V(5,2.96f,6),"01    /    "+V("TỔNG ĐÀI","CALL CENTRE","CENTRALITA"));
        Sign(V(15,2.96f,6),"02    /    "+V("HỒ SƠ","ARCHIVE","ARCHIVO"));
        Sign(V(25.5f,2.96f,6),"03    /    "+V("KHO","STORAGE","ALMACÉN"));
        Sign(V(16,2.61f,21),V("PHÒNG ĐIỆN","POWER","ELECTRICIDAD"));
        Sign(V(29.4f,2.4f,23.6f),V("LỐI RA   [G]","EXIT   [G]","SALIDA   [G]"));
        // Service hatch, camera and a striped waiting line at the operators' end of the archive.
        b.Box(0x182b37,V(9.84f,1.22f,9.35f),V(.09f,2.44f,2.33f));
        for(int n=0;n<10;n++)b.Box(0x476066,V(9.77f,.12f+.232f*n,9.35f),V(.08f,.2f,2.14f));
        for(int n=0;n<12;n++)b.Box(n%2==0?gold:steel,V(8.2f,.014f,8.24f+.2f*n),V(.18f,.02f,.2f));
        var eye=new FilmMesh();
        eye.Box(steel,V(-.32f,0,0),V(.84f,.27f,.41f));
        eye.Box(0x07151e,V(-.75f,0,0),V(.08f,.23f,.32f));
        eye.Box(0xff5639,V(-.81f,0,0),V(.08f,.15f,.21f));
        scanner=eye.Make("Camera 03",zone,paint).transform;
        scanner.localPosition=V(9.84f,2.76f,9.35f);
        // Breaker panel and a bank of recessed metal lockers in the archive.
        b.Box(0x162431,breaker,V(.78f,1.32f,.34f));
        b.Box(gold,breaker+V(0,.28f,-.19f),V(.54f,.1f,.1f));
        b.Box(0xd04032,breaker+V(0,-.08f,-.21f),V(.21f,.38f,.22f));
        for(int i=-1;i<2;i++)
        {
            var door=locker+V(.6f,.08f,1.02f*i);
            Block(door,V(1.01f,2.16f,.99f),0x294958);
            b.Box(0x58747a,door+V(-.52f,0,0),V(.06f,2.06f,.92f));
            b.Box(i==0?gold:steel,door+V(-.59f,0,.3f),V(.1f,.31f,.07f));
            for(int j=0;j<4;j++)b.Box(steel,door+V(-.57f,.59f+j*.08f,0),V(.05f,.043f,.6f));
        }
        b.Box(0x132335,V(9.66f,1.6f,9.35f),V(.11f,.64f,1.32f));
        var placard=new GameObject("Kho 03").AddComponent<TextMeshPro>();
        placard.transform.SetParent(zone,false);
        placard.transform.localPosition=V(9.59f,1.6f,9.35f);
        placard.transform.localRotation=Quaternion.Euler(0,90,0);
        placard.alignment=TextAlignmentOptions.Center;
        if(font)placard.font=font;
        placard.fontSize=4.3f;placard.text="03  [G]";placard.color=SurvivalUI.Gold;
        // Rice box, egg and chopsticks on the shelf beside the destination.
        b.Box(steel,V(23.6f,.84f,11.37f),V(1.65f,.12f,.81f));
        b.Box(0xefe7c1,V(23.6f,1,11.34f),V(.56f,.16f,.38f));
        b.Box(gold,V(23.51f,1.09f,11.34f),V(.12f,.03f,.12f));
        for(int i=0;i<2;i++)b.Box(wood,V(23.6f,1.1f,11.21f+.032f*i),V(.66f,.022f,.02f));
        BuildBreakRoom();
        b.Make("Cánh Tây • 32 × 24",zone,paint);
        b=null;
        sentry=StreetActor.Spawn(Cast.Officer,zone,controller,Origin+path[0]);
        if(GameManager.instance && Partner(GameManager.instance))
        {
            nam=StreetActor.Spawn(Cast.Nam,zone,controller,Origin+V(24.68f,0,10.61f));
            nam.gameObject.SetActive(false);
        }
        var ui=SurvivalUI.CanvasRoot("Lối kỹ thuật",78);
        monitor=SurvivalUI.Panel(ui,"Máy lẻ 07 / Kho 03",new Color32(11,24,36,242),.24f,.275f,.52f,.115f).gameObject;
        signal=SurvivalUI.Label(monitor.transform,font,28,.025f,.24f,.95f,.7f,"");
        signal.alignment=TextAlignmentOptions.Center;
        track=SurvivalUI.Panel(monitor.transform,"Đèn pin",Color.red,.03f,.1f,.94f,.076f);
        monitor.SetActive(false);
        var strip=SurvivalUI.Panel(ui,"Nhắc thám thính",new Color32(8,20,26,226),.156f,.193f,.688f,.071f);
        caption=SurvivalUI.Label(strip.transform,font,25,.02f,.04f,.96f,.92f,"");
        caption.alignment=TextAlignmentOptions.Center;
        caption.color=new Color32(255,208,86,255);
    }

    void Block(Vector3 p,Vector3 size,int color)
    {
        b.Box(color,p,size);
        var col=gameObject.AddComponent<BoxCollider>();
        col.center=p;
        col.size=size;
    }
    void Sign(Vector3 p,string name)
    {
        var obj=new GameObject("Bảng • "+name);
        obj.transform.SetParent(zone,false);
        obj.transform.localPosition=p;
        var label=obj.AddComponent<TextMeshPro>();
        if(font)label.font=font;
        label.fontSize=4.7f;
        label.alignment=TextAlignmentOptions.Center;
        label.text=name;
        label.color=new Color32(255,207,104,255);
        b.Box(0x10202b,p+V(0,0,.065f),V(5.39f,.72f,.062f));
        b.Box(mint,p+V(0,-.376f,.037f),V(5.39f,.04f,.081f));
    }
    void OnDestroy()
    {
        if(paint)Destroy(paint);
        foreach(var mesh in GetComponentsInChildren<MeshFilter>())
            if(mesh.name.StartsWith("Cánh Tây") || mesh.name=="Camera 03")Destroy(mesh.sharedMesh);
        if(monitor)Destroy(monitor.transform.parent.gameObject);
    }
    void MoveLift(Vector3 destination,bool enter,bool reverse)
    {
        var cc=hero.GetComponent<CharacterController>();
        cc.enabled=false;
        hero.transform.SetPositionAndRotation(destination,Quaternion.Euler(0,reverse?180:0,0));
        cc.enabled=true;
        inside=enter;hiding=false;
        seen=0;
        next=Time.time+2.4f;
        caption.text=enter?V("CÁNH TÂY   /   Tìm 3 dấu !   •   Tránh bảo vệ","WEST WING   /   Find 3 clues. Avoid the guard.","ALA OESTE   /   Busca 3 pistas. Evita al guardia."):"";
    }
    public void Use()
    {
        Vector3 p=hero.transform.position;
        if(!inside)
        {
            if(Vector3.Distance(p,Lobby)<2.65f)MoveLift(Origin+Entry,true,false);
            else if(Vector3.Distance(p,Upper)<2.65f)MoveLift(Origin+Exit,true,true);
            return;
        }
        p-=Origin;
        if(BreakRoom(p,true))return;
        if(Vector3.Distance(p,Entry)<2.9f){MoveLift(Lobby,false,false);return;}
        if(Vector3.Distance(p,Exit)<2.9f){MoveLift(Upper,false,false);return;}
        if(Vector3.Distance(p,breaker)<2.05f)
        {
            if(!powerOff)
            {
                powerOff=true;blindUntil=Time.time+18;
                caption.text=V("CẦU DAO   /   Camera tắt 18 giây. Tầm nhìn bảo vệ giảm.","POWER   /   Cameras off for 18 s. Guard vision reduced.","CORRIENTE   /   Cámaras apagadas 18 s. Visión reducida.");
                next=Time.time+2.4f;
            }
            return;
        }
        if(Vector3.Distance(p,locker)<1.8f)
        {
            hiding=!hiding;
            if(hiding)
            {
                returnSpot=hero.transform.position;
                Body.enabled=false;
                hero.transform.position=Origin+V(19.15f,.96f,12);
                Body.enabled=true;
            }
            else
            {
                Body.enabled=false;hero.transform.position=returnSpot;Body.enabled=true;
            }
            next=0;
            return;
        }
        if(AtDoor(p))
        {
            var gm=GameManager.instance;
            if(!Available(gm) || Time.time<lockout)return;
            var run=gm.survival;
            if(!DoorClear && Time.time>=blindUntil)
            {
                sweep=0;lockout=next=Time.time+1.35f;
                caption.text=V("BẢO VỆ   /   Ai đứng đó?    +3 nghi ngờ","GUARD   /   Who’s there?    +3 suspicion","GUARDIA   /   ¿Quién anda ahí?   +3 sospecha");
                run.Adjust(0,3);
            }
            else
            {
                MoveLift(Origin+landing,true,false);
                next=Time.time+4.4f;
                caption.text=Partner(gm)?V("“Sườn đâu?” Nam lật quả trứng. “Chắc ở mặt bên kia.”","“Where’s the pork?” Nam flips the egg. “Other side?”","¿Y la carne? Nam voltea el huevo. «¿Al otro lado?»"):
                  gm.currentDay==4 && run.extension07==1?V("Hộp cơm còn ấm. Nam gạch chữ “hai”, viết lại “một”.","Dinner is warm. Nam crossed out ‘two’ and wrote ‘one’.","La cena sigue caliente. Nam tachó «dos» y puso «uno»."):
                  V("QUA KHO   /   Khép cửa thật nhẹ.","STORE   /   Close the door quietly.","ALMACÉN   /   Cierra sin ruido.");
                if(!run.crossedStore)run.Adjust(-10);
                run.crossedStore=true;
                if(nam)
                {
                    nam.gameObject.SetActive(true);
                    SurvivalState.Earn(SurvivalState.Medal.Together);
                }
            }
            SaveManager.instance?.AutoSaveGameData();
            return;
        }
        for(int i=0;i<3;i++)if(Vector3.Distance(p,notes[i])<2.6f)
        {
            if((read & (1<<i))==0 && GameManager.instance)GameManager.instance.survival.Adjust(-4);
            read|=1<<i;
            if(read==7)SurvivalState.Earn(SurvivalState.Medal.Scout);
            if(GameManager.instance)
            {
                GameManager.instance.survival.westNotes=read;
                SaveManager.instance?.AutoSaveGameData();
            }
            next=Time.time+4;
            caption.text=read==7?V("ĐỦ 3 MANH MỐI   /   Mở kho 03 và phòng kín sau căng tin","3 CLUES   /   Store 03 and secret office unlocked","3 PISTAS   /   Almacén 03 y despacho secreto abiertos"):i==0?V("SỔ TRỰC   /   Kìm được cất trên bàn bảo trì.","Nippers are on the maintenance bench.","Los alicates están en el taller."):
                i==1?V("PHIẾU XUẤT KHO   /   Cuộn dây ở kệ trên tầng cao.","The rope is on the upper floor rack.","La cuerda está en la estantería de arriba."):
                V("SƠ ĐỒ   /   Mang đủ bốn món lên sân thượng đêm cuối.","Bring all four tools to the roof on the last night.","Lleva las cuatro herramientas al techo la última noche.");
            return;
        }
    }
    void LateUpdate()
    {
        if(caption)caption.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(caption.text));
    }
    void Update()
    {
        bool show=false;
        if(!hero || !hero.enabled || Time.timeScale==0){if(monitor)monitor.SetActive(false);if(caption)caption.text="";return;}
        Vector3 p=hero.transform.position;
        var manager=GameManager.instance;
        bool waiting=inside && AtDoor(p-Origin);
        if(!waiting)sweep=0;
        else if(Available(manager) && Time.time>=lockout)
        {
            float span=Window(manager);
            sweep=(sweep+Time.deltaTime)%(2.3f+span);
            show=true;
            signal.text=DoorClear?V("[G]  ĐI NGAY   /   Kho 03","[G]  GO NOW   /   Store 03","[G]  AHORA   /   Almacén 03"):
                Partner(manager)?V("NAM   /   Chờ đã… Để tớ gọi ông bảo vệ.","NAM   /   Wait… I’ll distract him.","NAM   /   Espera… voy a distraerlo."):
                V("CHỜ ĐÃ   /   Đèn pin đang quét","WAIT   /   Flashlight sweeping","ESPERA   /   Linterna encendida");
            signal.color=track.color=DoorClear?ShiftDesk.Mint:ShiftDesk.Red;
            float fraction=DoorClear?(sweep-2.3f)/span:sweep/2.3f;
            track.rectTransform.anchorMax=new Vector2(.97f-.94f*fraction,.176f);
        }
        bool blackout=Time.time<blindUntil;
        if(show && blackout)
        {
            signal.text=V("[G]  QUA KHO","[G]  CROSS","[G]  CRUZAR")+"   /   "+Mathf.CeilToInt(blindUntil-Time.time)+" s";
            signal.color=track.color=ShiftDesk.Mint;
            track.rectTransform.anchorMax=new Vector2(.03f+.94f*(blindUntil-Time.time)/18,.176f);
        }
        if(monitor.activeSelf!=show)monitor.SetActive(show);
        if(scanner)
        {
            float yaw=blackout?90:DoorClear?57:Mathf.Sin(Time.time*2.1f)*25;
            scanner.localRotation=Quaternion.RotateTowards(scanner.localRotation,Quaternion.Euler(0,yaw,blackout?65:24),Time.deltaTime*175);
        }
        if(Input.GetKeyDown(KeyCode.G))
        {
            Use();
            if(!inside)return;
            p=hero.transform.position;
            if(waiting && (!AtDoor(p-Origin) || lockout>Time.time))monitor.SetActive(false);
        }
        if(!inside)
        {
            caption.text=Mathf.Min(Vector3.Distance(p,Lobby),Vector3.Distance(p,Upper))<2.65f?
                V("[G]  Thang hàng  /  Thám thính cánh Tây","[G]  Freight lift  /  West wing","[G]  Montacargas  /  Ala oeste"):"";
            return;
        }
        if(nam && nam.gameObject.activeSelf)nam.Move(nam.transform.position,p-nam.transform.position,0,.36f);
        if(hiding && Vector3.Distance(p-Origin,V(19.15f,.96f,12))>.58f)hiding=false;
        var t=sentry.transform;
        Vector3 dest=Origin+path[waypoint],dir=dest-t.position;
        sentry.Move(Vector3.MoveTowards(t.position,dest,Time.deltaTime*2),dir,1);
        if(dir.sqrMagnitude<.03f)waypoint=(waypoint+1)%path.Length;
        var eye=t.position+Vector3.up*1.54f;
        var delta=p-eye;
        bool spotted=!hiding && delta.magnitude<(blackout?3:7) && Vector3.Angle(t.forward,delta)<46 &&
            (!Physics.Raycast(eye,delta.normalized,out var hit,delta.magnitude,~0,QueryTriggerInteraction.Ignore)||hit.transform==hero.transform);
        seen=Mathf.Clamp01(seen+(spotted?1:-2)*Time.deltaTime);
        if(seen>0)caption.text=V("CÓ NGƯỜI!   /   Núp sau kệ","HIDE BEHIND THE SHELVES","ESCÓNDETE");
        if(seen>=1)
        {
            var gm=GameManager.instance;
            MoveLift(Lobby,false,false);
            if(gm)gm.OnPlayerCaught();
            return;
        }
        if(Time.time<next || seen>0)return;
        caption.text="";
        var local=p-Origin;
        if(BreakRoom(local,false))return;
        if(Mathf.Min(Vector3.Distance(local,Entry),Vector3.Distance(local,Exit))<2.9f)
            caption.text=V("[G]  Quay về tòa chính","[G]  Main building","[G]  Edificio principal");
        if(Vector3.Distance(local,locker)<1.8f)
        {
            caption.text=hiding?V("ĐANG NÚP   /   [G] Ra khỏi tủ","HIDDEN   /   [G] Leave locker","OCULTO   /   [G] Salir"):
                V("[G] Núp sau tủ","[G] Hide at locker","[G] Ocultarse en la taquilla");
            return;
        }
        if(Vector3.Distance(local,breaker)<2.05f)
        {
            caption.text=powerOff?V("Đã dùng cầu dao","Breaker already used","Interruptor ya usado"):
                V("[G] Ngắt cầu dao 18 giây","[G] Cut power for 18 s","[G] Cortar luz 18 s");
            return;
        }
        if(waiting)
        {
            caption.text=blackout && Available(manager)?V("Đã cắt điện","Power off","Sin luz"):Available(manager)?(Partner(manager)?V("Nam câu giờ   /   3 giây","Nam buys 3 seconds","Nam te da 3 segundos"):
                V("Đi một mình   /   1,3 giây","Solo   /   1.3 seconds","Solo   /   1,3 segundos")):
                V("Lối tắt khóa   /   Tìm 3 manh mối","Shortcut locked   /   Find 3 clues","Atajo cerrado   /   Busca 3 pistas");
            return;
        }
        if(manager && manager.currentDay==4 && manager.survival.extension07!=0 && !manager.survival.crossedStore && local.x<8 && local.z<13)
            caption.text=V("MÁY 07   /   Tới vạch vàng bên phải dãy máy tính","EXT 07   /   Yellow line right of the desks","EXT 07   /   Línea amarilla a la derecha de las mesas");
        foreach(var clue in notes)if(Vector3.Distance(local,clue)<2.6f)
            caption.text=V("[G]  Xem manh mối","[G]  Inspect clue","[G]  Ver pista");
    }
}
