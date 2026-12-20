// draft: en
=== whitewash_file
~ observe("whitewash.windows")
Lidin puts an empty ledger on the table. #id:whitewash_file.0010
* [Who taught you to write? A priest. #id:whitewash_file.0020]
    ~ decide("teacher", "priest")
* [The circle at the factory. #id:whitewash_file.0030]
    ~ decide("teacher", "factory")
    ~ add_trust("Lidin", 1)
* [My mother. #id:whitewash_file.0040]
    ~ decide("teacher", "mother")
- Three entries an evening. Choose well. #id:whitewash_file.0050 #by:lidin
-> END
=== whitewash_rooms
~ observe("whitewash.maria_asks")
~ observe("whitewash.demidova")
Maria asks your name. #id:whitewash_rooms.0010
-> END
=== whitewash_woodpile
~ observe("whitewash.wood")
~ observe("whitewash.fresh_air")
He saws in silence. #id:whitewash_woodpile.0010
-> END
=== whitewash_mother
~ observe("whitewash.portrait")
The portrait is under her mattress. #id:whitewash_mother.0010
-> END
=== whitewash_agafya
~ observe("whitewash.three_sons")
Three photographs. One frame. #id:whitewash_agafya.0010
-> END
=== whitewash_senka
~ observe("whitewash.senka_sugar")
~ set_flag("met_senka")
Senka offers you a lump of sugar with a monogram on it. #id:whitewash_senka.0010 #play:sugar
-> END
=== whitewash_senka_again
Go on, they won't count it. #id:whitewash_senka_again.0010 #by:senka
-> END
