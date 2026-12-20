using static GameLanguage;

public static class StoryText
{
    static DialogueLine[] Lines(DialogueLine[] source,string[] en,string[] es)
    {
        var lines=new DialogueLine[source.Length];
        var translation=Index==1 ? en:es;
        for(int i=0;i<lines.Length;i++)
            lines[i]=new DialogueLine{speakerName=source[i].speakerName.Contains("Bảnh") ? "Bảnh":source[i].speakerName,
                sentence=Index==0 || i>=translation.Length ? source[i].sentence : translation[i]};
        return lines;
    }
    public static DialogueLine[] Intro(DialogueLine[] source)=>Lines(source,new[]{
        "I started university this year. It’s been a month since I left Dad and his drunken shouting behind for the night shift at this store.",
        "Another deposit notice from Mum’s hospital. Payday is weeks away. I’m staring at a pile of expired noodles.",
        "I can’t pick up. Dad’s drunk again, asking for money. I need a way to pay Mum’s bills and stay away from that house.",
        "First task • Put all the goods on the shelves to finish your shift."},new[]{
        "Acabo de empezar la universidad. Hace un mes dejé atrás los gritos de papá cuando bebe. Desde entonces trabajo por las noches en esta tienda.",
        "Otro aviso del hospital de mamá. Faltan semanas para cobrar. Solo veo una pila de fideos caducados.",
        "No puedo contestar. Papá está borracho y pide dinero otra vez. Necesito pagar el hospital de mamá y alejarme de esa casa.",
        "Primera tarea • Coloca todos los productos en las estanterías para terminar el turno."});

    public static DialogueLine[] Shift(DialogueLine[] source)=>Lines(source,new[]{
        "Hey, [PLAYER]! One month on nights and look at you. You’ve barely started university!",
        "Bảnh? Long time no see. Nice suit. The hospital’s chasing me about Mum’s bill again.",
        "That’s why I’m here! I manage a tech company across the border. Easy work, thirty million đồng a month.",
        "Thirty million? Just for typing? Why offer it to me?",
        "We’ve been friends for years. They need students who can use a computer. Room and board included. The bus leaves tonight.",
        "Thirty million… I need that money for Mum. Tell me more."},new[]{
        "¡[PLAYER]! Un mes de noches y mira cómo estás. ¡Acabas de empezar la universidad!",
        "¿Bảnh? Cuánto tiempo. Bonito traje. El hospital me reclama otra vez la factura de mamá.",
        "¡Por eso he venido! Dirijo una empresa tecnológica al otro lado de la frontera. Trabajo fácil, treinta millones de dongs al mes.",
        "¿Treinta millones? ¿Solo por teclear? ¿Por qué me lo ofreces a mí?",
        "Somos amigos de toda la vida. Buscan estudiantes que sepan usar un ordenador. Comida y alojamiento incluidos. El autobús sale esta noche.",
        "Treinta millones… Mamá necesita ese dinero. Cuéntame más."});

    public static DialogueLine[] Ride(DialogueLine[] source)
    {
        // The old last line described the effects before the player had taken a sip.
        if(source.Length>0 && source[source.Length-1].sentence.Contains("thuốc mê"))
            System.Array.Resize(ref source,source.Length-1);
        return Lines(source,new[]{
            "Lean back, [PLAYER]. We’ll cross the forest overnight and get straight to work tomorrow.",
            "Bảnh… why is there no phone signal? This road heads to the Golden Triangle.",
            "It’s a new development. You’ve been working nights for a month and worrying about your mum. Get some rest.",
            "Here, drink this. A welcome gift from the boss. You’ll feel better after a nap.",
            "Thanks. I’m so thirsty. My first paycheck will cover Mum’s hospital bill."},new[]{
            "Descansa, [PLAYER]. Cruzaremos el bosque esta noche. Mañana empezamos a trabajar.",
            "Bảnh… ¿por qué no hay señal? Esta carretera va hacia el Triángulo Dorado.",
            "Es una zona nueva. Llevas un mes sin dormir por el trabajo y por tu madre. Descansa.",
            "Toma, bebe. Un regalo de bienvenida del jefe. Te sentirás mejor después de dormir.",
            "Gracias. Tengo mucha sed. Con mi primer sueldo pagaré el hospital de mamá."});
    }

    public static string Advice(int day,string original)=>day switch
    {
        1=>V(original,"Eat while you can. We have five nights before the purge. Tomorrow night, wait for the guards to change shifts. Find the notebook with the escape route on floor 1.",
            "Come mientras puedas. Faltan cinco noches para la purga. Mañana, espera al cambio de guardia. Busca el cuaderno con la ruta de fuga en la planta 1."),
        2=>V(original,"Get the notebook first. The storeroom on floor 2 gets cutters on night 3, rope on night 4. Get caught three times in one night and you lose your supplies.",
            "Consigue el cuaderno primero. En el almacén de la planta 2 habrá alicates la noche 3 y cuerda la noche 4. Si te atrapan tres veces en una noche, perderás el equipo."),
        3=>V(original,"The cutters arrived. The rope comes tomorrow. Use the cutters on the metal cabinet in the manager’s office on floor 3 to find the key to the back gate.",
            "Ya llegaron los alicates. La cuerda llega mañana. Abre el armario metálico del jefe en la planta 3 con los alicates para sacar la llave del portón."),
        4=>V(original,"Notebook, cutters, rope, key. Have you got them all? I once made it to the top of that wall. They cut my rope. Night 5 is your last chance. Get home to your mum.",
            "Cuaderno, alicates, cuerda y llave. ¿Lo tienes todo? Una vez llegué hasta lo alto del muro. Me cortaron la cuerda. La quinta noche es tu última oportunidad. Vuelve con tu madre."),
        _=>V(original,"His chair is empty. No sign of the old man. Tonight is the last night.","Su silla está vacía. Ni rastro del anciano. Esta es la última noche.")
    };

    public static (string,string,string,string) Choice(int day)
    {
        bool english=Index==1;
        return day switch
        {
            1=>english?("Half a meal","Nam scrapes his empty tray. “They promised me a cashier job too.” The manager is watching.","Share your rice with Nam","Keep your portion"):
                ("Media ración","Nam raspa la bandeja vacía. «A mí también me ofrecieron ser cajero». El jefe os mira.","Compartir con Nam","Guardar tu ración"),
            2=>english?("Hospital fees","A mother’s note in the ledger reads “For my child’s heart surgery.” Her writing looks just like Mum’s. Nam hears keys at the door.","Copy the ledger","Put it back"):
                ("Gastos médicos","En el registro, una madre escribió «Para la operación de corazón de mi hijo». Su letra es igual a la de mamá. Nam oye unas llaves.","Copiar el registro","Devolverlo"),
            3=>english?("An empty chair","Nam was caught. The manager offers you a way out if you say where Nam hid the key. You know how to free him at shift change.","Free Nam at shift change","Reveal the hiding place"):
                ("Una silla vacía","Atraparon a Nam. El jefe te dejará salir si revelas dónde escondió la llave. Puedes liberarlo en el cambio de guardia.","Liberar a Nam","Revelar el escondite"),
            4=>english?("Seven years ago","Under the tray lies the old man’s death certificate, dated seven years ago. In the photo, a red thread still circles his wrist. A chair scrapes behind you.","Keep the certificate","Fold it away"):
                ("Hace siete años","Bajo la bandeja está el acta de defunción del anciano, de hace siete años. En la foto aún lleva el hilo rojo. Se arrastra una silla a tu espalda.","Guardar el acta","Doblarla y dejarla"),
            _=>english?("The last bus","Bảnh brings twelve newcomers. You need three tools to open the gate for them. To get everyone out, you need Nam, all four tools and a clean escape.","Promise to open the gate","Go alone"):
                ("El último autobús","Bảnh trae a doce personas. Necesitas tres objetos para abrir la puerta. Para escapar todos juntos necesitas a Nam, los cuatro objetos y que no te atrapen.","Prometer abrir la puerta","Irte por tu cuenta")
        };
    }
}
