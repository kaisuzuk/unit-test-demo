# GET /api/products

## 1. 基本情報

- HTTP Method: `GET`
- Path: `/api/products`
- 認証: 必須
- Controller: `ProductsController.GetProducts`
- Service: `MasterDataService.GetProductsAsync`
- Repository: `ProductRepository`

## 2. 目的

認証ユーザーの `account_id` に属する商品一覧を取得する。

## 3. リクエスト

### 3.1 ヘッダ

```http
Authorization: Bearer {accessToken}
```

### 3.2 パラメータ

- なし

## 4. レスポンス

Status: `200 OK`

```json
[
  {
    "productId": "e1000000-0000-0000-0000-000000000001",
    "productCode": "PRD-100",
    "productName": "A5 Notebook",
    "supplierId": "c1000000-0000-0000-0000-000000000001",
    "supplierName": "Northwind Supply",
    "unitPrice": 4.50,
    "isActive": true,
    "updatedAtUtc": "2026-03-15T11:20:19.41945Z"
  }
]
```

## 5. 処理詳細

### 5.1 Controller

1. Bearer 認証を通す
2. `User.GetAccountId()` で `account_id` を取得
3. `MasterDataService.GetProductsAsync(accountId)` を呼ぶ
4. `Ok(...)` で返す

### 5.2 Service

1. `ProductRepository.GetActiveByAccountAsync(accountId)` を呼ぶ
2. 取得した `Product` リストを `ProductResponse` に変換
3. `Supplier?.SupplierName ?? string.Empty` を `supplierName` に設定

### 5.3 Repository / SQL

SQL の要点:

- `FROM products p`
- `INNER JOIN suppliers s ON s.id = p.supplier_id`
- `WHERE p.account_id = @account_id`
- `ORDER BY p.product_code`

返却組み立て:

- `Product`
- ネストされた `Supplier`

## 6. エラー

- 認証失敗時は認証ミドルウェアで拒否

## 7. 備考

- メソッド名は `GetActiveByAccountAsync` だが、現状 SQL は `is_active` で絞っていない
- 返却 DTO には `isActive` を含む
