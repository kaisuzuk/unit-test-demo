# API詳細設計書

## 1. 文書の目的

本書は、現行実装されているすべての API について、コードに準拠した詳細設計を日本語で整理したものである。  
粒度は「ほぼコードを日本語へ起こす」レベルを目標とし、以下を API ごとに明記する。

- エンドポイント定義
- 認証要否
- 入力 DTO
- 出力 DTO
- Controller の責務
- Service の処理順
- バリデーション条件
- 利用 Repository
- 主な SQL / 永続化処理
- 例外と返却ステータス

## 2. 共通設計

### 2.1 実行方式

アプリケーションは ASP.NET Core Web API で構成される。  
基本的な処理の流れは以下である。

1. Controller が HTTP リクエストを受ける
2. 認証必須 API の場合は Bearer トークン認証を通す
3. Controller が DTO を Service に渡す
4. Service が業務ロジックとバリデーションを実行する
5. Repository が生 SQL を PostgreSQL に対して実行する
6. Service がレスポンス DTO を作成する
7. Controller が HTTP レスポンスとして返す

### 2.2 例外処理

Service 層では業務エラー時に `ApiException` を送出する。  
`Program.cs` の例外ハンドラで以下形式へ変換する。

```json
{
  "error": "エラーメッセージ"
}
```

### 2.3 認証

認証必須 API では、独自 Bearer トークン認証を使用する。  
トークンの payload は以下を保持する。

- `user_id`
- `account_id`
- `email`
- `expiresAtUtc`

認証済み Controller では `ClaimsPrincipalExtensions` を利用して以下を取り出す。

- `User.GetUserId()`
- `User.GetAccountId()`

### 2.4 テナント境界

認証済み API の業務データ取得・更新は、原則として `account_id` を条件に含める。  
これにより他テナントデータの参照・更新を防ぐ。

## 3. DTO一覧

### 3.1 認証系 DTO

#### RequestOtpRequest

- `email: string`

#### RequestOtpResponse

- `otpRequestId: Guid`
- `email: string`
- `devOtpCode: string`
- `expiresAtUtc: DateTime`

#### VerifyOtpRequest

- `email: string`
- `code: string`

#### VerifyOtpResponse

- `accessToken: string`
- `expiresAtUtc: DateTime`
- `userId: Guid`
- `accountId: Guid`
- `email: string`

### 3.2 マスタ参照系 DTO

#### ProductResponse

- `productId`
- `productCode`
- `productName`
- `supplierId`
- `supplierName`
- `unitPrice`
- `isActive`
- `updatedAtUtc`

#### WarehouseResponse

- `warehouseId`
- `warehouseCode`
- `warehouseName`
- `address`
- `isActive`
- `updatedAtUtc`

#### SupplierResponse

- `supplierId`
- `supplierCode`
- `supplierName`
- `contactName`
- `phoneNumber`
- `updatedAtUtc`

#### ReasonResponse

- `reasonId`
- `reasonCode`
- `reasonName`
- `adjustmentType`
- `sortOrder`
- `updatedAtUtc`

### 3.3 発注系 DTO

#### CreateOrderRequest

- `supplierId: Guid`
- `warehouseId: Guid`
- `reasonId: Guid`
- `notes: string`
- `lines: List<CreateOrderLineRequest>`

#### CreateOrderLineRequest

- `productId: Guid`
- `quantity: int`

#### OrderResponse

- `orderId`
- `orderNumber`
- `status`
- `supplierId`
- `supplierName`
- `warehouseId`
- `warehouseName`
- `reasonId`
- `reasonName`
- `notes`
- `totalAmount`
- `orderedAtUtc`
- `lines`

#### OrderLineResponse

- `productId`
- `productCode`
- `productName`
- `quantity`
- `unitPrice`
- `lineTotal`

### 3.4 在庫調整系 DTO

#### CreateInventoryAdjustmentRequest

- `productId: Guid`
- `warehouseId: Guid`
- `reasonId: Guid`
- `quantity: int`
- `unitCost: decimal`
- `referenceNumber: string`
- `notes: string`

#### InventoryAdjustmentResponse

- `inventoryAdjustmentId`
- `productId`
- `productCode`
- `productName`
- `warehouseId`
- `warehouseName`
- `reasonId`
- `reasonName`
- `adjustmentType`
- `quantityDelta`
- `balanceAfterAdjustment`
- `unitCost`
- `referenceNumber`
- `notes`
- `adjustedAtUtc`

## 4. 認証 API 詳細

### 4.1 OTP発行

#### 基本情報

- メソッド: `POST`
- パス: `/api/auth/request-otp`
- 認証: 不要
- Controller: `AuthController.RequestOtp`
- Service: `AuthService.RequestOtpAsync`

#### 入力

リクエスト本文:

```json
{
  "email": "buyer@demo.local"
}
```

#### Controller 処理

1. `RequestOtpRequest` を受け取る
2. `_authService.RequestOtpAsync(request)` を呼ぶ
3. 戻り値を `200 OK` で返す

#### Service 処理詳細

1. `request.Email.Trim().ToLowerInvariant()` で正規化する
2. 正規化後の email が空文字なら `400 Bad Request`
3. `UserRepository.FindByEmailAsync(normalizedEmail)` を呼ぶ
4. 対象ユーザーが存在しない、または `IsActive = false` の場合は `404 Not Found`
5. OTP 情報を生成する
   - `Id = Guid.NewGuid()`
   - `AccountId = user.AccountId`
   - `UserId = user.Id`
   - `Code = 6桁乱数`
   - `RequestedAtUtc = DateTime.UtcNow`
   - `ExpiresAtUtc = UtcNow + 5分`
6. `OtpRequestRepository.AddAsync(otpRequest)` を呼び DB 登録する
7. `RequestOtpResponse` を生成する
   - `OtpRequestId`
   - `Email`
   - `DevOtpCode`
   - `ExpiresAtUtc`

#### 利用 Repository

##### UserRepository.FindByEmailAsync

目的:

- メールアドレスでユーザーを 1 件取得する

SQL の要点:

- `lower(email) = lower(@email)`
- `LIMIT 1`

##### OtpRequestRepository.AddAsync

目的:

- `otp_requests` に新規 OTP レコードを登録する

INSERT 対象:

- `id`
- `account_id`
- `user_id`
- `code`
- `requested_at_utc`
- `expires_at_utc`
- `consumed_at_utc`

#### 出力

```json
{
  "otpRequestId": "7ef70a9f-ee95-4647-8192-3e165ae92137",
  "email": "buyer@demo.local",
  "devOtpCode": "718985",
  "expiresAtUtc": "2026-03-15T11:25:37.622576Z"
}
```

#### 備考

- 開発用途のため `devOtpCode` を返している
- 本番想定では OTP はメールや SMS 送信に置き換える

### 4.2 OTP検証

#### 基本情報

- メソッド: `POST`
- パス: `/api/auth/verify-otp`
- 認証: 不要
- Controller: `AuthController.VerifyOtp`
- Service: `AuthService.VerifyOtpAsync`

#### 入力

```json
{
  "email": "buyer@demo.local",
  "code": "718985"
}
```

#### Controller 処理

1. `VerifyOtpRequest` を受け取る
2. `_authService.VerifyOtpAsync(request)` を呼ぶ
3. 戻り値を `200 OK` で返す

#### Service 処理詳細

1. `email` を trim + lower で正規化する
2. email または code が空の場合は `400 Bad Request`
3. `UserRepository.FindByEmailAsync(normalizedEmail)` でユーザー取得
4. ユーザー不在または inactive の場合は `404 Not Found`
5. `OtpRequestRepository.GetLatestActiveAsync(user.Id, request.Code.Trim())` を呼ぶ
6. OTP が見つからない場合は `401 Unauthorized`
7. `otpRequest.ExpiresAtUtc <= DateTime.UtcNow` の場合は `401 Unauthorized`
8. `OtpRequestRepository.MarkConsumedAsync(otpRequest.Id, DateTime.UtcNow)` を呼ぶ
9. `AccessToken:LifetimeMinutes` を設定から取得する
   - 未設定時は `480`
10. トークン有効期限を `UtcNow + lifetimeMinutes` で計算する
11. `IAccessTokenProtector.Protect(...)` でアクセストークンを生成する
12. `VerifyOtpResponse` を返す

#### 利用 Repository

##### OtpRequestRepository.GetLatestActiveAsync

目的:

- 未消費かつコード一致の OTP を最新 1 件取得する

条件:

- `user_id = @user_id`
- `code = @code`
- `consumed_at_utc IS NULL`
- `ORDER BY requested_at_utc DESC`
- `LIMIT 1`

##### OtpRequestRepository.MarkConsumedAsync

目的:

- 対象 OTP の `consumed_at_utc` を更新する

#### 出力

```json
{
  "accessToken": "Bearer 用トークン文字列",
  "expiresAtUtc": "2026-03-15T19:21:12.980917Z",
  "userId": "b1000000-0000-0000-0000-000000000001",
  "accountId": "a1000000-0000-0000-0000-000000000001",
  "email": "buyer@demo.local"
}
```

## 5. マスタ参照 API 詳細

### 5.1 商品一覧取得

#### 基本情報

- メソッド: `GET`
- パス: `/api/products`
- 認証: 必須
- Controller: `ProductsController.GetProducts`
- Service: `MasterDataService.GetProductsAsync`

#### Controller 処理

1. Bearer 認証済みユーザーから `account_id` を取得
2. `_masterDataService.GetProductsAsync(accountId)` を呼ぶ
3. `200 OK` で返す

#### Service 処理詳細

1. `ProductRepository.GetActiveByAccountAsync(accountId)` を呼ぶ
2. 取得した `Product` のリストを `ProductResponse` に変換する
3. `Supplier?.SupplierName ?? string.Empty` を `supplierName` に設定する

#### 利用 Repository

##### ProductRepository.GetActiveByAccountAsync

目的:

- テナント内の商品一覧を仕入先情報付きで取得する

SQL の要点:

- `FROM products p`
- `INNER JOIN suppliers s ON s.id = p.supplier_id`
- `WHERE p.account_id = @account_id`
- `ORDER BY p.product_code`

#### 出力項目

- `productId`
- `productCode`
- `productName`
- `supplierId`
- `supplierName`
- `unitPrice`
- `isActive`
- `updatedAtUtc`

### 5.2 倉庫一覧取得

#### 基本情報

- メソッド: `GET`
- パス: `/api/warehouses`
- 認証: 必須
- Controller: `WarehousesController.GetWarehouses`
- Service: `MasterDataService.GetWarehousesAsync`

#### Service 処理詳細

1. `WarehouseRepository.GetByAccountAsync(accountId)` を呼ぶ
2. `WarehouseResponse` に変換する

#### 利用 Repository

##### WarehouseRepository.GetByAccountAsync

SQL の要点:

- `FROM warehouses`
- `WHERE account_id = @account_id`
- `ORDER BY warehouse_code`

#### 出力項目

- `warehouseId`
- `warehouseCode`
- `warehouseName`
- `address`
- `isActive`
- `updatedAtUtc`

### 5.3 仕入先一覧取得

#### 基本情報

- メソッド: `GET`
- パス: `/api/suppliers`
- 認証: 必須
- Controller: `SuppliersController.GetSuppliers`
- Service: `MasterDataService.GetSuppliersAsync`

#### Service 処理詳細

1. `SupplierRepository.GetByAccountAsync(accountId)` を呼ぶ
2. `SupplierResponse` に変換する

#### 利用 Repository

##### SupplierRepository.GetByAccountAsync

SQL の要点:

- `FROM suppliers`
- `WHERE account_id = @account_id`
- `ORDER BY supplier_code`

#### 出力項目

- `supplierId`
- `supplierCode`
- `supplierName`
- `contactName`
- `phoneNumber`
- `updatedAtUtc`

### 5.4 発注理由一覧取得

#### 基本情報

- メソッド: `GET`
- パス: `/api/order-reasons`
- 認証: 必須
- Controller: `OrderReasonsController.GetOrderReasons`
- Service: `MasterDataService.GetOrderReasonsAsync`

#### Service 処理詳細

1. `ReasonRepository.GetOrderReasonsAsync(accountId)` を呼ぶ
2. `ReasonResponse` に変換する
3. `adjustmentType` は設定しない

#### 利用 Repository

##### ReasonRepository.GetOrderReasonsAsync

SQL の要点:

- `FROM order_reasons`
- `WHERE account_id = @account_id`
- `ORDER BY sort_order`

### 5.5 在庫調整理由一覧取得

#### 基本情報

- メソッド: `GET`
- パス: `/api/inventory-adjustment-reasons`
- 認証: 必須
- Controller: `InventoryAdjustmentReasonsController.GetInventoryAdjustmentReasons`
- Service: `MasterDataService.GetInventoryAdjustmentReasonsAsync`

#### Service 処理詳細

1. `ReasonRepository.GetInventoryAdjustmentReasonsAsync(accountId)` を呼ぶ
2. `ReasonResponse` に変換する
3. `adjustmentType` を設定する

#### 利用 Repository

##### ReasonRepository.GetInventoryAdjustmentReasonsAsync

SQL の要点:

- `FROM inventory_adjustment_reasons`
- `WHERE account_id = @account_id`
- `ORDER BY sort_order`

## 6. 発注 API 詳細

### 6.1 発注一覧取得

#### 基本情報

- メソッド: `GET`
- パス: `/api/orders`
- 認証: 必須
- Controller: `OrdersController.GetOrders`
- Service: `OrderService.GetOrdersAsync`

#### Controller 処理

1. `User.GetAccountId()` で `account_id` 取得
2. `_orderService.GetOrdersAsync(accountId)` を呼ぶ
3. `200 OK` で返す

#### Service 処理詳細

1. `OrderRepository.GetByAccountAsync(accountId)` を呼ぶ
2. `Order` のリストを `MapOrder` で `OrderResponse` に変換する

#### 利用 Repository

##### OrderRepository.GetByAccountAsync

内部的には `QueryOrdersAsync(accountId, null)` を呼ぶ。

SQL の要点:

- `FROM orders o`
- `INNER JOIN suppliers s`
- `INNER JOIN warehouses w`
- `INNER JOIN order_reasons r`
- `LEFT JOIN order_details od`
- `LEFT JOIN products p`
- `WHERE o.account_id = @account_id`
- `ORDER BY o.ordered_at_utc DESC, od.id`

Repository 内部処理:

1. 1 行ずつ読み取る
2. `order_id` 単位で `Dictionary<Guid, Order>` に集約する
3. 明細がある場合は `Order.Details` に追加する
4. 最終的に `List<Order>` として返す

#### 出力

- 発注ヘッダ
- 明細配列
- 仕入先名
- 倉庫名
- 理由名

### 6.2 発注詳細取得

#### 基本情報

- メソッド: `GET`
- パス: `/api/orders/{orderId}`
- 認証: 必須
- Controller: `OrdersController.GetOrder`
- Service: `OrderService.GetOrderAsync`

#### Controller 処理

1. ルートパラメータ `orderId` を受け取る
2. `User.GetAccountId()` を取得する
3. `_orderService.GetOrderAsync(accountId, orderId)` を呼ぶ
4. `200 OK` で返す

#### Service 処理詳細

1. `OrderRepository.GetByIdAsync(accountId, orderId)` を呼ぶ
2. 該当発注が存在しない場合は `404 Not Found`
3. `MapOrder(order)` で `OrderResponse` に変換する

#### 利用 Repository

##### OrderRepository.GetByIdAsync

内部的には `QueryOrdersAsync(accountId, orderId)` を呼ぶ。

追加条件:

- `(@order_id IS NULL OR o.id = @order_id)`

### 6.3 発注作成

#### 基本情報

- メソッド: `POST`
- パス: `/api/orders`
- 認証: 必須
- Controller: `OrdersController.CreateOrder`
- Service: `OrderService.CreateOrderAsync`

#### 入力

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

#### Controller 処理

1. `CreateOrderRequest` を受け取る
2. `User.GetAccountId()` を取得する
3. `User.GetUserId()` を取得する
4. `_orderService.CreateOrderAsync(accountId, userId, request)` を呼ぶ
5. 戻り値を `201 Created` で返す
6. `Location` 相当として `GetOrder` を指す `CreatedAtAction` を利用する

#### Service 処理詳細

1. `request.Lines.Count == 0` の場合 `400 Bad Request`
2. `UserRepository.GetByIdAsync(accountId, userId)` を呼ぶ
3. ユーザーが見つからない場合 `401 Unauthorized`
4. `SupplierRepository.GetByIdAsync(accountId, request.SupplierId)` を呼ぶ
5. 見つからない場合 `400 Bad Request`
6. `WarehouseRepository.GetByIdAsync(accountId, request.WarehouseId)` を呼ぶ
7. 見つからない場合 `400 Bad Request`
8. `ReasonRepository.GetOrderReasonAsync(accountId, request.ReasonId)` を呼ぶ
9. 見つからない場合 `400 Bad Request`
10. `warehouse.IsActive == false` の場合 `400 Bad Request`
11. 明細から `productIds` を重複排除して抽出する
12. `ProductRepository.GetByIdsAsync(accountId, productIds)` を呼ぶ
13. 取得件数と要求件数が一致しない場合 `400 Bad Request`
14. `productsById` 辞書を作る
15. `orderDetails` と `totalAmount` を初期化する
16. 各明細行について以下を実施する
    - `line.Quantity <= 0` の場合 `400 Bad Request`
    - 対応する `product` を辞書から取得
    - `product.IsActive == false` の場合 `400 Bad Request`
    - `product.SupplierId != supplier.Id` の場合 `400 Bad Request`
    - `lineTotal = product.UnitPrice * line.Quantity`
    - `totalAmount += lineTotal`
    - `OrderDetail` を生成して `orderDetails` に追加
17. `Order` を生成する
    - `Id = Guid.NewGuid()`
    - `AccountId = accountId`
    - `OrderedByUserId = userId`
    - `OrderNumber = "PO-" + UTC日時`
    - `Status = "SUBMITTED"`
    - `Notes = request.Notes.Trim()`
    - `TotalAmount = totalAmount`
    - `OrderedAtUtc = DateTime.UtcNow`
    - `CreatedAtUtc = DateTime.UtcNow`
18. 明細ごとに `detail.OrderId = order.Id` を設定する
19. `OrderRepository.AddAsync(order)` を呼ぶ
20. `MapOrder(order)` を返す

#### 利用 Repository

##### ProductRepository.GetByIdsAsync

SQL の要点:

- `p.id = ANY(@product_ids)`
- `INNER JOIN suppliers s ON s.id = p.supplier_id`

##### OrderRepository.AddAsync

処理:

1. PostgreSQL 接続を開く
2. トランザクションを開始する
3. `orders` にヘッダ INSERT
4. `order_details` に明細を 1 行ずつ INSERT
5. コミットする

INSERT 対象:

- `orders`
  - `id`
  - `account_id`
  - `ordered_by_user_id`
  - `supplier_id`
  - `warehouse_id`
  - `order_reason_id`
  - `order_number`
  - `status`
  - `notes`
  - `total_amount`
  - `ordered_at_utc`
  - `created_at_utc`
- `order_details`
  - `id`
  - `order_id`
  - `product_id`
  - `quantity`
  - `unit_price`
  - `line_total`

#### 業務ルール

- 発注は最低 1 明細必要
- 数量は正数のみ
- 商品は指定仕入先に属していなければならない
- 単価は商品マスタの `unit_price` を採用する
- 発注ステータスは現状固定で `SUBMITTED`

## 7. 在庫調整 API 詳細

### 7.1 在庫調整一覧取得

#### 基本情報

- メソッド: `GET`
- パス: `/api/inventory-adjustments`
- 認証: 必須
- Controller: `InventoryAdjustmentsController.GetAdjustments`
- Service: `InventoryService.GetAdjustmentsAsync`

#### Controller 処理

1. `User.GetAccountId()` を取得する
2. `_inventoryService.GetAdjustmentsAsync(accountId)` を呼ぶ
3. `200 OK` で返す

#### Service 処理詳細

1. `InventoryAdjustmentRepository.GetByAccountAsync(accountId)` を呼ぶ
2. `balances` 辞書を初期化する
3. `AdjustedAtUtc` 昇順に並び替えた `orderedAdjustments` を作る
4. `orderedAdjustments` を先頭から走査し、商品 + 倉庫単位で残高を積み上げる
5. 元の `adjustments` を走査し、各調整に対応する `balanceAfterAdjustment` を計算する
6. `MapAdjustment` で `InventoryAdjustmentResponse` に変換する

#### 利用 Repository

##### InventoryAdjustmentRepository.GetByAccountAsync

SQL の要点:

- `FROM inventory_adjustments ia`
- `INNER JOIN products p`
- `INNER JOIN warehouses w`
- `INNER JOIN inventory_adjustment_reasons r`
- `WHERE ia.account_id = @account_id`
- `ORDER BY ia.adjusted_at_utc DESC`

#### 備考

- 返却時の `balanceAfterAdjustment` は Service 側で再計算している

### 7.2 在庫調整作成

#### 基本情報

- メソッド: `POST`
- パス: `/api/inventory-adjustments`
- 認証: 必須
- Controller: `InventoryAdjustmentsController.CreateAdjustment`
- Service: `InventoryService.CreateAdjustmentAsync`

#### 入力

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

#### Controller 処理

1. `CreateInventoryAdjustmentRequest` を受け取る
2. `User.GetAccountId()` を取得する
3. `User.GetUserId()` を取得する
4. `_inventoryService.CreateAdjustmentAsync(accountId, userId, request)` を呼ぶ
5. `200 OK` で返す

#### Service 処理詳細

1. `request.Quantity <= 0` の場合 `400 Bad Request`
2. `ProductRepository.GetByIdAsync(accountId, request.ProductId)` を呼ぶ
3. 見つからない場合 `400 Bad Request`
4. `WarehouseRepository.GetByIdAsync(accountId, request.WarehouseId)` を呼ぶ
5. 見つからない場合 `400 Bad Request`
6. `ReasonRepository.GetInventoryAdjustmentReasonAsync(accountId, request.ReasonId)` を呼ぶ
7. 見つからない場合 `400 Bad Request`
8. `product.IsActive == false` の場合 `400 Bad Request`
9. `warehouse.IsActive == false` の場合 `400 Bad Request`
10. `reason.AdjustmentType.Equals("DECREASE", OrdinalIgnoreCase)` を判定する
11. 減算理由なら `signedQuantity = -request.Quantity`
12. それ以外は `signedQuantity = request.Quantity`
13. `InventoryAdjustmentRepository.GetCurrentBalanceAsync(accountId, request.ProductId, request.WarehouseId)` を呼ぶ
14. `currentBalance + signedQuantity < 0` の場合 `400 Bad Request`
15. `InventoryAdjustment` を生成する
    - `Id = Guid.NewGuid()`
    - `AccountId = accountId`
    - `AdjustedByUserId = userId`
    - `ProductId = product.Id`
    - `WarehouseId = warehouse.Id`
    - `InventoryAdjustmentReasonId = reason.Id`
    - `QuantityDelta = signedQuantity`
    - `UnitCost = request.UnitCost > 0 ? request.UnitCost : product.UnitPrice`
    - `ReferenceNumber = request.ReferenceNumber.Trim()`
    - `Notes = request.Notes.Trim()`
    - `AdjustedAtUtc = DateTime.UtcNow`
16. `InventoryAdjustmentRepository.AddAsync(adjustment)` を呼ぶ
17. `MapAdjustment(adjustment, currentBalance + signedQuantity)` を返す

#### 利用 Repository

##### InventoryAdjustmentRepository.GetCurrentBalanceAsync

目的:

- 指定商品 + 指定倉庫の現在庫合計を算出する

SQL の要点:

- `SELECT COALESCE(SUM(quantity_delta), 0)`
- `FROM inventory_adjustments`
- `WHERE account_id = @account_id`
- `AND product_id = @product_id`
- `AND warehouse_id = @warehouse_id`

##### InventoryAdjustmentRepository.AddAsync

目的:

- `inventory_adjustments` に新規調整を INSERT する

#### 業務ルール

- 数量は必ず正数入力
- 減算かどうかは理由マスタの `adjustment_type` で決定する
- マイナス在庫は禁止
- `unitCost <= 0` の場合は商品単価で補完する

## 8. 認証付き API の共通前提

以下の API は Bearer トークン必須である。

- `GET /api/products`
- `GET /api/warehouses`
- `GET /api/suppliers`
- `GET /api/order-reasons`
- `GET /api/inventory-adjustment-reasons`
- `GET /api/orders`
- `GET /api/orders/{orderId}`
- `POST /api/orders`
- `GET /api/inventory-adjustments`
- `POST /api/inventory-adjustments`

Bearer トークンが無効または期限切れの場合、認証ハンドラで失敗する。

## 9. DB初期化と API の関係

アプリ起動時に `DatabaseInitializer.InitializeAsync()` が実行される。  
そのため、API 実行前提として以下が整う。

- 必要テーブル作成
- 初期アカウント作成
- 初期ユーザー作成
- 商品 / 倉庫 / 仕入先 / 理由マスタ作成
- 初期在庫調整データ作成

この初期データを前提に、OTP ログインや発注作成のサンプルが成立する。

## 10. 現状の設計上の特徴

本 API 実装は意図的に fat MVC 構成であり、以下の特徴を持つ。

- Controller は薄い
- Service は大きい
- Service が複数 Repository を直接呼び出す
- Repository は SQL とマッピングを直接持つ
- Domain クラスは永続化モデルに近い

このため、今後の設計改善フェーズでは以下が分解対象になる。

- 入力検証
- 業務ルール
- 集計ロジック
- SQL 実行責務
- DTO 変換責務
