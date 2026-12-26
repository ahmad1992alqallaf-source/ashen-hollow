import sys; sys.path.insert(0, '/home/claude/work/edit')
M = 'Marcellus'; S = 'Manrope'
segs = [
    ('card', [("NOT EVERY LEGEND IS WRITTEN IN BLOOD", 34, 560, S, 0.3)], 3.4),
    ('clip', 'dawn', 0.2, 5.6, None, None),
    ('clip', 'crowd', 0.3, 5.2, "THE ARTISAN'S PATH", "CRAFT  ·  GATHER  ·  TRADE"),
    ('clip', 'mine', 0.5, 4.3, "GATHER", "MINING  ·  WOODCUTTING  ·  HERBS  ·  FISHING"),
    ('clip', 'chop', 0.4, 3.8, None, None),
    ('clip', 'herbs', 0.4, 3.8, None, None),
    ('clip', 'fish', 0.6, 5.0, None, None),
    ('card', [("SHAPE THE WORLD", 66, 540, M, 0.2), ("WITH YOUR OWN HANDS", 66, 630, M, 0.6)], 3.0),
    ('clip', 'forge', 0.5, 4.5, "FORGE LEGENDARY GEAR", None),
    ('clip', 'furnace', 0.4, 3.8, None, None),
    ('clip', 'kitchen', 0.4, 3.8, "COOK  ·  BREW  ·  WEAVE", None),
    ('clip', 'alchemy', 0.4, 3.6, None, None),
    ('clip', 'loom', 0.4, 3.6, None, None),
    ('clip', 'jewel', 0.4, 3.6, None, None),
    ('clip', 'market', 0.4, 4.6, "TRADE WITH THE WORLD", "MARKETS AND THE AUCTION HOUSE"),
    ('clip', 'homestead', 0.4, 4.6, "BUILD YOUR HOMESTEAD", None),
    ('clip', 'ride', 0.3, 4.0, None, None),
    ('clip', 'hero', 0.3, 4.3, None, None),
    ('card', [("ASHEN HOLLOW", 130, 540, M, 0.3), ("COMING SOON", 30, 625, S, 1.2)], 5.5),
]
if __name__ == '__main__':
    from assemble import build
    build(segs, '/home/claude/work/music/artisan.wav', title='Artisan')
