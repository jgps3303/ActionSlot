using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>一次商店的貨架（進商店時生成，離開就丟掉）。</summary>
public class ShopStock
{
    public class Item { public CardData card; public int price; public bool sold, onSale; }
    public List<Item> cards = new List<Item>();
    public int removePrice, dicePrice;
    public bool removeUsed, diceUsed;   // 服務每次商店限一次
    public RelicRow relic; public int relicPrice; public bool relicSold;
}

/// <summary>商店流程：生成貨架（Shop.csv）→ 顯示 → 購買 → 重畫，直到離開。</summary>
public static class ShopRunner
{
    public static ShopStock Generate(RunState S, System.Random rng)
    {
        var stock = new ShopStock();
        int count = RunCommands.Value(GameData.Shop("cards", "5"), rng);
        foreach (var card in RunCommands.RewardOptions(GameData.Shop("card_pool", "shop"), count, rng))
            stock.cards.Add(new ShopStock.Item { card = card, price = RunCommands.Value(GameData.Shop("price_" + card.cardRarity, "50"), rng) });
        int sale = RunCommands.Value(GameData.Shop("sale", "0"), rng);
        if (sale > 0 && stock.cards.Count > 0)
        {
            var item = stock.cards[rng.Next(stock.cards.Count)];
            item.onSale = true;
            item.price = Mathf.Max(1, Mathf.RoundToInt(item.price * (100 - sale) / 100f));
        }
        stock.removePrice = RunCommands.Value(GameData.Shop("remove", "75"), rng) + S.shopRemovals * RunCommands.Value(GameData.Shop("remove_step", "25"), rng);
        stock.dicePrice = RunCommands.Value(GameData.Shop("dice_face", "70"), rng);
        // 遺物一個：普通／稀有／商店限定
        var relics = Relics.Options("random", 1, rng);
        if (rng.Next(100) < 35) { var shopOnly = Relics.Options("shop", 1, rng); if (shopOnly.Count > 0) relics = shopOnly; }
        if (relics.Count > 0)
        {
            stock.relic = relics[0];
            stock.relicPrice = RunCommands.Value(GameData.Shop("relic_" + stock.relic.rarity, "150"), rng);
        }
        // 折扣（遺物 shop_discount）
        int off = Mathf.Clamp(Relics.Stat("shop_discount"), 0, 90);
        if (off > 0)
        {
            int D(int p) => Mathf.Max(1, Mathf.RoundToInt(p * (100 - off) / 100f));
            foreach (var it in stock.cards) it.price = D(it.price);
            stock.removePrice = D(stock.removePrice); stock.dicePrice = D(stock.dicePrice); stock.relicPrice = D(stock.relicPrice);
        }
        return stock;
    }

    public static IEnumerator Run(RunState S, RunChoiceUI ui, List<string> notes)
    {
        var stock = Generate(S, S.NextRng());
        string last = "";
        while (true)
        {
            int pick = -1;
            yield return ui.ShowShop(S, stock, last, x => pick = x);
            if (pick == -1) yield break;
            var ctx = new CommandContext { S = S, rng = S.NextRng(), ui = ui };
            if (pick >= 0 && pick < stock.cards.Count)
            {
                var item = stock.cards[pick];
                if (item.sold || S.gold < item.price) continue;
                S.gold -= item.price;
                S.deck.Add(new CardSave { id = item.card.cardName, upgraded = item.card.upgraded });
                item.sold = true;
                ctx.notes.Add(Loc.Format("shop.bought", "購買 {c}", ("c", item.card.DisplayName)));
            }
            else if (pick == -2 && !stock.removeUsed && S.gold >= stock.removePrice)
            {
                // 先選卡（可返回），選了才扣錢
                yield return RunCommands.Run("card.remove(choose)", ctx);
                if (ctx.cancelled) { last = ""; continue; }
                S.gold -= stock.removePrice;
                S.shopRemovals++;
                stock.removeUsed = true;
            }
            else if (pick == -4 && stock.relic != null && !stock.relicSold && S.gold >= stock.relicPrice)
            {
                S.gold -= stock.relicPrice;
                stock.relicSold = true;
                yield return Relics.Gain(stock.relic, ctx);
            }
            else if (pick == -3 && !stock.diceUsed && S.gold >= stock.dicePrice)
            {
                yield return RunCommands.Run("dice.face(choose, +1)", ctx);
                if (ctx.cancelled) { last = ""; continue; }
                S.gold -= stock.dicePrice;
                stock.diceUsed = true;
            }
            notes.AddRange(ctx.notes);
            last = string.Join("、", ctx.notes);
        }
    }
}
