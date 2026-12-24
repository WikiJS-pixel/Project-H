// draft: ru
// День 9, февраль 1919. Откуда у следователя журнал, зависит от решения file в ночь на 17 июля.

=== interrogation_table
Февраль 1919 года. Белые взяли город в июле, через неделю после того, как в доме стало тихо. С тех пор они арестовывают всех, кто там стоял в карауле. #id:interrogation_table.0010
За Алексеем пришли в январе. По заявлению. #id:interrogation_table.0500
В коридоре тюрьмы пахнет карболкой и тифом. На стене свежее объявление: «О лицах, служивших у большевиков, сообщать дежурному офицеру». Кто не умеет писать, тому пишет писарь. #id:interrogation_table.0510
Ночью за стеной кого-то били, долго и без злости, как рубят дрова. #id:interrogation_table.0520
Следователь — штатский, из окружного суда. Свежий воротничок, усталые глаза, а перед ним на столе — караульный журнал. #id:interrogation_table.0030
{ decision("file"):
- "hidden":
    { flag("mother_taken") and not flag("mother_freed"):
        Это нашли у вас под тюфяком. Журнал Дома особого назначения. #id:interrogation_table.0530 #by:investigator
    - else:
        Это нашли у вашей матери под тюфяком. Журнал Дома особого назначения. Она сказала, что это ваши письма с фронта. Вы ведь на фронте не были. #id:interrogation_table.0540 #by:investigator
    }
- "burned":
    Подлинника нет. Говорят, вы его сожгли. Но ваш комиссар был аккуратный человек: он снимал копии. Это лежало у него в столе. #id:interrogation_table.0440 #by:investigator
- "named":
    Ваш комиссар уезжал в спешке. Это лежало у него в столе. Журнал Дома особого назначения. Подписан полностью: Алексей Павлович Горин. #id:interrogation_table.0450 #by:investigator
    Редкая смелость. Или редкая глупость. #id:interrogation_table.0460 #by:investigator
- else:
    Ваш комиссар уезжал в спешке. Это лежало у него в столе. Журнал Дома особого назначения. Караульные в один голос говорят: писать умели только вы. #id:interrogation_table.0550 #by:investigator
}
Вы знаете, что случилось в том доме в июле. #id:interrogation_table.0050 #by:investigator
Это знает весь город. В ночь на семнадцатое семью и четырёх их людей свели в подвал и расстреляли. Тел так и не нашли. #id:interrogation_table.0060
Позвольте, я прочту вам немного. #id:interrogation_table.0070 #by:investigator #show:reading
Он закрывает книгу, заложив страницу пальцем. #id:interrogation_table.0080
{ decision("file") != "burned":
    { decision("last_log"):
    - "heard":
        А последняя строка — ваша. «В нижнем этаже стреляли». Из всего караула это записали только вы. #id:interrogation_table.0470 #by:investigator
    - "truck":
        Последняя строка: грузовик въехал, грузовик выехал. Вы были точны. Как часовщик. #id:interrogation_table.0480 #by:investigator
    - "quiet":
        А последняя строка — «происшествий нет». В ту самую ночь. #id:interrogation_table.0490 #by:investigator
    }
}
{ decision("letters") == "report":
    И отдельный лист. Рапорт, со слов часового Горина: арестованные одеты, ждут сигнала. #id:interrogation_table.0730 #by:investigator
    Большевики потом напечатали, что был заговор. Это, стало быть, вы. #id:interrogation_table.0740 #by:investigator
}
{ question():
- "TheChildren":
    Журнал поведения арестованных, который вёл аккуратный человек. А дети? Где в нём дети? #id:interrogation_table.0090 #by:investigator
- "OneChild":
    -> one_child ->
- "TheServants":
    По той лестнице спустились одиннадцать человек. Четверо из них не были Романовыми. Ваш журнал должен был касаться каждого. #id:interrogation_table.0100 #by:investigator
- "Everyone":
    Вы написали о каждом из них. Значит, вы их видели. Когда вы поняли, что будет? #id:interrogation_table.0110 #by:investigator
}
* [Перелистать страницы. #id:interrogation_table.0120]
    Алексей сам листает страницы, одну за другой. #id:interrogation_table.0130 #show:pages
* [Промолчать. #id:interrogation_table.0140]
    Следователь долго не нарушает молчания. #id:interrogation_table.0150
* [Сказать, что это не относилось к делу. #id:interrogation_table.0160]
    Это к делу не относилось. #id:interrogation_table.0170 #by:alexei_gorin
    Чьи это слова? Думаю, не ваши. #id:interrogation_table.0180 #by:investigator
- { wrote("children.card_lesson") == "Explain":
    Здесь вы пишете, что девочке было скучно и страшно. Это единственная строка в книге, которой я верю вполне. #id:interrogation_table.0190 #by:investigator
}
{ wrote("children.card_lesson") == "Accuse":
    Он ещё раз, медленно, перечитывает строку о картах. #id:interrogation_table.0200
}
{ names("senka") or names("matvei") or names("varvara") or names("fyodor") or names("avdeev"):
    Нам ваш журнал очень помог. В нём, знаете ли, фамилии. #id:interrogation_table.0820 #by:investigator
- else:
    Фамилий у вас почти нет. Осторожный человек. Мы нашли их другим путём. #id:interrogation_table.0830 #by:investigator
}
{ names("fyodor"):
    Караульный, который пел под окнами про Ленские прииски. По вашей строке его нашли на Сысерти за один день. В тюрьме он заболел тифом. Фёдор, кажется? #id:interrogation_table.0570 #by:investigator
    Алексей понимает не сразу, что тот говорит в прошедшем времени. #id:interrogation_table.0580
}
{ names("matvei") and not flag("matvei_gone"):
    Гвардеец Матвей. Служил государю, потом стерёг его для красных. Военные этого не прощают. Я просил отложить. Не отложили. #id:interrogation_table.0590 #by:investigator
}
{ flag("matvei_gone"):
    Гвардеец Матвей погиб под Нязепетровском. С какой стороны стреляли — не разобрали. #id:interrogation_table.0750 #by:investigator
}
{ flag("senka_shot"):
    А Рябов у вас выходит чуть не герой нашего подполья. Штабс-капитан его и по имени не знал. Ложки покупал. #id:interrogation_table.0610 #by:investigator
}
{ not flag("senka_shot"):
    Рябов Семён показал на вас сам. Его взяли в сентябре. Он назвал всех, кого помнил, и вас первым: «Писарь, он всё знает». #id:interrogation_table.0620 #by:investigator
- else:
    { not flag("agafya_soothed"):
        Заявление на вас подала соседка. Лукина. Она, я вижу, писала не впервые: форму знает. #id:interrogation_table.0630 #by:investigator
    - else:
        Заявление на вас без подписи. Они почти все без подписи. #id:interrogation_table.0640 #by:investigator
    }
}
{ flag("carried_basket") and not flag("nuns_banned"):
    Впрочем, приходила монахиня. Сестра Варвара. Сказала, что вы донесли молоко. Я не вполне понял, что она имела в виду, но она стояла здесь два часа. #id:interrogation_table.0650 #by:investigator
}
{ flag("nuns_banned"):
    Сестра Варвара из монастыря отказалась о вас говорить. Сказала только, что поминает. #id:interrogation_table.0660 #by:investigator
}
{ trust("Town") == WARM:
    За вас просят. Бумага от жителей слободы. Подписей нет, одни крестики, одиннадцать штук. #id:interrogation_table.0840 #by:investigator
    { flag("wrote_petition"):
        Пишут, что вы им самим бумаги писали и денег не брали. #id:interrogation_table.0850 #by:investigator
    - else:
        За что просят, не сказано. Просто просят. #id:interrogation_table.0860 #by:investigator
    }
}
{ trust("Town") == COLD:
    { flag("senka_shot") and not flag("agafya_soothed"):
        Кроме Лукиной, никто на вашей улице не признался, что вас знает. #id:interrogation_table.0870 #by:investigator
    - else:
        Мы спрашивали о вас соседей. Никто вас не знает. Целая улица — и никто. #id:interrogation_table.0880 #by:investigator
    }
}
Буду с вами честен, Горин. Мне нужно написать доклад, и те, кто будет его читать, ждут простой истории. #id:interrogation_table.0780 #by:investigator
Горстка чудовищ, с именами. По возможности не русских. Это люди поймут. #id:interrogation_table.0230 #by:investigator
{ flag("heard_kishinev"):
    «Теперь что бы там ни случилось, скажут — это мы». Лейб говорил это в июле, не поднимая головы. #id:interrogation_table.0670
}
{ flag("named_leib"):
    Адрес портного Алексей однажды уже называл. Тогда за это тоже обещали оставить его в покое. #id:interrogation_table.0680
}
Дайте мне это, и сегодня же пойдёте домой. #id:interrogation_table.0690 #by:investigator
* [Рассказать всё, включая то, что ты записал и что пропустил. #id:interrogation_table.0250 #hold]
    ~ decide("testimony", "truth")
    Он рассказывает до вечера. И про дом, и про галочки на полях, и про то, чего в книге нет. #id:interrogation_table.0790
    { decision("letters") == "warn":
        И про ночь, когда он сказал в окно: не ждите. Этого следователь не записывает. Доказать нельзя. #id:interrogation_table.0800
    }
    { decision("letters") == "silent":
        И про ночь, когда его спросили из окна, а он не ответил. Это следователь записывает. #id:interrogation_table.0810
    }
    Всё. Хорошо. Тогда вы у нас погостите. #id:interrogation_table.0260 #by:investigator
    Он долго пишет и не поднимает глаз. #id:interrogation_table.0270
* [Дать ему чудовищ, которых он хочет. #id:interrogation_table.0280 #hold]
    ~ decide("testimony", "monsters")
    Благодарю. Это совершенно ясно. #id:interrogation_table.0290 #by:investigator
    { flag("named_leib"):
        Портной? Он у красных в списках расстрелянных. Монархист, представьте. Ничего, фамилия подойдёт. #id:interrogation_table.0710 #by:investigator
    - else:
        Он просит Алексея продиктовать по буквам фамилию портного и записывает её заглавными. #id:interrogation_table.0300
    }
* [Сказать, что это было необходимо. #id:interrogation_table.0310 #hold]
    ~ decide("testimony", "justified")
    Необходимо. #id:interrogation_table.0320 #by:investigator
    Он кладёт перо. #id:interrogation_table.0330
    Мне это сегодня уже говорили. Поручик, который ночью работал за стеной. Слово в слово. #id:interrogation_table.0720 #by:investigator
* [Сказать, что ничего не видел. #id:interrogation_table.0350 #hold]
    ~ decide("testimony", "nothing")
    Ничего. Два месяца на посту в том доме, и ничего. #id:interrogation_table.0360 #by:investigator
    Он закрывает журнал, но не убирает с него руки. #id:interrogation_table.0370
- -> END

// Порядок решает автор. Следователь спрашивает о первом ребёнке, которого нет в журнале.
= one_child
{
- not names("maria"):
    Была третья дочь, Мария. О ней здесь ни слова. #id:interrogation_table.0380 #by:investigator
- not names("olga"):
    А старшая, Ольга? Ни строчки. #id:interrogation_table.0390 #by:investigator
- not names("tatiana"):
    Вы не упоминаете Татьяну. Говорят, она вела всё хозяйство. #id:interrogation_table.0400 #by:investigator
- not names("anastasia"):
    Младшая, Анастасия. Вы её ни разу не видели? #id:interrogation_table.0410 #by:investigator
- else:
    У мальчика было ваше имя. Вы ни разу его не записали. #id:interrogation_table.0420 #by:investigator
}
->->
