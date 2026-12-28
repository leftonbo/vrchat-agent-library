---
name: vrchat-world-verification
description: Run repeatable ClientSim scenarios and diagnose VRChat world-space button hits, UI occlusion, and layer passthrough. Use for verification in a Unity world, excluding layout authoring and network delivery claims.
---

# VRChat ワールドの操作検証

## 導入

Unity 2022.3 と VPM の Worlds SDK が解決済みのプロジェクトで使う。テンプレートのコピー先またはライブラリ正本から [導入スクリプト](scripts/Install-WorldVerification.ps1) を PowerShell 7 で実行する。隣の udonsharp-authoring に共通の台帳処理が必要。独立した Skill 本文だけの配置からは正本の導入スクリプトを使う。

```powershell
./.agents/skills/vrchat-world-verification/scripts/Install-WorldVerification.ps1 -ProjectPath . -WhatIf
./.agents/skills/vrchat-world-verification/scripts/Install-WorldVerification.ps1 -ProjectPath .
```

## 選択した Canvas の検査

1. 対象 project と scene、未保存の編集を確認する。メニューを閉じた通常操作が対象。操作用 Canvas を選んで Agents > World Verification > Audit Selected Canvas を実行する。
2. Edit Mode は構成と正面2mからの物理判定、Play はさらに uGUI を検査する。画面内のボタンの左右と中央を調べる。作品の想定位置は [WorldUiAudit.Check](assets/Editor/WorldUiAudit.cs) に Canvas と名前付き View を渡して指定する。Desktop の視点、VR の左右の手元を分ける。位置はワールド座標。レイの起点が障害物の内側なら別の位置でも試す。
3. CLEAR は物理経路の予測、PASS uGUI はその点での仮想カメラによるヒット結果。FAIL は経路や構成の問題、REVIEW は無効なボタン、操作距離に依存する物体、未確認の条件など。対象を特定して実際の入力と結果を照合する。レイヤーを自動変更しない。マスク、別 Canvas、透明な画像、子のクリック処理にも注意する。
4. [レイヤー](https://creators.vrchat.com/worlds/layers/)と [UIShape](https://creators.vrchat.com/worlds/components/vrc_uishape/) の仕様、導入 SDK の ClientSimRaycaster と ClientSimInputModule を照合する。ユーザー層は Scene Descriptor の Interact Passthrough を使う。移動する物体、別カメラ、特殊なレイキャスター、VR の手が壁を越える場合は実測する。

各視点で同じ UIShape の Button を横幅の 10%、50%、90% の3点で検査する。
`SUMMARY Button` は検査した Button 数（checked）、検査できなかった Button 数（skipped）、対象外の操作部品数（unsupported）を示す。
Physics と uGUI は全視点の検査点を数える。
Slider、Toggle、ScrollRect などは `REVIEW` で型と階層を確認し、入れ子の UIShape は別に検査する。
`PASS uGUI` でもクリックは実行しないので、ClientSim と実機でそれぞれ操作し、意図した処理が動くか確かめる。

## 作品別シナリオ

`Assets/App/Tests/Editor/` の Editor コードで [IWorldScenario](assets/Editor/ClientSimRun.cs) を実装する。名前空間は TonboWorkshop.WorldVerification。引数なしの公開コンストラクターと ScenePath に副作用を持たせない。作品側の Agents メニューから ClientSimRun.Start<T>() を呼び、返された実行フォルダーを記録する。

- Steps は最初に作品の準備完了を待ち、操作と状態確認を別々の CheckStep にする。Poll は Editor 更新ごとに呼ばれる。待機中は false、完了時は true、失敗は例外。既定は各30秒。初回だけ行う操作を繰り返さない。
- Cleanup で変更した設定を戻す。途中停止や対象の破棄にも対応する。実行中の Play に接続すると自動終了しない。中断は Agents > World Verification > Cancel Run。
- `LocalOnly/WorldVerification/<id>/` の steps.txt と result.txt、UI 検査の ui.txt を区別する。実行IDが違う結果や終了記録のないものを合格扱いしない。シナリオから Check を使うときは返された各行を自分で保存し、FAIL や未確認を判定する。個人情報や認証情報を出力しない。
- 連続 Play と中断後の復元を確認する。ClientSim の結果と実機・複数人の結果を分ける。

### ClientSim の初回警告

`ClientSimRun` は、自分で開始した Play で初回警告が表示されたとき、シナリオを始める前に SDK の Accept と同じ処理で閉じる。受諾した実行の steps.txt には `ClientSim startup warning accepted` が残る。手動 Play や実行中の Play への途中接続で警告が表示された場合は、人が Accept を押す。

独自の Editor 検証コードで同じ処理を行う場合は、Play を開始した時点で所有権を記録し、その実行の初期化中だけ [ClientSimRun の処理](assets/Editor/ClientSimRun.cs) を参考にする。

1. ClientSim とローカルプレイヤーを待つ。SDK の `ClientSimMenu.GetDisplayedPage()` でページを確認し、起動待機ページなら表示が切り替わるのを待つ。設定不備のページが出た場合は SDK 設定を確認する。
2. `WARNING_PAGE` が表示中で、ClientSim のカメラスタックにカメラが作られてから `WarningAccepted()` を一度呼ぶ。メニューの Canvas には先にプレイヤーのカメラが割り当てられる場合がある。SDK を更新したときは、準備状態の判定と Accept の挙動を導入版で確認する。
3. 通常の Pause メニューは `Hide Menu On Launch` など既存の SDK 設定に従う。Worlds SDK 3.10.5 では Accept の結果が Unity の起動中に共有されるため、検証で受諾した後は同じ Editor の手動 Play にも初回警告は再表示されない。初回警告ありの確認には、新しい Editor プロセスを使う。
