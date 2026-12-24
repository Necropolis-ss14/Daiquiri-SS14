suicide-verb-name = Суицид
suicide-verb-message = Используйте оружие, чтобы покончить с собой.

# All the below localisation strings have access to the following variables
# attacker (the person committing the execution)
# victim (the person being executed)
# weapon (the weapon used for the execution)

execution-popup-gun-initial-internal = Вы наставляете дуло {THE($weapon)} на голову {THE($victim)}.
execution-popup-gun-initial-external  = { CAPITALIZE(THE($attacker)) } наставляет дуло {POSS-ADJ($attacker)} {$weapon} на голову {THE($victim)}.
execution-popup-gun-complete-internal = Вы стреляете {THE($victim)} в голову!
execution-popup-gun-complete-external = { CAPITALIZE(THE($attacker)) } стреляет {THE($victim)} в голову!

execution-popup-gun-clumsy-internal = Вы промахиваетесь мимо головы {THE($victim)} и вместо этого стреляете себе в ногу!
execution-popup-gun-clumsy-external = { CAPITALIZE(THE($attacker)) } промахивается мимо {THE($victim)} и стреляет себе в ногу!

execution-popup-gun-empty = { CAPITALIZE(THE($weapon)) } щёлкает.

execution-popup-self-gun-initial-internal = Вы засовываете дуло {THE($weapon)} себе в рот.
execution-popup-self-gun-initial-external = { CAPITALIZE(THE($attacker)) } засовывает дуло {POSS-ADJ($attacker)} {$weapon} себе в рот.
execution-popup-self-gun-complete-internal = Вы стреляете себе в голову!
execution-popup-self-gun-complete-external = { CAPITALIZE(THE($attacker)) } стреляет себе в голову!
