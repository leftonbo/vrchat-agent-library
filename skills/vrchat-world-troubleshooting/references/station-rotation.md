---
created_at: '2026-10-22T01:21:56+09:00'
updated_at: '2026-11-09'
source_ids:
- USER-STATION
- WEB-STATION-LEGACY
- WEB-STATION
- WEB-API
- LIBRARY-POLICY-20261025
---

# 傾斜座席で入場時に姿勢が崩れるとき

Enter/Exit Transform、座席の親の回転、Seated、移動座席の Mobility と Animator の設定を確認する。位置ずれと、特定のアバターや入場姿勢で起きるねじれは個別に再現する。[VRC Station](https://creators.vrchat.com/worlds/components/vrc_station/)

通常の設定で解決せず、入場時の傾斜が原因と疑われる場合は、同じ座席で水平入場との比較を試す。過去の回避例では、専用の座席 pivot と Enter の姿勢を保存し、Enter のワールド位置を保って一時的に水平化してから UseStation を呼ぶ。共用車両や他の乗員を動かさない。

この方式を採用するなら、ローカルの OnStationEntered 後に親に対する姿勢へ戻す。過去案の「2 フレーム後」「入場失敗なら 1 秒後」は比較用の値で、着座完了を示す SDK 契約はない。退出・無効化・連続入場でも古い復元処理が次の操作を壊さないことを対象座席で確かめる。
