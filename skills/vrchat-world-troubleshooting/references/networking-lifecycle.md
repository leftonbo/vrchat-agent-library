---
created_at: '2026-10-22T01:21:56+09:00'
updated_at: '2026-10-25T14:27:43+09:00'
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

# 同期・初期化・string配列

## Start前callback

**通常の選択**

新規の同期受信処理、および初期化順の不具合を修正する処理は、ローカル参照を準備する冪等な `EnsureLocalInitialized()` を使う。Startと受信callbackの両方から呼べるようにし、受信済みの同期値を初期値で上書きしない。

まだ用意できないUI等への反映はpendingにして、参照準備後に最新状態を1回反映する。複数の同期値が揃った状態を使う処理は `OnDeserialization` から反映する。

**例外条件**

- 参照準備も複合状態も不要な単純な処理には、形式だけの初期化frameworkを増やさない。
- 既存の正常な処理は維持する。該当症状や同じ処理の改修がある場合に適用する。
- PlayerObjectの保存データはローカル参照の初期化とは分け、`OnPlayerRestored`を待って扱う。

**完了条件**

Start先行とcallback先行の両順序で状態が同じになり、初期値による受信値の消失、二重登録、古いUI反映が起きない。固定フレーム待ちで初期化完了を推測しない。

## Start中のRequestSerialization

**通常の選択**

Startからの送信を一律に禁止しない。手動同期のscene objectでは、ローカル初期化と送信値の準備が終わったownerが `RequestSerialization()` を呼ぶ。根拠のない1フレーム待ちや起動時の連続再送は付けない。

**例外条件**

- PlayerObjectの保存値初期化は `OnPlayerRestored` 後に行い、Startで保存値を既定値に戻さない。
- 非ownerは送信せず、ownership取得後に必要な状態を送る。
- 対象SDK・構成でStart直後の送信が原因と切り分けられた場合だけ、初期送信を次フレームへ移す。追加の再送loopやACKは導入しない。待機を増やす前に送信結果・owner・受信状態を読む。

**完了条件**

ownerだけが準備済みの値を送る。新規参加・途中参加に必要な状態が同期変数から復元される設計で、対象症状の修正時は送信側と受信側の値を対照して確認する。

## string同期配列のnull要素

**通常の選択**

新規の同期string配列は配列本体を生成し、未使用要素を `string.Empty` で初期化する。値を追加するAPIもnullを未使用文字列として受け取る場合は空文字へ正規化する。

**例外条件**

- nullと空文字が仕様上別の意味なら、初期化済みflag・有効件数等で区別し、意味を失う一括変換はしない。
- 既存saveやprotocolは一括変換しない。
- 同期不具合の原因をnull要素に決めつけず、配列本体・要素・同期設定・ownerを順に確認する。

**完了条件**

0件・1件・複数件の構成で初期化と更新が成立し、送信する配列に意図しないnullが残らない。これは本libraryのデータ初期化規約として採用し、特定SDKの不具合を保証する説明にはしない。

## イベントと継続状態

- 途中参加者に必要な状態は同期変数から復元する。一度だけのnetwork eventの再生に頼らない。
- serialization要求直後のeventを、受信側で同期値が揃った合図にしない。
- 複数値の整合が必要ならOnDeserializationで最新の組を表示へ反映する。OnVariableChangedは個別変更に対応する処理へ限定する。
- 配列要素の変更と配列参照の変更を分け、要素変更だけで配列自体の変更callbackが来る設計にしない。
