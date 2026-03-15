# リポジトリ設計書

## 1. 目的

本書は、現行の Repository 層の責務、設計方針、SQL の持ち方を整理した設計書である。  
本プロジェクトでは、実務寄りの「生 SQL 実行型」を採用している。

## 2. 設計方針

### 2.1 採用方針

- ORM は使用しない
- Repository が SQL を直接保持する
- DB アクセスは `NpgsqlDataSource` を通じて行う
- テナント境界は `account_id` を明示的に SQL 条件へ埋め込む
- Service は複数 Repository をまたいで業務ロジックを実装する

### 2.2 位置づけ

責務の分離は以下のとおり。

- Controller:
  - HTTP 入出力
  - 認証済みユーザー情報の取得
- Service:
  - 業務ロジック
  - バリデーション
  - Repository の組み合わせ
- Repository:
  - SQL 実行
  - DB 行の取得
  - Domain オブジェクトへのマッピング

この構成は意図的に fat MVC であり、将来的な分解対象として使う。

## 3. 接続設計

### 3.1 接続生成

`Program.cs` で `NpgsqlDataSource` を DI コンテナへ Singleton 登録している。

役割:

- DB 接続の共通入口
- 接続プールの利用
- 各 Repository からの再利用

### 3.2 接続文字列

接続文字列は `appsettings.json` の `ConnectionStrings:DefaultConnection` を利用する。

現行の想定:

- Host: `localhost`
- Port: `5432`
- Database: `unit_test_demo`
- Username: `postgres`
- Password: `postgres`

## 4. 初期化設計

### 4.1 DatabaseInitializer

`DatabaseInitializer` はアプリ起動時に以下を行う。

1. `CREATE TABLE IF NOT EXISTS` によるスキーマ作成
2. `ON CONFLICT DO NOTHING` による seed 投入

特徴:

- Migration はまだ導入していない
- 学習用の簡易初期化として、アプリ起動時に実行する
- ローカル環境をすぐ再現できる

### 4.2 管理テーブル

現行で扱う主なテーブル:

- `accounts`
- `users`
- `otp_requests`
- `suppliers`
- `warehouses`
- `products`
- `order_reasons`
- `inventory_adjustment_reasons`
- `orders`
- `order_details`
- `inventory_adjustments`

## 5. Repository 一覧

| Repository | 主な責務 |
| --- | --- |
| `UserRepository` | ユーザー検索 |
| `OtpRequestRepository` | OTP 登録、取得、消費更新 |
| `ProductRepository` | 商品取得、商品 + 仕入先結合取得 |
| `SupplierRepository` | 仕入先取得 |
| `WarehouseRepository` | 倉庫取得 |
| `ReasonRepository` | 発注理由 / 在庫調整理由取得 |
| `OrderRepository` | 発注登録、発注一覧・詳細取得 |
| `InventoryAdjustmentRepository` | 在庫調整登録、一覧取得、残高集計 |

## 6. Repository 詳細

### 6.1 UserRepository

主なメソッド:

- `FindByEmailAsync(string email)`
- `GetByIdAsync(Guid accountId, Guid userId)`

設計ポイント:

- `lower(email)` によるメールアドレス検索
- テナント内ユーザー取得では `account_id` を条件に含める

### 6.2 OtpRequestRepository

主なメソッド:

- `AddAsync(OtpRequest otpRequest)`
- `GetLatestActiveAsync(Guid userId, string code)`
- `MarkConsumedAsync(Guid otpRequestId, DateTime consumedAtUtc)`

設計ポイント:

- 未消費 OTP のみ対象
- `requested_at_utc DESC` で最新を採用
- 消費後は `consumed_at_utc` を更新

### 6.3 ProductRepository

主なメソッド:

- `GetActiveByAccountAsync(Guid accountId)`
- `GetByIdsAsync(Guid accountId, IReadOnlyCollection<Guid> productIds)`
- `GetByIdAsync(Guid accountId, Guid productId)`

設計ポイント:

- 商品取得時に `suppliers` と結合
- 一覧・複数取得で `Product` 内に `Supplier` をネストして構築
- Service 側で発注先整合性チェックに利用する

### 6.4 SupplierRepository

主なメソッド:

- `GetByAccountAsync(Guid accountId)`
- `GetByIdAsync(Guid accountId, Guid supplierId)`

設計ポイント:

- テナント内の仕入先だけを返す
- マスタ参照用のシンプルな読み取り専用 SQL

### 6.5 WarehouseRepository

主なメソッド:

- `GetByAccountAsync(Guid accountId)`
- `GetByIdAsync(Guid accountId, Guid warehouseId)`

設計ポイント:

- 倉庫の有効/無効は Service 側の業務バリデーションで使用する

### 6.6 ReasonRepository

主なメソッド:

- `GetOrderReasonsAsync(Guid accountId)`
- `GetInventoryAdjustmentReasonsAsync(Guid accountId)`
- `GetOrderReasonAsync(Guid accountId, Guid reasonId)`
- `GetInventoryAdjustmentReasonAsync(Guid accountId, Guid reasonId)`

設計ポイント:

- 理由マスタは 2 種類を 1 つの Repository に集約
- 在庫調整理由では `adjustment_type` を返す

### 6.7 OrderRepository

主なメソッド:

- `AddAsync(Order order)`
- `GetByAccountAsync(Guid accountId)`
- `GetByIdAsync(Guid accountId, Guid orderId)`

設計ポイント:

- `orders` と `order_details` を分けて INSERT
- `AddAsync` はトランザクションを使用
- 一覧・詳細取得では:
  - `suppliers`
  - `warehouses`
  - `order_reasons`
  - `order_details`
  - `products`
  を JOIN して 1 回の読み取りで組み立てる

補足:

- 行レベルでは発注ヘッダと明細が重複して返るため、Repository 内で `Dictionary<Guid, Order>` を使って集約している

### 6.8 InventoryAdjustmentRepository

主なメソッド:

- `AddAsync(InventoryAdjustment inventoryAdjustment)`
- `GetByAccountAsync(Guid accountId)`
- `GetCurrentBalanceAsync(Guid accountId, Guid productId, Guid warehouseId)`

設計ポイント:

- 一覧取得では商品・倉庫・理由を JOIN
- 残高計算は `SUM(quantity_delta)` を SQL 側で行う
- 業務ルールは Service 側で判断するが、集計自体は Repository の責務とする

## 7. SQL 設計上のルール

### 7.1 テナント条件

業務データの取得 SQL では、可能な限り `account_id = @account_id` を明示条件に入れる。

対象:

- `users`
- `suppliers`
- `warehouses`
- `products`
- `order_reasons`
- `inventory_adjustment_reasons`
- `orders`
- `inventory_adjustments`

### 7.2 パラメータ化

すべての SQL は `NpgsqlCommand` のパラメータを使う。  
文字列連結による SQL 組み立ては行わない。

目的:

- SQL インジェクション対策
- 型の明示
- 可読性確保

### 7.3 マッピング

行データは Repository 内で Domain クラスへ変換する。  
共通的な `DbDataReader` 取得ヘルパとして `SqlDataReaderExtensions` を使用している。

## 8. トランザクション方針

現状で明示トランザクションを使うのは `OrderRepository.AddAsync` のみである。

理由:

- 発注ヘッダと明細を一体で保存する必要があるため

それ以外は単一 SQL のため、個別コマンド実行で完結している。

## 9. Service 層との責務境界

Repository では「SQL をどう実行するか」を担当し、Service では「何を許可するか」を担当する。

### 9.1 Service 側にあるロジック

- OTP の有効期限判定
- 発注時の仕入先整合性チェック
- 倉庫有効性判定
- 商品有効性判定
- 発注合計金額計算
- 在庫調整時の増減符号判定
- 在庫マイナス禁止判定

### 9.2 Repository 側にあるロジック

- JOIN
- フィルタ条件の組み立て
- `SUM(quantity_delta)` のような集計
- Domain オブジェクト構築

## 10. 現状の課題

現行設計は学習用としては適切だが、以下の課題を持つ。

- Repository が SQL とマッピングを強く抱える
- Service が複数 Repository を直接束ねている
- Domain クラスが永続化都合に寄っている
- DTO 変換、業務ルール、永続化が Service に集まりやすい

## 11. 将来の改善方針

今後の段階では以下の方向で改善できる。

- Repository Interface の導入
- UseCase 単位の分割
- 業務ロジックを pure function へ切り出し
- SQL 実行を Adapter 層へ寄せる
- Domain と Persistence Model の分離

以上により、Phase 1 の生 SQL fat MVC から、Hexagonal Architecture や Functional Architecture への比較がしやすくなる。
