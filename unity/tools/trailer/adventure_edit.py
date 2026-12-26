import sys; sys.path.insert(0, '/home/claude/work/edit')
M = 'Marcellus'; S = 'Manrope'
segs = [
    ('card', [("FROM THE ASHES OF AN OLD WORLD", 34, 560, S, 0.3)], 3.4),
    ('clip', 'dawn', 0.2, 5.8, None, None),
    ('clip', 'crowd', 0.3, 5.0, "A LIVING WORLD", "HEROES FROM EVERY CORNER OF THE HOLLOW"),
    ('clip', 'road', 0.2, 3.4, None, None),
    ('clip', 'wolves', 0.1, 2.4, None, None),
    ('clip', 'ride', 0.3, 4.0, "RIDE THE WILDS", None),
    ('clip', 'vale', 0.3, 3.8, None, None),
    ('card', [("BUT DARKNESS STIRS", 64, 570, M, 0.2)], 2.8),
    ('clip', 'frost_fight', 0.4, 3.8, None, None),
    ('clip', 'lava', 0.3, 3.6, "LANDS OF FIRE AND ICE", None),
    ('clip', 'ember_fight', 0.4, 4.2, "EIGHT CLASSES", "WARRIOR  ·  MAGE  ·  PRIEST  ·  ROGUE  ·  RANGER  ·  DRUID  ·  SHAMAN  ·  WARDEN"),
    ('clip', 'fossil_fight', 0.4, 3.6, None, None),
    ('clip', 'boss_molten', 1.0, 5.2, "LEGENDARY BOSSES", "GATHER YOUR PARTY", 0.85),
    ('clip', 'boss_frost', 0.8, 4.2, None, None),
    ('clip', 'boss_tomb', 0.8, 4.2, None, None),
    ('clip', 'abyss', 0.3, 4.4, "THE ABYSSAL REALM", None),
    ('card', [("ONLY THE BOLD", 72, 540, M, 0.2), ("REACH THE THRONE", 72, 640, M, 0.7)], 3.0),
    ('clip', 'throne', 0.6, 7.0, None, None, 0.85),
    # climax montage
    ('clip', 'boss_molten', 3.2, 1.7, None, None),
    ('clip', 'ember_fight', 2.2, 1.5, None, None),
    ('clip', 'boss_tomb', 2.6, 1.7, None, None),
    ('clip', 'fossil_fight', 2.4, 1.5, None, None),
    ('clip', 'boss_frost', 2.6, 1.7, None, None),
    ('clip', 'throne', 4.0, 2.2, None, None),
    ('clip', 'hero', 0.3, 4.3, None, None),
    ('card', [("ASHEN HOLLOW", 130, 540, M, 0.3), ("COMING SOON", 30, 625, S, 1.2)], 5.5),
]
if __name__ == '__main__':
    from assemble import build
    build(segs, '/home/claude/work/music/adventure.wav', title='Adventure')
