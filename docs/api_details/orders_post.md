# POST /api/orders

## 1. 基本情報

- HTTP Method: `POST`
- Path: `/api/orders`
- 認証: 必須
- Controller: `OrdersController.CreateOrder`
- Service: `OrderService.CreateOrderAsync`
- 主な Repository:
  - `UserRepository`
  - `SupplierRepository`
  - `WarehouseRepository`
  - `ProductRepository`
  - `ReasonRepository`
  - `OrderRepository`

## 2. 目的

発注ヘッダと発注明細を新規作成する。

## 3. リクエスト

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

## 4. レスポンス

Status: `201 Created`

返却内容:

- 作成された発注ヘッダ
- 明細
- 合計金額

## 5. 処理詳細

### 5.1 Controller

1. `CreateOrderRequest` を受け取る
2. `account_id` と `user_id` を claims から取得
3. `OrderService.CreateOrderAsync(accountId, userId, request)` を呼ぶ
4. `CreatedAtAction(nameof(GetOrder), new { orderId = order.OrderId }, order)` で返す

### 5.2 Service

1. 明細件数が 0 なら `400 Bad Request`
2. `UserRepository.GetByIdAsync(accountId, userId)` を呼ぶ
3. ユーザーが見つからなければ `401 Unauthorized`
4. `SupplierRepository.GetByIdAsync(accountId, request.SupplierId)` を呼ぶ
5. 見つからなければ `400 Bad Request`
6. `WarehouseRepository.GetByIdAsync(accountId, request.WarehouseId)` を呼ぶ
7. 見つからなければ `400 Bad Request`
8. `ReasonRepository.GetOrderReasonAsync(accountId, request.ReasonId)` を呼ぶ
9. 見つからなければ `400 Bad Request`
10. 倉庫が inactive なら `400 Bad Request`
11. 明細から商品 ID 一覧を重複排除して取得
12. `ProductRepository.GetByIdsAsync(accountId, productIds)` を呼ぶ
13. 商品数が一致しなければ `400 Bad Request`
14. `productsById` を辞書化
15. 明細を順に検証
    - `quantity <= 0` ならエラー
    - 商品が inactive ならエラー
    - 商品の `supplier_id` と指定仕入先が不一致ならエラー
16. 各明細について `lineTotal = unitPrice * quantity` を計算
17. `totalAmount` を合計
18. `Order` と `OrderDetail` 群を構築
19. `OrderNumber = "PO-" + DateTime.UtcNow:yyyyMMddHHmmss`
20. `Status = "SUBMITTED"`
21. `Notes = request.Notes.Trim()`
22. 各明細に `OrderId` を設定
23. `OrderRepository.AddAsync(order)` を呼ぶ
24. `MapOrder(order)` を返す

### 5.3 Repository / SQL

#### ProductRepository.GetByIdsAsync

SQL 条件:

- `p.account_id = @account_id`
- `p.id = ANY(@product_ids)`

#### OrderRepository.AddAsync

処理:

1. 接続を開く
2. トランザクションを開始する
3. `orders` にヘッダ INSERT
4. `order_details` に明細を順次 INSERT
5. コミット

## 6. バリデーション

- 明細 1 件以上
- 数量は正数
- ユーザーが同一テナント所属
- 仕入先が存在
- 倉庫が存在
- 倉庫が有効
- 理由が存在
- 商品が存在
- 商品が有効
- 商品と仕入先の組み合わせが一致

## 7. エラー

- `400 Bad Request`
  - `"At least one order line is required."`
  - `"Supplier not found."`
  - `"Warehouse not found."`
  - `"Order reason not found."`
  - `"Cannot create orders against an inactive warehouse."`
  - `"One or more products were not found."`
  - `"Order quantities must be greater than zero."`
  - `"Product {code} is inactive."`
  - `"Product {code} does not belong to supplier {supplierCode}."`
- `401 Unauthorized`
  - `"The current user does not belong to the tenant."`
