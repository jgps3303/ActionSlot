# 事件腳本格式

一個事件一個檔：`Assets/Resources/Events/<id>.txt`（檔名＝事件 id）。改完跑 `python tools/validate_tables.py`。
遊戲中在地圖按 **F8** 可直接選事件測試。其他語言：`Assets/Resources/EventsLoc/<語言>/<id>.txt`（整份複製後翻譯文字，沒有就顯示原文）。

```
event: wishing_well          # 事件 id（要和檔名一樣）
title: 許願池
image: well                  # 選填：Resources/EventArt/well.png
acts: 1,2                    # 選填：出現在哪幾大關（不寫＝全部）
weight: 10                   # 選填：隨機權重（預設 10）
once: yes                    # 選填：一局只出現一次
random: no                   # 選填：不進隨機池（只能由 anchor(事件id) 觸發，例如後續事件）

== start                     # 階段（一定要有 start）
描述文字，可以多行。

* 選項文字（{3|4|5} 依「第幾次選」取值；{chance} ＝本次成功率）
  require: money >= 30; has(Fireball)   # 選填：條件不成立時選項變灰
  do: money(-30); card.reward(treasure) # 選了就執行
  chance: 20|35|50                      # 選填：成功率（%），可依次數遞增
  success: relic(random)                # 選填：成功時執行
  fail: hp(-5)                          # 選填：失敗時執行
  goto: next_stage                      # 選填：成功（或沒有 chance）後前往的階段；不寫＝結束事件
  failgoto: end                         # 選填：失敗後前往；不寫＝留在本階段（可以再試）
* 離開
  end                                   # 結束事件（等於 goto: end）
```

## 條件（require，用 `;` 串，全部成立才可選）

`money` `hp` `maxhp` `lap`（經過起點次數）`visits`（停在這格的次數）`act` 搭配 `>= <= > < == !=` 與整數；
`has(卡牌id)`、`!has(卡牌id)`。沒有自訂變數與運算式。

## 指令（do / success / fail，用 `;` 串）

數值可寫 `30~50`（隨機）、`+5`、`-5`、`3|4|5`（依次數）。

| 指令 | 說明 |
|---|---|
| `money(n)` `hp(n)` `maxhp(n)` | 增減金錢／HP／最大 HP（HP 歸 0＝冒險結束） |
| `heal(n)` `heal(30%)` | 回復 HP（不超過最大值） |
| `card.reward(池[,張數])` | 卡牌 N 選一（預設 3）。池：normal/elite/boss/treasure（RewardPools.csv）或稀有度 rare/epic/normal |
| `card.add(id[,upgraded])` | 直接加卡 |
| `card.remove(choose\|random\|id)` `card.upgrade(choose\|random\|id)` | 移除／升級。choose 開牌組讓玩家選，可返回 |
| `dice.face(choose\|random\|面, +n)` | 骰面點數增減 |
| `dice.enchant(map, 指令)` `dice.enchant(battle, 效果, 值, 回合)` | 骰面附魔（展開骰子讓玩家選面）。效果名見 EffectId（Strength…） |
| `battle(normal\|elite\|boss\|遭遇id)` | 事件結束後開戰（打完正常拿戰鬥獎勵） |
| `anchor()` `anchor(事件id)` | 錨定這一格：經過起點不重排，再停到這格會觸發本事件／指定事件 |
| `unanchor()` | 解除錨定 |
| `relic(random\|common\|rare\|boss\|shop)` `relic(池, choose)` `relic(遺物id)` | 獲得遺物：隨機一個／三選一／指定（Relics.csv） |

**需要玩家選擇的指令放在最前面**：玩家按「返回」時，後面的代價不會扣，並留在本階段。
