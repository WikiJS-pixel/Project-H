// draft: en
=== interrogation_table
He turns the pages with one finger. #id:interrogation_table.0010 #show:reading
{ question():
- "TheChildren":
    And the children? What did you write about the children? #id:interrogation_table.0020 #by:investigator
- "OneChild":
    -> one_child ->
- "TheServants":
    Eleven people went down those stairs. You have written about seven. #id:interrogation_table.0030 #by:investigator
- "Everyone":
    So you saw all of them. When did you understand? #id:interrogation_table.0040 #by:investigator
}
* [Turn back through the pages. #id:interrogation_table.0050 #show:pages]
* [Say nothing. #id:interrogation_table.0060]
- He waits. #id:interrogation_table.0070
* [Tell him everything. #id:interrogation_table.0080 #hold]
    ~ decide("testimony", "truth")
* [Give him his monsters. #id:interrogation_table.0090 #hold]
    ~ decide("testimony", "monsters")
* [Say it was necessary. #id:interrogation_table.0100 #hold]
    ~ decide("testimony", "justified")
* [Say you saw nothing. #id:interrogation_table.0110 #hold]
    ~ decide("testimony", "nothing")
- He writes it down. #id:interrogation_table.0120
-> END

// The writer decides the order. The first child who is missing is asked about.
= one_child
{
- not names("maria"):
    There is a third daughter. Maria. I do not find her here. #id:interrogation_table.0130 #by:investigator
- not names("olga"):
    And the eldest? Olga? #id:interrogation_table.0140 #by:investigator
- not names("tatiana"):
    You do not mention Tatiana. #id:interrogation_table.0150 #by:investigator
- not names("anastasia"):
    The youngest girl, Anastasia. Not one line. #id:interrogation_table.0160 #by:investigator
- else:
    The boy had your name. You did not write it. #id:interrogation_table.0170 #by:investigator
}
->->
