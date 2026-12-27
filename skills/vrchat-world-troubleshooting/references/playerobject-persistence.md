---
created_at: '2026-10-22T01:21:56+09:00'
updated_at: '2026-12-28'
source_ids:
- LAB-PERSISTENCE
- WEB-PLAYEROBJECT
- WEB-NETVARS
- LIBRARY-POLICY-20261025
---

# 再入室や途中参加で保存値が違うとき

保存先が PlayerObject の同期変数か、PlayerData のキーかを、値を書き込むコードで確認する。

[OnPlayerRestored](https://creators.vrchat.com/worlds/udon/graph/event-nodes/#onplayerrestored) は対象者の PlayerData と PlayerObject の読み込み後に届く。
[保存データがなくても届く](https://creators.vrchat.com/worlds/udon/persistence/player-data/#best-practices)ので、通知だけでキーの有無は判断できない。
`Start` や `OnPlayerJoined` などで復元前に書いた値は、[PlayerObject](https://creators.vrchat.com/worlds/udon/persistence/player-object/#loading-persistent-user-data) でも [PlayerData](https://creators.vrchat.com/worlds/udon/persistence/player-data/#events) でも保存データの到着時に上書きされることがある。
どちらも対象者の通知を待って読み書きする。

## PlayerObject の同期変数

同期変数を持つ UdonBehaviour が PlayerObject 本体か子にあり、同じ GameObject に `VRCEnablePersistence` があるか確認する。
各プレイヤーが自分用の複製の [owner](https://creators.vrchat.com/worlds/udon/persistence/player-object/#ownership) になる。
同期する UdonBehaviour を持つ子も同じ owner で、所有権は移譲できない。
復元通知の `player` と複製の owner が一致するか確かめる。
[同期変数を更新できるのは owner だけ](https://creators.vrchat.com/worlds/udon/networking/ownership/#how-ownership-works)で、[Manual](https://creators.vrchat.com/worlds/udon/networking/variables/#how-synced-variables-work) なら変更後に `RequestSerialization()` を呼ぶ。

保存形式を変えるときは、既存の型・参照、旧データの読み込みと初回の既定値を扱う。独立した少数の値は名前付き field、同型で繰り返すデータは配列が候補になる。配列への変更を保存不具合の初手にしない。

## PlayerData のキー

参加者ごとの値を読めるが、[書き込めるのは自分のデータだけ](https://creators.vrchat.com/worlds/udon/persistence/player-data/#mutators)。
[PlayerData は UdonBehaviour の同期設定に依存せず自動同期される](https://creators.vrchat.com/worlds/udon/persistence/player-data/#networking)。
ワールド内の各 UdonBehaviour がキーを共有するため、同じキーに書く別の処理も探す。

以下は UdonSharp の `public override void OnPlayerRestored(VRCPlayerApi player)` の本体に入れる個別の例。
`VRC.SDKBase`、`VRC.SDK3.Persistence`、`UnityEngine` を使う。

### 復元後に GetInt が 0 を返す

[GetInt](https://creators.vrchat.com/worlds/udon/persistence/player-data/#accessors) はキーがないときも型が違うときも 0 を返す。
`TryGetInt` が成功したら 0 もそのまま使い、失敗したら次の二例でキーと型を調べる。

```csharp
int score;
bool ok = PlayerData.TryGetInt(player, "score", out score);
Debug.Log(ok ? "int=" + score : "整数を取得できません");
```

### 初回にキーが作られない

[HasKey](https://creators.vrchat.com/worlds/udon/persistence/player-data/#queries) が false ならキーは未作成。
書き込み側とキー名が一致するか確かめる。
初期値を保存する設計なら、自分のキーがない場合だけ書く。

```csharp
if (player.isLocal && !PlayerData.HasKey(player, "score"))
    PlayerData.SetInt("score", 10);
```

### キーはあるのに整数を読めない

`TryGetType` はキーがなければ false を返す。
成功したら保存型と `int` を比べる。
例えば旧形式が文字列なら、既定値で上書きせず `TryGetString` で読み、整数への移行方法を決める。

```csharp
System.Type savedType;
if (PlayerData.TryGetType(player, "score", out savedType) && savedType != typeof(int))
    Debug.LogWarning(savedType);
```

### 途中参加すると他人の得点が自分と同じになる

入室した側には自分を含む全員分、先にいた側には参加者分の復元通知が届く。
`Networking.LocalPlayer` を毎回読んでいないか、`isLocal` で他人を除外していないか確認する。
通知の `player` で読み、その人の表示欄に反映する。
復元後の変更も追う場合は [OnPlayerDataUpdated](https://creators.vrchat.com/worlds/udon/persistence/player-data/#events) の `player` で同じ欄を更新する。

```csharp
int score;
if (PlayerData.TryGetInt(player, "score", out score))
    Debug.Log(player.playerId + "=" + score);
```

## 復元の確認

同じ人が再入室し、退出前の値、復元時の値、その後の書き込み元と表示値を比べる。
送信成功や使用量だけで復元できたと判断しない。
