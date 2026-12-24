// Значения, которые возвращает trust()
CONST COLD = 0
CONST NEUTRAL = 1
CONST WARM = 2

// Значения, которые возвращает suspicion(): как читатели журнала смотрят на самого Алексея
CONST CALM = 0
CONST WATCHED = 1
CONST DANGER = 2

EXTERNAL flag(id)
EXTERNAL seen(id)
EXTERNAL trust(group)
EXTERNAL decision(id)
EXTERNAL question()
EXTERNAL names(person)
EXTERNAL wrote(id)
// О человеке прочитано достаточно, чтобы его тронули. Порог — limit в people.json.
EXTERNAL marked(person)
EXTERNAL suspicion()
// Сколько вечеров Алексей не написал ни строчки.
EXTERNAL empty_pages()
EXTERNAL set_flag(id)
EXTERNAL add_trust(group, delta)
EXTERNAL observe(id)
EXTERNAL decide(id, option)

// Заглушки, чтобы любую сцену можно было проиграть в Inky.
=== function flag(id)
~ return false
=== function seen(id)
~ return false
=== function trust(group)
~ return NEUTRAL
=== function decision(id)
~ return ""
=== function question()
~ return "TheChildren"
=== function names(person)
~ return false
=== function wrote(id)
~ return ""
=== function marked(person)
~ return false
=== function suspicion()
~ return CALM
=== function empty_pages()
~ return 0
=== function set_flag(id)
~ return
=== function add_trust(group, delta)
~ return
=== function observe(id)
~ return
=== function decide(id, option)
~ return
