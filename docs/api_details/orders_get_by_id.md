# GET /api/orders/{orderId}

## 1. 基本情報

- HTTP Method: `GET`
- Path: `/api/orders/{orderId}`
- 認証: 必須
- Controller: `OrdersController.GetOrder`
- Service: `OrderService.GetOrderAsync`
- Repository: `OrderRepository`

## 2. 目的

指定された発注 ID の詳細を取得する。

## 3. パスパラメータ

- `orderId`
  - 型: `Guid`
  - 必須

## 4. 処理詳細

### 4.1 Controller

1. `orderId` を受け取る
2. `account_id` を claims から取得
3. `OrderService.GetOrderAsync(accountId, orderId)` を呼ぶ
4. `200 OK` で返す

### 4.2 Service

1. `OrderRepository.GetByIdAsync(accountId, orderId)` を呼ぶ
2. 結果が `null` の場合 `404 Not Found`
3. `MapOrder(order)` を返す

### 4.3 Repository / SQL

内部メソッド:

- `QueryOrdersAsync(accountId, orderId)`

追加条件:

- `(@order_id IS NULL OR o.id = @order_id)`

## 5. エラー

- `404 Not Found`
  - `"Order not found."`
