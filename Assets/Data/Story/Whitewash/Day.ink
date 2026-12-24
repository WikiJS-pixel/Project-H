// draft: ru
// День 2, 15 мая 1918. Две недели после приезда. Лидин вручает журнал единственному грамотному в отряде.

=== whitewash_file
Пятнадцатое мая. С того дня, как их привезли, прошло две недели. #id:whitewash_file.0010
Вокруг дома теперь двойной забор, на чердаке пулемёт, и у дома новое имя: Дом особого назначения. #id:whitewash_file.0020
Внутри — бывший царь, его жена и одна из дочерей. Остальные дети ещё в Тобольске. #id:whitewash_file.0030
За две недели Алексей не сказал с ними ни слова, кроме «не положено». #id:whitewash_file.0040
Утром пришли маляры с вёдрами извести и начали снаружи белить окна верхнего этажа. #id:whitewash_file.0050 #sfx:brush
В одном окне стоит женщина и смотрит, как к ней приближается кисть. Бывшая императрица. Она не отходит, пока стекло не становится белым. #id:whitewash_file.0060
~ observe("whitewash.windows")
По лестнице спускается комендант Авдеев, а с ним трое заводских, навеселе. Водил показывать царя. #id:whitewash_file.0580
Сидит, глазами хлопает. Как мужик. Я думал, он выше. #id:whitewash_file.0590 #by:avdeev
~ observe("whitewash.guests")
С порога караульной Алексея окликают. #id:whitewash_file.0600
Это комиссар Лидин из Областного совета. До революции он защищал в суде забастовщиков и до сих пор носит адвокатский воротничок. #id:whitewash_file.0080
Горин? Я смотрел список вашего отряда. Тридцать крестиков и одна подпись. Ваша. #id:whitewash_file.0410 #by:lidin
И строку вашу видел, в книге дежурств за тридцатое апреля. #id:whitewash_file.0420 #by:lidin
{ decision("first_log") == "detail":
    «Поздоровался с часовым у ворот». Вот это мне и нужно: не только кто пришёл, но и как. #id:whitewash_file.0430 #by:lidin
- else:
    «Происшествий нет». Коротко. Посмотрим, можно ли вас научить видеть больше. #id:whitewash_file.0440 #by:lidin
}
Кто вас учил грамоте? #id:whitewash_file.0090 #by:lidin
* [Священник в церковно-приходской школе. #id:whitewash_file.0100]
    ~ decide("teacher", "priest")
    Батюшка, в приходской школе. #id:whitewash_file.0110 #by:alexei_gorin
    Значит, умеете вести метрическую книгу. Кто родился, кто умер. #id:whitewash_file.0450 #by:lidin
* [Рабочий кружок на заводе. #id:whitewash_file.0130]
    ~ decide("teacher", "factory")
    ~ add_trust("Lidin", 1)
    Рабочий кружок на заводе. #id:whitewash_file.0140 #by:alexei_gorin
    Хорошо. Значит, знаете, зачем нужна бумага. #id:whitewash_file.0150 #by:lidin
* [Мать, за кухонным столом. #id:whitewash_file.0160]
    ~ decide("teacher", "mother")
    Мать. За кухонным столом. #id:whitewash_file.0170 #by:alexei_gorin
    Значит, научила терпению. Пригодится. #id:whitewash_file.0180 #by:lidin
- Лидин кладёт на стол толстую конторскую книгу. Она из кабинета инженера внизу. Старые счета из неё вырваны. #id:whitewash_file.0190
Комендатуре нужен журнал. Что делают арестованные, кто к ним пришёл, кто ушёл, что внесли, что вынесли. И как держится караул. Каждый день, без пропусков. #id:whitewash_file.0460 #by:lidin
Комендант пишет с трудом и не любит этого. Других грамотных у вас в отряде нет. С сегодняшнего дня журнал ваш. #id:whitewash_file.0210 #by:lidin
Страницы разлинованы для счетов. Наверху дата, под ней три строки. #id:whitewash_file.0220
Одна страница в день, три строки. Больше никто читать не станет. #id:whitewash_file.0470 #by:lidin
* [Спросить, кто его читает. #id:whitewash_file.0240]
    Кто его читает? #id:whitewash_file.0250 #by:alexei_gorin
    Комендант, если осилит. Я, по понедельникам. Что покажется важным, передаю дальше. #id:whitewash_file.0480 #by:lidin
    Кому дальше? #id:whitewash_file.0490 #by:alexei_gorin
    Кому следует. #id:whitewash_file.0500 #by:lidin
* [Спросить, что считать важным. #id:whitewash_file.0510]
    А что важно, что нет? #id:whitewash_file.0520 #by:alexei_gorin
    Пишите всё, что касается дома. Что из этого важно, решат без вас. #id:whitewash_file.0530 #by:lidin
* [Промолчать. #id:whitewash_file.0270]
    Алексей листает пустые страницы. Их много. Больше, чем нужно на одно лето. #id:whitewash_file.0540
- Он уже идёт к двери, но останавливается. #id:whitewash_file.0550
Когда-нибудь его будут судить, Горин. Открыто, со свидетелями. Я в это верю, хоть меня и не спрашивают. #id:whitewash_file.0560 #by:lidin
Но это моё дело. Ваше — чтобы в книге было то, что было. #id:whitewash_file.0570 #by:lidin
Утром у вас верхний коридор, на прогулке двор. Потом два часа свободны, а там ужин. #id:whitewash_file.0390 #by:lidin
-> END

=== whitewash_rooms
До прогулки его пост — верхний коридор. Стул у двери коменданта, приказ не разговаривать с арестованными, а теперь ещё и журнал. Кто вошёл, кто вышел, что вынес. #id:whitewash_rooms.0010
С тех пор как забелили окна, свет в коридоре цвета молока. Пахнет известью. #id:whitewash_rooms.0020
Из комнаты императрицы выходит горничная с охапкой белья. Анна Демидова. Она приехала сюда с семьёй из Тобольска. #id:whitewash_rooms.0030
Чтобы пройти мимо его стула, ей приходится прижаться к стене, лишь бы не задеть винтовку. #id:whitewash_rooms.0040
~ observe("whitewash.demidova")
Виновата. #id:whitewash_rooms.0050 #by:demidova
За ней приоткрывается другая дверь, на ладонь. Выглядывает третья дочь, Мария. В караульной говорят, что она заговаривает с каждым новым лицом на этаже. #id:whitewash_rooms.0060
Вы здесь новый. Как вас зовут? #id:whitewash_rooms.0070 #by:maria
* [Назвать себя. #id:whitewash_rooms.0080]
    ~ add_trust("Family", 1)
    Алексей. #id:whitewash_rooms.0090 #by:alexei_gorin
    Как моего брата! Он будет смеяться, когда я ему скажу. Он скоро приедет, с сестрами. #id:whitewash_rooms.0100 #by:maria
* [Напомнить, что караулу запрещено говорить с арестованными. #id:whitewash_rooms.0110]
    Караулу не положено разговаривать с арестованными. #id:whitewash_rooms.0120 #by:alexei_gorin
    Вы только что разговаривали. #id:whitewash_rooms.0130 #by:maria
- Она смотрит на конторскую книгу у него на коленях. #id:whitewash_rooms.0140
Вы и меня туда запишете? Тогда запишите, что я спросила про вашу семью. Она здесь, в Екатеринбурге? Моя почти вся. #id:whitewash_rooms.0150 #by:maria
~ observe("whitewash.maria_asks")
* [Рассказать о матери. #id:whitewash_rooms.0160]
    Мать. За рекой. #id:whitewash_rooms.0170 #by:alexei_gorin
    Значит, вы можете вечером пойти к ней домой. Как странно, должно быть. #id:whitewash_rooms.0180 #by:maria
* [Сказать, что отец умер. #id:whitewash_rooms.0190]
    ~ set_flag("told_maria_father")
    Отец умер. #id:whitewash_rooms.0200 #by:alexei_gorin
    Простите. На войне? #id:whitewash_rooms.0210 #by:maria
    Он мог бы ей сказать. И понимает, что не хочет. #id:whitewash_rooms.0220
* [Промолчать. #id:whitewash_rooms.0230]
    Она ждёт, а потом улыбается, будто он ответил. #id:whitewash_rooms.0240
- Мария Николаевна, вас спрашивает Александра Фёдоровна. #id:whitewash_rooms.0250 #by:demidova
Дверь закрывается. Через минуту он слышит, как Мария за ней смеётся и вдруг замолкает, будто ей велели. #id:whitewash_rooms.0260
-> END

=== whitewash_woodpile
В три часа арестованных выпускают во двор. Его пост — угол у дровяного сарая, откуда видно всех. #id:whitewash_woodpile.0010
Бывший царь не гуляет. Он берёт в сарае пилу и принимается за бревно на козлах, будто занимался этим всю жизнь. #id:whitewash_woodpile.0020
Алексей ненавидел этого человека с шести лет. Тот, кого он ненавидел, не носил залатанную солдатскую рубаху. #id:whitewash_woodpile.0240
~ observe("whitewash.wood")
Оно всё время прыгает. Не подержите ли другой конец? #id:whitewash_woodpile.0040 #by:nicholas
* [Подержать бревно. #id:whitewash_woodpile.0050]
    ~ add_trust("Family", 1)
    -> sawing ->
* [Остаться на посту. #id:whitewash_woodpile.0080]
    Конечно. Вы на посту. Простите. #id:whitewash_woodpile.0090 #by:nicholas
- По ступенькам, задыхаясь, спускается седобородый человек в кителе. Доктор Боткин, врач семьи. Он мог остаться в Тобольске. Он поехал. #id:whitewash_woodpile.0100 #play:end
~ observe("whitewash.fresh_air")
Молодой человек, может быть, вы знаете. Правда ли, что прогулку сократят до получаса? #id:whitewash_woodpile.0110 #by:botkin
Мальчик болен. Когда он приедет, воздух будет нужен ему больше, чем всем нам. Скажите коменданту. Я писал ему дважды. #id:whitewash_woodpile.0120 #by:botkin
* [Пообещать передать. #id:whitewash_woodpile.0130]
    Передам. #id:whitewash_woodpile.0140 #by:alexei_gorin
    Спасибо. Вы первый, кто это сказал. #id:whitewash_woodpile.0150 #by:botkin
* [Сказать, что это не твоё дело. #id:whitewash_woodpile.0160]
    Это не моё дело. #id:whitewash_woodpile.0170 #by:alexei_gorin
    А чье же? Чье-нибудь оно да должно быть. #id:whitewash_woodpile.0180 #by:botkin
* {decision("teacher") == "factory"} [Сказать, что на заводе прогулок не дают вовсе. #id:whitewash_woodpile.0190]
    На заводе люди по двенадцать часов стоят, и прогулок им никто не даёт. #id:whitewash_woodpile.0200 #by:alexei_gorin
    Знаю. Я их лечил. Но это не причина поступать так с этими. #id:whitewash_woodpile.0210 #by:botkin
- Евгений Сергеевич тревожится за всех нас. А о себе забывает. #id:whitewash_woodpile.0220 #by:nicholas
Царь возвращается к пиле. У ворот зевает часовой. #id:whitewash_woodpile.0230
-> END
= sawing
Тяните на себя и отпускайте. Обратно я сам. #id:whitewash_woodpile.0250 #by:nicholas #play:saw.1 #sfx:saw
Какое-то время между ними ходит только пила, туда и обратно. #id:whitewash_woodpile.0060
Чтобы она шла, нужно одно: не мешать тому, кто напротив. Алексей ловит себя на том, что старается не дёрнуть. #id:whitewash_woodpile.0260
Вы не давите. Это правильно. Все поначалу давят. #id:whitewash_woodpile.0270 #by:nicholas
* [Спросить, где он этому научился. #id:whitewash_woodpile.0280]
    Где вы научились? #id:whitewash_woodpile.0290 #by:alexei_gorin
    В Тобольске мы напилили дров на две зимы. Больше нам ничего не поручали. #id:whitewash_woodpile.0300 #by:nicholas
* [Промолчать. #id:whitewash_woodpile.0310]
    Николай не ждёт ответа. Он смотрит только на бревно, и ему, кажется, хорошо. #id:whitewash_woodpile.0320
* [Не отпускать ручку. #id:whitewash_woodpile.0330]
    Алексей держит. Пила стоит. Николай не тянет к себе и ни о чём не спрашивает, просто ждёт. #id:whitewash_woodpile.0340
    И Алексей отпускает первым. #id:whitewash_woodpile.0350
- Ещё немного. Дальше пойдёт легче. #id:whitewash_woodpile.0360 #by:nicholas #play:saw.2 #sfx:saw
Бревно расходится надвое. У обоих рукава в опилках. #id:whitewash_woodpile.0370 #sfx:log
Благодарю вас. Вы это уже делали. #id:whitewash_woodpile.0070 #by:nicholas
->->

=== whitewash_senka
~ set_flag("met_senka")
Сенька Рябов спит на соседних с Алексеем нарах. #id:whitewash_senka.0010
Сенька считает новую должность Алексея самым смешным, что случилось за весь месяц. #id:whitewash_senka.0020
Он колет рукояткой ножа сахарную голову. #id:whitewash_senka.0030
На, писарь. Отломи себе. #id:whitewash_senka.0040 #by:senka
На обёрточной бумаге, в которую был завёрнут сахар, напечатана корона. #id:whitewash_senka.0050
~ observe("whitewash.senka_sugar")
Не смотри так. Наверху в кладовой два мешка. #id:whitewash_senka.0060 #by:senka
У сестры трое ребят, они сахара с Рождества не видели. #id:whitewash_senka.0070 #by:senka
* [Взять сахар. #id:whitewash_senka.0080]
    Он очень сладкий. #id:whitewash_senka.0090
* [Вернуть. #id:whitewash_senka.0100]
    ~ add_trust("Barracks", -1)
    Как хочешь. Ребятам больше достанется. #id:whitewash_senka.0110 #by:senka
- Ты ведь это в свою книгу не запишешь, а? #id:whitewash_senka.0120 #by:senka
* [Пообещать, что не запишет. #id:whitewash_senka.0180]
    ~ add_trust("Barracks", 1)
    Не запишу. #id:whitewash_senka.0190 #by:alexei_gorin
    Вот это я понимаю. #id:whitewash_senka.0150 #by:senka
* [Промолчать. #id:whitewash_senka.0160]
    Сенька смеётся, но не отводит от Алексея глаз, пока тот сам не отводит свои. #id:whitewash_senka.0170
- -> END

=== whitewash_senka_again
Бери, писарь. Наверху никто не считает. #id:whitewash_senka_again.0010 #by:senka
-> END

=== whitewash_mother
Два часа свободных. Комнаты матери за рекой, десять минут бегом. У хлебной лавки очередь заворачивает за угол, и никто в ней не разговаривает. #id:whitewash_mother.0210
Дарья Горина берёт шитьё у портного Лейба. Весь стол завален чужими брюками. Она расчищает угол под самовар. #id:whitewash_mother.0020
Исхудал. Кормят тебя в том доме? #id:whitewash_mother.0030 #by:darya
А их кормят? #id:whitewash_mother.0220 #by:darya
* [Сказать, что кормят. #id:whitewash_mother.0230]
    Кормят. Щи из общего котла. #id:whitewash_mother.0240 #by:alexei_gorin
    Из общего. Царицу — из общего котла. #id:whitewash_mother.0250 #by:darya
* [Сказать, что это не её забота. #id:whitewash_mother.0260]
    Тебе-то что? Не твоя забота. #id:whitewash_mother.0270 #by:alexei_gorin
    А чья? Там девочка сидит, взаперти, за белыми окнами. #id:whitewash_mother.0280 #by:darya
- { flag("asked_mother_why"):
    Ты спрашивал, почему мне не нравится, что ты его сторожишь. #id:whitewash_mother.0200 #by:darya
}
Она подходит к кровати, приподнимает матрас и достаёт что-то, завёрнутое в полотенце. #id:whitewash_mother.0140
Царь смотрит из дешёвой золочёной рамки. Чуть ниже воротника — дырка размером с кончик пальца. #id:whitewash_mother.0150
~ set_flag("saw_portrait")
Отец нёс его перед собой от самой Нарвской заставы. Как икону. Думал, убережёт. #id:whitewash_mother.0160 #by:darya
Потом это назвали <t=bloody_sunday>Кровавым воскресеньем</t>. Будто от названия легче. #id:whitewash_mother.0170 #by:darya
* [Сказать, что стреляли солдаты царя. #id:whitewash_mother.0290]
    Это же его солдаты стреляли, мама. #id:whitewash_mother.0300 #by:alexei_gorin
    Солдаты стреляли. Офицеры велели. А он и не знал ничего, его в городе не было. Отец так и сказал бы. #id:whitewash_mother.0310 #by:darya
* [Спросить, зачем она его хранит. #id:whitewash_mother.0320]
    Зачем ты его хранишь? С дыркой. #id:whitewash_mother.0330 #by:alexei_gorin
    Это последнее, что он в руках держал. Куда ж я его. #id:whitewash_mother.0340 #by:darya
* [Сказать, что за такой портрет теперь могут прийти. #id:whitewash_mother.0350]
    За такое сейчас забирают. Убери. #id:whitewash_mother.0360 #by:alexei_gorin
    Тринадцать лет под матрасом лежит. Кто туда полезет? #id:whitewash_mother.0370 #by:darya
- Она заворачивает портрет обратно, уголок к уголку. #id:whitewash_mother.0380
Сенька в обед к сестре бегал, всем растрепал: ты теперь ведёшь на них книгу. Всё, что делают. #id:whitewash_mother.0390 #by:darya
Не пиши про них худого, Алёша. #id:whitewash_mother.0400 #by:darya
Он не отвечает. Худого в книге пока нет. Там вообще пока ничего нет. #id:whitewash_mother.0410
-> END

=== whitewash_agafya
Агафья Лукина живёт с матерью на одной площадке. Она ждала его на лестнице. #id:whitewash_agafya.0010
Ты Дарьин. Тот, что его сторожит. #id:whitewash_agafya.0020 #by:agafya
Зайди. На минутку, я не задержу. #id:whitewash_agafya.0030 #by:agafya
Комната у неё такая маленькая, что кровать служит и столом. Над кроватью три фотографии в одной рамке. Трое парней, один за другим, в одном и том же мундире из фотографического ателье. #id:whitewash_agafya.0040
Расскажи, какой он теперь. Растолстел? Спит по ночам? #id:whitewash_agafya.0050 #by:agafya
* [Сказать правду. #id:whitewash_agafya.0060]
    Худой. Дрова пилит. Говорит «спасибо», когда ему открываешь дверь. #id:whitewash_agafya.0070 #by:alexei_gorin
    Спасибо. Он говорит спасибо. #id:whitewash_agafya.0080 #by:agafya
* [Сказать, что об этом нельзя рассказывать. #id:whitewash_agafya.0090]
    Мне не положено рассказывать. #id:whitewash_agafya.0100 #by:alexei_gorin
    Не положено. Ну конечно. #id:whitewash_agafya.0110 #by:agafya
- Она поднимает глаза на рамку. #id:whitewash_agafya.0120
Михаил. Под Танненбергом, в первое лето. Иван — в Карпатах. Григорий — не знаю где. В письме только и было, что пал смертью храбрых. #id:whitewash_agafya.0130 #by:agafya
~ set_flag("heard_sons")
Ты ж книгу пишешь. Запиши, что он их послал. #id:whitewash_agafya.0220 #by:agafya
* [Спросить, винит ли она только его. #id:whitewash_agafya.0150]
    Только его? #id:whitewash_agafya.0160 #by:alexei_gorin
    А кого ещё? Немцев? У немцев тоже матери есть. #id:whitewash_agafya.0170 #by:agafya
* [Сказать, что журнал только о доме. #id:whitewash_agafya.0230]
    Книга про дом. Кто пришёл, кто ушёл. Про это в ней места нет. #id:whitewash_agafya.0240 #by:alexei_gorin
    Нет места. Троим — и нет места. #id:whitewash_agafya.0250 #by:agafya
* [Промолчать. #id:whitewash_agafya.0210]
    Она ждёт. Потом сама поправляет рамку, хотя та висит ровно. #id:whitewash_agafya.0260
- А Дарья твоя за него молится. Стенка тонкая, я слышу. #id:whitewash_agafya.0270 #by:agafya
Он муж ей убил, а она за него молится. Чудно, правда? #id:whitewash_agafya.0280 #by:agafya
-> END

=== whitewash_letter
После ужина Сенька подсаживается к нему с мятым листком и огрызком карандаша. #id:whitewash_letter.0010
Писарь. Раз ты теперь писарь — напиши мне письмо. Клаве, на Сысерть. #id:whitewash_letter.0020 #by:senka
Пиши: «Здравствуй, Клавдия Петровна». С уважением чтоб. #id:whitewash_letter.0030 #by:senka
Пиши, что я теперь царя стерегу. Лично. Что он мне руку подал. #id:whitewash_letter.0040 #by:senka
* [Написать, как он сказал. #id:whitewash_letter.0050]
    Алексей пишет про руку. Сенька заглядывает через плечо и важно кивает. Прочесть он не может. #id:whitewash_letter.0060
* [Написать, как было. #id:whitewash_letter.0070]
    Алексей пишет: «Стою в карауле. Кормят. Жалованье обещают в пятницу». Сенька заглядывает через плечо и важно кивает. Прочесть он не может. #id:whitewash_letter.0080
* [Отказаться. #id:whitewash_letter.0090]
    ~ add_trust("Barracks", -1)
    Некогда мне. #id:whitewash_letter.0100 #by:alexei_gorin
    Ну и чёрт с тобой. Попрошу Матвея, он хоть крестик поставит. #id:whitewash_letter.0110 #by:senka
    -> END
- Сенька складывает листок вчетверо и прячет за пазуху. #id:whitewash_letter.0120
Ты это... никому. Что я сам не могу. Ладно? #id:whitewash_letter.0130 #by:senka
-> END

=== whitewash_workers
У печки в углу караульной трое с Сысертского завода сушат портянки. Старший, Фёдор, рассказывает, остальные слушают. #id:whitewash_workers.0010
Мой брат на Лене был, на приисках. В двенадцатом году, в апреле. #id:whitewash_workers.0020 #by:fyodor
Рабочие встали из-за гнилого мяса в лавке. Пошли толпой просить, чтоб выборных отпустили. А навстречу солдаты. И залп, прямо по толпе. #id:whitewash_workers.0030 #by:fyodor
~ set_flag("heard_lena")
Двести семьдесят человек на снегу. Брат живой ушёл: упал и лежал, будто мёртвый, пока не стемнело. #id:whitewash_workers.0040 #by:fyodor
* [Спросить, кто велел стрелять. #id:whitewash_workers.0050]
    А кто велел стрелять? #id:whitewash_workers.0060 #by:alexei_gorin
    Жандармский ротмистр. А ротмистра кто туда поставил? А того кто? Вот и докапывайся. #id:whitewash_workers.0070 #by:fyodor
* [Спросить, что с братом теперь. #id:whitewash_workers.0080]
    А брат теперь как? #id:whitewash_workers.0090 #by:alexei_gorin
    На Сысерти, в литейке. Когда гроза — под стол лезет. Взрослый мужик. #id:whitewash_workers.0100 #by:fyodor
* [Промолчать. #id:whitewash_workers.0110]
    Фёдор переворачивает портянку на другую сторону. Пар от неё идёт, как от живой. #id:whitewash_workers.0120
- Царь потом комиссию прислал. Комиссия приехала, посмотрела и уехала. #id:whitewash_workers.0130 #by:fyodor
Потому я здесь и стою. Не за паёк. #id:whitewash_workers.0140 #by:fyodor
-> END
