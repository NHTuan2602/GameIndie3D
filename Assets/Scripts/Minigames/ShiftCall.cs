using static GameLanguage;

// Fictional lines for the call-centre scenes. The caller's answer changes the next beat.
internal readonly struct ShiftCall
{
    public readonly string prompt, line, other, joke, reply;
    ShiftCall(string question,string answer,string b,string c,string reaction)
    {
        prompt=question;line=answer;other=b;joke=c;reply=reaction;
    }

    public static ShiftCall Pick(int story,int i)
    {
        if(story==2)return Alarm(i);
        if(story==3)return Lunch(i);
        if(story==0)
        {
            switch(i)
            {
                case 0:return new(
                    V("Sếp bảo cậu bán Wi-Fi đuổi muỗi. Thế phát sóng bằng gì?","You sell mosquito Wi-Fi? What broadcasts it?","¿Wifi antimosquitos? ¿Cuál es el emisor?"),
                    V("Cục phát hình vợt muỗi.","A racket-shaped router.","Un router con forma de raqueta."),
                    V("Quạt bàn.","A desk fan.","Un ventilador."),V("Cục nước đá.","An ice cube.","Un cubito de hielo."),
                    V("Vợt mà cũng có ăng ten à?","A racket with antennas?","¿Una raqueta con antenas?"));
                case 1:return new(
                    V("Tôi có cái vợt rồi. Đèn nào báo có muỗi?","I have that racket. Which light detects a mosquito?","Ya tengo la raqueta. ¿Qué luz detecta mosquitos?"),
                    V("Đèn đỏ có hình cánh muỗi.","The red light with wings.","La luz roja con alas."),
                    V("Đèn đường trước cửa.","The street lamp.","La farola de la calle."),V("Đèn xi nhan trái.","The left turn signal.","El intermitente izquierdo."),
                    V("Thôi rồi, đỏ cả phòng!","My whole room is red!","¡Toda la habitación está roja!"));
                case 2:return new(
                    V("Muỗi nhà tôi đeo tai nghe. Sóng có tác dụng gì?","My mosquitoes wear headphones. What does the signal do?","Mis mosquitos llevan auriculares. ¿Qué hace la señal?"),
                    V("Phát tiếng vỗ tay vào tai chúng.","Plays clapping in their ears.","Reproduce aplausos en sus oídos."),
                    V("Rút nước bể cá.","Drains the fish tank.","Vacía el acuario."),V("Làm cơm chín nhanh.","Cooks rice faster.","Cuece el arroz antes."),
                    V("Nó đang vỗ tay theo luôn.","They're clapping along.","También están aplaudiendo."));
                case 3:return new(
                    V("Tôi muốn tắt tiếng vỗ tay. Bấm nút nào?","I need silence. Which button stops the clapping?","Quiero silencio. ¿Qué botón para los aplausos?"),
                    V("Nút có cái loa bị gạch.","The crossed-out speaker.","El altavoz tachado."),
                    V("Nút nấu cơm.","The cook button.","El de cocinar."),V("Bấm chuông nhà bên.","Ring the neighbour's bell.","El timbre del vecino."),
                    V("Yên rồi. Giờ nghe rõ tiếng sếp cậu.","Quiet. Now I can hear your boss.","Silencio. Ahora oigo a tu jefe."));
                default:return new(
                    V("Sếp cậu hét gì vậy? Cậu có ổn không?","Why is your boss shouting? Are you okay?","¿Por qué grita tu jefe? ¿Estás bien?"),
                    V("Tôi muốn về nhà. Cảm ơn đã hỏi.","I want to go home. Thanks for asking.","Quiero volver a casa. Gracias por preguntar."),
                    V("A lô, bên này là con muỗi.","Hello, mosquito speaking.","Hola, soy el mosquito."),V("Xin chờ đến mùa mưa.","Wait until the rainy season.","Espere a la temporada de lluvias."),
                    V("Cố lên nhé. Tôi sẽ nhớ giọng cậu.","Hang in there. I'll remember your voice.","Ánimo. Recordaré tu voz."));
            }
        }
        if(i==4 && GameManager.instance && GameManager.instance.survival.betrayedNam)
            return new(V("Tới cổng rồi. Nam có đi cùng cậu không?","At the gate. Is Nam with you?","Ya en la puerta. ¿Va Nam contigo?"),
              V("Tôi đã khai chỗ giấu chìa. Cậu ấy đi riêng.","I gave him up. He’s going alone.","Lo delaté. Va solo."),
              V("Chờ chuông báo thức.","Wait for the alarm.","Espera la alarma."),V("Chờ sếp ký đơn.","Wait for the boss.","Espera al jefe."),
              V("Tôi vẫn sẽ để cổng mở cho cả hai.","I’ll leave the gate open for both of you.","Dejaré la puerta abierta para ambos."));
        return i switch
        {
            0=>new(V("Bảo hành giấc mơ à? Tôi mơ bị rượt trên xe gì nhỉ? Có hai bàn đạp.","Dream warranty? My escape ride had two pedals. What was it?","¿Garantía de sueños? Huí en algo con dos pedales. ¿Qué era?"),
                   V("Một chiếc BMX đỏ.","A red BMX.","Una BMX roja."),V("Xe lu.","A steamroller.","Una apisonadora."),V("Thuyền thúng.","A basket boat.","Una barca."),
                   V("Đúng rồi. Nó còn bị khóa.","Yes, it was locked.","Sí, estaba bloqueada.")),
            1=>new(V("Có sợi xích trên bánh sau. Túi đồ còn kềm, sổ và bánh mì.","The wheel is chained. I've got cutters, a book and bread.","Hay una cadena en la rueda. Tengo alicates, un libro y pan."),
                   V("Dùng kềm cắt xích.","Use the cutters.","Usa los alicates."),V("Đọc sổ cho xích nghe.","Read to the chain.","Lee a la cadena."),V("Mời xích ăn sáng.","Offer it breakfast.","Invítala a desayunar."),
                   V("Xích rơi rồi!","The chain fell off!","¡Cayó la cadena!")),
            2=>new(V("Tôi thấy dấu chấm than đỏ với cái gương bên trái!","A red exclamation mark and a mirror on the left!","¡Veo una alerta roja y un espejo a la izquierda!"),
                   V("Đổi làn, có EX phía sau.","Switch lanes. Bike behind!","Cambia de carril. ¡Moto detrás!"),V("Đứng tạo dáng.","Pose for a photo.","Posa para una foto."),V("Nhắm mắt lại.","Close your eyes.","Cierra los ojos."),
                   V("Nó bốc đầu vượt qua rồi!","It just flew past me!","¡Pasó haciendo un caballito!")),
            3=>new(V("Tôi vẫn chưa cắt đuôi được. Có con dốc trước mặt.","Still being chased. There's a ramp ahead.","Me siguen persiguiendo. Hay una rampa delante."),
                   V("Lấy đà chạy lên dốc.","Ride up the ramp.","Sube por la rampa."),V("Đỗ xe ngủ tiếp.","Park and nap.","Aparca y duerme."),V("Bấm chuông xin đường.","Ring the bell.","Toca el timbre."),
                   V("Lần đầu mình bay được trong mơ.","My first flight in a dream.","Mi primer vuelo en sueños.")),
            _=>new(V("Đến cổng rồi. Cậu muốn tôi đợi ai không?","I'm at the gate. Anyone I should wait for?","Estoy en la puerta. ¿Espero a alguien?"),
                   V("Chờ Nam. Bọn tôi cùng về.","Wait for Nam. We go together.","Espera a Nam. Volvemos juntos."),V("Chờ chuông báo thức.","Wait for the alarm clock.","Espera al despertador."),V("Chờ sếp ký đơn.","Wait for the boss to sign.","Espera la firma del jefe."),
                   V("Tôi sẽ để cổng mở.","I'll leave the gate open.","Dejaré abierta la puerta."))
        };
    }

    static ShiftCall Alarm(int i)=>i switch
    {
        0=>new(V("A lô! Tôi vừa ngủ được thì bên cậu gọi. Đây là dịch vụ gì?","I just fell asleep! What service is this?","¡Acabo de dormirme! ¿Qué servicio es?"),
        V("Báo thức theo yêu cầu.","A wake-up call.","Un despertador."),
        V("Ru ngủ bằng còi xe.","Horns for sleep.","Bocinas para dormir."),V("Sửa vòi nước.","Fixing taps.","Fontanería."),
        V("Thế thì đúng giờ… hôm qua.","Right on time… yesterday.","Puntual… ayer.")),
        1=>new(V("Đồng hồ nhà tôi chạy chậm đúng một ngày. Chỉnh cái nào trước?","My clock is a day late. What needs fixing?","Mi reloj atrasa un día. ¿Qué ajusto?"),
        V("Chỉnh lại ngày.","The date.","La fecha."),V("Chỉnh lại gối.","Your pillow.","La almohada."),V("Chỉnh lại mái tóc.","Your hair.","El pelo."),
        V("Ơ, nay chủ nhật rồi à?","Wait, is it Sunday?","¿Ya es domingo?")),
        2=>new(V("Tôi muốn ngủ nướng. Có nút nào cho thêm năm phút không?","I want five more minutes. Which button?","Quiero cinco minutos más. ¿Qué botón?"),
        V("Báo lại sau.","Snooze.","Posponer."),V("Hâm nóng.","Reheat.","Recalentar."),V("Gọi sếp dậy.","Wake your boss.","Despertar al jefe."),
        V("Sao bên cậu có tiếng đập bàn?","Who’s banging on the desk?","¿Quién golpea la mesa?")),
        3=>new(V("Nghe giọng cậu còn buồn ngủ hơn tôi. Cậu trực từ bao giờ?","You sound more tired than me. When did you start?","Suenas agotado. ¿Cuándo empezaste?"),
        V("Từ ca sáng.","This morning.","Esta mañana."),V("Từ kiếp trước.","In my past life.","En otra vida."),V("Từ thứ tám.","The eighth weekday.","El octavo día."),
        V("Thế là cả ngày rồi.","That’s a long shift.","Llevas todo el día.")),
        _=>new(V("Tôi không mắng nữa đâu. Cậu cần gì trước khi tôi gác máy?","I won’t yell. What do you need?","No voy a gritar. ¿Qué necesitas?"),
        V("Cho tôi nghe tiếng phố một chút.","Let me hear the street for a moment.","Déjeme oír la calle."),
        V("Một cái đồng hồ nữa.","Another clock.","Otro reloj."),V("Một con gà trống.","A rooster.","Un gallo."),
        V("Đợi nhé. Tôi mở cửa sổ.","Hold on. I’ll open the window.","Espera. Abro la ventana."))
    };
    static ShiftCall Lunch(int i)=>i switch
    {
        0=>new(V("Tổng đài cơm hộp phải không? Hộp cơm tôi mua thiếu một thứ.","Is this lunch support? Something’s missing.","¿Servicio de comidas? Falta algo."),
        V("Thiếu món gì vậy?","Which dish?","¿Qué plato?"),V("Thiếu sóng Wi-Fi?","No Wi-Fi?","¿Falta wifi?"),V("Thiếu cái bàn?","A table?","¿Una mesa?"),
        V("Thiếu cơm. Còn mỗi hộp.","The food. I only got the box.","La comida. Solo hay una caja.")),
        1=>new(V("Nắp hộp ghi mở bên kia. Bên kia ở đâu?","The lid says open other side. Where?","La tapa dice abrir por el otro lado. ¿Dónde?"),
        V("Lật hộp lại.","Turn the box over.","Dele la vuelta."),V("Qua đường.","Across the street.","Cruce la calle."),V("Sang năm.","Next year.","El año que viene."),
        V("Thấy rồi! Hai ngăn.","Found it! Two compartments.","¡Ya veo dos compartimentos!")),
        2=>new(V("Một ngăn cơm, một ngăn canh. Giờ làm sao ăn canh?","Rice and soup. What do I use for the soup?","Arroz y sopa. ¿Cómo tomo la sopa?"),
        V("Dùng thìa.","Use the spoon.","Con la cuchara."),V("Dùng đũa.","Chopsticks.","Con palillos."),V("Dùng thước.","A ruler.","Una regla."),
        V("Tôi tìm được hai cái thìa.","I found two spoons.","Encontré dos cucharas.")),
        3=>new(V("Có hai suất. Cậu có ai ăn chung không?","Two lunches. Who sits with you?","Hay dos raciones. ¿Con quién comes?"),
        V("Có một người tên Nam.","Someone called Nam.","Un chico llamado Nam."),
        V("Cái ghế xoay.","A swivel chair.","Una silla."),V("Cục phát sóng.","The router.","El router."),
        V("Sao tự dưng cậu im thế?","You went quiet.","Te has quedado en silencio.")),
        _=>new(V("Tôi nghe tiếng khóa cửa. Người ta có cho cậu về không?","I heard a lock. Are they letting you out?","Oigo una cerradura. ¿Te dejan salir?"),
        V("Tôi đang tìm đường về.","I’m trying to get home.","Busco el camino a casa."),
        V("Đấy là tiếng nhai.","That was chewing.","Estoy masticando."),V("Tại cái thìa.","It was the spoon.","Fue la cuchara."),
        V("Cơm nguội hâm lại được. Nhớ về nhé.","Dinner can wait. Get home safe.","La cena puede esperar. Vuelve a salvo."))
    };
}
