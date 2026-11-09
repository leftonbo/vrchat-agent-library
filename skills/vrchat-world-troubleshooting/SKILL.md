---
name: vrchat-world-troubleshooting
description: Diagnose tilted station entry, wrapped instance clocks, lost PlayerObject saves, or late-join and network event ordering problems in VRChat worlds.
---

# VRChat World の症状を切り分ける

発生するプレイヤー、参加／再入室の条件、期待値と実際の値を特定し、該当する経路を追う。

| 症状 | 確認すること |
|---|---|
| 傾いた座席に入る瞬間だけ姿勢が崩れる | [Station の設定と入場姿勢](references/station-rotation.md) |
| タイマーが負になる、期限が再入室後にずれる | [時計の起点・単位・差分](references/server-time-wraparound.md) |
| PlayerObject の保存値が初期状態に戻る | [復元イベントと既存保存形式](references/playerobject-persistence.md) |
| owner だけ値が正しい、途中参加時に初期化や表示がずれる | [送信・受信・初期化順](references/networking-lifecycle.md) |

原因の候補を一つずつ変え、症状が出た参加順や入力で結果を比べる。同期の切り分けでは送信側の値と受信側の値を別々に確認する。
