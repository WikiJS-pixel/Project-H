// Values returned by trust()
CONST COLD = 0
CONST NEUTRAL = 1
CONST WARM = 2

EXTERNAL flag(id)
EXTERNAL seen(id)
EXTERNAL trust(group)
EXTERNAL decision(id)
EXTERNAL question()
EXTERNAL names(person)
EXTERNAL wrote(id)
EXTERNAL charge(id)
EXTERNAL set_flag(id)
EXTERNAL add_trust(group, delta)
EXTERNAL observe(id)
EXTERNAL decide(id, option)

// Fallbacks, so that a writer can play any scene in Inky.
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
=== function charge(id)
~ return "Weak"
=== function set_flag(id)
~ return
=== function add_trust(group, delta)
~ return
=== function observe(id)
~ return
=== function decide(id, option)
~ return
