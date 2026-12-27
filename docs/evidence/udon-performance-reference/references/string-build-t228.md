---
created_at: "2026-12-28"
updated_at: "2026-12-28"
status: "conditional"
source_ids: ["LAB-STRING-T228"]
execution_layer: "historical-editor-udon-vm-and-pc-desktop-client"
measured_at: "2026-10-27T13:17:00+09:00"
runtime_revalidated: false
evidence_kinds: ["local-measurement-record", "source-inspected"]
limitations: ["Single PC, one session per environment", "SDK 3.10.5; client 2026.4.1-1935 with Udon debug logging enabled", "HMD, Quest, multiplayer, long runs and GC not measured", "Format specifiers, decimals, localization, rich text and TMP update cost not measured"]
---

# 文字列連結と StringBuilder の比較（T228）

[利用側の選択指針](../../../../skills/udon-performance-reference/references/string-build-t228.md)の根拠記録。

## 原典

LAB-STRING-T228: VRCWorld-TonboUdonLabs `c0a644af9a565d07175442ca33f51af82bc90280` の `Documents/Reports/2026-10-27-udon-string-build-t228.md` と同名フォルダー。`measured_at` は Editor の計測開始。PC Desktop は同日 13:34 から。

## 2026-12-28 の再集計

保存済みの生 CSV 2 組（Editor と PC Desktop、各 9,600 バッチ）で原典の `analyze.py` を実行した。集計と比較の CSV は、保存済みのものと全行一致した。長さの合計と完全一致の検査も全行で通った。Unity・クライアントでの再計測はしていない。

### 再利用した StringBuilder ／ 通常の式（個別 Append、大きい反復数）

| 入力 | Editor の中央値比 | Desktop の中央値比 | Desktop の中央値 µs／件（通常の式 → StringBuilder） |
|---|---:|---:|---|
| 実行時の文字列 8 断片 | 1.025 | 1.136 | 4.854 → 5.515 |
| 変換済み 8 行 | 0.809 | 0.944 | 15.555 → 14.680 |
| 変換済み 32 行 | 0.782 | 0.878 | 59.012 → 51.803 |
| 変換済み 128 行 | 0.743 | 0.721 | 284.206 → 204.825 |
| 数値入り 8 行 | 0.825 | 0.959 | 18.200 → 17.451 |
| 数値入り 32 行 | 0.770 | 0.851 | 73.737 → 62.784 |
| 数値入り 128 行 | 0.708 | 0.708 | 378.231 → 267.762 |

Desktop の数値入り 8 行は、同じバッチ番号で組にした差の bootstrap 95% 区間が −2.119〜+1.310 µs でゼロをまたぐ。小さい反復数の変換済み 8 行も −1.756〜+1.078 µs でまたぐ。32 行・128 行は、両方の反復数、両巡で StringBuilder が短い。

毎回新しく作る StringBuilder も、大きい反復数の 32 行・128 行では両環境とも通常の式より中央値が短い。容量指定と再利用の順位は一定しない。

### 定数式

全部が定数の通常の式は、生成 Assembly で結合済みの文字列を COPY して返す。Desktop の 1.224 µs（通常の式）と 3.863 µs（再利用した StringBuilder）の差は、連結方法の差として扱わない。

### 個別の Append とチェーン

中央値の比は Editor 0.964〜1.072、Desktop 0.871〜1.124。8 断片で 8 回、統計の 1 行で 4 回という Append の回数は、どちらの書き方でも同じ。

## 読み方の限界

通常の式の一覧は、行ごとに `text += label + ": " + value + "\n"` とする形を測った。9〜31 行の境目、数千行、数値を含む 1 行だけのラベルは測っていない。利用側の目安を 32 行以上としたのは、測った行数のうち Desktop の全条件で差が一貫した最小の行数だから。
