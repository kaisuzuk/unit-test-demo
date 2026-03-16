# 単体テスト対象の抽出ガイド

## 1. このドキュメントの目的

このドキュメントは、学習用プロジェクトにおいて

- 「観測可能な振る舞い」をどう捉えるか
- fat MVC の Service から、何を単体テスト対象として切り出すべきか
- 今回の `OrderPricingCalculator` / `OrderPlacementPolicy` 抽出が、なぜ妥当なのか

を後から振り返れるように整理したものです。

本プロジェクト全体の目的は [project_context.md](./project_context.md) にある通り、

1. 最初に fat MVC を作る
2. そこから Hexagonal / Functional / Functional Core に寄せていく
3. その過程でテスタビリティや責務分離の違いを理解する

ことです。

そのため、このドキュメントは「今の設計をどう責めるか」ではなく、
**今の設計から、どのように次の学習段階へ進むか** を説明するものです。

---

## 2. まず結論

### 2.1 private メソッドのままなら実装詳細

`OrderService` の中で

- `private decimal CalculateLineTotal(...)`
- `private bool CanPlaceOrder(...)`

のように切り出しただけなら、それは `OrderService` の内部手順です。  
この場合は **実装詳細** です。

`OrderService` を SUT とする限り、これらを直接テスト対象にしてはいけません。

### 2.2 独立した責務として抽出したら、別の SUT になる

一方で、たとえば

- `OrderPricingCalculator`
- `OrderPlacementPolicy`
- `InventoryAdjustmentPolicy`

のように、**単独の責務を持つ別クラス** として抽出した場合は話が変わります。

このとき、そのクラス自身を SUT と見れば、
その public API はそのクラスにとっての **観測可能な振る舞い** です。

つまり重要なのは、

- `public` にしたかどうか
- `private` を無理やり外に出したかどうか

ではなく、

- **そのロジックが独立した責務として成立しているか**
- **SUT の境界をどこに置くか**

です。

---

## 3. 「観測可能な振る舞い」とは何目線か

「観測可能」という言葉は、アプリ全体から見て観測可能という意味ではありません。  
**その単体の利用者から見て観測可能か** という意味です。

### 3.1 `OrderService` を SUT にする場合

この場合に観測可能なのは、たとえば:

- `CreateOrderAsync(...)` の戻り値
- 例外
- 保存された注文

です。

逆に、

- 途中でどの `private` メソッドを呼んだか
- 何段階で計算したか

は観測可能ではありません。

### 3.2 `OrderPricingCalculator` を SUT にする場合

この場合に観測可能なのは、たとえば:

- `Calculate(...)` に何を渡したら
- どの line total / total amount が返るか

です。

これは十分に観測可能です。

---

## 3.5 AAA パターンでどう整理するか

このプロジェクトのテストは、基本的に **AAA パターン** で書く想定です。

- `Arrange`
  - テスト対象を動かすための前提を用意する
  - 入力データ、フェイク依存、初期状態を作る
- `Act`
  - テスト対象の public API を 1 回実行する
- `Assert`
  - 戻り値、例外、状態変化を確認する

### 3.5.1 何が AAA に反するのか

よくある崩れ方は次です。

- `Act` が複数回ある
- `Assert` のために途中で別の操作を挟む
- `Arrange` の中に検証が混ざる
- 1 テストで複数の振る舞いを同時に確認する

AAA の目的は見た目の作法ではなく、
**テストの意図を 1 本ごとに読み取りやすくすること** です。

### 3.5.2 今のテストコードは AAA に沿っているか

結論として、今のテストコードは **概ね AAA に沿っています**。

- [OrderPricingCalculatorTests.cs](../tests/UnitTestDemo.Api.Tests/Services/OrderPricingCalculatorTests.cs)
  - 入力を用意し、`Calculate(...)` を 1 回呼び、戻り値を検証している
- [OrderPlacementPolicyTests.cs](../tests/UnitTestDemo.Api.Tests/Services/OrderPlacementPolicyTests.cs)
  - 前提データを作り、`EnsurePlaceable(...)` を 1 回呼び、例外または成功を検証している
- [OrderServiceTests.cs](../tests/UnitTestDemo.Api.Tests/Services/OrderServiceTests.cs)
  - フェイク依存を用意し、`CreateOrderAsync(...)` を 1 回呼び、例外または保存結果を検証している

ただし以前は区切りが暗黙的でした。  
勉強会で読みやすくするため、現在は各テストに

- `Arrange`
- `Act`
- `Assert`

のコメントを付けて、構造を明示しています。

### 3.5.3 このプロジェクトでの AAA の使い分け

`OrderPricingCalculator` のような pure なクラスでは、
AAA はかなり単純です。

- `Arrange`
  - Product と数量を用意する
- `Act`
  - `Calculate(...)`
- `Assert`
  - line total と total amount

`OrderService` のような orchestration では、
`Arrange` がやや重くなります。

- `Arrange`
  - フェイク Repository
  - 入力 request
  - 必要な master/entity
- `Act`
  - `CreateOrderAsync(...)`
- `Assert`
  - 例外、戻り値、保存された Order

この違いはありますが、どちらも AAA です。

### 3.5.4 AAA と「観測可能な振る舞い」の関係

AAA の `Act` で呼ぶべきなのは、
**その SUT の public API 1 回** です。

したがって:

- `OrderService` を SUT にするなら `CreateOrderAsync(...)`
- `OrderPlacementPolicy` を SUT にするなら `EnsurePlaceable(...)`
- `OrderPricingCalculator` を SUT にするなら `Calculate(...)`

が `Act` になります。

ここでも大事なのは、
**Service の public メソッドだけが AAA の対象なのではない**
という点です。

SUT が違えば、AAA の対象となる public API も変わります。

---

## 4. 今回題材にしたコード

今回の題材は、発注作成を行う [OrderService](../src/UnitTestDemo.Api/Services/OrderService.cs) です。

変更後の `CreateOrderAsync` は以下の責務を持っています。

1. 入力の最低限の前提確認
2. Repository から必要データを取得
3. 発注可能かどうかの業務ルールを `OrderPlacementPolicy` に委譲
4. 金額計算を `OrderPricingCalculator` に委譲
5. `Order` を組み立てて保存
6. `OrderResponse` を返す

この中で段階的に切り出したのは次です。

- `3. 発注可能かどうかの業務ルール`
- `4. 金額計算`

---

## 5. なぜ「発注明細金額計算」は切り出してよいのか

発注明細金額計算は、次の特徴を持ちます。

- 入力と出力で説明できる
- DB アクセスが不要
- HTTP に依存しない
- 業務上「価格計算」という名前が付けられる
- ルールとして独立させても違和感がない

このため、`OrderService` の内部手順の一部ではなく、
**独立した責務** として扱う価値があります。

---

## 6. 今回の変換内容

このプロジェクトでは、発注処理に対して次の Step を加えています。

1. `OrderPricingCalculator` を抽出
2. `OrderPlacementPolicy` を抽出
3. 抽出した単位に対する unit test を追加

以下、それぞれの変換内容を整理します。

### 6.1 Step 1: `OrderPricingCalculator` を追加した

[OrderPricingCalculator.cs](../src/UnitTestDemo.Api/Services/OrderPricingCalculator.cs)

このファイルには次を追加しました。

- `OrderPricingCalculator`
- `OrderPricingItem`
- `OrderPricingLine`
- `OrderPricingResult`

役割は非常に限定的です。

- `OrderPricingItem`
  - 計算対象 1 行分の入力
- `OrderPricingLine`
  - 計算後 1 行分の結果
- `OrderPricingResult`
  - 明細結果と合計金額
- `OrderPricingCalculator`
  - 入力に対して価格計算を行う

### 6.2 Step 1 での `OrderService` の変更

[OrderService.cs](../src/UnitTestDemo.Api/Services/OrderService.cs)

変更の意図は次です。

- `OrderService` は価格計算ロジックを自前で持たない
- `OrderService` は「計算対象を集めて渡す」だけにする
- 計算自体は `OrderPricingCalculator` に任せる

当時の流れは次の通りです。

1. 商品や倉庫の存在確認
2. 数量や supplier 整合性の確認
3. `OrderPricingItem` を作る
4. `_orderPricingCalculator.Calculate(...)` を呼ぶ
5. 返ってきた計算結果から `OrderDetail` を作る
6. 合計金額を `Order.TotalAmount` に入れる

### 6.3 Step 2: `OrderPlacementPolicy` を追加した

[OrderPlacementPolicy.cs](../src/UnitTestDemo.Api/Services/OrderPlacementPolicy.cs)

このファイルには次を追加しました。

- `OrderPlacementPolicy`
- `OrderPlacementLine`

役割は次の通りです。

- `OrderPlacementLine`
  - 発注可否判定の対象となる 1 行分の入力
- `OrderPlacementPolicy`
  - 注文を受け付けてよいかどうかを判定する

ここで扱うのは、価格計算ではなく **業務上の受け付け条件** です。

- 倉庫が active か
- 数量が正か
- 商品が存在するか
- 商品が active か
- 商品の supplier が一致するか

### 6.4 Step 2 での `OrderService` の変更

[OrderService.cs](../src/UnitTestDemo.Api/Services/OrderService.cs)

変更の意図は次です。

- `OrderService` は業務ルール判定を自前で持たない
- `OrderService` は判定に必要なデータを集める
- 判定そのものは `OrderPlacementPolicy` に任せる

現在の流れは次の通りです。

1. 商品や倉庫の存在確認
2. `OrderPlacementLine` を作る
3. `_orderPlacementPolicy.EnsurePlaceable(...)` を呼ぶ
4. 妥当な明細だけを `OrderPricingItem` に変換する
5. `_orderPricingCalculator.Calculate(...)` を呼ぶ
6. 返ってきた計算結果から `OrderDetail` を作る
7. 合計金額を `Order.TotalAmount` に入れる

### 6.5 DI 追加

[Program.cs](../src/UnitTestDemo.Api/Program.cs)

次を DI 登録しました。

- `OrderPricingCalculator`
- `OrderPlacementPolicy`

### 6.6 Step 3: unit test を追加した

テストプロジェクト:

- [UnitTestDemo.Api.Tests.csproj](../tests/UnitTestDemo.Api.Tests/UnitTestDemo.Api.Tests.csproj)

追加したテスト:

- [OrderPricingCalculatorTests.cs](../tests/UnitTestDemo.Api.Tests/Services/OrderPricingCalculatorTests.cs)
- [OrderPlacementPolicyTests.cs](../tests/UnitTestDemo.Api.Tests/Services/OrderPlacementPolicyTests.cs)

意図は次の通りです。

- `OrderService` 全体をモックだらけで重くテストしない
- 抽出した単位を、それぞれ独立した SUT として直接テストする
- 「観測可能な振る舞い」の意味をコードで確認できるようにする

今回追加したテストの対応関係は次です。

- `OrderPricingCalculatorTests`
  - 金額計算の戻り値を検証する
- `OrderPlacementPolicyTests`
  - 受け付け可否と例外メッセージを検証する

ここで重要なのは、
`OrderService` の内部を覗くテストではなく、
**抽出後の public API を直接叩くテスト** にしていることです。

### 6.7 Step 3 で分かったこと: `OrderService` を unit test するには抽象依存が必要

`OrderPricingCalculator` と `OrderPlacementPolicy` のテストは、
純粋なクラスなのでそのまま書けました。

しかし `OrderService` 自体を unit test しようとすると、
次の問題にぶつかります。

- `OrderService` が concrete Repository に直接依存している
- テスト時に依存先を差し替えにくい
- 本物の DB を使わないとテストしづらい

この問題を解くために、今回の Step では次も追加しました。

- [RepositoryContracts.cs](../src/UnitTestDemo.Api/Repositories/RepositoryContracts.cs)

ここで `OrderService` に必要な最小限のインターフェースを定義し、
`OrderService` は concrete class ではなく interface に依存するようにしています。

その結果、テストではフェイク実装を使って
`CreateOrderAsync(...)` の orchestration を unit test できるようになりました。

対応するテストは:

- [OrderServiceTests.cs](../tests/UnitTestDemo.Api.Tests/Services/OrderServiceTests.cs)

この Step は、単にテストを追加しただけでなく、
**「unit test を書こうとすると、依存の向きの問題が露出する」**
という教材にもなっています。

---

## 7. 変換前後の考え方

### 7.1 変換前

`OrderService.CreateOrderAsync(...)` の中で

- 数量チェック
- 商品状態チェック
- supplier 一致チェック
- `lineTotal = unitPrice * quantity`
- `totalAmount += lineTotal`
- `OrderDetail` 作成

まで全部やっていました。

この状態では、価格計算を単体テストしたくても、
`OrderService` 全体を相手にする必要がありました。

その結果、

- Repository の前提準備
- 商品や倉庫のセットアップ
- 例外条件の調整

まで巻き込まれ、テストが重くなります。

### 7.2 Step 1 後

価格計算だけは `OrderPricingCalculator` へ切り出しました。

これにより、

- `OrderService` のテスト
  - ユースケース全体の流れを薄く確認する
- `OrderPricingCalculator` のテスト
  - 価格計算の仕様を厚く確認する

という役割分担ができます。

### 7.3 Step 2 後

発注可否判定も `OrderPlacementPolicy` へ切り出しました。

これにより、

- `OrderService` のテスト
  - ユースケース全体の流れと依存先のつなぎ方を薄く確認する
- `OrderPlacementPolicy` のテスト
  - 発注可否ルールを厚く確認する
- `OrderPricingCalculator` のテスト
  - 価格計算の仕様を厚く確認する

という形で、

- orchestration
- 受け付け条件
- 金額計算

を分けて扱えるようになります。

---

## 8. 何をどこでテストするか

### 8.1 `OrderService` でテストすること

`OrderService` はユースケースの進行役です。  
ここでは次のようなテストが中心になります。

- 明細が空ならエラー
- supplier が存在しなければエラー
- warehouse が存在しなければエラー
- order reason が存在しなければエラー
- 正常時に `OrderRepository.AddAsync(...)` が呼ばれる
- 正常時に `OrderResponse` が返る

ここでは、**業務ルールや価格計算の詳細までは厚く見ない** のがポイントです。

### 8.2 `OrderPlacementPolicy` でテストすること

`OrderPlacementPolicy` では次を細かく見ます。

- 倉庫が inactive なら失敗
- 数量 0 以下なら失敗
- 商品が見つからなければ失敗
- 商品が inactive なら失敗
- supplier 不一致なら失敗
- すべて妥当なら成功

ここでも Repository や DB は不要です。

### 8.3 `OrderPricingCalculator` でテストすること

`OrderPricingCalculator` では次を細かく見ます。

- 単価 100、数量 2 なら line total は 200
- 複数明細の合計金額が正しい
- 明細ごとの `UnitPrice` / `LineTotal` が期待通り

ここでは Repository や DB は不要です。

---

## 9. まだ `OrderService` に残っているもの

今回の変換で、`OrderService` はまだ十分に太いです。

特に以下はまだ `OrderService` に残っています。

- `Order` / `OrderDetail` の組み立て
- `OrderNumber` の採番
- `OrderResponse` へのマッピング

これらは、まだユースケース進行と出力整形の責務に混ざっています。

---

## 10. 次の一歩

今回の変換は「抽出と単体テスト追加」まで進んでいます。  
次は以下の順で進めるのが自然です。

1. `InventoryService` から `InventoryAdjustmentPolicy` を切り出す
2. 必要なら `MasterDataService` のバリデーションを独立させる
3. `Order` の生成責務を Factory 的な単位へ寄せる

この順に進めると、

- orchestration
- business rule
- pure calculation

が少しずつ分かれていきます。

---

## 11. このドキュメントの要点まとめ

- `private` メソッドのままなら、それは `Service` の実装詳細
- ただし、独立した責務として別クラスにしたなら、その public API は別の SUT の観測可能な振る舞い
- 今回の `OrderPricingCalculator` と `OrderPlacementPolicy` は、その具体例
- 目的は「テストしやすくするために public を増やすこと」ではなく、**責務を分離して、テスト可能な単位を自然に得ること**

以上が、今回の変換と「観測可能な振る舞い」の関係です。

---

## 12. 勉強会で出やすい誤解

チーム内の勉強会では、次のような理解が出やすいです。

- Controller には 1 つの Service メソッドが対応する
- public な Service メソッドだけが観測可能である
- `private` メソッドは観測可能ではない
- だから単体テストの対象は Service の public メソッド 1 つだけである
- 内部処理の分割は `private` メソッドで行い、それらは直接テストしない
- 必要な網羅は、すべて Service メソッドのテストデータパターンで担保する

この理解は **半分は正しく、半分は誤り** です。

### 12.1 正しい部分

正しいのは次です。

- `private` メソッドは、そのクラスの内部実装である
- `private` メソッドを直接テスト対象にしてはいけない

これはその通りです。

`OrderService` の `private` メソッドを直接テストし始めると、
`OrderService` の内部構造にテストが強く依存します。

### 12.2 誤っている部分

誤っているのは次です。

- **「その Service の public メソッドしか観測可能ではない」**

という考え方です。

これは、**SUT の境界を Service で固定してしまっている** ために起きる誤解です。

観測可能かどうかは、

- システム全体から見て観測可能か

ではなく、

- **その単体の利用者から見て観測可能か**

で決まります。

つまり、`OrderService` を SUT にするなら `OrderService.CreateOrderAsync(...)` が観測対象です。  
しかし、`OrderPricingCalculator` を SUT にするなら `OrderPricingCalculator.Calculate(...)` も観測対象です。

どちらも public API ですが、**SUT が違う** だけです。

### 12.3 どこで認識がズレるのか

誤解の根っこは、次の 2 つを混同していることです。

1. `Service` の中の `private` メソッドに分解すること
2. 独立した責務を別クラスとして抽出すること

この 2 つは見た目が似ていますが、意味はまったく違います。

#### A. `private` メソッドへの分解

これは単に、1 クラスの内部実装を読みやすく分けているだけです。

例:

- `private void ValidateLines(...)`
- `private decimal SumAmounts(...)`

これらは `OrderService` の内部手順です。  
したがって、直接テスト対象にはしません。

#### B. 別クラスへの抽出

これは、責務の境界を引き直している行為です。

例:

- `OrderPricingCalculator.Calculate(...)`
- `OrderPlacementPolicy.EnsurePlaceable(...)`

これらは `OrderService` の内部手順ではなく、
**別の責務を持つ別の単体** です。

このとき、その public API はそのクラスの利用者から見て観測可能です。

### 12.4 図で見るとどう違うか

#### 誤解しやすい見方

`OrderService` だけが単体で、他はすべて内部実装:

`Controller -> OrderService(public) -> private helper -> private helper -> Repository`

この見方だと、

- 単体テストの対象は `OrderService.CreateOrderAsync(...)` だけ

という結論になります。

#### 境界を引き直した見方

`OrderService` と `OrderPlacementPolicy` / `OrderPricingCalculator` は別の単体:

`Controller -> OrderService -> OrderPlacementPolicy`

`Controller -> OrderService -> OrderPricingCalculator`

この見方では、

- `OrderService` の観測可能な振る舞い
- `OrderPlacementPolicy` の観測可能な振る舞い
- `OrderPricingCalculator` の観測可能な振る舞い

がそれぞれ存在します。

### 12.5 なぜ Service 1 メソッドだけで網羅しようとすると辛くなるのか

Service 1 メソッドだけで網羅しようとすると、
本来は別責務であるものまで全部そこに押し込みます。

たとえば `CreateOrderAsync(...)` の 1 メソッドで、

- 倉庫の活性状態
- 商品の活性状態
- supplier 整合性
- 数量チェック
- 金額計算

の全パターンを網羅しようとすると、

- 前提データの準備が重い
- モックが多い
- 1 テストが複数のルールを同時に確認してしまう
- 失敗時に何が壊れたのか分かりづらい

という問題が起きます。

これは「もっと頑張って Service テストを書けばよい」という話ではなく、
**単体の切り方が大きすぎる** サインです。

### 12.6 正しい整理

勉強会で説明するなら、次のように整理すると伝わりやすいです。

- `private` メソッドは実装詳細であり、直接テストしない
- しかし、独立した責務を別クラスへ抽出したなら、それは新しい単体である
- 新しい単体の public API は、その単体にとって観測可能な振る舞いである
- したがって、「Service の public メソッドしか観測可能ではない」という理解は誤り

### 12.7 このプロジェクトでの具体例

今回の変換前:

- [OrderService](../src/UnitTestDemo.Api/Services/OrderService.cs) が
  - 倉庫活性 / 数量 / 商品状態 / supplier 整合性の判定
  - 商品価格の計算
  - 合計金額の計算
  - `OrderDetail` 生成
  を自前で持っていた

今回の変換後:

- [OrderService](../src/UnitTestDemo.Api/Services/OrderService.cs) は
  - 発注ユースケースの進行役
- [OrderPlacementPolicy](../src/UnitTestDemo.Api/Services/OrderPlacementPolicy.cs)
  - 発注可否判定の責務
- [OrderPricingCalculator](../src/UnitTestDemo.Api/Services/OrderPricingCalculator.cs)
  - 金額計算の責務

という形に分かれました。

この結果、

- `OrderService.CreateOrderAsync(...)`
- `OrderPlacementPolicy.EnsurePlaceable(...)`
- `OrderPricingCalculator.Calculate(...)`

の両方が、それぞれ別の SUT に対する観測可能な振る舞いになります。

### 12.8 勉強会向けの短い言い方

勉強会で短く言うなら、次の言い方が実用的です。

> `private` メソッドは実装詳細です。  
> でも、責務を別クラスに分けたなら、そのクラスの public API はもう実装詳細ではありません。  
> 「観測可能かどうか」は Service 目線ではなく、SUT の境界ごとに決まります。
