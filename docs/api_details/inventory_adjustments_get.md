# GET /api/inventory-adjustments

## 1. 基本情報

- HTTP Method: `GET`
- Path: `/api/inventory-adjustments`
- 認証: 必須
- Controller: `InventoryAdjustmentsController.GetAdjustments`
- Service: `InventoryService.GetAdjustmentsAsync`
- Repository: `InventoryAdjustmentRepository`

## 2. 目的

在庫調整履歴一覧を取得し、各商品・倉庫単位の調整後残高を返す。

## 3. 処理詳細

### 3.1 Controller

1. `User.GetAccountId()` を取得
2. `InventoryService.GetAdjustmentsAsync(accountId)` を呼ぶ
3. `200 OK` で返す

### 3.2 Service

1. `InventoryAdjustmentRepository.GetByAccountAsync(accountId)` を呼ぶ
2. `balances` 辞書を初期化
3. `AdjustedAtUtc` 昇順で `orderedAdjustments` を作成
4. 調整ごとに `(ProductId, WarehouseId)` をキーに残高を積み上げる
5. 元の一覧順で `MapAdjustment` を適用し `InventoryAdjustmentResponse` を作る
6. `BalanceAfterAdjustment` に計算済み残高を設定する

### 3.3 Repository / SQL

SQL 結合対象:

- `inventory_adjustments`
- `products`
- `warehouses`
- `inventory_adjustment_reasons`

SQL 条件:

- `ia.account_id = @account_id`
- `ORDER BY ia.adjusted_at_utc DESC`

## 4. レスポンス項目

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
