// draft: ru
// День 6, четверг 4 июля 1918 (21 июня по старому стилю). Список расстрелянных на дверях «Американской».
// Авдеева снимают. Юровский прочёл журнал за ночь. Если о Сеньке накопилось достаточно, его расстреляют; если нет — выгонят.
// Вечером — обыск у матери или тишина. С этого дня Алексей только снаружи.

=== yurovsky_list
Четвёртое июля, раннее утро. На дверях «Американской» висит лист, отпечатанный на машинке. Перед ним толпа. Никто не говорит вслух, что там. #id:yurovsky_list.0010
Грамотный есть? #id:yurovsky_list.0020 #by:evdokia
Люди оборачиваются на его винтовку и расступаются. #id:yurovsky_list.0030
Читай, Горин. Читай, что там. У меня брат в тюрьме сидит. #id:yurovsky_list.0040 #by:evdokia
«В ответ на убийство товарища Малышева расстреляны заложники». И список. Девятнадцать фамилий. #id:yurovsky_list.0180
Он читает. После каждой фамилии ждёт, не вскрикнет ли кто. На пятой вскрикивают. #id:yurovsky_list.0060
Ближе к концу он видит две, которые знает. #id:yurovsky_list.0070
«Нагорный». Матрос, который носил мальчика на руках. «Седнев». Лакей, дядя поварёнка Лёньки. Обоих увели из дома в мае. #id:yurovsky_list.0080
~ observe("yurovsky.hostages")
* [Прочитать и их. #id:yurovsky_list.0090]
    Он читает. Никто не вскрикивает. Этих двоих в городе никто не знал. #id:yurovsky_list.0100
* [Пропустить их. #id:yurovsky_list.0110]
    Он читает следующую. Никто не замечает. #id:yurovsky_list.0120
- Брата нет? #id:yurovsky_list.0130 #by:evdokia
Нет. #id:yurovsky_list.0140 #by:alexei_gorin
Слава Богу. #id:yurovsky_list.0150 #by:evdokia
Она говорит это среди плачущих и сама пугается. #id:yurovsky_list.0160
У дверей за столом сидит дежурный, и к нему уже стоит новая очередь, с бумажками. #id:yurovsky_list.0170
-> END

=== yurovsky_commandant
К девяти наружную охрану строят во дворе дома Попова, через переулок. Караул живёт здесь с июня: в ипатьевском доме стало тесно. #id:yurovsky_commandant.0290
Авдеева нет. Вчера его вызвали в Совет и обратно не отпустили. В караульной говорят: из дома пропадали вещи, а комендант пил с караулом и смотрел в другую сторону. #id:yurovsky_commandant.0020
Перед строем стоит новый комендант. Невысокий, плотный, чёрная бородка, кожаная куртка. Говорит негромко, и поэтому его слушают. #id:yurovsky_commandant.0030
Я <t=yurovsky>Юровский</t>. С сегодняшнего дня комендант. Внутреннюю охрану несут мои люди. Ваше дело — забор, улица и пулемёты. #id:yurovsky_commandant.0040 #by:yurovsky
Под мышкой у него журнал. Он прочёл его за ночь, весь. #id:yurovsky_commandant.0690
{ wrote("whitewash.guests") != "":
    Ваш прежний комендант водил сюда приятелей, как в цирк. Это я узнал не от него. #id:yurovsky_commandant.0700 #by:yurovsky
}
{ empty_pages() > 0:
    Есть вечера, когда у вашего писаря ничего не случилось. Так не бывает. #id:yurovsky_commandant.0770 #by:yurovsky
}
Рябов. Шаг вперёд. #id:yurovsky_commandant.0780 #by:yurovsky
{ marked("senka") or wrote("letters.senka_fence") == "Accuse":
    ~ set_flag("senka_shot")
    Рядом с комендантом становится человек из «Американской», с папкой. #id:yurovsky_commandant.0320
    { wrote("whitewash.senka_sugar") != "" or wrote("children.chain") != "" or wrote("name.basket") != "" or wrote("letters.senka_fence") != "":
        Юровский открывает журнал и читает вслух, ровно, без выражения. Алексей узнаёт свои слова. #id:yurovsky_commandant.0330
        { wrote("whitewash.senka_sugar") != "":
            Пятнадцатое мая. Сахар из кладовой. #id:yurovsky_commandant.0340 #by:yurovsky
        }
        { wrote("children.chain") != "":
            Двадцать седьмое мая. Золотая цепочка. #id:yurovsky_commandant.0350 #by:yurovsky
        }
        { wrote("name.basket") != "":
            Восемнадцатое июня. Корзина у ворот. #id:yurovsky_commandant.0360 #by:yurovsky
        }
        { wrote("letters.senka_fence") != "":
            Двадцать шестое июня. Узел через забор. #id:yurovsky_commandant.0370 #by:yurovsky
        }
        { wrote("whitewash.senka_sugar") != "" or wrote("children.chain") != "" or wrote("name.basket") != "":
            По одной — мелочи. А вместе стало интересно, кому он всё это носит. Мы нашли кому. #id:yurovsky_commandant.0790 #by:yurovsky
        - else:
            Одной этой строки хватило. Мы посмотрели, кто приходил к забору. #id:yurovsky_commandant.0800 #by:yurovsky
        }
    - else:
        Листы, где писали про вас, Рябов, из журнала вырваны. Но их успели прочесть. #id:yurovsky_commandant.1010 #by:yurovsky
        Мы проверили, кому вы носите краденое. #id:yurovsky_commandant.1020 #by:yurovsky
    }
    Покупателя взяли на вокзале. Штабс-капитан. В подкладке — план дома и число пулемётов. Кто ему считал пулемёты, Рябов? #id:yurovsky_commandant.0390 #by:yurovsky
    Какой капитан? Он же ложки брал! Писарь, скажи им! Писарь! #id:yurovsky_commandant.0710 #by:senka
    { flag("warned_senka") and wrote("letters.senka_fence") != "":
        Ты ж меня сам предупредил. А потом сам и записал? #id:yurovsky_commandant.0720 #by:senka
    }
- else:
    Из Сенькиного вещмешка вытряхивают серебряную ложку с вензелем и две пачки английского чая. #id:yurovsky_commandant.0410
    В кармане у него справка: паёк на сестру и троих детей. #id:yurovsky_commandant.0420
    { wrote("letters.senka_fence") != "":
        И узел через забор, двадцать шестого. Кому? #id:yurovsky_commandant.0810 #by:yurovsky
        Мужику одному! Ложки он берёт. Ей-богу, ложки. #id:yurovsky_commandant.0820 #by:senka
        Мужика поищем. Если он не мужик, я вас найду. #id:yurovsky_commandant.0830 #by:yurovsky
    }
    Вор. У вас таких половина отряда, но попались вы. #id:yurovsky_commandant.0840 #by:yurovsky
    Писарь, скажи ему! Ты же знаешь! #id:yurovsky_commandant.0440 #by:senka
}
~ observe("yurovsky.senka_taken")
* [Заступиться за Сеньку. #id:yurovsky_commandant.0450]
    ~ set_flag("vouched_senka")
    ~ add_trust("Barracks", 1)
    ~ add_trust("Lidin", -1)
    Он дурак, а не враг. Он детям носил. #id:yurovsky_commandant.0460 #by:alexei_gorin
    Юровский смотрит на него ровно столько, чтобы Алексей понял: его фамилию запомнили. #id:yurovsky_commandant.0130
* {seen("letters.senka_fence") and not flag("senka_shot")} [Сказать, что тот человек считал пулемёты. #id:yurovsky_commandant.0850]
    ~ set_flag("senka_shot")
    ~ add_trust("Barracks", -1)
    ~ add_trust("Lidin", 1)
    ~ set_flag("informed_senka")
    Он ночью узел через забор передавал. Человеку в тужурке. Тот про пулемёты спрашивал. #id:yurovsky_commandant.1030 #by:alexei_gorin
    Во дворе становится тихо. Юровский закрывает мешок. #id:yurovsky_commandant.0490
    { wrote("letters.senka_fence") != "":
        В журнале только узел. Про пулемёты там ни слова. Почему? #id:yurovsky_commandant.0860 #by:yurovsky
    - else:
        Почему этого нет в журнале? #id:yurovsky_commandant.0870 #by:yurovsky
    }
    Писарь... #id:yurovsky_commandant.0170 #by:senka
* [Промолчать. #id:yurovsky_commandant.0180]
    Алексей смотрит прямо перед собой. Сенька кричит что-то ещё. #id:yurovsky_commandant.0190
- { flag("senka_shot"):
    Сеньку уводят двое, под руки, как пьяного. У ворот он оборачивается. Один раз. #id:yurovsky_commandant.1040
    { flag("informed_senka"):
        Смотрит не на коменданта — на Алексея. #id:yurovsky_commandant.1050
    - else:
        Смотрит не на коменданта — на журнал. #id:yurovsky_commandant.1060
    }
- else:
    Сапоги казённые снять. Винтовку сдать. И чтобы я вас больше не видел. #id:yurovsky_commandant.0520 #by:yurovsky
    Сенька уходит босиком через весь двор. У ворот оборачивается и показывает язык. Он ещё не понял, как ему повезло. #id:yurovsky_commandant.0530
}
Горин. Мне сказали, вы один грамотный. Пойдёмте со мной. #id:yurovsky_commandant.0540 #by:yurovsky
Наверху, в комнате арестованных, Юровский велит выложить на стол всё, что на них надето. Кольца, браслеты, часы. #id:yurovsky_commandant.0220
Алексей пишет опись под диктовку. «Браслет золотой — один. Часы мужские серебряные — одни. Кольцо обручальное — одно». #id:yurovsky_commandant.0230
Один браслет у Александры Фёдоровны не снимается: она носит его с юности, и он врос. Юровский велит оставить и записать отдельно. #id:yurovsky_commandant.0240
~ observe("yurovsky.inventory")
Николай снимает часы сам и кладёт их на опись, циферблатом вверх. Потом смотрит на Алексея, будто хочет спросить, который час, и не спрашивает. #id:yurovsky_commandant.0260
{ marked("botkin"):
    Доктор, писем вы больше не пишете. И прошений тоже. Мне хватило тех, что в журнале. #id:yurovsky_commandant.0550 #by:yurovsky
    Боткин кладёт на стол карандаш, рядом с часами. #id:yurovsky_commandant.0560
}
{ marked("maria"):
    ~ set_flag("maria_watched")
    К окну не подходить. Это касается прежде всего вас, Мария Николаевна. Вы слишком разговорчивы с караулом. #id:yurovsky_commandant.0570 #by:yurovsky
    Мария смотрит не на коменданта. На Алексея. #id:yurovsky_commandant.0580
}
{ decision("letters"):
- "warn":
    В ночь на двадцать седьмое часовой разговаривал с этим окном. Пулемётчик слышал. #id:yurovsky_commandant.1070 #by:yurovsky
    { wrote("letters.maria_19") == "Accuse" or wrote("letters.maria_19") == "Record":
        И в журнале есть: «заговорила с часовым». А что ответил часовой, не написано. #id:yurovsky_commandant.1080 #by:yurovsky
    - else:
        { wrote("letters.maria_19") == "Explain":
            И в журнале есть: «поздравили шёпотом». А кто поздравил, не написано. #id:yurovsky_commandant.1170 #by:yurovsky
        - else:
            А в журнале об этом разговоре ни слова. #id:yurovsky_commandant.1180 #by:yurovsky
        }
    }
    Он говорит это Марии, а смотрит на Алексея. #id:yurovsky_commandant.1100
    Становится тихо. Потом Мария говорит громко, на всю комнату: #id:yurovsky_commandant.0890
    Это я говорила. Сама с собой. #id:yurovsky_commandant.1110 #by:maria
    Разумеется. Пишите дальше, Горин. #id:yurovsky_commandant.1120 #by:yurovsky
- "report":
    В ночь на двадцать седьмое вы были одеты и ждали. Мне об этом доложили. Поэтому окно на ночь закрывать, а гулять будете вдвое меньше. #id:yurovsky_commandant.1130 #by:yurovsky
    Никто из них не смотрит на Алексея. Они знают, кто стоял тогда под окном. #id:yurovsky_commandant.0920
- "silent":
    Мария снимает кольцо и, проходя мимо Алексея, говорит одними губами: #id:yurovsky_commandant.0930
    Мы ждали до утра. #id:yurovsky_commandant.0940 #by:maria
}
{ flag("demidova_pillow"):
    На кровати лежит подушка. Та самая. Алексей помнит, как под пальцами перекатывался горох. #id:yurovsky_commandant.0590
    -> pillow ->
}
Юровский запечатывает шкатулку сургучом и оставляет её на столе, у них перед глазами. #id:yurovsky_commandant.0270
Это ваше. Пусть лежит у вас. Я буду проверять каждый день. #id:yurovsky_commandant.0280 #by:yurovsky
На лестнице он возвращает Алексею журнал. #id:yurovsky_commandant.1140
{ decision("letters") == "warn":
    Пост между заборами в ту ночь был ваш. Расписание я тоже читаю. #id:yurovsky_commandant.1150 #by:yurovsky
    Другого писаря у меня нет. Пока нет. #id:yurovsky_commandant.1160 #by:yurovsky
}
Я читаю каждый вечер. Внимательно. Пишите так, будто я стою у вас за плечом. #id:yurovsky_commandant.0610 #by:yurovsky
Наверх вам больше не надо. #id:yurovsky_commandant.0950 #by:yurovsky
У ворот ждут две послушницы с корзиной. Комендант выходит к ним сам. Вынимает из бутылки пробку, нюхает, вертит в пальцах. #id:yurovsky_commandant.0960
Как вас зовут? #id:yurovsky_commandant.0970 #by:yurovsky
Варвара. Это для мальчика. #id:yurovsky_commandant.0980 #by:varvara
~ observe("yurovsky.nuns")
Он забирает одну бутылку из четырёх, остальное ставит обратно в корзину. И говорит Алексею, не понижая голоса: #id:yurovsky_commandant.0990
Запишите её. #id:yurovsky_commandant.1000 #by:yurovsky
-> END
= pillow
* [Сказать про подушку. #id:yurovsky_commandant.0630]
    ~ add_trust("Lidin", 1)
    ~ add_trust("Family", -1)
    Подушку проверьте. #id:yurovsky_commandant.0640 #by:alexei_gorin
    Юровский берёт подушку, прощупывает угол и кладёт обратно. Демидова закрывает лицо руками. #id:yurovsky_commandant.0730
    Это не вносите. Пусть думают, что я не знаю. #id:yurovsky_commandant.0740 #by:yurovsky
    Потом тише, уже на пороге: #id:yurovsky_commandant.0750
    А вы, значит, знали с апреля. #id:yurovsky_commandant.0760 #by:yurovsky
* [Промолчать. #id:yurovsky_commandant.0670]
    Демидова стоит у стены и не дышит. Алексей пишет: «Кольцо с камнем — одно». #id:yurovsky_commandant.0680
- ->->

=== yurovsky_yard_gap
Первый день снаружи. Пост у забора со стороны двора. Между досками щель в палец. #id:yurovsky_yard_gap.0010
Во дворе прогулка. Мальчика выносят на руках и сажают в кресло у самого забора, в тень. #id:yurovsky_yard_gap.0020
Он смотрит прямо на щель. Потом говорит в доски, негромко: #id:yurovsky_yard_gap.0030
Кто там? Скажите, который час? У нас часы забрали. #id:yurovsky_yard_gap.0040 #by:tsarevich
~ observe("yurovsky.watch_boy")
* [Сказать время. #id:yurovsky_yard_gap.0050]
    ~ add_trust("Family", 1)
    Часов у Алексея нет. Он прикидывает по солнцу. #id:yurovsky_yard_gap.0060
    Четвёртый час. #id:yurovsky_yard_gap.0070 #by:alexei_gorin
    Спасибо. Я так и думал. Я по тени считаю, меня матрос научил. #id:yurovsky_yard_gap.0080 #by:tsarevich
* [Промолчать. #id:yurovsky_yard_gap.0090]
    Не можете. Я понимаю. Новые тоже не могут. #id:yurovsky_yard_gap.0100 #by:tsarevich
- Его уносят в дом раньше всех. Через плечо он оглядывается на забор. #id:yurovsky_yard_gap.0110
-> END

=== yurovsky_kitchen_gap
Со стороны кухни в заборе дырка от выпавшего сучка. Через неё видно кухонное крыльцо. #id:yurovsky_kitchen_gap.0010
На крыльцо выходит повар Харитонов, садится на ступеньку и закуривает. Курит он долго, как человек, которому больше незачем торопиться к плите. #id:yurovsky_kitchen_gap.0020
~ observe("yurovsky.cook_smoke")
Рядом поварёнок Лёнька Седнев чистит морковь. Утром Алексей видел его фамилию на дверях. Дядину. #id:yurovsky_kitchen_gap.0130
Обед на одиннадцать человек из того, что дают на пятерых. Я при дворе тридцать лет готовил. Такого меню ещё не составлял. #id:yurovsky_kitchen_gap.0040 #by:kharitonov
Иван Михайлович, а мясо будет? #id:yurovsky_kitchen_gap.0050 #by:sednev
Будет, Лёня. В воскресенье. #id:yurovsky_kitchen_gap.0060 #by:kharitonov
* [Просунуть повару махорки в дырку. #id:yurovsky_kitchen_gap.0070]
    ~ add_trust("Family", 1)
    Харитонов замечает щепоть табака в дыре от сучка. Подходит, берёт, нюхает. #id:yurovsky_kitchen_gap.0080
    Махорка. Ну, на безрыбье. Спасибо, кто бы вы ни были. #id:yurovsky_kitchen_gap.0090 #by:kharitonov
* [Промолчать. #id:yurovsky_kitchen_gap.0100]
    Харитонов докуривает до самых пальцев. #id:yurovsky_kitchen_gap.0110
- Он гасит окурок о ступеньку и уходит к плите. Лёнька остаётся с морковью. #id:yurovsky_kitchen_gap.0120
-> END

=== yurovsky_tatiana
С угла забора виден край окна — того, единственного, которое открыто. #id:yurovsky_tatiana.0010
У окна стоит Татьяна. Не смотрит на улицу — смотрит на часового на дальнем посту, будто считает, сколько раз он зевнёт. #id:yurovsky_tatiana.0020
Потом она замечает Алексея. Чуть поднимает руку — не здороваясь, а словно проверяя, видно ли её отсюда. #id:yurovsky_tatiana.0030
~ observe("yurovsky.tatiana_fence")
Сзади её зовут. Она отходит не торопясь, как хозяйка, которая сама решает, когда уйти. #id:yurovsky_tatiana.0040
Иду, мама. Я смотрела, какая погода. #id:yurovsky_tatiana.0050 #by:tatiana
-> END

=== yurovsky_leib
Лейб шьёт при свете из окна под потолком. Сегодня он не поднимает головы. #id:yurovsky_leib.0010
Слышал, у вас новый комендант. Говорят, из евреев. #id:yurovsky_leib.0020 #by:leib
Теперь что бы там ни случилось, скажут — это мы. Всегда так говорят. #id:yurovsky_leib.0030 #by:leib
У меня был брат, Мордхе. В Кишинёве, в девятьсот третьем, на Пасху. Его убили в собственном дворе, ломом. Полиция два дня не выходила из участка. #id:yurovsky_leib.0040 #by:leib
~ set_flag("heard_kishinev")
* [Сказать, что новый комендант за погромы не отвечает. #id:yurovsky_leib.0050]
    Комендант за погромы не отвечает. #id:yurovsky_leib.0060 #by:alexei_gorin
    Комендант — нет. А отвечать будем мы. Запомни, что я сказал. #id:yurovsky_leib.0070 #by:leib
* [Спросить, наказали ли убийц. #id:yurovsky_leib.0080]
    Убийц-то наказали? #id:yurovsky_leib.0090 #by:alexei_gorin
    Судили десяток мужиков. Дали по году, по два. Брату дали яму на кладбище. #id:yurovsky_leib.0100 #by:leib
* [Промолчать. #id:yurovsky_leib.0110]
    Лейб откусывает нитку и долго вдевает новую. #id:yurovsky_leib.0120
- Детей там не трогайте. Я тебе уже говорил. #id:yurovsky_leib.0130 #by:leib
-> END

=== yurovsky_nyura
У матери на лавке сидит Нюра, Сенькина сестра, с младшим на руках. Двое старших жмутся к её юбке. #id:yurovsky_nyura.0010
{ flag("senka_shot"):
    Алёша. Сеню-то увели. Говорят, в «Американскую». Ты грамотный. Напиши за меня бумагу, чтоб отпустили. #id:yurovsky_nyura.0130 #by:nyura
- else:
    Рядом на полу сидит Сенька, босой, и строгает детям лодку. #id:yurovsky_nyura.0140
    Писарь! А меня выперли. Без сапог. Ну и ладно, на базар пойду, семечками торговать. #id:yurovsky_nyura.0220 #by:senka
    { flag("vouched_senka"):
        Это он за меня перед комендантом заступился. Один из всех. #id:yurovsky_nyura.0230 #by:senka
    }
    Алёша, ты б написал коменданту. Хоть жалованье за июнь чтоб отдали. #id:yurovsky_nyura.0160 #by:nyura
}
* [Написать прошение. #id:yurovsky_nyura.0240]
    ~ set_flag("wrote_petition")
    ~ add_trust("Town", 1)
    Алексей пишет под её диктовку: «Брат мой Семён Рябов кормил троих моих детей. Муж убит в шестнадцатом году». Нюра ставит под прошением крестик. #id:yurovsky_nyura.0070
* [Сказать, что это не поможет. #id:yurovsky_nyura.0080]
    Не поможет. Новый комендант прошений не читает. #id:yurovsky_nyura.0170 #by:alexei_gorin
    Так ты напиши. А там как Бог даст. #id:yurovsky_nyura.0100 #by:nyura
    ~ set_flag("wrote_petition")
    Он пишет. Нюра ставит крестик. #id:yurovsky_nyura.0250
* [Отказаться. #id:yurovsky_nyura.0120]
    ~ add_trust("Town", -1)
    Нюра встаёт, перехватывает ребёнка поудобнее и отворачивается. #id:yurovsky_nyura.0180
- { flag("senka_shot"):
    { flag("informed_senka"):
        Говорят, это ты на него показал. При всех. Это правда? #id:yurovsky_nyura.0260 #by:nyura
    - else:
        Говорят, комендант по книге читал. По твоей. Это правда? #id:yurovsky_nyura.0270 #by:nyura
    }
    Он не отвечает. Старшая девочка смотрит на его руки. Пальцы у него в чернилах. #id:yurovsky_nyura.0200
}
Мать ставит детям на стол свою миску. Себе не ставит ничего. #id:yurovsky_nyura.0210
-> END

=== yurovsky_search
В сумерках он забегает к матери за хлебом. #id:yurovsky_search.0010
{ not flag("agafya_soothed") or suspicion() > CALM:
    Дверь открыта. В комнате двое в кожанках. Матрас сброшен на пол, чужие брюки раскиданы, из жестяной коробки высыпаны Стёпины письма. #id:yurovsky_search.0020
    { decision("portrait") == "moved":
        -> nothing_found
    - else:
        -> found
    }
- else:
    -> quiet_evening
}
= quiet_evening
Дверь заперта, а за дверью тихо. Мать стоит на коленях перед иконой и шепчет имена. Он узнаёт их: Николай, Александра, Ольга, Татьяна, Мария, Анастасия, Алексей. #id:yurovsky_search.0030
Два раза Алексей. #id:yurovsky_search.0040 #by:darya
За стеной Агафья скребёт ложкой по миске. Доедает его паёк. #id:yurovsky_search.0050
* [Стать рядом. #id:yurovsky_search.0060]
    Он становится на колени, как в детстве, и молчит. Мать двигается, чтобы ему хватило места на половике. #id:yurovsky_search.0070
* [Подождать за дверью. #id:yurovsky_search.0080]
    Он ждёт на лестнице, пока шёпот не кончится. Внизу по улице проходит патруль. #id:yurovsky_search.0090
- Мать заворачивает ему хлеб. Сегодня её никто не тронул. #id:yurovsky_search.0100
-> END
= nothing_found
Мать сидит на табурете, сложив руки. На кровати голые доски. #id:yurovsky_search.0110
Поступил сигнал. Монархическая агитация, портрет Романова. Портрета нет. #id:yurovsky_search.0120 #by:cheka_man
Старший поднимает с пола письмо, смотрит на свет, бросает обратно. #id:yurovsky_search.0130
Вы — Горин? Который журнал ведёт? Мы ваш журнал тоже читаем. #id:yurovsky_search.0140 #by:cheka_man
Он сказал это вежливо. Дверь за ними остаётся открытой. #id:yurovsky_search.0150
Это Агафья. Слышала я, как она вчера уходила. #id:yurovsky_search.0460 #by:darya
* [Поправить матрас. #id:yurovsky_search.0170]
    Они вдвоём поднимают матрас. Он легче, чем был. #id:yurovsky_search.0180
* [Спросить, что она им сказала. #id:yurovsky_search.0190]
    Что ты им сказала? #id:yurovsky_search.0200 #by:alexei_gorin
    Правду. Что молюсь. За это же ещё не забирают? #id:yurovsky_search.0210 #by:darya
- Она собирает письма по одному и складывает по датам. #id:yurovsky_search.0220
-> END
= found
На столе, лицом вверх, лежит царь в золочёной рамке. С дыркой. #id:yurovsky_search.0470
{ not flag("saw_portrait"):
    Алексей видит его впервые. И всё понимает: и чей он, и откуда дырка, и почему мать не хотела говорить. #id:yurovsky_search.0480
}
Поступил сигнал. И не зря. Чьё? #id:yurovsky_search.0240 #by:cheka_man
Мать смотрит на Алексея и чуть качает головой: не надо. #id:yurovsky_search.0250
Гражданка Горина молчит. А вы — сын? Тот, что журнал ведёт? Тогда вы человек точный. Скажите, чьё это. #id:yurovsky_search.0260 #by:cheka_man
* [Сказать, что портрет его. #id:yurovsky_search.0270]
    ~ set_flag("took_blame")
    ~ add_trust("Lidin", -1)
    Мой. Подобрал на улице. Из-за рамки. #id:yurovsky_search.0280 #by:alexei_gorin
    Из-за рамки. С дыркой. #id:yurovsky_search.0290 #by:cheka_man
    Он записывает что-то в книжечку. Долго. #id:yurovsky_search.0300
    Из города вы теперь никуда, Горин. Дом, мать, забор. Чтобы мы вас всегда могли найти. #id:yurovsky_search.0490 #by:cheka_man
    Портрет они забирают. Мать не плачет, пока не стихают шаги. #id:yurovsky_search.0320
* [Сказать, что портрет оставил портной. #id:yurovsky_search.0330]
    ~ set_flag("named_leib")
    ~ add_trust("Lidin", 1)
    ~ add_trust("Town", -1)
    Это портного Лейба. Он матери работу носит. Оставил с узлом. #id:yurovsky_search.0340 #by:alexei_gorin
    Алёша! #id:yurovsky_search.0350 #by:darya
    Еврей с портретом Николая. Чего только не бывает. Адрес? #id:yurovsky_search.0360 #by:cheka_man
    Алексей называет адрес. Голос у него обычный. #id:yurovsky_search.0370
    Когда они уходят, мать смотрит на него так, будто видит впервые. #id:yurovsky_search.0380
* [Промолчать. #id:yurovsky_search.0390]
    ~ set_flag("mother_taken")
    Молчание тянется. Потом мать встаёт и снимает с гвоздя платок. #id:yurovsky_search.0400
    Мой. Мужнин. Пойдёмте, что ли. #id:yurovsky_search.0410 #by:darya
    На лестнице она оборачивается. #id:yurovsky_search.0420
    Щи на печке. Съешь, пропадут. #id:yurovsky_search.0430 #by:darya
- За стеной тихо. Так тихо бывает, когда кто-то стоит и слушает. #id:yurovsky_search.0440
-> END

=== yurovsky_matvei
Ужинают в доме Попова, в бывшей гостиной. Нары в два яруса, на обоях светлое пятно от снятой картины. Сенькино место пустое. #id:yurovsky_matvei.0140
{ flag("senka_shot"):
    { flag("informed_senka"):
        Сеньку жалко. Дурак, а жалко. По твоему ведь слову, писарь. #id:yurovsky_matvei.0240 #by:matvei
    - else:
        Сеньку жалко. Дурак, а жалко. По твоей ведь книге, писарь. #id:yurovsky_matvei.0250 #by:matvei
    }
    Матвей говорит это без злости. Так говорят про погоду. #id:yurovsky_matvei.0160
- else:
    Легко Сенька отделался. Босиком, да живой. #id:yurovsky_matvei.0170 #by:matvei
}
Я всё думал. Ты тогда спрашивал, кто офицеру приказал. Я вспомнил. #id:yurovsky_matvei.0180 #by:matvei
Нам перед выходом читали приказ. Подписал командующий гвардией, князь Васильчиков. А над ним был <t=grand_duke>великий князь Владимир Александрович</t>. Царёв дядя. #id:yurovsky_matvei.0040 #by:matvei
Приказ был — к дворцу толпу не пускать. Как не пускать, не написано. Ружьём. #id:yurovsky_matvei.0050 #by:matvei
Я это помню слово в слово. Тринадцать лет. И присягу помню. #id:yurovsky_matvei.0190 #by:matvei
~ observe("yurovsky.matvei_order")
* [Спросить, знал ли царь. #id:yurovsky_matvei.0060]
    А царь знал? #id:yurovsky_matvei.0070 #by:alexei_gorin
    Дядя-то племяннику, поди, докладывал. А может, и нет. Я рядовой был, мне не докладывали. #id:yurovsky_matvei.0080 #by:matvei
* [Спросить, жалеет ли он царя. #id:yurovsky_matvei.0200]
    Тебе его жалко? #id:yurovsky_matvei.0210 #by:alexei_gorin
    Мне мальчишку жалко. И девок. А ему я честь отдавал, пока он в шинели был. Теперь не знаю. #id:yurovsky_matvei.0220 #by:matvei
* [Промолчать. #id:yurovsky_matvei.0120]
    Матвей кивает, будто Алексей что-то сказал. #id:yurovsky_matvei.0130
- За соседним столом замолчали. Кто-то из новых, внутренних, пришёл за кипятком и стоит с чайником. #id:yurovsky_matvei.0230 #sfx:kettle
-> END

=== yurovsky_workers
В углу, у окна, заводские с Сысерти тянут песню. Медленно, на голоса. Запевает Фёдор. #id:yurovsky_workers.0120
«Как на Лене, на реке, снег лежал у рудника. Шли мы хлеба попросить, а дождались свинца». #id:yurovsky_workers.0020
{ decision("letters") == "report":
    За переулком, в ипатьевском доме, окно ещё не закрыли на ночь. Песню там слышно. #id:yurovsky_workers.0190
- else:
    За переулком, в ипатьевском доме, открыто одно окно. Песню там слышно. #id:yurovsky_workers.0030
}
Это брат сложил, тот, что с Лены. Пусть послушают. #id:yurovsky_workers.0040 #by:fyodor
~ observe("yurovsky.lena_song")
* [Подтянуть песню. #id:yurovsky_workers.0050]
    ~ add_trust("Barracks", 1)
    Слов Алексей не знает. Он тянет без слов, вместе со всеми. #id:yurovsky_workers.0060
* [Сказать, что за забором дети. #id:yurovsky_workers.0070]
    Там дети. #id:yurovsky_workers.0080 #by:alexei_gorin
    А на Лене детей не было? У Кузьмы Сурина двое осталось. #id:yurovsky_workers.0090 #by:fyodor
* {flag("heard_widow")} [Сказать про Верх-Исетский. #id:yurovsky_workers.0130]
    А на Верх-Исетском за что стреляли? Они тоже хлеба просили. #id:yurovsky_workers.0140 #by:alexei_gorin
    Фёдор обрывает песню. Остальные тянут ещё полстроки и тоже умолкают. #id:yurovsky_workers.0150
    Ты это где слышал? #id:yurovsky_workers.0160 #by:fyodor
    Он не сердится. Он просит, чтобы это оказалось неправдой. #id:yurovsky_workers.0170
* [Промолчать. #id:yurovsky_workers.0100]
    Алексей слушает, глядя в окно напротив. #id:yurovsky_workers.0110
- В открытом окне напротив гасят лампу. #id:yurovsky_workers.0180
-> END
