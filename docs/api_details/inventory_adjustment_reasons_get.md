# GET /api/inventory-adjustment-reasons

## 1. 基本情報

- HTTP Method: `GET`
- Path: `/api/inventory-adjustment-reasons`
- 認証: 必須
- Controller: `InventoryAdjustmentReasonsController.GetInventoryAdjustmentReasons`
- Service: `MasterDataService.GetInventoryAdjustmentReasonsAsync`
- Repository: `ReasonRepository`

## 2. 目的

在庫調整理由マスタ一覧を取得する。

## 3. 処理詳細

### 3.1 Controller

1. `account_id` を claims から取得
2. `MasterDataService.GetInventoryAdjustmentReasonsAsync(accountId)` を呼ぶ
3. `200 OK` を返す

### 3.2 Service

1. `ReasonRepository.GetInventoryAdjustmentReasonsAsync(accountId)` を呼ぶ
2. 各 `InventoryAdjustmentReason` を `ReasonResponse` に変換
3. `AdjustmentType` をレスポンスへ含める

### 3.3 Repository / SQL

SQL:

- `FROM inventory_adjustment_reasons`
- `WHERE account_id = @account_id`
- `ORDER BY sort_order`

## 4. レスポンス項目

- `reasonId`
- `reasonCode`
- `reasonName`
- `adjustmentType`
- `sortOrder`
- `updatedAtUtc`
