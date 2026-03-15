# POST /api/inventory-adjustments

## 1. 基本情報

- HTTP Method: `POST`
- Path: `/api/inventory-adjustments`
- 認証: 必須
- Controller: `InventoryAdjustmentsController.CreateAdjustment`
- Service: `InventoryService.CreateAdjustmentAsync`
- 主な Repository:
  - `ProductRepository`
  - `WarehouseRepository`
  - `ReasonRepository`
  - `InventoryAdjustmentRepository`

## 2. 目的

在庫調整を 1 件登録する。  
理由マスタに応じて増減符号を決め、更新後在庫が負にならないことを保証する。

## 3. リクエスト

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

## 4. レスポンス

Status: `200 OK`

返却内容:

- 登録した在庫調整
- 調整後在庫

## 5. 処理詳細

### 5.1 Controller

1. `CreateInventoryAdjustmentRequest` を受け取る
2. `account_id`, `user_id` を claims から取得
3. `InventoryService.CreateAdjustmentAsync(accountId, userId, request)` を呼ぶ
4. `200 OK` で返す

### 5.2 Service

1. `request.Quantity <= 0` なら `400 Bad Request`
2. `ProductRepository.GetByIdAsync(accountId, request.ProductId)` を呼ぶ
3. 商品がなければ `400 Bad Request`
4. `WarehouseRepository.GetByIdAsync(accountId, request.WarehouseId)` を呼ぶ
5. 倉庫がなければ `400 Bad Request`
6. `ReasonRepository.GetInventoryAdjustmentReasonAsync(accountId, request.ReasonId)` を呼ぶ
7. 理由がなければ `400 Bad Request`
8. 商品が inactive なら `400 Bad Request`
9. 倉庫が inactive なら `400 Bad Request`
10. `reason.AdjustmentType == "DECREASE"` の場合 `signedQuantity = -request.Quantity`
11. それ以外は `signedQuantity = request.Quantity`
12. `InventoryAdjustmentRepository.GetCurrentBalanceAsync(accountId, request.ProductId, request.WarehouseId)` を呼ぶ
13. `currentBalance + signedQuantity < 0` の場合 `400 Bad Request`
14. `InventoryAdjustment` を組み立てる
15. `UnitCost = request.UnitCost > 0 ? request.UnitCost : product.UnitPrice`
16. `ReferenceNumber`, `Notes` を trim する
17. `InventoryAdjustmentRepository.AddAsync(adjustment)` を呼ぶ
18. `MapAdjustment(adjustment, currentBalance + signedQuantity)` を返す

### 5.3 Repository / SQL

#### InventoryAdjustmentRepository.GetCurrentBalanceAsync

SQL:

- `SELECT COALESCE(SUM(quantity_delta), 0)`
- `FROM inventory_adjustments`
- `WHERE account_id = @account_id`
- `AND product_id = @product_id`
- `AND warehouse_id = @warehouse_id`

#### InventoryAdjustmentRepository.AddAsync

INSERT 対象:

- `id`
- `account_id`
- `adjusted_by_user_id`
- `product_id`
- `warehouse_id`
- `inventory_adjustment_reason_id`
- `quantity_delta`
- `unit_cost`
- `reference_number`
- `notes`
- `adjusted_at_utc`

## 6. バリデーション

- 数量は正数
- 商品存在
- 倉庫存在
- 理由存在
- 商品が有効
- 倉庫が有効
- 更新後在庫が 0 未満にならない

## 7. エラー

- `400 Bad Request`
  - `"Adjustment quantity must be greater than zero."`
  - `"Product not found."`
  - `"Warehouse not found."`
  - `"Inventory adjustment reason not found."`
  - `"Cannot adjust an inactive product."`
  - `"Cannot adjust stock in an inactive warehouse."`
  - `"Inventory cannot drop below zero."`
