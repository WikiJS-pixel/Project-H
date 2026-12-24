// draft: ru

=== children_cards
Вечером пост Алексея — у дверей столовой. Семья поужинала и разошлась. За столом осталась одна Анастасия, младшая дочь, с колодой карт. #id:children_cards.0010
Она раскладывает пасьянс, не глядя на руки, и проигрывает его уже в третий раз. #id:children_cards.0020
Вы играете в карты, господин часовой? #id:children_cards.0030 #by:anastasia
Не смотрите так. Мне шестнадцать лет, и мне скучно до смерти. #id:children_cards.0040 #by:anastasia
{ flag("told_maria_father"):
    Маша сказала, что у вас умер отец. Я не буду об этом спрашивать. Я хочу только играть. #id:children_cards.0050 #by:anastasia
}
* [Сесть за стол. #id:children_cards.0060]
    ~ add_trust("Family", 1)
    ~ observe("children.card_lesson")
    Одну партию. #id:children_cards.0070 #by:alexei_gorin #go:alexei_gorin@dining_chair
    -> game ->
* {seen("whitewash.maria_asks")} [Спросить, почему она не играет с Марией. #id:children_cards.0100]
    ~ observe("children.card_lesson")
    А с Марией Николаевной вы не играете? #id:children_cards.0110 #by:alexei_gorin
    Машка поддаётся. С ней скучно. Садитесь же. #id:children_cards.0120 #by:anastasia
    Он садится. Она раздаёт карты и объясняет правила, слишком быстро, чтобы их можно было запомнить. #id:children_cards.0130 #go:alexei_gorin@dining_chair
    -> game ->
* [Промолчать. #id:children_cards.0140]
    ~ set_flag("refused_cards")
    Алексей смотрит мимо неё, на дверь. #id:children_cards.0150
    Как хотите. Тогда я сыграю за вас, и вы проиграете. #id:children_cards.0160 #by:anastasia
- В коридоре скрипит половица. Анастасия прячет карты под скатерть, хотя карты ей никто не запрещал. #id:children_cards.0170 #sfx:floorboard #play:end
-> END
= game
Это <t=bezique>безик</t>. Играют двумя колодами, а потом объявляют марьяж, и… Нет, вы уже не слушаете. #id:children_cards.0180 #by:anastasia
Тогда по-простому. Старшая карта берёт младшую той же масти. А черви бьют все остальные масти. Запомнили? #id:children_cards.0190 #by:anastasia
По четыре карты, ходим по очереди. Я первая, а вы бейте. #id:children_cards.0200 #by:anastasia #play:cards.1
Теперь вы. Кладите любую, а бить буду я. #id:children_cards.0210 #by:anastasia #play:cards.2
Папа всегда проигрывает. Он думает о другом. #id:children_cards.0090 #by:anastasia #play:cards.3
Последняя. Кладите. #id:children_cards.0220 #by:anastasia #play:cards.4
Ой. Нет. Я передумала. #id:children_cards.0230 #by:anastasia #play:cards.5
Семёрку она забирает обратно и кладёт вместо неё даму червей. Смотрит ему прямо в глаза и ничуть не прячется. #id:children_cards.0240
* [Сказать, что она жульничает. #id:children_cards.0250]
    Вы жульничаете. #id:children_cards.0260 #by:alexei_gorin
    Конечно. И что вы мне сделаете? Посадите под арест? #id:children_cards.0270 #by:anastasia
* [Сделать вид, что не заметил. #id:children_cards.0280]
    Вы всё видели. И молчите. #id:children_cards.0290 #by:anastasia
    Маша тоже так делает. #id:children_cards.0300 #by:anastasia
- Вы тот, кто всё записывает? Тогда запишите, что я выиграла. #id:children_cards.0095 #by:anastasia
->->
