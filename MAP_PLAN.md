# 地圖系統規劃（2026-11-25，狀態：M1～M5 完成並實測；M6 待使用者規劃）

> 大富翁式繞圈地圖 × roguelike 房間。每個大關有固定擲骰次數，用完打王，贏了進下一大關。
> 本檔是設計決定的唯一來源；改設計就改這裡。

## 核心循環

```
大關開始（給 N 次擲骰）
  → 擲 3 顆骰，選擇全用或捨掉 1 顆 → 移動 → 停下的格子觸發
  → 戰鬥/事件/商店… → 回到地圖（經過起點時，未錨定的格子重新排序）
  → 擲骰次數用完 → 打王 → 贏：下一大關／輸：遊戲結束
```

## 已確定的設計

| 項目 | 決定 |
|---|---|
| 骰子 | 地圖與戰鬥用**同一顆**；事件可強化骰面（DiceManager 已有骰面附魔） |
| 地圖擲骰 | 擲 3 顆 → 玩家選「全用」或「捨掉其中 1 顆」→ 點數加總＝步數（開局骰面全 1 → 可走 2 或 3 步）。戰鬥仍是 3 顆全加總＝能量 |
| 落點預覽 | 每個選項滑鼠移上時，在地圖上標出停下的格子 |
| 觸發 | 只有**停下**的格子觸發 |
| 繞圈 | 格子**不會變空格**，可重複觸發 |
| 重新排序 | **經過起點**時，所有「未錨定」的格子重新排序（依生成規則） |
| 錨定 | 由**事件本身**決定（事件表欄位）：特定事件走過後錨定在原位，再走到會觸發後續（如「故地重遊」）；一般問號事件照樣重排。起點永遠固定 |
| 王 | 擲骰次數用完才打 |
| HP | 跨戰鬥保留 |
| 遺物 | 會有（M5） |
| 棋盤生成 | **模板＋規則**：每個大關/模式在表格設定各種格子的數量與限制（例：菁英不相鄰），改表格即可做特殊模式 |
| 敵人 AI | 之後大改；這次只做「敵人由表格生成」，不動 AI |
| 場景 | 地圖、戰鬥分兩個場景；冒險狀態放在跨場景的 RunManager |
| 骰面附魔 | 分兩種：**戰鬥附魔**（戰鬥擲到時觸發，現有機制）與**地圖附魔**（地圖擲到時觸發，如加錢、多走一步、回血）；附魔資料要標明適用範圍 |
| 地圖視覺 | **2.5D 斜視角**（等角/斜俯視），不做純平面：格子依等角投影排列、棋子與格子依深度排序；暫代美術用程式產生的菱形色塊 |

## 待定

- 商店、休息是否屬於「村莊」（永遠固定）
- 棋盤格數、每大關擲骰次數（M2 依「每次約 2～3 步」調）
- 岔路/捷徑（後續地圖設計）


## M3 決定（2026-11-25）

- 戰鬥獎勵畫面在戰鬥場景打贏後直接跳出，選完才回地圖
- 稀有度機率參考殺戮尖塔（一般 NORMAL 60 / RARE 37 / EPIC 3；菁英、頭目提高），放在 RewardPools.csv
- 卡池：所有屬性大混池（之後再改）；BASIC 與標記 NoReward 的卡不出現
- 寶箱：較多金錢＋一次三選一（稀有以上）；遺物做好後改
- 休息：回 30% HP 或升級一張卡（二選一）

## 事件腳本（M4 已實作，完整格式見 `Assets/Resources/Events/README.md`）

- **一個事件一個檔**（Assets/Resources/Events/），文字直接寫中文；其他語言放對應翻譯檔，沒翻的顯示中文
- 以「AI 好讀好寫」為優先、變數簡單：只支援固定條件（金錢、HP、圈數、造訪次數、有某張卡），不做自訂變數與運算式
- 結構：`event:` `title:` `image:` `acts:` `weight:` `once:` `random:` → `== 階段` 描述 → `* 選項` 文字＋ `require:` / `do:` / `chance:` / `success:` / `fail:` / `goto:` / `failgoto:` / `end`
- 錨定改用指令 `anchor()` / `anchor(後續事件id)` / `unanchor()`（由選項決定要不要錨定）；後續事件設 `random: no`
- 翻譯檔放 `Resources/EventsLoc/<語言>/<id>.txt`；地圖按 F8 可直接觸發任一事件測試
- 指令與寶箱、休息、商店、遺物、地圖附魔共用（M3 實作），寫法 `名稱(參數)`，`;` 串接，`30~50` 為隨機範圍：
  `money(n)` `hp(n)` `maxhp(n)` `heal(n|n%)` `card.reward(池[,張數])` `card.add(id)` `card.remove(choose|random|id)`
  `card.upgrade(choose|random|id)` `dice.face(random|面, +n)` `dice.enchant(map, 指令)` `dice.enchant(battle, 效果, 值, 回合)`
  `move(n)`（只在地圖擲骰）`battle(強度|遭遇)`（M4）`relic(…)`（M5）
- 事件必備獎懲（2026-11-25 使用者定）：金錢、HP、**指定稀有度的卡牌三選一**、遺物、**骰面附魔**
  （附魔要有獨立 UI：點骰子展開六面，選要附魔的面）
- **機率選項**（類似「一直扣血、扣越多成功率越高」）：同一選項可重複選，數值用 `|` 依「第幾次」取值，不需變數/運算式，例：
  `* 伸手進去（失去 {hp} HP，{chance}% 機率）` / `repeat: hp(-3|-4|-5|-6); chance(25|40|60|100)` /
  `success: relic(random); goto 拿到了`（失敗就留在本階段、次數+1；超出列表用最後一個值）——M4 實作時定案

## 遺物框架（M5）

- 表格 `Relics.csv`：`trigger` 決定何時觸發、`effect` 寫指令；數值型直接寫表，機制型之後再加 trigger / stat / 程式
- 冒險端 trigger（RunCommands 指令）：`pickup` 撿到時、`battle_end` 戰鬥勝利後、`pass_start` 經過起點、`rest` 休息處
- 戰鬥端 trigger（BattleCommands：guard/draw/heal/slot/effect/damage_all/lose_hp/advance/start＋鍊金 element_*/alchemy_base/transmute）：`battle_start`、`turn_start`、`card_played`、`hp_below_half`、`element_discarded`、`transmute`
- 遺物表 `class` 欄：限定角色（BARD／ALCHEMIST，空白＝通用）
  - `advance(n, self|enemies|all)` 照推遲規則；`start(n, 對象)` ＝開場起點（只在 battle_start，可設負數從推遲區起跑，**不算推遲**——推遲規則的例外，2026-12-06）
- **複合遺物**：effect 寫 `時機: 指令 / 時機: 指令`（例 `battle_start: start(-30, enemies) / turn_start: lose_hp(1)`），trigger 欄可空白
- **佔用格數**：`free_first`（每回合行動槽前 N 張為 0）**優先於一切格數變動**（使用者定案）；`card_cost` 所有卡 ±N，最低 0
- `passive`：`stat(名稱, 值)`，程式在對應處讀 `Relics.Stat`（draw、map_dice、shop_discount、card_choices、burn_bonus、card_cost、free_first）
- 限制：`per_battle` 每場上限、`counter` 每 N 次觸發一次（跨戰鬥累計）、`charges` 整局次數（用完變灰）
- 來源：菁英 `relic(random)`、王 `relic(boss, choose)`、寶箱 `money + relic(random)`、商店一格、事件 `relic(...)`

## 資料表（延續卡牌的做法：CSV + Text.csv + validate_tables）

| 表 | 內容 | 階段 |
|---|---|---|
| `Enemies.csv` | 敵人：HP、速度、AI、外觀（暫代：顏色＋名稱） | M1 |
| `Encounters.csv` | 遭遇：敵人組合、大關、強度（normal/elite/boss）、權重 | M1 |
| `TileTypes.csv` | 格子種類：名稱、顏色、處理方式 | M2 |
| `BoardTemplates.csv` | 每大關/模式：格數、各種格子數量、限制 | M2 |
| `Events/*.txt` | 事件腳本（一事件一檔） | M4 |
| `Rewards.csv` / `RewardPools.csv` | 獎勵指令、稀有度權重 | M3 |
| `Relics.csv` | 遺物 | M5 |

效果指令見上方「事件腳本」（RunCommands.cs，M3 實作）。

## 開發階段

| 階段 | 內容 | 完成後可測 |
|---|---|---|
| **M1 地基** ✅ | RunState（牌組、HP、金錢、骰子、遺物欄、大關、擲骰次數、位置、種子）＋ RunManager（跨場景）＋ 地圖↔戰鬥場景切換 ＋ 戰鬥由資料設定（敵人表、遭遇表、戰鬥開始**複製牌組**、HP/骰子帶入、勝負回報） | 從簡易地圖進戰鬥、打完回地圖，HP 與牌組保留 |
| **M2 棋盤** ✅ | 格子種類表、模板生成、錨定、經過起點重排、擲 3 選用、落點預覽、次數用完打王；**2.5D 斜視角棋盤**（世界座標＋等角投影、深度排序、攝影機）；骰面附魔加「適用範圍」並支援地圖附魔觸發點 | 完整一個大關循環 |
| **M3 獎勵** ✅ | 戰鬥後三選一加卡＋金錢（勝利後在戰鬥場景彈出，可跳過）、寶箱（金錢＋稀有以上三選一）、休息（回復 30%／升級一張，升級有前後對照）；共用指令系統 RunCommands＋選擇視窗 RunChoiceUI | 牌組成長 |
| **M4 事件** ✅ | 事件腳本（一事件一檔、條件、機率重複選項、錨定/故地重遊、開戰、骰面展開選擇、F8 測試）＋ 商店（Shop.csv：賣卡含特價、移除卡價格遞增、骰面 +1） | 格子種類齊全 |
| **M5 遺物** ✅ | Relics.csv（trigger＋effect 指令）；觸發：pickup／battle_start／turn_start／card_played／hp_below_half／battle_end／pass_start／rest／passive（stat）；per_battle、counter、charges；菁英掉落、王三選一、寶箱、商店；遺物列 UI；F7 測試 | 遺物生效 |
| **M6 完整一局** | 多大關、難度曲線、存讀檔 | 完整一局 |

## 技術注意

- 戰鬥開始要**複製**冒險牌組的 CardData，否則「本場戰鬥升級」（鍛造）會變永久
- 直接開戰鬥場景（沒有 RunManager）時，沿用目前的測試設定（場景敵人、testDeck），方便單獨測戰鬥
