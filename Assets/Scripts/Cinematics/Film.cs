using UnityEngine;
using static GameLanguage;

public enum FilmId { Bus, Boss, Lunch, TrueEscape, BadCredit, Arrested, RiotSurvivor, Death, Trapped, Savior, Traitor, Truth, LastPromise, RiotLoss, Refuse }

public sealed class Film
{
    public readonly FilmId id;
    public readonly string title;
    public readonly string[] lines;
    public readonly Cast lead;
    public readonly Cast? partner;
    public bool Ending => (int)id >= (int)FilmId.TrueEscape;
    public bool Gate => Ending && id != FilmId.Refuse && id != FilmId.Traitor && id != FilmId.BadCredit && id != FilmId.Truth;
    public bool Free => id==FilmId.TrueEscape || id==FilmId.Savior || id==FilmId.RiotSurvivor;
    public float Length => 10.8f;
    public const float Beat = 3.6f;

    public static FilmId Outcome(EndingType ending, int tools)
    {
        if(ending==EndingType.RiotSurvivor && tools<3)return FilmId.RiotLoss;
        return System.Enum.TryParse(ending.ToString(),out FilmId film) ? film : FilmId.Trapped;
    }
    public Film(FilmId clip)
    {
        id=clip;
        lead=Cast.Player;
        lines=new string[3];
        switch(clip)
        {
            case FilmId.Bus:
                lead=Cast.Banh;
                title="TAM GIÁC VÀNG";
                lines[0]=V("Bảnh… nước này có gì mà tao buồn ngủ thế?","Bảnh… what’s in this water? I can’t stay awake.","Bảnh… ¿qué tiene el agua? No puedo mantener los ojos abiertos.");
                lines[1]=V("Ngủ đi. Đến nơi tao gọi.","Get some sleep. I’ll wake you when we arrive.","Duerme. Te aviso cuando lleguemos.");
                lines[2]=V("A lô, anh à? Thuốc ngấm rồi. Còn mười phút.","Hello? He’s out. Ten minutes away.","¿Hola? Ya hizo efecto. Llegamos en diez minutos.");
                break;
            case FilmId.Boss:
                title=V("PHÒNG QUẢN LÝ","THE MANAGER","EL JEFE");
                lead=Cast.Boss;
                lines[0]=V("Bạn mày nhận tiền rồi. Còn mày thì ở lại.","Your friend got paid. You’re staying.","Tu amigo ya cobró. Tú te quedas.");
                lines[1]=V("Mỗi ngày lừa đủ hai người. Thiếu một, nhịn cơm.","Two victims a day. Miss one and you go hungry.","Dos víctimas al día. Si falta una, no comes.");
                lines[2]=V("Năm ngày. Đừng để tao phải nhắc lần hai.","Five days. Don’t make me repeat myself.","Cinco días. No me hagas repetirlo.");
                break;
            case FilmId.Lunch:
                lead=Cast.Nam;
                title=V("NAM “BAO CƠM”","NAM “FREE LUNCH”","NAM «MENÚ GRATIS»");
                lines[0]=V("Tớ là Nam. Bạn bè gọi tớ là “Bao Cơm”.","I’m Nam. My friends call me Free Lunch.","Soy Nam. Mis amigos me llaman «Menú Gratis».");
                lines[1]=V("Sao, cậu hay mời cả hội à?","What, you always pick up the bill?","¿Qué pasa? ¿Siempre invitas tú?");
                lines[2]=V("Đâu. Đi xin việc, câu đầu tớ hỏi là “Có bao cơm không?”","No. First thing I ask at every interview is “Free lunch?”","No. En cada entrevista pregunto «¿El menú es gratis?».");
                break;
            case FilmId.Refuse:
                title=V("CHỌN Ở LẠI","STAYING HOME","QUEDARSE EN CASA");
                partner=Cast.Mother;
                lines[0]=V("Ba mươi triệu mà chẳng cần phỏng vấn?","Thirty million without an interview?","¿Treinta millones sin entrevista?");
                lines[1]=V("Bảnh, tao không lên xe đâu.","Bảnh, I’m not getting on that bus.","Bảnh, no voy a subir a ese autobús.");
                lines[2]=V("Con về rồi đây, mẹ. Sáng nay mình ăn gì?","I’m back, Mum. What’s for breakfast?","Ya estoy en casa, mamá. ¿Qué desayunamos?");
                break;
            case FilmId.Savior:
                title=V("NGƯỜI CỨU RỖI","NO ONE LEFT BEHIND","NADIE SE QUEDA ATRÁS");
                partner=Cast.Nam;
                lines[0]=V("Nam, giữ cổng! Vẫn còn người!","Nam, hold the gate! There’s more!","¡Nam, sujeta la puerta! ¡Falta gente!");
                lines[1]=V("Mười… mười một… mười hai!","Ten… eleven… twelve!","¡Diez… once… doce!");
                lines[2]=V("Đủ rồi, Nam. Về nhà thôi.","That’s everyone, Nam. Let’s go home.","Ya estamos todos, Nam. Vamos a casa.");
                break;
            case FilmId.LastPromise:
                title=V("LỜI HỨA CUỐI CÙNG","THE LAST PROMISE","LA ÚLTIMA PROMESA");
                partner=Cast.Mother;
                lines[0]=V("Chạy đi! Để tôi giữ!","Run! I’ve got the gate!","¡Corran! ¡Yo sujeto la puerta!");
                lines[1]=V("Nếu gặp mẹ tôi, đưa bà chiếc khăn này.","If you see Mum, give her this scarf.","Si ves a mi madre, dale este pañuelo.");
                lines[2]=V("Một tuần sau, chỉ chiếc khăn về đến nhà.","A week later, only the scarf made it home.","Una semana después, solo volvió el pañuelo.");
                break;
            case FilmId.Traitor:
                title=V("KẺ PHẢN BỘI","THE BETRAYAL","LA TRAICIÓN");
                lines[0]=V("Tôi đã khai chỗ Nam giấu chìa khóa.","I told them where Nam hid the key.","Les dije dónde escondía Nam la llave.");
                lines[1]=V("Họ giữ lời. Tôi được về nhà.","They kept their word. I went home.","Cumplieron su palabra. Volví a casa.");
                lines[2]=V("Mẹ ơi… sao con vẫn xới hai bát?","Mum… why do I still serve two?","Mamá… ¿por qué sigo sirviendo para dos?");
                break;
            case FilmId.Truth:
                title=V("SỰ THẬT","THE TRUTH","LA VERDAD");
                partner=Cast.Officer;
                lines[0]=V("Đây là sổ chuyển tiền. Cả ảnh nữa.","Here’s the ledger. And the photos.","Aquí está el registro. Y las fotos.");
                lines[1]=V("Nhờ cậu, chúng tôi đã tìm ra cả đường dây.","You helped us bring down the whole ring.","Gracias a ti hemos desmantelado toda la red.");
                lines[2]=V("Nhưng ông lão trong ảnh… mất bảy năm rồi.","But the old man in that picture… died seven years ago.","Pero el anciano de la foto… murió hace siete años.");
                break;
            case FilmId.Arrested:
                title=V("SA LƯỚI","UNDER ARREST","BAJO ARRESTO");
                partner=Cast.Officer;
                lines[0]=V("Ra được rồi…","I’m out…","He salido…");
                lines[1]=V("Đứng yên! Cậu bị bắt vì tội lừa đảo.","Stop! You’re under arrest for fraud.","¡Alto! Quedas detenido por fraude.");
                lines[2]=V("Tôi mới mười tám.","I was only eighteen.","Solo tenía dieciocho años.");
                break;
            case FilmId.BadCredit:
                title=V("MÓN NỢ KHÔNG ĐÁY","ENDLESS DEBT","DEUDA SIN FIN");
                partner=Cast.Boss;
                lines[0]=V("Tôi chỉ muốn đủ viện phí cho mẹ.","I just wanted to pay Mum’s hospital bill.","Solo quería pagar el hospital de mamá.");
                lines[1]=V("Lãi hôm qua cộng vào nợ hôm nay.","Yesterday’s interest goes on today’s tab.","El interés de ayer se suma a la deuda de hoy.");
                lines[2]=V("Làm tiếp đi. Bao giờ trả hết thì về.","Back to work. You leave when it’s paid.","A trabajar. Te irás cuando pagues.");
                break;
            case FilmId.Trapped:
                title=V("MẮC KẸT","TRAPPED","SIN SALIDA");
                partner=Cast.Boss;
                lines[0]=V("Chỉ còn một bước nữa…","Just one more step…","Solo un paso más…");
                lines[1]=V("Mai quay lại bàn cũ.","Same desk tomorrow.","Mañana, a tu sitio.");
                lines[2]=V("Thẻ mới. Vẫn ghi ngày thứ nhất.","A new badge. It still says Day One.","Una tarjeta nueva. Aún dice «Día uno».");
                break;
            case FilmId.Death:
            case FilmId.RiotLoss:
                bool riot=clip==FilmId.RiotLoss;
                title=riot ? V("ĐÊM THANH TRỪNG","THE LAST NIGHT","LA ÚLTIMA NOCHE") : V("CUỘC GỌI NHỠ","MISSED CALL","LLAMADA PERDIDA");
                lines[0]=riot ? V("Kìm đâu rồi?","Where are the cutters?","¿Dónde están los alicates?") : V("Mẹ gọi kìa…","Mum’s calling…","Llama mamá…");
                lines[1]=riot ? V("Không kịp nữa rồi.","Too late.","Demasiado tarde.") : V("Tay mình… không nhấc lên được.","I… can’t lift my hand.","No… puedo mover la mano.");
                lines[2]=V("Ở nhà, mẹ vẫn chờ máy.","Back home, Mum stayed on the line.","En casa, mamá siguió al teléfono.");
                break;
            default:
                partner=Cast.Mother;
                title=clip==FilmId.RiotSurvivor ? V("QUA LÀN KHÓI","THROUGH THE SMOKE","ENTRE EL HUMO") : V("ĐƯỜNG VỀ","THE WAY HOME","DE VUELTA A CASA");
                lines[0]=clip==FilmId.RiotSurvivor ? V("Hàng rào đứt rồi. Chạy!","The fence is down. Run!","¡La valla ha caído! ¡Corre!") : V("Ổ khóa bật rồi!","The lock’s open!","¡Se abrió el candado!");
                lines[1]=V("Năm đêm rồi con mới thấy mặt trời.","Five nights since I last saw the sun.","Cinco noches sin ver el sol.");
                lines[2]=V("Mẹ ơi, con về rồi.","Mum, I’m home.","Mamá, ya estoy en casa.");
                break;
        }
    }
}
