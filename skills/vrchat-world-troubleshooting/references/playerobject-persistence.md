---
created_at: '2026-10-22T01:21:56+09:00'
updated_at: '2026-11-09'
source_ids:
- LAB-PERSISTENCE
- WEB-PLAYEROBJECT
- LIBRARY-POLICY-20261025
---

# PlayerObject の値が再入室後に戻る場合

1. 復元対象の synced field と同じ GameObject に VRCEnablePersistence があり、そのオブジェクトが PlayerObject またはその子であることを確認する。
2. 対象プレイヤー、owner、復元時の値とその後の書き込み元を追う。対象プレイヤーの OnPlayerRestored を待って永続値を読み書きする。Start の初期化で復元値を上書きしていないか確認する。
3. 同じプレイヤーが再入室し、対象の値を再読込できたかで判断する。送信成功や使用量は復元の確認にはならない。

保存形式を変えるときは、既存の型・参照、旧データの読み込みと初回の既定値を扱う。独立した少数の値は名前付き field、同型で繰り返すデータは配列が候補になる。配列への変更を保存不具合の初手にしない。[PlayerObject](https://creators.vrchat.com/worlds/udon/persistence/player-object/)
