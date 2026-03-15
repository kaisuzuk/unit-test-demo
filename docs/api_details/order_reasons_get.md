# GET /api/order-reasons

## 1. 基本情報

- HTTP Method: `GET`
- Path: `/api/order-reasons`
- 認証: 必須
- Controller: `OrderReasonsController.GetOrderReasons`
- Service: `MasterDataService.GetOrderReasonsAsync`
- Repository: `ReasonRepository`

## 2. 目的

発注理由マスタ一覧を取得する。

## 3. 処理詳細

### 3.1 Controller

1. `account_id` を claims から取得
2. `MasterDataService.GetOrderReasonsAsync(accountId)` を呼ぶ
3. `200 OK` を返す

### 3.2 Service

1. `ReasonRepository.GetOrderReasonsAsync(accountId)` を呼ぶ
2. 各 `OrderReason` を `ReasonResponse` へ変換する
3. `adjustmentType` は設定しない

### 3.3 Repository / SQL

SQL:

- `FROM order_reasons`
- `WHERE account_id = @account_id`
- `ORDER BY sort_order`

## 4. レスポンス項目

- `reasonId`
- `reasonCode`
- `reasonName`
- `sortOrder`
- `updatedAtUtc`
