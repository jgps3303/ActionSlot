# 卡牌表格與工具

表格位置：`Assets/Resources/Data/`（UTF-8 BOM，用 Excel 直接開；另存請選「CSV UTF-8（逗號分隔）」）

| 檔案 | 內容 |
|---|---|
| `Cards.csv` | 數值表，一張卡一列 |
| `Text.csv` | 文本表：`key, zh-TW, en`（key：`card.<id>.name / .desc / .upgrade`） |

> 遊戲以表格為準（CardFactory 建卡後套用）。C# 卡牌類別只寫特殊行為邏輯。

## Cards.csv 欄位

| 欄位 | 說明 |
|---|---|
| `id` | 卡牌 ID（＝類別名＝CardFactory key），英文 |
| `element` | 屬性：`basic` / `fire` / `water` / `wind` |
| `art` | 卡圖檔名（放 `Assets/Resources/CardArt/`，不含副檔名）。**空白＝用 id 找圖**；找不到圖就顯示純色卡面。多張卡可填同一個名字共用圖 |
| `type` | `ATTACK` / `SKILL` / `POWER` / `MATERIAL` |
| `target` | `SELF` / `ENEMY` / `ALL_ENEMY` / `ALLY` / `ALL_ALLY` / `NONE` |
| `rarity` | `BASIC` / `NORMAL` / `RARE` / `EPIC` |
| `cost` | 佔用格數 |
| `damage` `hits` | 傷害、段數（`hits` 預設 1） |
| `guard` `draw` | 格擋值、抽牌數 |
| `magic` `magic2` | 卡牌專屬數值（例：給幾層、獲得幾點力量） |
| `advance` `advance2` | 時間軸百分比（推條/拉條）。**一律填正數**，提前或推遲由卡牌邏輯決定 |
| `duration` | 效果持續回合數（如演奏 4 回合） |
| `action` | 空白＝一般；`CONSUMABLE`＝[消耗] |
| `special` | 空白＝無；`BOUNCE`＝打出後回到抽牌堆頂 |
| `tags` | 多個用 `\|` 分隔：`Innate`（固有）、`Retain`、`Bounce`、`Ethereal`（虛無） |
| `up_cost_to` | 升級後的佔用格數（**設定成**這個值，不是加減） |
| `up_damage` … `up_duration` | 升級時**加減**多少（空白＝不變） |
| `up_tags` | 升級時加上的標記 |

## Text.csv 佔位符

說明可用 `{damage}` `{hits}` `{guard}` `{draw}` `{magic}` `{magic2}` `{advance}` `{advance2}` `{duration}` `{cost}`，
遊戲會代入**目前數值**（升級、加成後的數字自動正確，不用另寫升級說明）。

## 工具

```
python tools/validate_tables.py   # 改完表格必跑：0 個錯誤才算 OK（也會檢查術語表）
python tools/extract_cards.py     # 已完成任務（P1 用），保留備查；表格已存在時不會覆蓋
```

`tools/reports/extract_report.md`：抽表時需要人工確認的項目（寫死在程式裡的數字、自訂欄位對應…）。
