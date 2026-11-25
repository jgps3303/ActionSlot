# 重構計畫：卡牌資料驅動化（2026-11-25 更新，狀態：P1、P2 完成，待 Unity 實測；下一步 P3）

> 目標：卡牌的**數值與文本放在表格**，C# 類別只寫「特殊行為」；文本走 key，日後可多語言；
> 調平衡只改表、不改程式。美術到位後再接「通用 prefab + 依卡名載入卡圖」。

## 已完成（不用再做）

- 牌堆存 CardData（升級、佔用格數修改跟著卡走）——`DeckManager`
- 手牌一律用暫代卡面（純色+文字，執行時生成，不需 prefab）——`CardView`
- `deckByName` 用卡名配牌組；臨時升級整份快照還原；`UpgradeName` 只改顯示名
- 術語表、效果規則、速度尺度已定案（見 CLAUDE.md）

## 階段

### P0：存檔點
- 使用者實測目前改動 → 分批 commit。**重構前必做**，出事才有地方回溯。

### P1：建表 ✅（commit 441ee5d）
- `Assets/Resources/Data/Cards.csv`：一張卡一列
  `id, element, type, target, rarity, cost, damage, guard, draw, magic, hits, tags, action, special,`
  `up_cost, up_damage, up_guard, up_draw, up_magic, up_hits, up_tags`
  （`up_*` = 升級時的增減；特殊升級仍寫在程式）
- `Assets/Resources/Data/Text.csv`：`key, zh-TW, en`；key 例：`card.BasicShoot.name`、`card.BasicShoot.desc`
  說明用佔位符：`造成{damage}點傷害{hits}次` → 升級後數字自動正確，不再手寫升級說明
- `tools/extract_cards.py`：從現有 103 個類別的建構子與 `Upgrade()` 自動抽出第一版表格
- `tools/validate_tables.py`：卡名 ↔ CardFactory、佔位符 ↔ 欄位、術語表檢查（抓「費用」「護盾」「點灼傷」…）
- CSV 存 UTF-8 BOM（Excel 直接開中文不亂碼）

### P2：執行期讀表 ✅（2a50b7a、5236da9；待使用者 Unity 實測）
- `CardDatabase`（C#）啟動時讀 CSV；`CardFactory.CreateCard` = `new 類別()` → 套用表格列
- `CardData.Upgrade()` 預設套用 `up_*` 欄位 → 大部分卡的 `Upgrade/TempUpgrade` 覆寫可刪
- 103 個建構子移除寫死的數值/文本（腳本批次處理），**逐張搬移時順便審查 `Use()` 邏輯**（取代另做的卡牌審查）
- 純數值卡（只有傷害/格擋/抽牌）可不寫類別，用通用卡（是否採用到時再決定）

### P3：多語言
- `Loc.Get(key)` + 語言設定；CardView、關鍵字（[消耗][固有]…）、效果名都走 key

### P4：美術到位後
- 通用卡牌 prefab + `CardArtDB`（依卡名載入卡圖，查無用預設圖）——需 Unity Editor

## 待使用者決定

1. 表格來源：**CSV 放在專案裡用 Excel 編**（推薦：git 看得到 diff、AI 好改）／Google Sheets 匯出
2. 升級寫在表裡（`up_*` 欄位）可以嗎？特殊升級（如加 [固有]）仍寫程式
3. `element`（基礎/火/水/風）要不要進表——暫代卡面可用它決定顏色，之後篩卡、獎勵池也會用到

## 風險

- P2 動到每張卡的建構子：靠腳本批次處理 + 編譯檢查 + 表格驗證腳本把關
- 執行期讀表失敗 = 全部卡壞掉 → 讀表時對每一列報錯並顯示是哪張卡、哪個欄位
