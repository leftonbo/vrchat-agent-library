---
created_at: '2026-12-28'
updated_at: '2026-12-28'
source_ids:
- LAB-STRING-T228
- LIBRARY-POLICY-20261025
---

# 文字列の連結方法を選ぶ

## 通常の選択

| 組み立てる文字列 | 選び方 |
|---|---|
| 全部が定数 | 1 つのリテラルか定数式にする。実行時の連結は起きない |
| 数個の断片をつなぐ短いラベル | `+` を 1 つの式で使う |
| 数値を含む行が 32 行以上並ぶ一覧 | `StringBuilder` を使い、最後に 1 回だけ `ToString()` する |
| 8 行前後の一覧 | 読みやすい方。速さが必要なら対象の文字列で測る |

PC Desktop の計測では、実行時の文字列 8 断片（56 文字）は `+` が軽く、`"Stat0: 37"` のような行は 32 行・128 行で `StringBuilder` が軽かった。数値 128 行の中央値は 1 件あたり `+` が 378 µs、再利用した `StringBuilder` が 268 µs。8 行では差がはっきりしない条件があった。

数値は `Append(int)` にそのまま渡せる。`Append` を 1 つずつ書くか、つなげて書くかは読みやすさで選ぶ。どちらも呼び出し回数は同じで、速さの順位は条件によって入れ替わった。

## 選択例

短いラベルは、`StringBuilder` へ置き換えずにこのまま使う。

```csharp
m_Label.text = playerName + " / " + teamName;
```

統計画面のような長い一覧は、同じ表示のまま `StringBuilder` へ置き換える候補になる。

```csharp
// using System.Text;
private StringBuilder m_StatsBuilder;

private void Start()
{
    m_StatsBuilder = new StringBuilder(2048); // 想定する最大の文字数に合わせる
}

// 変更前
private string BuildStatsPlus(string[] labels, int[] values)
{
    string text = "";
    for (int i = 0; i < labels.Length; i++)
        text += labels[i] + ": " + values[i] + "\n";
    return text;
}

// 変更後。labels と values は同じ長さで渡す
private string BuildStats(string[] labels, int[] values)
{
    m_StatsBuilder.Clear();
    for (int i = 0; i < labels.Length; i++)
        m_StatsBuilder.Append(labels[i]).Append(": ").Append(values[i]).Append("\n");
    return m_StatsBuilder.ToString();
}
```

## 比較が意味を持たない例

`"HP" + ": " + "100"` のように全部が定数の式は、コンパイル時に 1 つの文字列へまとまる。これと `StringBuilder` を比べても、完成済みの文字列のコピーと、実行時の組み立てを比べたことにしかならない。連結方法を比べるときは、実際と同じく実行時に決まる文字列や数値を入力にする。

## 例外条件

- 表示する値が変わっていないなら、組み立て自体を省く方を先に検討する。
- 再利用する `StringBuilder` は、組み立ての途中で別の処理から使わない。複数の表示を並行して作る場合は分ける。
- 小数や桁区切りなどの書式指定、ローカライズ、装飾タグを含む文字列は、上の行数の目安に当てはめず、その文字列で比べる。

## 完了条件

- 空の一覧、1 行、最大行数、負の数で、変更前後の文字列が末尾の改行まで完全に一致する。
- 速さが目的なら、実際の行数と更新頻度で前後を比べる。画面の更新が重い場合は、連結とは別に、テキストの反映とレイアウトの時間も測る。
