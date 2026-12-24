// draft: ru
// День 10, сентябрь 1977. Свердловск. Дом Ипатьева сносят по решению сверху, за одну ночь.
// Алексею Павловичу семьдесят девять. Последняя фраза зависит от того, что он сказал следователю.

=== demolition_girl
Сентябрь 1977 года. Екатеринбург уже полвека называется <t=sverdlovsk>Свердловском</t>. Вознесенский проспект — улица Карла Либкнехта. #id:demolition_girl.0010
Дом стоит, где стоял. Облез, осел, окна нижнего этажа ушли в землю. В нём была контора, потом склад, потом его заколотили. #id:demolition_girl.0020
С утра вокруг дома забор из свежих досок. Как тогда. #id:demolition_girl.0030
Алексею Павловичу Горину семьдесят девять. Он приехал на трамвае с другого конца города и стоит у забора второй час. #id:demolition_girl.0040
Рядом останавливается девочка с портфелем. Лет десяти, в коричневой форме, в пионерском галстуке. #id:demolition_girl.0050
Дедушка, а что тут будет? #id:demolition_girl.0060 #by:girl
Ничего не будет. Сносят. #id:demolition_girl.0070 #by:alexei_gorin
А что тут было? #id:demolition_girl.0080 #by:girl
* [Сказать, что здесь жил инженер. #id:demolition_girl.0090]
    Дом. Инженер жил. #id:demolition_girl.0100 #by:alexei_gorin
    А нам в школе говорили, тут царя расстреляли. #id:demolition_girl.0110 #by:girl
* [Спросить, что она сама знает. #id:demolition_girl.0120]
    А ты как думаешь? #id:demolition_girl.0130 #by:alexei_gorin
    Я знаю. Тут царя расстреляли. Он был кровавый, нам говорили. #id:demolition_girl.0140 #by:girl
* [Промолчать. #id:demolition_girl.0150]
    Вы не знаете? Тут царя расстреляли. Это все знают. #id:demolition_girl.0160 #by:girl
- Её окликают с той стороны улицы. Она убегает, но на бегу оборачивается. #id:demolition_girl.0170
Я ещё приду! Посмотреть, как ломать будут! #id:demolition_girl.0180 #by:girl
-> END

=== demolition_operator
У ворот стоит экскаватор. Экскаваторщик, парень лет двадцати пяти, курит, сидя на гусенице. #id:demolition_operator.0010
Отец, отойди. Сейчас начнём. #id:demolition_operator.0020 #by:operator
Решение обкома. За одну ночь велели. Говорят, иностранцы сюда ездить повадились, фотографировать. Ну, снесём — и ездить некуда. #id:demolition_operator.0030 #by:operator
* [Спросить, знает ли он, что здесь было. #id:demolition_operator.0040]
    Знаешь, что тут было? #id:demolition_operator.0050 #by:alexei_gorin
    Знаю. А мне что? Мне за ночную по двойной ставке. #id:demolition_operator.0060 #by:operator
* [Сказать, что стоял здесь в карауле. #id:demolition_operator.0070]
    Я тут в карауле стоял. В восемнадцатом. #id:demolition_operator.0080 #by:alexei_gorin
    Да ну? Это ж сколько тебе... Ну, отец, ты даёшь. Героем, значит, был. #id:demolition_operator.0090 #by:operator
* [Промолчать. #id:demolition_operator.0100]
    Экскаваторщик пожимает плечами. #id:demolition_operator.0110
- Он бросает окурок и лезет в кабину. #id:demolition_operator.0120
-> END

=== demolition_last
Ковш бьёт в стену верхнего этажа. Сначала сыплется штукатурка, потом кирпич. Окна, которые когда-то белили известью, вываливаются целиком, вместе с рамами. #id:demolition_last.0010
К вечеру от дома остаётся нижний этаж. Потом открывается полуподвал. Угловая комната с низким сводом. Сверху она похожа на ящик без крышки. #id:demolition_last.0020
Девочка опять здесь. Стоит рядом и держит портфель обеими руками. #id:demolition_last.0280
{ flag("has_card"):
    В кармане пальто у него игральная карта. Дама червей, стёртая до белого. Он держит её двумя пальцами и не вынимает. #id:demolition_last.0290
}
Дедушка. А вы там были? Тогда? #id:demolition_last.0040 #by:girl
{ decision("testimony"):
- "truth":
    Был. Я стоял вон там, на углу. И записывал. Каждый день. #id:demolition_last.0050 #by:alexei_gorin
    А что записывали? #id:demolition_last.0060 #by:girl
    Как их звали. Ольга. Татьяна. Мария. Анастасия. Алексей. Доктор Боткин. Анна Демидова. Повар Харитонов. Трупп. И отец с матерью. #id:demolition_last.0070 #by:alexei_gorin
    { flag("senka_shot") or flag("matvei_gone") or flag("named_leib") or (flag("mother_taken") and not flag("mother_freed")):
        А другие? #id:demolition_last.0210 #by:girl
        А других я сам записал. Или назвал. #id:demolition_last.0220 #by:alexei_gorin
        { flag("senka_shot"):
            Сенька Рябов. Он сахар носил сестриным ребятам. #id:demolition_last.0230 #by:alexei_gorin
        }
        { flag("matvei_gone"):
            Матвей. Он мальчику игрушку поднял. #id:demolition_last.0240 #by:alexei_gorin
        }
        { flag("named_leib"):
            Лейб, портной. Он просил детей не трогать. #id:demolition_last.0250 #by:alexei_gorin
        }
        { flag("mother_taken") and not flag("mother_freed"):
            Дарья Горина. Мама. #id:demolition_last.0260 #by:alexei_gorin
        }
    }
    { decision("letters"):
    - "warn":
        Одной я сказал: не ждите. Она мне спасибо сказала. #id:demolition_last.0300 #by:alexei_gorin
    - "report":
        На одну я донёс. У неё в тот день был день рождения. Девятнадцать лет. #id:demolition_last.0310 #by:alexei_gorin
    - "silent":
        Одна спросила меня, придут ли за ними. Я знал и не ответил. #id:demolition_last.0320 #by:alexei_gorin
    }
    Девочка шевелит губами, повторяя за ним. Она старается запомнить. #id:demolition_last.0330
- "monsters":
    Нет. Это не наши сделали. Чужие. Пришлые. #id:demolition_last.0090 #by:alexei_gorin
    А нам говорили — рабочие. #id:demolition_last.0100 #by:girl
    Мало ли что тебе скажут. #id:demolition_last.0110 #by:alexei_gorin
    Он не смотрит на неё. Он смотрит через улицу, туда, где когда-то была портновская мастерская. Её давно нет. #id:demolition_last.0120
- "justified":
    Был. Так надо было. Время было такое. #id:demolition_last.0130 #by:alexei_gorin
    А дети? #id:demolition_last.0140 #by:girl
    К делу не относится, думает он. И не отвечает. Ковш опускается в полуподвал. #id:demolition_last.0270
- else:
    Нет. Ничего я не видел. #id:demolition_last.0160 #by:alexei_gorin
    Совсем ничего? #id:demolition_last.0170 #by:girl
    Дом как дом. Забор. #id:demolition_last.0180 #by:alexei_gorin
    Девочка пожимает плечами и уходит. Он стоит у забора до темноты. #id:demolition_last.0190
}
Утром на этом месте будет ровная площадка, засыпанная щебнем. #id:demolition_last.0200
-> END
