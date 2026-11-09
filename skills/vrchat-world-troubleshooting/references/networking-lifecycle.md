---
created_at: '2026-10-22T01:21:56+09:00'
updated_at: '2026-11-09'
source_ids:
- WEB-LATEJOIN
- WEB-NETCOMP
- WEB-NET-ORDER
- WEB-NET-EARLY
- WEB-NET-START
- WEB-ARRAY-NULL
- WEB-PLAYEROBJECT
- LIBRARY-POLICY-20261025
---

# 同期と初期化の切り分け

1. 対象が owner、通常参加者、途中参加者のどれかを確認する。継続状態は同期変数から復元する。以前の一度限りのイベントは途中参加者に再生されない。
2. Manual なら、送信時の owner、更新値、RequestSerialization の順序と送信結果を見る。Start での送信失敗を疑うときは準備済みの送信と比較する。遅延や再送を加える前に原因を絞る。
3. 受信時に複数の値が揃っている必要がある処理は OnDeserialization で反映する。個々の変数変更や直後の network event は、組全体が届いた合図にはならない。配列の要素変更と参照変更も区別する。
4. 参照準備前の受信が確認できたら、必要な参照を両方の入口で準備するか、準備後に最新値を反映する。Start で受信済みの値を上書きしない。PlayerObject の永続値は当該プレイヤーの OnPlayerRestored を待つ。
5. 配列で送信が失敗する場合は配列本体の初期化、要素、owner、同期設定を確認する。未使用文字列を空文字にする方法は既存データの意味と整合する場合に試す。null 要素だけで失敗するという一般則は確立していない。

同じ参加順で送信値・受信値・表示がどこから異なるかを再確認する。[Network Components](https://creators.vrchat.com/worlds/udon/networking/network-components/)・[Late Joiners](https://creators.vrchat.com/worlds/udon/networking/late-joiners/)
