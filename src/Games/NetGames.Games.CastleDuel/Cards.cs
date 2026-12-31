namespace NetGames.Games.CastleDuel;

/// <summary>The three resources. Each is made every turn by its own workers.</summary>
public enum Resource
{
    /// <summary>Made by Builders. Spent on building cards (red).</summary>
    Bricks,

    /// <summary>Made by Soldiers. Spent on attack cards (green).</summary>
    Weapons,

    /// <summary>Made by Magi. Spent on magic cards (blue).</summary>
    Crystals
}

/// <summary>Which picture a card shows. Several cards share one, so we only need a small set of icons.</summary>
public enum CardArt
{
    CastleUp, FenceUp, Fortress, Workers, Swap, Quake,
    Arrow, Sword, Catapult, Thief, Dagger, Fire, Horse,
    Conjure, Shatter, Bolt, Dragon, Fairy, Curse, Shield, Heal, Again,
    Rocks, Market, Hand, Golem, Meteor, Hourglass
}

/// <summary>
/// One kind of card. The effect gets "me" (the player who played it) and "enemy".
/// Effects use the helpers in <see cref="Fx"/>, which keep every number within its limits.
/// </summary>
public sealed record CardDef(
    int Id,
    string Name,
    Resource Kind,
    int Cost,
    string Text,
    CardArt Art,
    Action<DuelPlayer, DuelPlayer> Effect,
    bool PlayAgain = false)
{
    /// <summary>How often the card is drawn. Cheap cards turn up more often than big ones.</summary>
    public int Weight => Cost switch
    {
        <= 5 => 4,
        <= 12 => 3,
        <= 20 => 2,
        _ => 1
    };
}

/// <summary>Small building blocks for card effects. Nothing goes below its minimum.</summary>
public static class Fx
{
    public const int MinWorkers = 1;

    /// <summary>Normal damage: it hits the fence first, and only what's left reaches the castle.</summary>
    public static void Attack(DuelPlayer target, int damage)
    {
        var onFence = Math.Min(target.Fence, damage);
        target.Fence -= onFence;
        target.Castle = Math.Max(0, target.Castle - (damage - onFence));
    }

    public static void Castle(DuelPlayer p, int change) => p.Castle = Math.Max(0, p.Castle + change);
    public static void Fence(DuelPlayer p, int change) => p.Fence = Math.Max(0, p.Fence + change);

    public static void Builders(DuelPlayer p, int change) => p.Builders = Math.Max(MinWorkers, p.Builders + change);
    public static void Soldiers(DuelPlayer p, int change) => p.Soldiers = Math.Max(MinWorkers, p.Soldiers + change);
    public static void Magi(DuelPlayer p, int change) => p.Magi = Math.Max(MinWorkers, p.Magi + change);

    public static void Bricks(DuelPlayer p, int change) => p.Bricks = Math.Max(0, p.Bricks + change);
    public static void Weapons(DuelPlayer p, int change) => p.Weapons = Math.Max(0, p.Weapons + change);
    public static void Crystals(DuelPlayer p, int change) => p.Crystals = Math.Max(0, p.Crystals + change);

    public static void AllStocks(DuelPlayer p, int change)
    {
        Bricks(p, change);
        Weapons(p, change);
        Crystals(p, change);
    }

    public static void AllWorkers(DuelPlayer p, int change)
    {
        Builders(p, change);
        Soldiers(p, change);
        Magi(p, change);
    }

    /// <summary>Takes up to <paramref name="amount"/> of one resource from the victim and gives it to the thief.</summary>
    public static void StealStock(DuelPlayer thief, DuelPlayer victim, Resource kind, int amount)
    {
        var taken = Math.Min(amount, victim.Stock(kind));
        victim.Pay(kind, taken);
        thief.Gain(kind, taken);
    }

    /// <summary>Spends every brick you have: castle +1 for each <paramref name="per"/>.</summary>
    public static void BricksToCastle(DuelPlayer me, int per)
    {
        var bricks = me.Bricks;
        me.Bricks = 0;
        Castle(me, bricks / per);
    }

    /// <summary>Spends every weapon you have: attack 1 for each <paramref name="per"/>.</summary>
    public static void WeaponsToAttack(DuelPlayer me, DuelPlayer enemy, int per)
    {
        var weapons = me.Weapons;
        me.Weapons = 0;
        Attack(enemy, weapons / per);
    }

    /// <summary>Spends every crystal you have: enemy castle −1 for each <paramref name="per"/>, ignoring the fence.</summary>
    public static void CrystalsToCastleDamage(DuelPlayer me, DuelPlayer enemy, int per)
    {
        var crystals = me.Crystals;
        me.Crystals = 0;
        Castle(enemy, -(crystals / per));
    }

    /// <summary>Your workers make their resources again, as at the start of a turn.</summary>
    public static void Produce(DuelPlayer me) => me.Produce();

    /// <summary>Takes up to <paramref name="amount"/> of each resource from one player and gives it to another.</summary>
    public static void Steal(DuelPlayer thief, DuelPlayer victim, int amount)
    {
        var bricks = Math.Min(amount, victim.Bricks);
        var weapons = Math.Min(amount, victim.Weapons);
        var crystals = Math.Min(amount, victim.Crystals);
        victim.Bricks -= bricks;
        victim.Weapons -= weapons;
        victim.Crystals -= crystals;
        thief.Bricks += bricks;
        thief.Weapons += weapons;
        thief.Crystals += crystals;
    }
}

/// <summary>
/// Every card in the game: 25 building, 24 attack and 24 magic cards.
/// To add a card, add a line here with a new Id (gaps from removed cards are fine). Nothing else needs to change.
/// </summary>
public static class CardLibrary
{
    private static readonly CardDef[] cards =
    [
        // ----- Building (red, Bricks): castle and fence -----
        new(1, "Cornerstone", Resource.Bricks, 1, "Castle +2", CardArt.CastleUp, (me, _) => Fx.Castle(me, 2)),
        new(2, "Palisade", Resource.Bricks, 1, "Fence +3", CardArt.FenceUp, (me, _) => Fx.Fence(me, 3)),
        new(3, "Mortar", Resource.Bricks, 2, "Castle +1. Play again", CardArt.Again, (me, _) => Fx.Castle(me, 1), PlayAgain: true),
        new(4, "Stone Wall", Resource.Bricks, 3, "Fence +6", CardArt.FenceUp, (me, _) => Fx.Fence(me, 6)),
        new(5, "Reclaim Stone", Resource.Bricks, 3, "Castle +8, your fence −4", CardArt.Swap, (me, _) => { Fx.Castle(me, 8); Fx.Fence(me, -4); }),
        new(6, "Repair Crew", Resource.Bricks, 4, "Castle +3, fence +3", CardArt.CastleUp, (me, _) => { Fx.Castle(me, 3); Fx.Fence(me, 3); }),
        new(7, "Masonry", Resource.Bricks, 5, "Castle +5", CardArt.CastleUp, (me, _) => Fx.Castle(me, 5)),
        new(8, "Earthquake", Resource.Bricks, 6, "Both castles −5", CardArt.Quake, (me, enemy) => { Fx.Castle(me, -5); Fx.Castle(enemy, -5); }),
        new(9, "Moat", Resource.Bricks, 7, "Fence +9", CardArt.FenceUp, (me, _) => Fx.Fence(me, 9)),
        new(10, "Builders' Guild", Resource.Bricks, 8, "Builders +1", CardArt.Workers, (me, _) => Fx.Builders(me, 1)),
        new(11, "Watchtower", Resource.Bricks, 9, "Castle +6, fence +3", CardArt.CastleUp, (me, _) => { Fx.Castle(me, 6); Fx.Fence(me, 3); }),
        new(12, "Battering Ram", Resource.Bricks, 10, "Castle +8, enemy castle −4", CardArt.Fortress, (me, enemy) => { Fx.Castle(me, 8); Fx.Castle(enemy, -4); }),
        new(13, "Undermine", Resource.Bricks, 11, "Enemy fence −12", CardArt.Quake, (_, enemy) => Fx.Fence(enemy, -12)),
        new(14, "Great Wall", Resource.Bricks, 12, "Fence +22", CardArt.FenceUp, (me, _) => Fx.Fence(me, 22)),
        new(16, "Keep", Resource.Bricks, 18, "Castle +20", CardArt.Fortress, (me, _) => Fx.Castle(me, 20)),
        new(17, "Bulwark", Resource.Bricks, 24, "Castle +15, fence +15", CardArt.Fortress, (me, _) => { Fx.Castle(me, 15); Fx.Fence(me, 15); }),
        new(18, "Citadel", Resource.Bricks, 39, "Castle +32", CardArt.Fortress, (me, _) => Fx.Castle(me, 32)),
        new(55, "Grand Rebuild", Resource.Bricks, 0, "Spend all bricks: castle +1 per 2", CardArt.CastleUp, (me, _) => Fx.BricksToCastle(me, 2)),
        new(56, "Tax Collector", Resource.Bricks, 6, "Steal 6 crystals", CardArt.Hand, (me, enemy) => Fx.StealStock(me, enemy, Resource.Crystals, 6)),
        new(57, "Rockslide", Resource.Bricks, 9, "Attack 8", CardArt.Rocks, (_, enemy) => Fx.Attack(enemy, 8)),
        new(58, "Brick Market", Resource.Bricks, 10, "Weapons +6, crystals +6", CardArt.Market, (me, _) => { Fx.Weapons(me, 6); Fx.Crystals(me, 6); }),
        new(59, "Siege Engineers", Resource.Bricks, 13, "Attack 3 per builder", CardArt.Catapult, (me, enemy) => Fx.Attack(enemy, me.Builders * 3)),
        new(60, "Foundations", Resource.Bricks, 14, "Builders +1, castle +6", CardArt.Workers, (me, _) => { Fx.Builders(me, 1); Fx.Castle(me, 6); }),
        new(62, "Fortify", Resource.Bricks, 30, "Castle +15, fence +20", CardArt.Fortress, (me, _) => { Fx.Castle(me, 15); Fx.Fence(me, 20); }),
        new(63, "Cathedral", Resource.Bricks, 48, "Castle +45", CardArt.Fortress, (me, _) => Fx.Castle(me, 45)),

        // ----- Attack (green, Weapons): damage and theft -----
        new(19, "Archer", Resource.Weapons, 1, "Attack 2", CardArt.Arrow, (_, enemy) => Fx.Attack(enemy, 2)),
        new(20, "Ambush", Resource.Weapons, 2, "Attack 2. Play again", CardArt.Again, (_, enemy) => Fx.Attack(enemy, 2), PlayAgain: true),
        new(21, "Spearman", Resource.Weapons, 2, "Attack 3", CardArt.Sword, (_, enemy) => Fx.Attack(enemy, 3)),
        new(22, "Knight", Resource.Weapons, 3, "Attack 4", CardArt.Sword, (_, enemy) => Fx.Attack(enemy, 4)),
        new(23, "Squad", Resource.Weapons, 5, "Attack 6", CardArt.Sword, (_, enemy) => Fx.Attack(enemy, 6)),
        new(24, "Berserkers", Resource.Weapons, 5, "Attack 8, your castle −3", CardArt.Sword, (me, enemy) => { Fx.Attack(enemy, 8); Fx.Castle(me, -3); }),
        new(25, "Fire Arrows", Resource.Weapons, 6, "Enemy fence −10", CardArt.Fire, (_, enemy) => Fx.Fence(enemy, -10)),
        new(26, "Raid", Resource.Weapons, 7, "Attack 5, enemy bricks −3", CardArt.Horse, (_, enemy) => { Fx.Attack(enemy, 5); Fx.Bricks(enemy, -3); }),
        new(27, "Barracks", Resource.Weapons, 8, "Soldiers +1", CardArt.Workers, (me, _) => Fx.Soldiers(me, 1)),
        new(28, "Cavalry", Resource.Weapons, 9, "Attack 10", CardArt.Horse, (_, enemy) => Fx.Attack(enemy, 10)),
        new(29, "Desertion", Resource.Weapons, 9, "Enemy soldiers −1", CardArt.Dagger, (_, enemy) => Fx.Soldiers(enemy, -1)),
        new(30, "Catapult", Resource.Weapons, 10, "Attack 12", CardArt.Catapult, (_, enemy) => Fx.Attack(enemy, 12)),
        new(31, "Saboteurs", Resource.Weapons, 12, "Enemy bricks, weapons and crystals −4", CardArt.Dagger, (_, enemy) => Fx.AllStocks(enemy, -4)),
        new(32, "Bandits", Resource.Weapons, 15, "Steal up to 5 of each enemy resource", CardArt.Thief, (me, enemy) => Fx.Steal(me, enemy, 5)),
        new(33, "Assassin", Resource.Weapons, 18, "Enemy castle −10 (ignores the fence)", CardArt.Dagger, (_, enemy) => Fx.Castle(enemy, -10)),
        new(35, "Trebuchet", Resource.Weapons, 22, "Attack 24", CardArt.Catapult, (_, enemy) => Fx.Attack(enemy, 24)),
        new(36, "Siege Army", Resource.Weapons, 28, "Attack 32", CardArt.Catapult, (_, enemy) => Fx.Attack(enemy, 32)),
        new(64, "All-Out Assault", Resource.Weapons, 0, "Spend all weapons: attack 1 per 2", CardArt.Sword, (me, enemy) => Fx.WeaponsToAttack(me, enemy, 2)),
        new(65, "Pickpocket", Resource.Weapons, 3, "Steal 5 bricks", CardArt.Hand, (me, enemy) => Fx.StealStock(me, enemy, Resource.Bricks, 5)),
        new(66, "Looters", Resource.Weapons, 5, "Steal 6 weapons", CardArt.Hand, (me, enemy) => Fx.StealStock(me, enemy, Resource.Weapons, 6)),
        new(67, "Highwaymen", Resource.Weapons, 7, "Steal 8 crystals", CardArt.Thief, (me, enemy) => Fx.StealStock(me, enemy, Resource.Crystals, 8)),
        new(68, "Arson", Resource.Weapons, 9, "Enemy bricks −12", CardArt.Fire, (_, enemy) => Fx.Bricks(enemy, -12)),
        new(69, "Raiders", Resource.Weapons, 11, "Steal 7 bricks and 7 crystals", CardArt.Thief, (me, enemy) => { Fx.StealStock(me, enemy, Resource.Bricks, 7); Fx.StealStock(me, enemy, Resource.Crystals, 7); }),
        new(70, "Warband", Resource.Weapons, 14, "Attack 3 per soldier", CardArt.Sword, (me, enemy) => Fx.Attack(enemy, me.Soldiers * 3)),

        // ----- Magic (blue, Crystals): resources, curses and big spells -----
        new(37, "Haste", Resource.Crystals, 3, "Crystals +6", CardArt.Again, (me, _) => Fx.Crystals(me, 6), PlayAgain: true),
        new(38, "Conjure Bricks", Resource.Crystals, 4, "Bricks +8", CardArt.Conjure, (me, _) => Fx.Bricks(me, 8)),
        new(39, "Conjure Weapons", Resource.Crystals, 4, "Weapons +8", CardArt.Conjure, (me, _) => Fx.Weapons(me, 8)),
        new(40, "Conjure Crystals", Resource.Crystals, 4, "Crystals +8", CardArt.Conjure, (me, _) => Fx.Crystals(me, 8)),
        new(41, "Shatter Bricks", Resource.Crystals, 4, "Enemy bricks −8", CardArt.Shatter, (_, enemy) => Fx.Bricks(enemy, -8)),
        new(42, "Shatter Weapons", Resource.Crystals, 4, "Enemy weapons −8", CardArt.Shatter, (_, enemy) => Fx.Weapons(enemy, -8)),
        new(43, "Shatter Crystals", Resource.Crystals, 4, "Enemy crystals −8", CardArt.Shatter, (_, enemy) => Fx.Crystals(enemy, -8)),
        new(44, "Transmute", Resource.Crystals, 5, "Bricks +5, weapons +5", CardArt.Conjure, (me, _) => { Fx.Bricks(me, 5); Fx.Weapons(me, 5); }),
        new(45, "Shield Spell", Resource.Crystals, 6, "Fence +10", CardArt.Shield, (me, _) => Fx.Fence(me, 10)),
        new(46, "Healing Light", Resource.Crystals, 7, "Castle +7", CardArt.Heal, (me, _) => Fx.Castle(me, 7)),
        new(47, "Academy", Resource.Crystals, 8, "Magi +1", CardArt.Workers, (me, _) => Fx.Magi(me, 1)),
        new(48, "Lightning", Resource.Crystals, 10, "Enemy castle −8 (ignores the fence)", CardArt.Bolt, (_, enemy) => Fx.Castle(enemy, -8)),
        new(49, "Mirror Walls", Resource.Crystals, 12, "Swap your fence with the enemy's", CardArt.Swap, (me, enemy) => (me.Fence, enemy.Fence) = (enemy.Fence, me.Fence)),
        new(50, "Plague", Resource.Crystals, 24, "Enemy builders −1, enemy soldiers −1", CardArt.Curse, (_, enemy) => { Fx.Builders(enemy, -1); Fx.Soldiers(enemy, -1); }),
        new(52, "Dragon", Resource.Crystals, 21, "Attack 25", CardArt.Dragon, (_, enemy) => Fx.Attack(enemy, 25)),
        new(53, "Fairy Ring", Resource.Crystals, 22, "Castle +22", CardArt.Fairy, (me, _) => Fx.Castle(me, 22)),
        new(72, "Starfall", Resource.Crystals, 0, "Spend all crystals: enemy castle −1 per 2", CardArt.Meteor, (me, enemy) => Fx.CrystalsToCastleDamage(me, enemy, 2)),
        new(73, "Mana Forge", Resource.Crystals, 9, "Weapons +10", CardArt.Market, (me, _) => Fx.Weapons(me, 10)),
        new(74, "Siphon", Resource.Crystals, 10, "Steal 4 of each enemy resource", CardArt.Hand, (me, enemy) => Fx.Steal(me, enemy, 4)),
        new(75, "Alchemy", Resource.Crystals, 12, "Bricks +8, weapons +8", CardArt.Market, (me, _) => { Fx.Bricks(me, 8); Fx.Weapons(me, 8); }),
        new(76, "Barrier", Resource.Crystals, 15, "Fence +20", CardArt.Shield, (me, _) => Fx.Fence(me, 20)),
        new(77, "Time Warp", Resource.Crystals, 16, "Your workers produce again", CardArt.Hourglass, (me, _) => Fx.Produce(me), PlayAgain: true),
        new(79, "Stone Golem", Resource.Crystals, 26, "Attack 28", CardArt.Golem, (_, enemy) => Fx.Attack(enemy, 28)),
        new(80, "Meteor", Resource.Crystals, 38, "Enemy castle −24 (ignores the fence)", CardArt.Meteor, (_, enemy) => Fx.Castle(enemy, -24)),
    ];

    private static readonly Dictionary<int, CardDef> byId = cards.ToDictionary(c => c.Id);
    private static readonly int totalWeight = cards.Sum(c => c.Weight);

    public static IReadOnlyList<CardDef> All => cards;

    public static CardDef Get(int id) => byId[id];

    /// <summary>A random card, with cheap cards more likely than expensive ones.</summary>
    public static CardDef Draw(Random random)
    {
        var roll = random.Next(totalWeight);
        foreach (var card in cards)
        {
            roll -= card.Weight;
            if (roll < 0) return card;
        }
        return cards[^1];
    }
}
