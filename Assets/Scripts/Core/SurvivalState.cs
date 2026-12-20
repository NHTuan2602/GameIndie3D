using System;
using static GameLanguage;
using UnityEngine;

// Dữ liệu của một lượt chơi. Không lưu tham chiếu tới đối tượng trong scene.
[Serializable]
public class SurvivalState
{
    public int stress = 15;
    public int suspicion;
    public int trust;
    public bool helpedNam, savedNam, betrayedNam, rescueGroup;
    public bool ledger, deathRecord, phone;
    // Stored in the same snapshot as the canteen decisions. Zero is a pre-extension save.
    // Profile milestones survive a new run, just like unlocked endings.
    public enum Medal { Typist, Scout, Together, Cyclist }
    public static void Earn(Medal badge)
    {
        if(CityTour.Active)return;
        string key="TGV.Medal."+(int)badge;
        if(PlayerPrefs.GetInt(key)==1)return;
        PlayerPrefs.SetInt(key,1);
        PlayerPrefs.Save();
    }
    public int extension07; // 0 pending, 1 answered, 2 hung up
    public bool crossedStore, foundRoster;
    public int lastRestDay;
    public int westNotes, bestStreak;
    public bool HasPartner => extension07 == 1 && savedNam && !betrayedNam;
    public float StoreWindow => HasPartner ? 3f : 1.3f;
    public bool TakeCall(bool listen)
    {
        if (extension07 != 0 || !Decided(3)) return false;
        extension07 = listen ? 1 : 2;
        if (listen) Adjust(0,5);
        return true;
    }
    public string WestNote(int day)
    {
        int clues = (westNotes&1) + ((westNotes>>1)&1) + ((westNotes>>2)&1);
        string plan = V("Cánh Tây","West wing","Ala oeste") + "  " + clues + "/3";
        if (day != 4 || extension07 == 0) return plan;
        return plan + "    /    " + (crossedStore ? V("Đã qua kho","Warehouse clear","Almacén cruzado") :
          HasPartner ? V("Hẹn Nam ở kho 03","Meet Nam at 03","Cita con Nam en 03") :
          V("Kho 03 • Đi một mình","03 • Going solo","03 • Sin ayuda"));
    }
    public int decidedDays;
    public int lastSignalDay;
    public int lastNightmareDay;

    public static string Messages => V("Ngày 1    Con đi làm ổn không? Nhớ ăn uống đầy đủ nha con.\n\n" +
        "Ngày 3    Sao mấy hôm nay mẹ gọi con không được?\n\n" +
        "Ngày 5    Mẹ xuất viện rồi. Mẹ không cần tiền nữa đâu, con về đi…",
        "Day 1    How’s work? Don’t skip meals, love.\n\nDay 3    I can’t get through to you. Are you all right?\n\nDay 5    I’m out of hospital. I don’t need money. Please come home…",
        "Día 1    ¿Qué tal el trabajo? Come bien, cariño.\n\nDía 3    No consigo hablar contigo. ¿Estás bien?\n\nDía 5    Ya salí del hospital. No necesito dinero. Vuelve a casa…");

    public int Evidence => (ledger ? 1 : 0) + (deathRecord ? 1 : 0) + (phone ? 1 : 0);
    public bool Decided(int day) => (decidedDays & (1 << day)) != 0;
    public bool CanSignal(int day) => trust > 0 && !betrayedNam && (day < 3 || savedNam)
        && lastSignalDay != day;

    public void Adjust(int tension, int attention = 0)
    {
        stress = Mathf.Clamp(stress + tension, 0, 100);
        suspicion = Mathf.Clamp(suspicion + attention, 0, 100);
    }

    public bool Decide(int day, bool intervene)
    {
        if (day < 1 || day > 5 || Decided(day)) return false;
        decidedDays |= 1 << day;
        switch (day)
        {
            case 1:
                helpedNam = intervene;
                if (helpedNam) { trust++; Adjust(-12, 8); }
                else Adjust(6);
                break;
            case 2:
                ledger = intervene;
                if (ledger) Adjust(-8, 18);
                else Adjust(16, -8);
                break;
            case 3:
                savedNam = intervene;
                betrayedNam = !intervene;
                if (savedNam) { trust++; Adjust(-10, 25); }
                else { trust = 0; Adjust(25, -30); }
                break;
            case 4:
                deathRecord = intervene;
                if (deathRecord) Adjust(16, 10);
                else Adjust(-10);
                break;
            case 5:
                rescueGroup = intervene;
                if (rescueGroup) Adjust(8, 20);
                else Adjust(-5);
                break;
        }
        return true;
    }

    public EndingType ResolveEnding(int hp, bool inDebt, int tools, bool caught, bool wanted)
    {
        if (hp < 20) return EndingType.Death;
        if (inDebt) return EndingType.BadCredit;
        if (rescueGroup && tools >= 3)
            return savedNam && tools == 4 && !caught ? EndingType.Savior : EndingType.LastPromise;
        if (tools == 4 && !caught)
        {
            if (betrayedNam) return EndingType.Traitor;
            if (Evidence == 3) return EndingType.Truth;
            return EndingType.TrueEscape;
        }
        if (tools >= 3) return EndingType.RiotSurvivor;
        if (wanted && tools == 0) return EndingType.Arrested;
        return EndingType.Trapped;
    }

    public static bool NeedsBike(EndingType ending) =>
        ending == EndingType.TrueEscape || ending == EndingType.Savior ||
        ending == EndingType.Traitor || ending == EndingType.Truth;

    public string Journal(int day)
    {
        string notes = "Tầng 1   /   Sổ tay từ đêm 2      •      Tầng 2   /   Kềm từ đêm 3, dây từ đêm 4\n" +
            "Tầng 3   /   Tủ quản lý mở bằng kềm. Tìm điện thoại vào đêm 5.\n\n";
        if (Decided(1)) notes += helpedNam ? "01    Đã chia cơm. Nam hứa sẽ canh hành lang.\n" : "01    Nam lặng lẽ dọn khay cơm.\n";
        if (Decided(2)) notes += ledger ? "02    Giữ được bản sao sổ chuyển tiền.\n" : "02    Đã trả lại cuốn sổ chuyển tiền.\n";
        if (Decided(3)) notes += savedNam ? "03    Nam đã ra khỏi phòng kỷ luật.\n" : "03    Mình đã chỉ chỗ Nam giấu chìa khóa.\n";
        if (Decided(4)) notes += deathRecord ? "04    Ông lão đã chết bảy năm trước. Mình giữ tờ khai tử.\n" : "04    Đã gấp hồ sơ lại. Cái ghế ấy vẫn trống.\n";
        if (Decided(5)) notes += rescueGroup ? "05    Đã hứa mở cổng cho đoàn người mới.\n" : "05    Mình sẽ đi một mình.\n";
        if (CanSignal(day)) notes += "\n[Q] Nhờ Nam gây tiếng động một lần đêm nay.";
        if(GameLanguage.Index==0)return notes;
        notes=V("","Floor 1 • Notebook, night 2. Floor 2 • Cutters, night 3. Rope, night 4.\nFloor 3 • Cut open the manager’s cabinet. Find your phone on night 5.\n\n",
            "Planta 1 • Cuaderno, noche 2. Planta 2 • Alicates, noche 3. Cuerda, noche 4.\nPlanta 3 • Abre el armario del jefe. Busca el teléfono la noche 5.\n\n");
        if(Decided(1))notes+=helpedNam?V("","01   I shared my rice. Nam will keep watch.\n","01   Compartí mi arroz. Nam vigilará.\n"):V("","01   Nam cleared his tray in silence.\n","01   Nam recogió su bandeja en silencio.\n");
        if(Decided(2))notes+=ledger?V("","02   Copied the ledger.\n","02   Copié el registro.\n"):V("","02   Returned the ledger.\n","02   Devolví el registro.\n");
        if(Decided(3))notes+=savedNam?V("","03   Freed Nam.\n","03   Liberé a Nam.\n"):V("","03   I gave up Nam’s secret.\n","03   Delaté a Nam.\n");
        if(Decided(4))notes+=deathRecord?V("","04   Kept the death certificate.\n","04   Guardé el acta de defunción.\n"):V("","04   Left the file.\n","04   Dejé el expediente.\n");
        if(Decided(5))notes+=rescueGroup?V("","05   I promised to open the gate.\n","05   Prometí abrir la puerta.\n"):V("","05   I’ll go alone.\n","05   Iré a solas.\n");
        if(CanSignal(day))notes+=V("","\n[Q] Ask Nam for one distraction tonight.","\n[Q] Pide a Nam una distracción esta noche.");
        return notes;
    }
}
