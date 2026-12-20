// draft: ru
=== children_cards
Анастасия тасует колоду, не глядя на руки. #id:children_cards.0010
Вы играете въ карты, господинъ часовой? #id:children_cards.0020 #by:anastasia
* [Сесть за стол. #id:children_cards.0030]
    ~ add_trust("Family", 1)
    ~ observe("children.card_lesson")
    Одну партию. #id:children_cards.0040 #by:alexei_gorin #go:alexei_gorin@dining_chair #play:cards
* {seen("whitewash.maria_asks")} [Спросить, играет ли Мария. #id:children_cards.0050]
    ~ observe("children.card_lesson")
    Машка? Она поддаётся. Съ ней скучно. #id:children_cards.0060 #by:anastasia
* [Промолчать. #id:children_cards.0070]
    ~ set_flag("refused_cards")
    Вы смотрите мимо неё, на дверь. #id:children_cards.0080
- В коридоре скрипит половица. #id:children_cards.0090 #sfx:floorboard
-> END
