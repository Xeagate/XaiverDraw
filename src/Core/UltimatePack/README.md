# 小夜 Draw 絕本資料包｜候選 v1

用官方 BossModReborn 7.5.8.36 BSD 3-Clause 原始碼、Xaiver 既有的 cactbot 固定時間軸，以及公開 XIVAPI 讀出的遊戲 Action 表驗證 **15 個已觀測讀條範圍**（12 個簡單幾何、3 個明確標示的首段／初始讀條範圍）。每場一份 schema-1 JSON、每個機制獨立 Enabled 預設 false，所有名稱按 P# 分組。非完整絕本攻略、不是安全站位預測、沒有自動循環或走位。

| 場次 | 規則 | 階段 |
|---|---:|---|
| 絕妖星亂舞 | 2 | P3 1、P5 1 |
| 絕伊甸 | 6 | P1 2、P2 4 |
| 絕龍詩 | 2 | P1 1、P6 1 |
| 絕歐米茄 | 2 | P6 2 |
| 絕亞歷山大 | 1 | P2 1 |
| 絕神兵 | 1 | P1 1 |
| 絕巴哈姆特 | 1 | P5 1 |

## 限制
- 目前 Draw 用已觀測施法者位置；公開 Dalamud API15 沒有可靠的 native cast location／rotation，地面指定點、扇形、長方形、十字、動態轉向全部延後。判定只限 hostile 原生有效讀條、正確 Territory/AID。不能獨立辨識階段的跨階段同 ID（例如 25306 Empty Dimension、11090 Eye of the Storm）不加入。
- DMU 47927 僅初始圈，不支援持續地板及 map effect；TEA 18513 僅初始地雷圈，不支援隱形地雷追蹤；UCoB 9968 僅第一枚百京火光讀條圈，不支援後續移動火光。這三項不可視為整個機制完成。UWU 棘羽只在 Draw 能觀測到活著、敵對的原生讀條時繪製，死亡事件不另行推論。
- 47890 與 11078 的遊戲 Action CastType 5、原始 EffectRange 分別 11、6；BMR 元件對該戰鬥施法者使用固定 15、6.5，作者已納入該來源碰撞半徑，未另猜測偏移。
- 只畫實際讀條中的範圍；狀態、危險時機、引導站位或順序、組隊策略、塔、擊退落點、地圖效果及無讀條傷害皆不實作。不保證 live helper 可被公開 API 列出，須實戰驗收。
- Phase 是 UI 分組及來源標註，不是 runtime phase guard。未完成階段在 index 頁面列為 not implemented；不要把 15 個範圍誤稱為舊版 260 機制的重製。

## 來源
- BossMod Reborn 7.5.8.36: https://github.com/FFXIV-CombatReborn/BossmodReborn/tree/eeefd107636588a7d0918438088d45a226c3495d ，BSD 3-Clause（見 LICENSE-BossModReborn.txt）。每項 AID／幾何／狀態的精確檔徑、行號、Git blob SHA 在 provenance.json。
- Xaiver 既有固定 cactbot 時間軸來源 commit 82629dcfad4850e46f23bb352986f97c2aa1dd30，來源資料所在 Xaiver commit 83b8a9dde2a7554b4ccc6904b45a68214f5b0032（僅引用行號與 hash，未另分發來源時間軸）。
- 公開 XIVAPI v2 遊戲 Action 表：https://v2.xivapi.com/docs/guides/sheets/ ，回傳 version a6763f1ad063eb10 / schema exdschema@2:rev:e773c41a90aed788cf4c1c48469fa85618ef01fb；詳細逐 ID 原始欄位見 game-action-evidence.json。兩個最新 DMU 英文名稱為 RSV placeholder，未聲稱已驗證正式中譯；以 BMR／既有時間軸標籤顯示。

## 使用與驗收
modules/*.json 可以經現有 Draw ModuleLibrary.TryImport 驗證；資料包與註解未寫入其他 checkout、未發布、未安裝。測試連結現有 Draw 核心原始碼，檢查所有幾何與啟用／關閉、territory、AID、讀條結束、非敵對、非原生、invalid gate。真實遊戲觀測未驗證。
