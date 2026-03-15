# GET /api/orders

## 1. 基本情報

- HTTP Method: `GET`
- Path: `/api/orders`
- 認証: 必須
- Controller: `OrdersController.GetOrders`
- Service: `OrderService.GetOrdersAsync`
- Repository: `OrderRepository`

## 2. 目的

認証ユーザーのテナントに属する発注一覧を取得する。

## 3. 処理詳細

### 3.1 Controller

1. `User.GetAccountId()` を取得
2. `OrderService.GetOrdersAsync(accountId)` を呼ぶ
3. `200 OK` で返す

### 3.2 Service

1. `OrderRepository.GetByAccountAsync(accountId)` を呼ぶ
2. 取得した `Order` の一覧を `MapOrder` で `OrderResponse` に変換

### 3.3 Repository / SQL

内部メソッド:

- `QueryOrdersAsync(accountId, null)`

SQL 結合対象:

- `orders`
- `suppliers`
- `warehouses`
- `order_reasons`
- `order_details`
- `products`

SQL 条件:

- `o.account_id = @account_id`
- `ORDER BY o.ordered_at_utc DESC, od.id`

Repository 内部組み立て:

1. 行ごとに `order_id` を読む
2. まだ辞書に存在しなければ `Order` ヘッダを作る
3. 明細行が存在すれば `OrderDetail` を追加する
4. 全件読了後に `Dictionary<Guid, Order>.Values` を返す

## 4. レスポンス項目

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

## 5. 備考

- 発注一覧でも明細配列を含む
