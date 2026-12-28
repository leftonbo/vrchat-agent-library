---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-25T13:31:09+09:00"
category: "provenance"
---

# 出典と取り込み元

全件の読取日・原典path・hash・対象commitは[sources.json](sources.json)。取り込み済み14ファイルの原文hashは[import-manifest.json](import-manifest.json)。取り込み時のcopy比較記録はローカル専用の `LocalOnly/import-audits/` に保管し、共有内容の検証には含めない。

ローカル原典のsnapshot_commitは今回読んだファイルを固定できる保存済みcommit。実験開始commitや計測日時とは別。Labsの生データ/Unity資産は移動・複製していない。原典の確認はgit show <snapshot_commit>:<path>で行える。共通repo側の文書編集を、原典の再測定として扱わない。

| ID | 根拠の種類 | 原典 |
|---|---|---|
| LOCAL-AUTHORING | local-git-snapshot | `World-Itagashi` @ `a28be6e1ca88fc1727686088754695e6908a3975` |
| LOCAL-UI | local-git-snapshot | `VRCWorld-HotPlateSurvival` @ `829b4ce631a5bab190e17c1fbee4a0522c2f3c21` |
| LAB-MEMBER | local-git-snapshot | `VRCWorld-TonboUdonLabs` @ `dd1a4ed2fe1f593a328b10d15b73d5e42ed1a337` |
| LAB-SHARED | local-git-snapshot | `VRCWorld-TonboUdonLabs` @ `dd1a4ed2fe1f593a328b10d15b73d5e42ed1a337` |
| LAB-INTERDATA | local-git-snapshot | `VRCWorld-TonboUdonLabs` @ `dd1a4ed2fe1f593a328b10d15b73d5e42ed1a337` |
| LAB-PERSISTENCE | local-git-snapshot | `VRCWorld-TonboUdonLabs` @ `dd1a4ed2fe1f593a328b10d15b73d5e42ed1a337` |
| USER-STATION | user-report | 本依頼のユーザー報告 |
| USER-TIME | user-report | 本依頼のユーザー報告 |
| WEB-SKILLS | official-documentation | [Build skills](https://learn.chatgpt.com/docs/build-skills) |
| WEB-STATION | official-documentation | [VRC Station](https://creators.vrchat.com/worlds/components/vrc_station/) |
| WEB-STATION-TWIST | community-reproduction | [Lower/upper body twists in moving stations for desktop](https://feedback.vrchat.com/bug-reports/p/lower-upper-body-twists-in-moving-stations-for-desktop) |
| WEB-STATION-POSE | community-reproduction | [Wrong behavior in desktop when entering upright in stations](https://feedback.vrchat.com/vrchat-ik-20/p/wrong-behavior-in-desktop-when-entering-upright-in-stations) |
| WEB-API | official-documentation | [VRChat API: Networking](https://udonsharp.docs.vrchat.com/vrchat-api/#networking) |
| WEB-TIME-PHI | community-reproduction | [メモ GetServerTimeInSecondsの結果を引き算してはいけない](https://phi16.hatenablog.com/entry/2025/01/08/023655) |
| WEB-TIME-REPORT | community-report | [Networking.GetServerTimeInMilliseconds odd behavior](https://feedback.vrchat.com/udon/p/networkinggetservertimeinmilliseconds-odd-behavior) |
| WEB-TIME-DOCREQUEST | community-report | [Document GetServerTimeInSeconds wrapping](https://feedback.vrchat.com/sdk-bug-reports/p/document-getservertimeinseconds-wrapping) |
| WEB-NETCOMP | official-documentation | [Network Components](https://creators.vrchat.com/worlds/udon/networking/network-components/) |
| WEB-LATEJOIN | official-documentation | [Late Joiners and Sync Issues](https://creators.vrchat.com/worlds/udon/networking/late-joiners/) |
| WEB-NET-ORDER | community-primary-response | [VRChat Udon Sync break Compatibility](https://feedback.vrchat.com/udon/p/vrchat-udon-sync-break-compatibility-due-to-networkchange) |
| WEB-NET-EARLY | community-reproduction | [Later-Joiner OnVariableChanged before Start](https://feedback.vrchat.com/udon/p/1539-later-joiners-onvariablechanged-can-be-fired-before-start-if-the-object-own) |
| WEB-NET-START | historical-community-reproduction | [RequestSerialization during Start late joiners](https://feedback.vrchat.com/udon/p/requestserialization-during-start-does-not-synchronise-to-late-joiners) |
| WEB-ARRAY-NULL | community-suggestion | [Is array cannot be synced?](https://ask.vrchat.com/t/is-array-cannot-be-synced/22863) |
| WEB-DATALIST | official-documentation | [Data Lists](https://creators.vrchat.com/worlds/udon/data-containers/data-lists/) |
| WEB-NETVARS | official-documentation | [Network Variables](https://creators.vrchat.com/worlds/udon/networking/variables/) |

UIはHotPlateと新規worldセットアップテンプレートで一致。authoringはユーザー領域・Itagashi・HotPlateで13ファイル一致。ユーザー領域自体に確認済みのrelease履歴はないため、内容が一致するworldのcommitを併記する。

licenseの新規付与は行っていない。自作Skillと同梱コードはそのまま取り込み、外部汎用Skillsは取り込まない。外部ページはリンクと独自要約だけとし、コード/画像/記事全文を配布しない。

## T209 nullチェックの追加

LAB-NULL-T209: VRCWorld-TonboUdonLabs `626f732055ad53ae8eb2dbf33cbf61af46030d95` の `Documents/Reports/2026-10-24-udon-null-check-t209.md` と保存証跡。測定は2026-10-24のSDK 3.10.5 / Unity 2022.3.22f1 Editor Udon VM。保存commitと実験開始時の基点を区別する。今回の共通repo作業は原典読取・hash照合であり、再解析・再測定ではない。[指針と限界](../skills/udon-performance-reference/references/null-checks-t209.md)。

## T486 毎フレーム更新・T228 文字列連結の追加（2026-12-28）

- LAB-UPDATE-T486: VRCWorld-TonboUdonLabs `19a992ad451d79add70eca1eec7479973c3259e2` の `Documents/Reports/2026-12-20-udon-update-dispatch-t486.md` と保存証跡。[指針](../skills/udon-performance-reference/references/update-dispatch-t486.md)、[根拠記録](evidence/udon-performance-reference/references/update-dispatch-t486.md)。
- LAB-STRING-T228: 同 `c0a644af9a565d07175442ca33f51af82bc90280` の `Documents/Reports/2026-10-27-udon-string-build-t228.md` と保存証跡。[指針](../skills/udon-performance-reference/references/string-build-t228.md)、[根拠記録](evidence/udon-performance-reference/references/string-build-t228.md)。

どちらも保存済みの生CSVを原典の解析コードで再集計し、保存済みの集計と一致することを確認した。Unity・クライアントでの再計測はしていない。生データと実験sceneはLabsに残す。

## レビュー時の追記

- WEB-STATION-LEGACY: [VRChat 技術メモ帳: VRC_Station](https://vrcworld.wiki.fc2.com/wiki/VRC_Station)。最終更新表示2019-09-02。水平入場→傾ける手順を記した過去資料。現在版での回避効果は未検証。
- WEB-STATION-REDESIGN: [Station更新要望](https://feedback.vrchat.com/feature-requests/p/create-a-new-version-of-vrcstation)。要望本文2024-04-03、直立していない座席へのコメント2026-03-11。投稿者の経験と公式仕様を区別する。
- CHAT-STATION: 補足会話 `6ad8e982-b788-83ee-b580-f947d4c04fcb`。本文取得不具合のため利用者提供の回答本文を参照し、外部URLを直接確認。会話の推論・実装例を検証結果として扱わない。

初期取り込みhashは保持する。今回からの意図した変更は [改訂台帳](import-revisions.json) に初期hash・現在hash・理由を記録する。上記のcopy一致確認は初期時点の記録であり、共通repoで改訂した文書が今も原本一致するという意味ではない。

## MassiveMedalPusherのUI Skill収録確認（2026-10-25）

共通repoには [vrchat-ui-authoring-guidelines](../skills/vrchat-ui-authoring-guidelines/SKILL.md) を初期commitから収録済み。LOCAL-UI-MMPとしてWorld-MassiveMedalPusher `44f0393a1fac05e09edfd425e66d4cfbc4e684de` の `.agents/skills/vrchat-ui-authoring-guidelines/SKILL.md` を読取り・hash照合し、共通repoの `a3059d7` 時点と差分比較した。原文一致ではなく、主要チェック項目が既にあることの確認である。

- 両版ともWorld Space Canvas、GraphicRaycaster/VRCUiShape、trigger BoxCollider、SDK material選択、Selectable Navigation=None、ScrollRect感度0を扱う。
- MassiveMedalPusher版には、audit-onlyは読取専用、対象hierarchyの限定、Editor利用不可時の報告、unity-skills利用が明記されている。共通版の使用時も対象projectと依頼の権限・手順を優先する。
- 共通版には意図したcustom Materialの保持、project承認済みEditor手段、兄弟Skillへの参照、Editor/ClientSimと実client/HMDの確認層分離がある。これらをMassiveMedalPusher版で上書きしない。

「未収録なら取り込む」という依頼に対し、既存Skillを維持して照合結果を記録した。別名・二重copyの追加、両版の自動同期、MassiveMedalPusherや他worldへの変更は行っていない。これは文書内容の確認で、実際のUIやruntime動作の検証ではない。初期取り込み元LOCAL-UIとそのhash台帳は維持する。

## 採用手順と根拠の配置

[17項目の採用](guidance-decisions.md)により、利用側は通常・例外・完了条件を正本とする。測定値・実機未検証の注記・根拠metadataは[根拠資料](evidence/index.md)へ移し、sources.jsonのreference_evidenceで元commit・hash・metadataを保持する。WEB-PLAYEROBJECTは復元完了のAPI契約、LIBRARY-POLICY-20261025は承認されたlibrary方針を表し、両者を測定結果として扱わない。

## 2026-11-09 の再確認

SDK-WORLDS-3106 は解決済み com.vrchat.worlds 3.10.6 の静的確認。追加 API、同期方式の補正と兄弟への書き込み、通常 scene の列挙、旧 Prefab/scene の移行処理のファイル hash を sources.json に記録した。公開文書 WEB-USHARP-EDITOR の 0.x モデルと WEB-USHARP-MIGRATION の 1.0 以降の差、および WEB-USHARP-MODES、WEB-UNITY-PREFAB は [SDK reference](../skills/udonsharp-authoring/references/current-sdk.md) に対応する。WEB-UISHAPE は UI の入力設定と症状別の対処を区別するために参照した。

USER-SYNC-UI-20261109 は制作経験に基づくレビュー。新規 RPC 専用の Manual、Continuous の通信負荷を考慮した選択、ScrollRect の感度と移動入力の競合を利用手順に反映した。3.10.6 の同期モード補正と ObjectSync 同居時の警告は SDK ソースで確認できる。通信量や実機入力の観測とは区別する。

## ClientSim の初回警告（T664）

SDK-WORLDS-3105-CLIENTSIM-MENU は、同梱 prefab の Accept ボタンと `WarningAccepted()` の接続、ページの切替、カメラの準備、Unity の `SessionState` への受諾記録を確認した SDK 3.10.5 のソース。公式の [ClientSim Menu](https://creators.vrchat.com/worlds/clientsim/systems/runtime/menu/) はページの役割、[SDK 3.7.6 リリースノート](https://creators.vrchat.com/releases/release-3-7-6/#client-sim) は `Hide Menu on Launch` の適用条件を説明する。受諾後の表示範囲は対象 SDK の実装を参照する。
