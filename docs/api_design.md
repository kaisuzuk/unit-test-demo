# API設計書

## 1. 目的

本書は、`UnitTestDemo.Api` の現行 API 仕様を日本語で整理した設計書である。  
本プロジェクトは学習用であり、Phase 1 として fat MVC 構成を採用している。

構成の流れ:

- Controller
- Service
- Repository
- PostgreSQL

現時点では以下を重視している。

- OTP ログイン
- `account_id` によるテナント分離
- マスタ参照 API
- 発注 API
- 在庫調整 API

## 2. システム構成

### 2.1 認証方式

- 認証方式: OTP ベース認証
- アクセストークン: 独自 Bearer トークン
- トークンに含まれる主な情報:
  - `user_id`
  - `account_id`
  - `email`
  - `exp`

認証不要 API:

- `POST /api/auth/request-otp`
- `POST /api/auth/verify-otp`

認証必須 API:

- 上記以外の全 API

### 2.2 テナント分離

すべての業務データは `account_id` 単位で分離する。  
認証済み API では Bearer トークンから `account_id` を取得し、その値を Service / Repository に渡して検索・更新条件へ反映する。

## 3. 共通仕様

### 3.1 ベース URL

ローカル実行時の想定:

- `http://127.0.0.1:5160`

### 3.2 ヘッダ

認証必須 API の例:

```http
Authorization: Bearer {accessToken}
```

JSON リクエストの例:

```http
Content-Type: application/json
```

### 3.3 エラーレスポンス

エラー時は以下形式の JSON を返す。

```json
{
  "error": "エラーメッセージ"
}
```

代表的なステータス:

- `400 Bad Request`
- `401 Unauthorized`
- `404 Not Found`
- `500 Internal Server Error`

## 4. API一覧

| 区分 | メソッド | パス | 認証 | 用途 |
| --- | --- | --- | --- | --- |
| 認証 | POST | `/api/auth/request-otp` | 不要 | OTP 発行 |
| 認証 | POST | `/api/auth/verify-otp` | 不要 | OTP 検証とアクセストークン発行 |
| マスタ | GET | `/api/products` | 必須 | 商品一覧取得 |
| マスタ | GET | `/api/warehouses` | 必須 | 倉庫一覧取得 |
| マスタ | GET | `/api/suppliers` | 必須 | 仕入先一覧取得 |
| マスタ | GET | `/api/order-reasons` | 必須 | 発注理由一覧取得 |
| マスタ | GET | `/api/inventory-adjustment-reasons` | 必須 | 在庫調整理由一覧取得 |
| 発注 | GET | `/api/orders` | 必須 | 発注一覧取得 |
| 発注 | GET | `/api/orders/{orderId}` | 必須 | 発注詳細取得 |
| 発注 | POST | `/api/orders` | 必須 | 発注作成 |
| 在庫 | GET | `/api/inventory-adjustments` | 必須 | 在庫調整一覧取得 |
| 在庫 | POST | `/api/inventory-adjustments` | 必須 | 在庫調整作成 |

## 5. API詳細

### 5.1 OTP発行

`POST /api/auth/request-otp`

リクエスト:

```json
{
  "email": "buyer@demo.local"
}
```

レスポンス:

```json
{
  "otpRequestId": "7ef70a9f-ee95-4647-8192-3e165ae92137",
  "email": "buyer@demo.local",
  "devOtpCode": "718985",
  "expiresAtUtc": "2026-03-15T11:25:37.622576Z"
}
```

補足:

- 学習用のため `devOtpCode` をレスポンスに含めている
- 実運用では OTP は外部通知に置き換える想定

### 5.2 OTP検証

`POST /api/auth/verify-otp`

リクエスト:

```json
{
  "email": "buyer@demo.local",
  "code": "718985"
}
```

レスポンス:

```json
{
  "accessToken": "Bearer 用トークン文字列",
  "expiresAtUtc": "2026-03-15T19:21:12.980917Z",
  "userId": "b1000000-0000-0000-0000-000000000001",
  "accountId": "a1000000-0000-0000-0000-000000000001",
  "email": "buyer@demo.local"
}
```

### 5.3 商品一覧取得

`GET /api/products`

レスポンス例:

```json
[
  {
    "productId": "e1000000-0000-0000-0000-000000000001",
    "productCode": "PRD-100",
    "productName": "A5 Notebook",
    "supplierId": "c1000000-0000-0000-0000-000000000001",
    "supplierName": "Northwind Supply",
    "unitPrice": 4.50,
    "isActive": true,
    "updatedAtUtc": "2026-03-15T11:20:19.41945Z"
  }
]
```

### 5.4 倉庫一覧取得

`GET /api/warehouses`

返却項目:

- `warehouseId`
- `warehouseCode`
- `warehouseName`
- `address`
- `isActive`
- `updatedAtUtc`

### 5.5 仕入先一覧取得

`GET /api/suppliers`

返却項目:

- `supplierId`
- `supplierCode`
- `supplierName`
- `contactName`
- `phoneNumber`
- `updatedAtUtc`

### 5.6 発注理由一覧取得

`GET /api/order-reasons`

返却項目:

- `reasonId`
- `reasonCode`
- `reasonName`
- `sortOrder`
- `updatedAtUtc`

### 5.7 在庫調整理由一覧取得

`GET /api/inventory-adjustment-reasons`

返却項目:

- `reasonId`
- `reasonCode`
- `reasonName`
- `adjustmentType`
- `sortOrder`
- `updatedAtUtc`

### 5.8 発注一覧取得

`GET /api/orders`

返却内容:

- 発注ヘッダ
- 明細配列
- 仕入先名
- 倉庫名
- 理由名

用途:

- 一覧表示
- 発注確認

### 5.9 発注詳細取得

`GET /api/orders/{orderId}`

返却内容は一覧の 1 件詳細版であり、明細も含む。

### 5.10 発注作成

`POST /api/orders`

リクエスト:

```json
{
  "supplierId": "c1000000-0000-0000-0000-000000000001",
  "warehouseId": "d1000000-0000-0000-0000-000000000001",
  "reasonId": "f1000000-0000-0000-0000-000000000001",
  "notes": "Initial restock order",
  "lines": [
    {
      "productId": "e1000000-0000-0000-0000-000000000001",
      "quantity": 10
    },
    {
      "productId": "e1000000-0000-0000-0000-000000000002",
      "quantity": 25
    }
  ]
}
```

主なバリデーション:

- 明細が 1 行以上あること
- `quantity > 0`
- 対象ユーザーが同一テナントに属すること
- 仕入先が存在すること
- 倉庫が存在し、かつ有効であること
- 発注理由が存在すること
- 商品が存在し、有効であること
- 商品の `supplier_id` が指定仕入先と一致すること

レスポンス:

- 作成した発注のヘッダ
- 明細
- 合計金額

### 5.11 在庫調整一覧取得

`GET /api/inventory-adjustments`

返却内容:

- 調整対象商品
- 倉庫
- 理由
- `quantityDelta`
- `balanceAfterAdjustment`
- `unitCost`
- `referenceNumber`
- `notes`
- `adjustedAtUtc`

### 5.12 在庫調整作成

`POST /api/inventory-adjustments`

リクエスト:

```json
{
  "productId": "e1000000-0000-0000-0000-000000000001",
  "warehouseId": "d1000000-0000-0000-0000-000000000001",
  "reasonId": "11000000-0000-0000-0000-000000000002",
  "quantity": 3,
  "unitCost": 4.5,
  "referenceNumber": "ADJ-001",
  "notes": "Damaged stock"
}
```

主なバリデーション:

- `quantity > 0`
- 商品が存在し、有効であること
- 倉庫が存在し、有効であること
- 在庫調整理由が存在すること
- 減算時に在庫残高がマイナスにならないこと

## 6. 業務ルール

### 6.1 発注

- 発注は `supplier_id`, `warehouse_id`, `reason_id` を必須とする
- 発注明細の単価は商品マスタの `unit_price` を採用する
- `lineTotal = unitPrice * quantity`
- `totalAmount = 各 lineTotal の合計`
- 発注ステータスは現状固定で `SUBMITTED`

### 6.2 在庫調整

- 理由マスタの `adjustment_type` が `DECREASE` の場合、数量は負値化する
- 理由マスタの `adjustment_type` が `INCREASE` の場合、数量は正値とする
- 調整後在庫が負になる更新は禁止する

## 7. 初期データ

起動時に SQL 初期化処理で seed を行う。

主な seed データ:

- Account: `demo-retail`
- Users:
  - `buyer@demo.local`
  - `manager@demo.local`
- Suppliers:
  - `SUP-100`
  - `SUP-200`
- Warehouses:
  - `WHS-MAIN`
  - `WHS-OVF`
- Products:
  - `PRD-100`
  - `PRD-200`
  - `PRD-300`

## 8. 今後の改善対象

現状は学習目的で fat MVC に寄せているため、今後は以下が改善対象となる。

- Service の責務分割
- バリデーションの独立
- SQL と業務ロジックの分離
- ユースケース単位への再編
- Hexagonal Architecture への移行
