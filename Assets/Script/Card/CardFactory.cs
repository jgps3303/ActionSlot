using System;
using System.Collections.Generic;

public static class CardFactory
{
    private static Dictionary<string, Func<CardData>> cardCreators = new Dictionary<string, Func<CardData>>()
    {
        { "AllInOne", ()=> new AllInOne() },
        { "ArrowGet", () => new ArrowGet() },
        { "BasicShoot", () => new BasicShoot() },
        { "Aiming", ()=> new Aiming() },
        { "AngerOfPoseidon", ()=> new AngerOfPoseidon() },
        { "BigDraw", ()=> new BigDraw() },
        { "BouncingArrow", ()=> new BouncingArrow() },
        { "Breeze", ()=> new Breeze() },
        { "Bubble", ()=> new Bubble() },
        { "BurstShoot", ()=> new BurstShoot() },
        { "Campfire", ()=> new Campfire() },
        { "Cloak", ()=> new Cloak() },
        { "CrimsonMelody", ()=> new CrimsonMelody() },
        { "Cyclone", ()=> new Cyclone() },
        { "Dash", ()=> new Dash() },
        { "DelayShoot", ()=> new DelayShoot() },
        { "DirectAttack", ()=> new DirectAttack() },
        { "DisguiseAndWaiting", ()=> new DisguiseAndWaiting() },
        { "DoubleShoot", ()=> new DoubleShoot() },
        { "DragonBless", ()=> new DragonBless() },
        { "DragonFlame", ()=> new DragonFlame() },
        { "DragonIre", ()=> new DragonIre() },
        { "DragonScale", ()=> new DragonScale() },
        { "ElfPrank", ()=> new ElfPrank() },
        { "Encourage", ()=> new Encourage() },
        { "EveryBodyGO", ()=> new EveryBodyGO() },
        { "Explosion", ()=> new Explosion() },
        { "ExpandBag", ()=> new ExpandBag() },
        { "FireSong", ()=> new FireSong() },
        { "FireBall", ()=> new FireBall() },
        { "FireEnchant", ()=> new FireEnchant() },
        { "FireGuard", ()=> new FireGuard() },
        { "FirePunch", ()=> new FirePunch() },
        { "FireShoot", ()=> new FireShoot() },
        { "FireArmor", ()=> new FireArmor() },
        { "FireWork", ()=> new FireWork() },
        { "Forging", ()=> new Forging() },
        { "FrozenShoot", ()=> new FrozenShoot() },
        { "GreenMelody", ()=> new GreenMelody() },
        { "Guard", ()=> new Guard() },
        // 鍊金術士
        { "Transmute", ()=> new Transmute() },
        { "AlcStrike", ()=> new AlcStrike() },
        { "AlcGuard", ()=> new AlcGuard() },
        { "Catalyst", ()=> new Catalyst() },
        { "VolatileFlask", ()=> new VolatileFlask() },
        { "PhilosopherStone", ()=> new PhilosopherStone() },
        { "Distill", ()=> new Distill() },
        { "Refine", ()=> new Refine() },
        { "Infuse", ()=> new Infuse() },
        { "Hiding", ()=> new Hiding() },
        { "Hook", ()=> new Hook() },
        { "Hurricane", ()=> new Hurricane() },
        { "Ignite", ()=> new Ignite() },
        { "Impaling", ()=> new Impaling() },
        { "LightLeg", ()=> new LightLeg() },
        { "Magma", ()=> new Magma() },
        { "MakingArrow", ()=> new MakingArrow() },
        { "MasterOfBow", ()=> new MasterOfBow() },
        { "Mist", ()=> new Mist() },
        { "SummonMoonLightWolf", ()=> new SummonMoonLightWolf() },
        { "OverDrawShoot", ()=> new OverDrawShoot() },
        { "Perfection", ()=> new Perfection() },
        { "PiercingShoot", ()=> new PiercingShoot() },
        { "PlayingWater", ()=> new PlayingWater() },
        { "PrairieFire", ()=> new PrairieFire() },
        { "PrimaryColor", ()=> new PrimaryColor() },
        { "PreparingShoot", ()=> new PreparingShoot() },
        { "Puddle", ()=> new Puddle() },
        { "PushUp", ()=> new PushUp() },
        { "ReBorn", ()=> new ReBorn() },
        { "RiskingLife", ()=> new RiskingLife() },
        { "SandCastle", ()=> new SandCastle() },
        { "SummonSeaDragon", ()=> new SummonSeaDragon() },
        { "SharpenArrow", ()=> new SharpenArrow() },
        { "ShootLeaf", ()=> new ShootLeaf() },
        { "SlowShoot", ()=> new SlowShoot() },
        { "SmithWisdom", ()=> new SmithWisdom() },
        { "SmokeGrenade", ()=> new SmokeGrenade() },
        { "SongPreparing", ()=> new SongPreparing() },
        { "SoothThroat", ()=> new SoothThroat() },
        { "Sparkle", ()=> new Sparkle() },
        { "Splash", ()=> new Splash() },
        { "Stumble", ()=> new Stumble() },
        { "Storm", ()=> new Storm() },
        { "Strong", ()=> new Strong() },
        { "SummonWaterFighter", ()=> new SummonWaterFighter() },
        { "SummonWaterGuardian", ()=> new SummonWaterGuardian() },
        { "Surprise", ()=> new Surprise() },
        { "Through", ()=> new Through() },
        { "TidalSlash", ()=> new TidalSlash() },
        { "ToolKit", ()=> new ToolKit() },
        { "TweetShoot", ()=> new TweetShoot() },
        { "TwineShoot", ()=> new TwineShoot() },
        { "Typhoon", ()=> new Typhoon() },
        { "Volcano", ()=> new Volcano() },
        { "Walking", ()=> new Walking() },
        { "Warming", ()=> new Warming() },
        { "WaterEnchant", ()=> new WaterEnchant() },
        { "WaterGuard", ()=> new WaterGuard() },
        { "WaterGun", ()=> new WaterGun() },
        { "WaterMelody", ()=> new WaterMelody() },
        { "WaterSong", ()=> new WaterSong() },
        { "WaterShoot", ()=> new WaterShoot() },
        { "Waves", ()=> new Waves() },
        { "WeakShoot", ()=> new WeakShoot() },
        { "WindSong", ()=> new WindSong() },
        { "WindBless", ()=> new WindBless() },
        { "WindBomb", ()=> new WindBomb() },
        { "WindElf", ()=> new WindElf() },
        { "WindEnchant", ()=> new WindEnchant() },
        { "WindGuard", ()=> new WindGuard() },
        { "WindShoot", ()=> new WindShoot() },
    };

    public static CardData CreateCard(string cardId)
    {
        if (string.IsNullOrEmpty(cardId)) return null;
        if (cardCreators.TryGetValue(cardId, out var creator))
        {
            var data = creator();
            CardDatabase.Apply(data);   // 表格為準：數值、類型、文本
            return data;
        }
        return null;
    }

    public static IEnumerable<string> GetAllCardIds()
    {
        return cardCreators.Keys;
    }
}
