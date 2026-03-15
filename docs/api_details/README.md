# API個別詳細設計一覧

本ディレクトリは「1 API 1 ファイル」の詳細設計書を格納する。

## 認証

- [POST /api/auth/request-otp](./auth_request_otp.md)
- [POST /api/auth/verify-otp](./auth_verify_otp.md)

## マスタ参照

- [GET /api/products](./products_get.md)
- [GET /api/warehouses](./warehouses_get.md)
- [GET /api/suppliers](./suppliers_get.md)
- [GET /api/order-reasons](./order_reasons_get.md)
- [GET /api/inventory-adjustment-reasons](./inventory_adjustment_reasons_get.md)

## 発注

- [GET /api/orders](./orders_get.md)
- [GET /api/orders/{orderId}](./orders_get_by_id.md)
- [POST /api/orders](./orders_post.md)

## 在庫調整

- [GET /api/inventory-adjustments](./inventory_adjustments_get.md)
- [POST /api/inventory-adjustments](./inventory_adjustments_post.md)
