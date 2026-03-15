# POST /api/auth/verify-otp

## 1. 基本情報

- HTTP Method: `POST`
- Path: `/api/auth/verify-otp`
- 認証: 不要
- Controller: `AuthController.VerifyOtp`
- Service: `AuthService.VerifyOtpAsync`
- 主な Repository:
  - `UserRepository`
  - `OtpRequestRepository`

## 2. 目的

入力された OTP を検証し、正しい場合はアクセストークンを発行する。

## 3. リクエスト

```json
{
  "email": "buyer@demo.local",
  "code": "718985"
}
```

### 3.1 項目詳細

- `email`
  - 型: `string`
  - 必須
  - trim + lower 正規化対象
- `code`
  - 型: `string`
  - 必須
  - trim 対象

## 4. レスポンス

Status: `200 OK`

```json
{
  "accessToken": "Bearer 用トークン文字列",
  "expiresAtUtc": "2026-03-15T19:21:12.980917Z",
  "userId": "b1000000-0000-0000-0000-000000000001",
  "accountId": "a1000000-0000-0000-0000-000000000001",
  "email": "buyer@demo.local"
}
```

## 5. 処理詳細

### 5.1 Controller

1. `VerifyOtpRequest` を受け取る
2. `AuthService.VerifyOtpAsync(request)` を呼ぶ
3. 戻り値を `Ok(...)` で返す

### 5.2 Service

1. email を trim + lower で正規化
2. email または code が空なら `400 Bad Request`
3. `UserRepository.FindByEmailAsync(normalizedEmail)` を呼ぶ
4. ユーザーがいない、または inactive なら `404 Not Found`
5. `OtpRequestRepository.GetLatestActiveAsync(user.Id, request.Code.Trim())` を呼ぶ
6. OTP が見つからなければ `401 Unauthorized`
7. OTP が期限切れなら `401 Unauthorized`
8. `OtpRequestRepository.MarkConsumedAsync(otpRequest.Id, DateTime.UtcNow)` を呼ぶ
9. `AccessToken:LifetimeMinutes` を構成から取得
10. 未設定なら 480 分を採用
11. `IAccessTokenProtector.Protect(...)` でトークン生成
12. `VerifyOtpResponse` を返す

### 5.3 Repository / SQL

#### OtpRequestRepository.GetLatestActiveAsync

取得条件:

- `user_id = @user_id`
- `code = @code`
- `consumed_at_utc IS NULL`
- `ORDER BY requested_at_utc DESC`
- `LIMIT 1`

#### OtpRequestRepository.MarkConsumedAsync

更新内容:

- `consumed_at_utc = @consumed_at_utc`

## 6. バリデーション

- email と code が空でないこと
- 対象ユーザーが存在し有効であること
- OTP が存在すること
- OTP が期限切れでないこと

## 7. エラー

- `400 Bad Request`
  - `"Email and code are required."`
- `404 Not Found`
  - `"Active user not found for the supplied email."`
- `401 Unauthorized`
  - `"OTP code is invalid."`
  - `"OTP code is expired."`

## 8. 備考

- 発行するトークンは JWT ではなく独自保護トークン
- トークンには `user_id` と `account_id` を含む
