---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:16:21+09:00"
status: "conditional"
runtime_revalidated: false
evidence_kinds: ["documented", "community-reproduction", "community-report", "user-report"]
source_ids: ["USER-TIME", "WEB-API", "WEB-TIME-PHI", "WEB-TIME-REPORT", "WEB-TIME-DOCREQUEST", "WEB-NETCOMP"]
execution_layer: "official-documentation-and-external-observation"
limitations: ["Current client wrap and delta behavior not retested", "Internal algorithm and unlimited elapsed-time horizon not guaranteed"]
---

# サーバータイムの負値と周回

## 確認できたこと

[公式API表](https://udonsharp.docs.vrchat.com/vrchat-api/#networking)は、GetServerTimeInMillisecondsがint、GetServerTimeInSecondsがdouble、CalculateServerDeltaTimeが秒timestamp間の差分APIであることを記載する。intからdoubleへの見かけの型変更だけでは非周回時計と判断できない。

[phi16の調査記事](https://phi16.hatenablog.com/entry/2025/01/08/023655)は周回の観測動画へのリンクと観察用コードを掲載している。記事内の内部処理・境界値は推定を含む。今回そのコード/動画の実行・再現は行っていない。

[負値の公開報告](https://feedback.vrchat.com/udon/p/networkinggetservertimeinmilliseconds-odd-behavior)は再入室等に伴う符号差を報告するが、取得時の状態はneeds more information。[周回の文書化要望](https://feedback.vrchat.com/sdk-bug-reports/p/document-getservertimeinseconds-wrapping)もtrackedであり、投稿者の内部実装の説明を公式保証として採用しない。

## 症状と注意

負値を未初期化のsentinelにすると有効な時刻を拒否する可能性がある。単純な `now >= deadline` や巨大な差を通常の経過時間として扱う実装は、周回を考慮しているか調べる。DeserializationResult.sendTimeの負値は起動時刻基準による別の現象であり、この周回と混同しない。

## 対処の出発点

秒timestamp同士の差分は公式のCalculateServerDeltaTime(now, previous)を候補にする。引数順、起点の共有方法、負値の扱い、時計の単位を確認する。負値を0へclamp、Abs、正値へmaskする変更は連続性を失うので一律の修正にしない。

長期間・複数周回を無制限に解決するAPIとは確認していない。記事の推定アルゴリズムや「約半数」「約25日」を全clientの保証へ変えない。起動・joinが0始まり、符号が滞在中不変、全clientに完全同時刻という仮定も採用しない。

## 未検証と次の確認

現在SDK/clientで正→負境界と負→正境界、通常/負値起点、late joinでの起点復元、期限/経過の判定を分けて確認する。境界値を注入した算術テスト、ClientSim、実client時計の検証は別結果として残す。今回API表と原投稿を読んだ段階で、runtime修正コードは提供していない。
