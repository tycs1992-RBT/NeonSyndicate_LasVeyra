"""The kinds of recordings the effects are built from. One row of SOURCES: what must be in the title, the tags or the description of
a recording (every group needs one hit, words are beginnings of words), what makes it better, what rules it out, and how many we
want. LAYERS says which kind a wished layer of names.tsv is made from (the first row that fits counts). Read by sound_pick.py and
sound_mix.py, no engine and no network."""
import re

STEP = 'footstep|foot step|footfall|walking|walk |steps|boots'
SOURCES = {
    # feet
    'step_stone': ([STEP, 'stone|concrete|pavement|street|cobble|asphalt|sidewalk'], 'boot|heel|hard|single', 'snow|gravel|sand|grass|wood|metal|leaves|water|stairs', 6),
    'step_metal': ([STEP, 'metal|grate|iron|steel'], 'boot|stairs|grid', 'snow|gravel|grass|wood', 4),
    'step_wood': ([STEP, 'wood|floorboard|parquet'], 'boot|heel|floor', 'snow|gravel|grass|metal', 5),
    'step_water': ([STEP, 'puddle|water|wet|mud'], 'splash|boot', 'snow|sand', 4),
    'step_snow': ([STEP, 'snow'], 'boot|deep|crunch', 'gravel|wood', 5),
    'step_sand': ([STEP, 'sand|beach'], 'dry|soft', 'snow|wood|water', 4),
    'step_grass': ([STEP, 'grass|leaves|forest|field|undergrowth'], 'dry|boot', 'snow|wood floor|concrete', 5),
    'step_gravel': ([STEP, 'gravel|pebble|stones|dirt'], 'boot|crunch', 'snow|wood', 5),
    'step_tiles': ([STEP, 'tile|indoor|hall|corridor|marble|floor|lino'], 'heel|shoe|clean', 'snow|gravel|grass|wood|metal|water', 4),
    'claws': (['claw|paw|dog walking|nails'], 'floor|stone|scratch', 'music', 2),
    # cloth, leather, paper, small things in a hand
    'cloth': (['cloth|fabric|clothing|jacket|shirt|coat|textile'], 'rustl|movement|foley|mov', 'zip|rip|tear|scissor|washing', 6),
    'cloth_tear': (['rip|tear|torn', 'cloth|fabric|shirt|paper|textile'], 'cloth|fabric|long', 'zip', 2),
    'cloth_flap': (['flag|flap|sail|cape|sheet|tarp'], 'wind|cloth|fabric', 'bird|wing|roulette', 3),
    'leather': (['leather|belt|buckle|holster|strap'], 'creak|squeez|glove|jacket', 'whip', 3),
    'paper': (['paper|page|book|card'], 'turn|flip|rustl', 'tear|rip|printer|shred', 3),
    'coins': (['coin|coins|money|change'], 'drop|hand|bag|jingl', 'machine|register|slot', 3),
    'keys': (['keys|keychain|rattl|jingl'], 'metal|small', 'keyboard|piano|music|snake', 2),
    # blows
    'punch': (['punch|hit|kick|smack', 'body|punch|bag|face|meat|flesh|boxing|fight'], 'heavy|impact|foley', 'drum|bass|kick drum|snare|synth', 8),
    'slap': (['slap|smack|clap'], 'hand|skin|single|one', 'applause|crowd|audience|bass|snare', 4),
    'thump': (['thump|thud|body fall|drop'], 'heavy|low|dull|impact|floor|ground', 'heart|drum|bass|water', 8),
    'wet': (['squelch|splat|squish|slime|gore|wet|goo'], 'meat|flesh|hit|mud', 'rain|street|car|road', 4),
    'crunch': (['crunch|bite|bone|celery|chew|carrot'], 'break|snap|crack', 'snow|gravel|footstep|leaves', 4),
    'gulp': (['gulp|swallow|drink'], 'throat|water', 'machine', 2),
    # air
    'whoosh': (['whoosh|swoosh|swish|swing'], 'fast|air|stick|sword|rope|short|staff', 'music|creak|door|playground|train|car', 14),
    'wings': (['wing|wings|flap|flutter'], 'bird|pigeon|bat|large', 'flag|roulette|card', 3),
    'wind': (['wind|gust|breeze|storm wind'], 'howl|strong|desert|mountain|tree', 'chime|instrument|window|music|wind up|rewind', 7),
    'hiss': (['hiss|steam|air release|compressed|pressure|spray|valve'], 'pneumatic|short|burst', 'tape|cat|snake|vinyl|noise floor', 5),
    'bottle': (['bottle|jug|flute', 'blow|wind|over'], 'low|soft', 'break|smash|open', 2),
    'cork': (['cork|pop', 'bottle|wine|champagne|cork'], 'open', 'corn|music', 1),
    'breath': (['breath|inhal|exhal|sigh|gasp'], 'deep|in|out|man|male', 'music|synth|sleep|snor', 6),
    'heart': (['heartbeat|heart beat'], 'real|stethoscope', 'synth|music', 1),
    # deep
    'boom': (['boom|cannon|artillery|blast'], 'deep|low|distant|big|impact', 'bass drum|808|synth|music|box', 6),
    'explosion': (['explosion|explo|dynamite|detonat|firework|firecracker'], 'big|large|single|debris', 'music|8bit|retro', 6),
    'rumble': (['rumble|rumbl|earthquake|quake|low drone'], 'low|deep|ground', 'music|stomach|synth', 4),
    'drum': (['timpani|tom |taiko|bass drum|floor tom|frame drum|bodhran|djembe'], 'low|deep|single|one shot', 'loop|beat|groove|808|hat', 4),
    'thunder': (['thunder|lightning'], 'close|crack|clap|rolling|loud', 'music', 7),
    # glass and ice
    'glass_break': (['glass|window|bottle|mirror', 'break|broke|smash|shatter|crash'], 'big|large|window|pane', 'ice', 12),
    'glass_bits': (['glass|shard', 'debris|pieces|shard|falling|sweep|scatter|broken|bits'], 'small|floor', 'full', 6),
    'glass_clink': (['glass|crystal|bottle|cup', 'clink|tink|tap|ting|ding|hit|cheers|clank'], 'single|small|wine', 'break|smash|shatter|water', 8),
    'glass_bowl': (['singing bowl|wine glass|glass harp|glass rim|crystal glass|tibetan bowl|glass bowl'], 'rub|ring|long|soft', 'break|pour|smash', 5),
    'glass_chime': (['wind chime|chimes|glass chime|shell chime'], 'glass|soft|small', 'clock|door bell', 2),
    'ice': (['ice', 'crack|break|crush|smash|scrap|frozen'], 'lake|thick', 'cream|cube|drink|glass|nice', 6),
    # fire and electricity
    'fire': (['fire|campfire|fireplace|bonfire'], 'crackl|wood|burn|close', 'work|gun|alarm|truck|engine|cracker|machine|cease', 6),
    'flame': (['flame|torch|ignit|fireball|flamethrower|burner|gas stove|lighter|match'], 'burst|whoosh|start|light', 'flash|laptop|football', 6),
    'electric': (['electric|electricity|spark|tesla|arc |zap|short circuit|high voltage|taser'], 'crackl|buzz|discharg', 'guitar|piano|toothbrush|shaver|car|train|bass|drill|razor', 8),
    # water
    'drop': (['drip|drop', 'water|sink|cave|tap|drip'], 'single|cave|echo', 'bass|beat|object', 5),
    'stream': (['stream|gurgl|drain|trickl|brook|creek|flowing|gutter|pipe'], 'water|small', 'video|music|smoking', 5),
    'splash': (['splash|plop|dive', 'water|stone|splash|pool|lake'], 'deep|big|stone|rock', 'cymbal|car', 5),
    'rain': (['rain|raining|rainfall'], 'street|roof|heavy|steady|stone', 'train|thunder|forest|music|stick', 4),
    'wave': (['wave|waves|surf|ocean|sea'], 'shore|beach|big|crash', 'synth|sine|square|sound wave|radio', 1),
    'bubble': (['bubbl|boil|lava|mud'], 'thick|deep|slow', 'gum|wrap|music', 3),
    # stone, sand, earth
    'rock': (['rock|stone|boulder|brick|concrete', 'fall|drop|hit|impact|throw|crash|break|smash|slam'], 'heavy|big|large', 'music|band|guitar|rock and|water|footstep|glass', 10),
    'rubble': (['rubble|debris|crumbl|collaps|avalanche|rockslide|landslide|gravel|pebble|stones'], 'fall|slide|pour|dump', 'footstep|walk|car|tyre|glass|music', 7),
    'stone_grind': (['stone|concrete|brick|rock|millstone|sarcophag', 'grind|drag|scrap|slid|rub|mov'], 'heavy|slow', 'music|guitar|skate', 5),
    'earth': (['shovel|dirt|soil|digging|dig|earth'], 'throw|scoop|sand', 'quake|music|worm', 4),
    'sand': (['sand|salt|sugar|rice'], 'pour|fall|spill|slid', 'footstep|walk|beach|paper|wave', 3),
    'clay': (['ceramic|pot|clay|vase|plate|porcelain|tile|flowerpot', 'break|broke|smash|shatter|crash'], 'single|floor', 'hot', 3),
    # metal
    'metal_ring': (['metal|steel|iron|pipe|rod|triangle', 'ring|ping|ting|hit|strike|struck|resona'], 'long|single|clean', 'train|door|music|heavy metal|phone', 8),
    'metal_heavy': (['metal|steel|iron|anvil|dumpster|container', 'clank|clang|slam|impact|crash|bang|drop'], 'heavy|big|large|industrial', 'music|train|band', 6),
    'metal_scrape': (['metal|sword|knife|blade|steel', 'scrap|slid|draw|sharpen|unsheath|drag|grind'], 'short|sword', 'music|train|skate', 5),
    'metal_creak': (['creak|squeak|bend|stress|groan', 'metal|iron|gate|steel|hinge|rust'], 'slow|bend', 'music|toy|wood', 3),
    'metal_tick': (['tick|click|tink|cooling', 'metal|radiator|engine|oven|can'], 'small|cool', 'clock|music|camera', 3),
    'sword': (['sword|blade|sabre|knives|katana'], 'clash|hit|fight|clang|impact', 'music|draw', 5),
    'chain': (['chain|chains'], 'rattl|metal|drag|drop|heavy', 'saw|store|bike|music|key', 3),
    'anvil': (['anvil|hammer|blacksmith'], 'metal|forge|single', 'piano|drill|wood', 3),
    'foil': (['sheet metal|metal sheet|metal plate|tin|can ', 'bend|dent|hit|shake|crush'], 'large|thunder', 'open|soda|beer', 2),
    # wood
    'wood_creak': (['creak|squeak', 'wood|door|floor|chair|board|stairs'], 'slow|old|soft', 'metal|toy|gate|music', 6),
    'wood_break': (['wood|branch|stick|plank|twig|board|tree|crate', 'break|broke|crack|snap|smash|split'], 'big|thick', 'music|fire', 6),
    'wood_knock': (['wood|wooden|table|box|plank', 'knock|tap|hit|thud|block|bang|stick'], 'single|dull|low', 'break|music|door knock', 6),
    # doors and small machines
    'door_wood': (['door', 'open|clos|slam|shut'], 'wood|heavy|old|big', 'car|fridge|metal|bell|train|elevator|microwave|garage', 5),
    'door_iron': (['door|gate|hatch|vault|portcullis', 'metal|iron|steel|prison|jail|dungeon'], 'heavy|slam|slid', 'car|train|elevator', 4),
    'lock': (['lock|latch|bolt|padlock|deadbolt'], 'metal|door|click|open|turn', 'clock|block|car|music|lightning', 5),
    'chest': (['chest|trunk|box|crate|suitcase', 'open|clos|lid|creak'], 'wood|old', 'music|hair|car|punch|cardboard', 2),
    'switch': (['switch|click|button|lever|toggle'], 'single|small|mechanic|light', 'mouse|camera|music|whip', 5),
    'gears': (['gear|ratchet|winch|crank|clockwork|mechanism|mechanical|pulley'], 'slow|wood|old', 'music|camera|car|bag', 4),
    'clock': (['clock|ticking'], 'slow|old|tick', 'alarm|music|digital|oclock', 1),
    'machine': (['machine|motor|fan|ventilat|generator|turbine|factory|air condition|hum '], 'loop|steady|low|room', 'gun|washing|coffee|sewing|slot|drum|music|pinball', 6),
    'engine': (['engine|motorcycle|motorbike|truck|idle|idling'], 'idle|steady|diesel|low', 'search|train|plane|start|toy|fire', 5),
    'crash': (['car crash|crash|collision|wreck'], 'car|metal|big', 'cymbal|glass only|plane|music|wave', 2),
    'skid': (['skid|screech|tire|tyre', 'car|tire|tyre|brake|skid'], 'long|stop', 'flat|pump', 1),
    'carhorn': (['car horn|horn|honk', 'car|truck|old|vehicle'], 'short|single|old', 'french|music|goose|alarm|train', 2),
    'siren': (['siren|air raid|hand crank'], 'old|slow|crank', 'police|ambulance|synth|music|phone', 1),
    'cart': (['cart|carriage|wagon|horse', 'wheel|wood|carriage|cart|hoov|hooves|wagon'], 'pass|street|stone', 'shopping|golf|mario', 2),
    # guns and bows
    'gun': (['gunshot|gun shot|gun |pistol|revolver|rifle|shotgun|firearm|musket'], 'single|shot|outdoor|fire', 'reload|cock|load|toy|nail|laser|glue|machine gun|empty|spray|staple|airsoft', 9),
    'gun_auto': (['machine gun|automatic|submachine|ak47|burst|m16|assault rifle'], 'fire|shot|gun', 'toy|laser|reload|door|car', 2),
    'gun_parts': (['reload|cock|bolt|magazine|slide|chamber|dry fire|trigger|pump action|safety', 'gun|rifle|pistol|shotgun|weapon|revolver|airsoft'], 'metal|click', 'shoot|laser|music', 7),
    'ricochet': (['ricochet|bullet|whizz'], 'hit|metal|impact|by', 'laser|train', 2),
    'bow': (['bow|arrow|crossbow|archery'], 'shoot|release|hit|string', 'violin|cello|wow|bowl|rainbow|elbow|music|bowed', 4),
    # beasts
    'growl': (['growl|snarl|grunt|grumbl'], 'dog|lion|tiger|bear|low|animal|monster|beast', 'stomach|engine|music|synth|bass', 9),
    'roar': (['roar|bellow|bear|lion|tiger|elephant|walrus|seal|cow'], 'roar|loud|animal|growl', 'crowd|engine|fire|bearing|motor|music|forbear', 5),
    'yelp': (['yelp|whimper|whine|puppy|dog'], 'small|puppy|sad|short', 'hot|walk|music|collar', 3),
    'purr': (['purr'], 'cat|loop|close', 'engine', 2),
    'screech': (['screech|hawk|eagle|crow|raven|gull|parrot|scream', 'bird|hawk|eagle|crow|raven|gull|parrot|animal|bat|monkey'], 'loud|single', 'brake|tire|song|music|woman|man', 5),
    'chirp': (['chirp|squeak|squeal|chatter|guinea|mouse|rat |hamster|chick'], 'small|animal|single|short', 'door|toy|shoe|bed|click|computer|chicken|kitchen|cricket', 5),
    'howl': (['howl|wolf|wolves|loon|whale'], 'long|single|call', 'wind|music|synth', 2),
    'snort': (['snort|horse|pig|boar|sniff'], 'breath|eat|close', 'hoov|gallop|cart|music', 3),
    'insect': (['cricket|insect|cicada|beetle|bug|fly '], 'night|loop|click|wing', 'music|game|ball|computer', 3),
    'spit': (['spit|spray|squirt'], 'short|mouth', 'fire|music|paint', 1),
    # bells, horns, strings: single notes
    'bell_small': (['bell|glockenspiel|handbell|hand bell|bicycle bell|celesta|triangle|finger cymbal'], 'small|single|hand|struck|note|soft', 'church|door|school|alarm|cow|phone|jingle|sleigh|clock', 7),
    'bell_big': (['church bell|bell|gong', 'church|big|large|bronze|temple|tower|gong|low'], 'single|one|stroke|deep', 'door|bicycle|hand|small|cow|jingle|school|phone', 5),
    'cymbal': (['cymbal|gong|tam tam|tamtam'], 'roll|swell|soft|mallet|bowed', 'hi hat|hihat|loop|beat|groove|crash rock', 3),
    'horn': (['horn|tuba|trombone|didgeridoo|conch|shofar|ship horn|foghorn|bugle'], 'low|long|note|single|deep', 'car|bike|train|party|melody|song|jazz', 5),
    'strings': (['cello|viola|violin|double bass|contrabass|strings|harp'], 'note|single|long|low|sustain', 'pizz|melody|song|guitar|loop|tuning|orchestra tuning', 5),
    'whistle': (['whistl', 'finger|human|mouth|man|short'], 'loud|one', 'train|kettle|police|referee|song|melody|bird', 1),
    # places
    'crowd': (['tavern|pub|restaurant|crowd|market|people talking|murmur|chatter|cafe|bar '], 'distant|quiet|indoor|cup', 'music|protest|football|chant|laugh|tv', 4),
    'cheer': (['cheer|applause|crowd'], 'far|outdoor|stadium', 'music|laugh|small', 1),
    'room': (['room tone|roomtone|ambience|ambient|atmosphere|cave|hall|cathedral|basement|tunnel'], 'quiet|empty|large|indoor|low|echo', 'music|synth|drone|pad|people|talk|voice|car|traffic|bird', 6),
}

LAYERS = [
    (r'town square', 'crowd'), (r'(hall|cathedral|storehouse|library|quiet|workshop|office) .*loop|^quiet (room|stone room)|cave air|cave echo', 'room'),
    (r'pieces rain down', 'rubble'), (r'rocket launch', 'explosion'), (r'whoosh falling', 'whoosh'), (r'clockwork', 'clock'), (r'hammer', 'anvil'), (r'explosion', 'explosion'),
    (r'footstep in deep snow|footstep in snow', 'step_snow'), (r'footstep.*sand', 'step_sand'), (r'footstep.*grass', 'step_grass'), (r'footstep.*gravel', 'step_gravel'),
    (r'footstep.*puddle', 'step_water'), (r'footstep.*metal|heavy metal footstep', 'step_metal'), (r'footstep.*wood', 'step_wood'), (r'footstep.*tiles', 'step_tiles'),
    (r'footstep.*broken glass', 'glass_bits'), (r'footstep|running step|two feet land|shoe |^boot$|heavy stomp|stone stomp|animal runs', 'step_stone'), (r'claws', 'claws'), (r'paw step', 'claws'),
    (r'heartbeat', 'heart'), (r'one swallow|gulp|liquid sucked', 'gulp'), (r'cork', 'cork'), (r'whistle with fingers', 'whistle'), (r'over (a bottle|glass bottles)', 'bottle'),
    (r'gun taken|holster|leather|pouch|belt|buckle', 'leather'), (r'^gunshot echo|sniper|rifle shot|pistol shot|revolver shot|shotgun shot|gun shot', 'gun'),
    (r'machine gun|assault rifle|submachine', 'gun_auto'), (r'rifle|shotgun|empty gun|grenade pin|safety', 'gun_parts'), (r'ricochet|bullet', 'ricochet'), (r'crossbow|arrow', 'bow'),
    (r'motorbike|engine|truck engine', 'engine'), (r'car crash', 'crash'), (r'tires', 'skid'), (r'car horn|truck horn', 'carhorn'), (r'siren', 'siren'), (r'carriage|carts', 'cart'),
    (r'turbine|electric motor|big fan|machine room|factory|furnace throb', 'machine'), (r'tavern|people talk|crowd murmur', 'crowd'), (r'people cheer', 'cheer'),
    (r'purr', 'purr'), (r'whimper|yelp', 'yelp'), (r'howl|whale|loon', 'howl'), (r'snort|horse eats|stable', 'snort'), (r'insect|crickets|crab', 'insect'), (r'creature spit', 'spit'),
    (r'\bwings?\b(?! glide)', 'wings'), (r'bird screech|eagle|bat screech|screeching|creatures screech', 'screech'),
    (r'roar in pain|animal roar|lion|dragon roar|low roar|huge roar|creature call|animal call|creature roar', 'roar'),
    (r'chirp|chatter|small creature|far creatures', 'chirp'), (r'growl|snarl|grunt|groan, last|animal soft', 'growl'), (r'jaw|bite|bone', 'crunch'),
    (r'heavy bag|punch|hits body|hand catches|pillow', 'punch'), (r'slap on skin|hand clap|clap', 'slap'), (r'wet|splat|meat', 'wet'),
    (r'glass bowl|wine glass|glass rod|struck crystal|crystal glass', 'glass_bowl'), (r'wind chimes', 'glass_chime'),
    (r'glass pieces|pieces tinkling|glass and metal pieces|glass chip|crystals poured|coins and crystals', 'glass_bits'),
    (r'glass.*(shatter|breaks?\b|cracks?\b|snap)|(shatter|breaks).*glass|window glass|thick glass', 'glass_break'), (r'glass|shimmer', 'glass_clink'),
    (r'\bice\b', 'ice'), (r'clay|pot breaks', 'clay'), (r'coins', 'coins'),
    (r'electric start|electric power up|electric charge up|electric|sparks sizzle|small sparks', 'electric'),
    (r'thunder', 'thunder'), (r'torch|fire (burst|puff|whoosh|hiss)|flame|lighter|gas torch|fuse|furnace blast|fire growing', 'flame'),
    (r'fire|coals|burning|fireplace|lava cave|forge', 'fire'), (r'lava|bubbl', 'bubble'),
    (r'heavy rain|rain on|steady rain|\brain', 'rain'), (r'wave rolls', 'wave'), (r'deep water|falls into water', 'splash'), (r'water drops?|drip|drops', 'drop'), (r'water|gutter|gurgle|swirl down', 'stream'),
    (r'steam|hiss|valve|air release|gas canister', 'hiss'), (r'breath', 'breath'),
    (r'low drum|deep drum|war drum|drum', 'drum'), (r'church bell|bronze bell, slow|low bell|warm low bell', 'bell_big'), (r'bell', 'bell_small'),
    (r'horn', 'horn'), (r'string|harp', 'strings'), (r'swell|low hum|fading tone|long low tail|low tail|hums up|power (dying|down)', 'cymbal'), (r'brass', 'horn'),
    (r'heartwood|wooden chest|chest', 'chest'), (r'iron door|iron gate|portcullis|iron lift', 'door_iron'), (r'wooden door|wooden gate', 'door_wood'), (r'lock|latch|clamp', 'lock'),
    (r'chain', 'chain'), (r'winch|ratchet|mechanism|tripod|metal parts|wheel turns|slow metal turn', 'gears'),
    (r'sword clash|heavy metal clash|sword hits', 'sword'), (r'sword slice|knife|blade scrape|metal scrape|grinding with sparks|scraping up|metal whisper', 'metal_scrape'),
    (r'metal (creak|bend|jam)|plate (bends|dent)|pipe creak', 'metal_creak'), (r'metal (tick|cools)|ticks|tapped, dull|metal click|clicks together', 'metal_tick'),
    (r'metal (ring|hits)|thin metal|metal ring|hand catches metal|armour|rare metal clink|pipe knock|small metal', 'metal_ring'),
    (r'metal|iron|clank', 'metal_heavy'), (r'keys|rattle', 'keys'),
    (r'stone (door|grind|lid)|stones? (grind|scrap)|grinds|stone tearing|stone creak|stone groan|rock groan|stone building|stone and wood', 'stone_grind'),
    (r'crumble|debris|dust|gravel|small stones|small rocks|collapse|rocks (fall|slid)|falling|pieces (fall|rain)|earth and stones|earth falls|fine grit', 'rubble'),
    (r'shovel|earth', 'earth'), (r'\bsand\b', 'sand'), (r'stone|rock', 'rock'),
    (r'wood creak', 'wood_creak'), (r'wood crack|wooden board breaks|planks|thick wood|wood breaks|gate breaks', 'wood_break'), (r'wood|stick', 'wood_knock'),
    (r'cloth tear', 'cloth_tear'), (r'cloth flap|flapping|flag', 'cloth_flap'), (r'cloth', 'cloth'), (r'paper|book|page|card|library|office', 'paper'), (r'leaves|straw', 'step_grass'),
    (r'whip crack', 'slap'), (r'grenade|rocket|cannon', 'explosion'), (r'boom|impact|burst|blast', 'boom'), (r'rumble', 'rumble'),
    (r'whoosh|swing|sweep|flick|throw|suck|implodes|puff|\bair (flow|burst)', 'whoosh'), (r'air loop|cave|hall|room|town square|echo', 'room'),
    (r'wind|gust|tunnel|canyon|air', 'wind'), (r'switch|click|tick|clack', 'switch'), (r'thump|thud|slam|body|hit|knock|animal lies|landing|crack|small thing', 'thump'), (r'energy|power', 'whoosh'), (r'bell|tone', 'bell_small'),
]
LAYERS = [(re.compile(p), s) for p, s in LAYERS]


def source_of(layer):
    """The kind of recording a wished layer is made from."""
    for p, s in LAYERS:
        if p.search(layer): return s
    return None


def layers_of(wish):
    """'heavy punch 1.0 | cloth rustle 0.15' as [('heavy punch', 1.0), ('cloth rustle', 0.15)]."""
    out = []
    for part in wish.split('|'):
        m = re.match(r'^(.*?)\s+([0-9.]+)$', part.strip())
        if m: out.append((m.group(1).strip(), float(m.group(2))))
        elif part.strip(): out.append((part.strip(), 1.0))
    return [l for l in out if not re.match(r'(silence|then)\b', l[0])]
