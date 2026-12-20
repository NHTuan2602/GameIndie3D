using UnityEngine;
using static FilmMesh;
using static GameLanguage;

public sealed partial class OfficeAnnex
{
    static readonly Vector3 tea=V(5.05f,1,22.6f),panel=V(8.4f,1,23.2f),back=V(8.4f,1,26.6f);
    void BuildBreakRoom()
    {
        // The far end of the switchboard doubles as a rest area and staff canteen.
        Sign(V(5,2.94f,17.4f),V("CĂNG TIN   /   CA ĐÊM","NIGHT CANTEEN","COMEDOR NOCTURNO"));
        Block(V(1.72f,1.31f,17.91f),V(3.4f,2.62f,.15f),0x587074);
        Block(V(3.4f,1.31f,19.36f),V(.15f,2.62f,2.94f),0x587074);
        var wash=new GameObject("WC").AddComponent<TMPro.TextMeshPro>();
        if(font)wash.font=font;
        wash.transform.SetParent(zone,false);
        wash.transform.localPosition=V(1.74f,2.07f,17.8f);
        wash.alignment=TMPro.TextAlignmentOptions.Center;
        wash.fontSize=5;wash.text="WC";wash.color=SurvivalUI.Gold;
        // Wash basin, mirror and screen.
        b.Box(0x9ec8ca,V(1.5f,1.74f,18.01f),V(1.7f,1.08f,.05f));
        Block(V(1.5f,.5f,18.47f),V(1.76f,1,.76f),0xe8e6d9);
        b.Box(0x407082,V(1.5f,1.02f,18.51f),V(1.14f,.04f,.47f));
        b.Box(steel,V(1.5f,1.16f,18.22f),V(.08f,.36f,.1f));
        b.Box(steel,V(1.5f,1.32f,18.33f),V(.08f,.08f,.32f));
        Block(V(.95f,1.23f,22.1f),V(1.92f,2.46f,.14f),0x829494);
        Block(V(.89f,.32f,23.1f),V(.62f,.64f,.8f),0xd7e3dc);
        Block(V(5.73f,.48f,23.17f),V(3.11f,.96f,1.05f),wood);
        b.Box(0xdeb177,V(5.73f,1,23.17f),V(3.19f,.1f,1.08f));
        b.Box(0x98c7be,V(5.05f,1.27f,23.14f),V(.41f,.47f,.45f));
        b.Box(steel,V(5.05f,1.53f,23.14f),V(.36f,.08f,.4f));
        for(int i=0;i<4;i++)
        {
            b.Box(0xffe2a7,V(5.65f+i*.34f,1.16f,22.91f),V(.17f,.22f,.17f));
            b.Box(0x553922,V(5.65f+i*.34f,1.273f,22.91f),V(.14f,.01f,.14f));
        }
        Block(V(5.67f,.4f,19.36f),V(2.52f,.8f,.92f),0x78452a);
        b.Box(0xb88049,V(5.67f,.83f,19.36f),V(2.64f,.1f,1.04f));
        for(int i=0;i<3;i++)
        {
            float x=4.83f+.85f*i;
            b.Box(0xddddbf,V(x,.92f,19.36f),V(.59f,.09f,.37f));
            b.Box(gold,V(x,.98f,19.39f),V(.16f,.03f,.17f));
            b.Box(0x287a72,V(x,.31f,18.4f),V(.54f,.62f,.53f));
        }
        b.Box(0x263445,V(8.41f,1.28f,23.8f),V(1.76f,2.56f,.22f));
        for(int i=0;i<3;i++)b.Box(gold,V(8.05f+i*.36f,1.66f,23.66f),V(.2f,.13f,.11f));

        // A sealed records room beyond the back wall, reached through the disguised door.
        Block(V(6,-.14f,29.5f),V(10,.28f,9),0x3d5658);
        Block(V(6,3.94f,29.5f),V(10,.28f,9),steel);
        for(int i=0;i<2;i++)
        {
            Block(V(1+10*i,1.94f,29.5f),V(.2f,3.88f,9),0x354451);
            Block(V(6,1.94f,25+9*i),V(10,3.88f,.2f),0x354451);
            b.Box(0xffe097,V(4+i*4,3.77f,29.5f),V(2.31f,.06f,.26f));
        }
        Block(V(5.2f,.46f,31.46f),V(4.76f,.92f,1.46f),wood);
        b.Box(0x231c22,V(5.2f,.98f,31.46f),V(4.98f,.13f,1.66f));
        b.Box(steel,V(4,1.45f,31.51f),V(1.42f,.85f,.12f));
        b.Box(0x53d6ae,V(4,1.45f,31.43f),V(1.27f,.67f,.05f));
        for(int i=0;i<7;i++)b.Box(i==6?0xf3e8cc:0xcd5943,V(5.63f,1.1f+.034f*i,31.1f),V(.77f,.03f,.56f),V(0,i*4,0));
        b.Box(gold,V(5.64f,1.71f,31.1f),V(.09f,.46f,.09f));
        b.Box(gold,V(5.64f,1.39f,31.1f),V(.1f,.1f,.1f));
        Sign(V(5.4f,2.83f,33.71f),V("HỒ SƠ MẬT","CONFIDENTIAL","CONFIDENCIAL"));
        b.Box(0x233442,V(8.4f,1.28f,25.2f),V(1.83f,2.56f,.19f));
        b.Box(mint,V(8.4f,2.61f,25.2f),V(1.9f,.09f,.19f));
    }

    bool BreakRoom(Vector3 p,bool interact)
    {
        var gm=GameManager.instance;
        if(!gm)return false;
        var run=gm.survival;
        if(Vector3.Distance(p,tea)<1.65f)
        {
            bool ready=gm.currentDay!=run.lastRestDay;
            caption.text=ready?V("[G] Uống trà   /   -8 căng thẳng","[G] Drink tea   /   -8 stress","[G] Tomar té   /   -8 estrés"):
                V("Ấm trà đã cạn.","The pot is empty.","La tetera está vacía.");
            if(interact && ready)
            {
                run.lastRestDay=gm.currentDay;
                run.Adjust(-8);
                next=Time.time+2;
                caption.text=V("Trà hơi đắng.   -8 căng thẳng","Bitter tea.   -8 stress","Té amargo.   -8 estrés");
                SaveManager.instance?.AutoSaveGameData();
            }
            return true;
        }
        bool leave=Vector3.Distance(p,back)<2.11f && p.z>25;
        if(leave || Vector3.Distance(p,panel)<1.59f)
        {
            caption.text=leave?V("[G] Trở về căng tin","[G] Back to canteen","[G] Volver al comedor"):
                read==7?V("[G] Mở phòng kín của sếp","[G] Open secret office","[G] Entrar al despacho secreto"):
                V("Cửa khóa   /   Tìm ba manh mối","Locked   /   Find three clues","Cerrado   /   Busca tres pistas");
            if(interact && (leave || read==7))
            {
                MoveLift(Origin+(leave?V(8.3f,.96f,21.75f):V(8.4f,.96f,27)),true,leave);
                caption.text=leave?V("CĂNG TIN","CANTEEN","COMEDOR"):
                    V("PHÒNG KÍN   /   Bàn làm việc của sếp","SECRET OFFICE   /   Check the desk","DESPACHO   /   Revisa la mesa");
            }
            return true;
        }
        if(Vector3.Distance(p,V(5.63f,1,30.78f))>2.15f)return false;
        caption.text=run.foundRoster?V("Đã xem sổ trực đêm.","Roster checked.","Lista revisada."):
            V("[G] Xem lịch tuần tra","[G] Read guard roster","[G] Ver lista de guardias");
        if(interact && !run.foundRoster)
        {
            run.foundRoster=true;
            run.Adjust(0,-12);
            next=Time.time+4;
            caption.text=V("Tên mình vẫn ở ca sáng mai.   -12 nghi ngờ","I’m still on tomorrow’s roster.   -12 suspicion","Mañana sigo de turno.   -12 sospecha");
            SaveManager.instance?.AutoSaveGameData();
        }
        return true;
    }
}
