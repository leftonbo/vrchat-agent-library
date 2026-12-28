# 根拠資料（保守用）

利用側へ配置していた9 referenceの根拠記録を、共通repo `05717148ed2f3906f4ad6be2734f521914504a0c` 時点から内容を変えずに保存した。以下は過去の出典・測定・調査の記録であり、現在の実装手順の正本ではない。

採用した手順は各Skill、17項目の対応は[採用決定](../guidance-decisions.md)を読む。元のmetadata・測定日・限界は[sources台帳](../sources.json)のreference_evidenceにも保持する。

| 利用側reference | 根拠記録 |
|---|---|
| [skills/udon-performance-reference/references/interdata-t174.md](../../skills/udon-performance-reference/references/interdata-t174.md) | [元の記録](udon-performance-reference/references/interdata-t174.md) |
| [skills/udon-performance-reference/references/member-access.md](../../skills/udon-performance-reference/references/member-access.md) | [元の記録](udon-performance-reference/references/member-access.md) |
| [skills/udon-performance-reference/references/null-checks-t209.md](../../skills/udon-performance-reference/references/null-checks-t209.md) | [元の記録](udon-performance-reference/references/null-checks-t209.md) |
| [skills/udon-performance-reference/references/shared-data-and-dictionary.md](../../skills/udon-performance-reference/references/shared-data-and-dictionary.md) | [元の記録](udon-performance-reference/references/shared-data-and-dictionary.md) |
| [skills/udonsharp-authoring/references/current-sdk.md](../../skills/udonsharp-authoring/references/current-sdk.md) | [元の記録](udonsharp-authoring/references/current-sdk.md) |
| [skills/vrchat-world-troubleshooting/references/networking-lifecycle.md](../../skills/vrchat-world-troubleshooting/references/networking-lifecycle.md) | [元の記録](vrchat-world-troubleshooting/references/networking-lifecycle.md) |
| [skills/vrchat-world-troubleshooting/references/playerobject-persistence.md](../../skills/vrchat-world-troubleshooting/references/playerobject-persistence.md) | [元の記録](vrchat-world-troubleshooting/references/playerobject-persistence.md) |
| [skills/vrchat-world-troubleshooting/references/server-time-wraparound.md](../../skills/vrchat-world-troubleshooting/references/server-time-wraparound.md) | [元の記録](vrchat-world-troubleshooting/references/server-time-wraparound.md) |
| [skills/vrchat-world-troubleshooting/references/station-rotation.md](../../skills/vrchat-world-troubleshooting/references/station-rotation.md) | [元の記録](vrchat-world-troubleshooting/references/station-rotation.md) |

## 移行後に追加した記録

次の2件は旧referenceからの移行ではなく、2026-12-28に新しく作った記録。原典の生データは複製せず、固定commitとhashで参照する。

| 利用側reference | 根拠記録 |
|---|---|
| [skills/udon-performance-reference/references/update-dispatch-t486.md](../../skills/udon-performance-reference/references/update-dispatch-t486.md) | [T486の記録](udon-performance-reference/references/update-dispatch-t486.md) |
| [skills/udon-performance-reference/references/string-build-t228.md](../../skills/udon-performance-reference/references/string-build-t228.md) | [T228の記録](udon-performance-reference/references/string-build-t228.md) |

Stationの2frameと入場復旧期限1秒、null判定の既定形、string配列の空文字初期化等はユーザーが承認したlibraryの方針。上の記録やSDKがその全てを保証したという扱いにはしない。

## ClientSim の初回警告（T664、2026-12-28）

- ソース確認。Worlds SDK 3.10.5 の Accept ボタン、受諾処理、カメラの準備順、Unity セッションへの保存を照合した。[確認した SDK ファイル](../sources.md#clientsim-の初回警告t664)
- Editor / ClientSim の実行確認。Windows の Unity 2022.3.22f1、Worlds SDK 3.10.5 の隔離プロジェクトで [検証シナリオ](../../distribution/tests/WorldVerificationFixture.cs) を実行した。起動待機 0.5 秒、`Hide Menu On Launch` はオフ。手動 Play 相当では検証ランナーを使わず、Editor API から Play を開始した。
- 変更前は、ツールが開始した Play でも警告が表示されたままでシナリオが失敗した。変更後は初回の手動 Play 相当と途中接続で警告が残り、ツールが開始した Play でだけ受諾ログが一度出て警告が閉じた。同じ Editor の再実行とその後の手動 Play 相当では、通常の Pause メニューが表示された。UI 検査と、意図したタイムアウト・例外・中断の後始末も通過した。新しい Unity プロセスでも同じ結果を確認した。
- 警告の表示は ClientSim のページと Canvas の状態から判定した。Game ビューの画像、VRChat クライアント、既存ワールドへの適用は検証対象外。
