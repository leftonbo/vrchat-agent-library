---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:16:21+09:00"
status: "conditional"
runtime_revalidated: false
evidence_kinds: ["documented", "community-primary-response", "historical-community-reproduction"]
source_ids: ["WEB-LATEJOIN", "WEB-NETCOMP", "WEB-NET-ORDER", "WEB-NET-EARLY", "WEB-NET-START"]
execution_layer: "official-documents-and-versioned-community-reports"
limitations: ["Historical reports are not verified current regressions", "No multiplayer test in this import"]
---

# 同期・初期化で混同しやすい条件

## 公式資料で確認した仕様

| 症状 | 条件と確認 |
|---|---|
| 途中参加者に演出だけ届かない | 一回限りのイベントは再生されない。継続状態は同期変数から復元する設計か確認する |
| callbackで別の同期値が古い | OnVariableChangedは個別変数書き込み時、OnDeserializationは同期値適用後。複数値が揃った前提で前者を使わない |
| 配列要素の変更callbackが来ない | 配列参照が同じままの要素変更は変数自体の変更と区別する |

出典: [Late Joiners](https://creators.vrchat.com/worlds/udon/networking/late-joiners/)、[Network Components](https://creators.vrchat.com/worlds/udon/networking/network-components/)。文書で確認した仕様であり、このrepoでの複数clientテストではない。

## コミュニティの一次報告・回答

| ID | 報告と判断 |
|---|---|
| NET-ORDER | [同期送信直後のイベントの順序](https://feedback.vrchat.com/udon/p/vrchat-udon-sync-break-compatibility-due-to-networkchange): 提示されたコードへの_tau_の回答は、serializationとnetwork event間の到着順を保証しないと説明。送信順だけで受信側の値の準備を仮定しない |
| NET-EARLY | [build 1539の初期化前callback](https://feedback.vrchat.com/udon/p/1539-later-joiners-onvariablechanged-can-be-fired-before-start-if-the-object-own): 高頻度同期時のlate joinに再現手順あり。現在clientでの再現は未確認 |
| NET-START | [Start中送信の2024.4.1p3回帰](https://feedback.vrchat.com/udon/p/requestserialization-during-start-does-not-synchronise-to-late-joiners): 修正予告ありの歴史的報告。現在もStart送信が常に壊れるとは結論しない |

## 安全な調査・対処候補

owner、送信成功/byteCount、受信値、初期化完了、再入室、first join、初期inactiveの違いを必要に応じて記録する。既存の状態機械を先に読む。初期化は重複呼び出しでも破綻しない設計、受信状態の保持後に表示反映する設計等を候補とするが、特定の待ちフレーム数を全projectへ導入しない。

複数同期値の整合、イベントと状態の関係、late join・owner離脱・pool再利用を独立clientで確認する。通信ごとに新しいACK/heartbeatを追加することを既定の解決策にしない。
