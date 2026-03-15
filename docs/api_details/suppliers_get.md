# GET /api/suppliers

## 1. 基本情報

- HTTP Method: `GET`
- Path: `/api/suppliers`
- 認証: 必須
- Controller: `SuppliersController.GetSuppliers`
- Service: `MasterDataService.GetSuppliersAsync`
- Repository: `SupplierRepository`

## 2. 目的

認証ユーザーのテナントに属する仕入先一覧を取得する。

## 3. 処理詳細

### 3.1 Controller

1. `User.GetAccountId()` を取得
2. `MasterDataService.GetSuppliersAsync(accountId)` を呼ぶ
3. `200 OK` で返す

### 3.2 Service

1. `SupplierRepository.GetByAccountAsync(accountId)` を呼ぶ
2. `SupplierResponse` の一覧へ変換する

### 3.3 Repository / SQL

SQL:

- `FROM suppliers`
- `WHERE account_id = @account_id`
- `ORDER BY supplier_code`

## 4. レスポンス項目

- `supplierId`
- `supplierCode`
- `supplierName`
- `contactName`
- `phoneNumber`
- `updatedAtUtc`

## 5. エラー

- 認証失敗時のみ拒否
