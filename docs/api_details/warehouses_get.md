# GET /api/warehouses

## 1. 基本情報

- HTTP Method: `GET`
- Path: `/api/warehouses`
- 認証: 必須
- Controller: `WarehousesController.GetWarehouses`
- Service: `MasterDataService.GetWarehousesAsync`
- Repository: `WarehouseRepository`

## 2. 目的

認証ユーザーのテナントに属する倉庫一覧を取得する。

## 3. リクエスト

- Body: なし
- Query: なし
- Header: `Authorization: Bearer {accessToken}`

## 4. レスポンス

返却項目:

- `warehouseId`
- `warehouseCode`
- `warehouseName`
- `address`
- `isActive`
- `updatedAtUtc`

## 5. 処理詳細

### 5.1 Controller

1. `account_id` を claims から取得
2. `MasterDataService.GetWarehousesAsync(accountId)` を呼ぶ
3. `200 OK` で返す

### 5.2 Service

1. `WarehouseRepository.GetByAccountAsync(accountId)` を呼ぶ
2. `WarehouseResponse` のリストへ変換して返す

### 5.3 Repository / SQL

SQL:

- `FROM warehouses`
- `WHERE account_id = @account_id`
- `ORDER BY warehouse_code`

## 6. 備考

- 倉庫の active / inactive 判定はこの API ではフィルタせず値として返す
