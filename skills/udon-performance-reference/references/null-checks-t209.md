---
created_at: "2026-10-25T13:29:57+09:00"
updated_at: "2026-10-25T13:29:57+09:00"
status: "conditional"
source_ids: ["LAB-NULL-T209"]
execution_layer: "historical-editor-udon-vm"
measured_at: "2026-10-24T19:33:00+09:00"
runtime_revalidated: false
evidence_kinds: ["local-measurement-record", "source-inspected"]
limitations: ["SDK 3.10.5 / Unity 2022.3.22f1", "No current client/HMD/Quest/multiplayer/GC test", "System.Object, VRCPlayerApi and UdonSharp proxy types not benchmarked", "Reported timings include loop and array access"]
---

# Udonのnull・有効性判定を選ぶ（T209）

## 指針

**型と必要な判定の意味を先に選び、短い命令数だけで一括置換しない。** この実験では `if (obj)` と `Utilities.IsValid(obj)` のどちらも `obj != null` より短い生成コードになったが、暗黙boolがIsValidより一律に高速という主張は支持されなかった。

以下は原典から導く設計指針であり、全SDK/client版での性能保証ではない。

| 対象・目的 | 選び方 |
|---|---|
| GameObject / Material / Transform / 実行時UdonBehaviour / UnityEngine.Objectの存在確認 | 意図が読み取りやすいなら `if (obj)` は候補。測定した型・入力ではIsValidとも判定結果が一致した。既存IsValidを速度だけで置き換える根拠はない |
| objectやVRCPlayerApiも含めた有効性確認 | 暗黙boolへ横展開せず、対象型のAPI契約に沿ってIsValid等を選ぶ。T209はこれらの型の速度・意味を測っていない |
| 既存の `obj != null` | 直ちに誤りとしない。頻度・型・生成コードを調べ、必要な箇所だけ代替を検討する。既存分岐や副作用を保つ |
| 変更・破棄され得る参照 | 必要な使用時点の有効性を確認する。判定boolを保持する案は別の設計変更で、参照変更・破棄に追従しないため無条件に代用しない |

UnityEngine.Object系の破棄済み参照と実nullを区別して確認する。手動でSystem.Objectへcastした比較や、UdonSharpBehaviourのC# proxyを実行時UdonBehaviourの代わりにした比較を同じ結果と扱わない。複数型に共通するヘルパーへ変更する際も、静的型と生成コードが変わっていないか確認する。

## 原典と適用範囲

LAB-NULL-T209: VRCWorld-TonboUdonLabs `626f732055ad53ae8eb2dbf33cbf61af46030d95` の `Documents/Reports/2026-10-24-udon-null-check-t209.md`、実験UDON-NULL-T209。実験開始時の基点は `dd1a4ed2fe1f593a328b10d15b73d5e42ed1a337`、上記は結果の保存commitであり測定開始commitではない。ファイルhashと原典pathは配布時にも添付するsources台帳に保持する。生CSV・実験scene・解析コードはLabsに残す。

Unity 2022.3.22f1 / Worlds・Base SDK 3.10.5同梱U#。Windows 11 build 26200、i7-9700K、RTX 3070 Ti。Editor実Udon VM / UdonHeapで、ClientSimコンポーネント存在下。通常C# proxyの時間でも、実VRChat client測定でもない。

Playを入り直した2セッション（2026-10-24 19:33–19:35 JST）。N=128/1024、各構成5 warmup・30記録batch・2 run、時計/bool対照を含む17caseを順序入替。計16,320記録行と128意味検算行が原典の検算で成功。本repoでは資料・保存物を読み、hashを照合しただけで、再解析・再測定はしていない。バックグラウンド負荷・温度・clock推移は未統制。

## 意味と生成コードの確認範囲

GameObject、Material、Transform、VRC.Udon.UdonBehaviour、UnityEngine.Objectの5宣言型で、3方式ともC# / U# compile成功。valid / 実null / 交互 / 破棄済みを比べ、2セッションとも期待するtrue/falseに一致した。専用入力の破棄後120frame待ち、残存wrapperと実nullの違いも原典で確認している。**120frameは実験の入力準備であり、worldへ導入する待機規則ではない。**

| 生成された判定部分 | `!= null` | IsValid | 暗黙bool |
|---|---:|---:|---:|
| 派生4型 | 10命令 | 3命令 | 3命令 |
| UnityEngine.Object宣言 | 7命令 | 3命令 | 3命令 |

判定直前のcopy/PUSHから判定EXTERNまでを数え、配列取得・分岐・加算・loop制御は除外した数。3方式はそれぞれ別のEXTERNを1回呼ぶ。IsValidと暗黙boolの命令数一致から、EXTERN内部処理や実測時間の一致は結論しない。

## 性能の読み方

第2セッション、N=1024、valid GameObjectの未差引き中央値は `!= null` 3.6950、IsValid 3.1128、暗黙bool 3.0903 **ms/batch**。計時にはRun/switch、配列取得、分岐・sum加算、loop制御を含み、null判定だけの純粋な時間ではない。bool対照差引きを純粋な判定費用と呼ばない。

- validの暗黙bool / `!= null` は同条件5型で0.803–0.887。第1セッションでも同方向だった。
- validの暗黙bool / IsValidは型・runで順位が変わり、一律の優劣は識別できない。valid GameObjectの対応差中央値は+14.8ns/op、記述的bootstrap 95%区間は−40.4〜+51.7ns/op。独立中央値の大小だけで勝者を決めない。
- 実null / 破棄済みでは両セッション・両NでIsValidが短い傾向。第2セッションN=1024の対応差中央値（暗黙bool−IsValid）はそれぞれ+26〜+47 / +21〜+44ns/opと小さい。多重比較や時間相関は補正していない。

## 変更時に残す確認

変更対象の宣言型、valid / 実null / 破棄済みの分岐結果と例外、参照の取得時点・副作用をまず比較する。実clientで採用する場合は最初に破棄済み参照の意味と例外有無を確認し、必要なら同条件で再測定する。Editorの絶対時間・比率を実client値やwhole-world FPS改善率へ換算しない。Build & Test、PC client、HMD、Quest、多人数、長時間、GC量は原典でも未測定。元の「暗黙boolが最速」という直接出典はT209でも未特定。
