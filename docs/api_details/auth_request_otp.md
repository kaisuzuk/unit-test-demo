# POST /api/auth/request-otp

## 1. 基本情報

- HTTP Method: `POST`
- Path: `/api/auth/request-otp`
- 認証: 不要
- Controller: `AuthController.RequestOtp`
- Service: `AuthService.RequestOtpAsync`
- 主な Repository:
  - `UserRepository`
  - `OtpRequestRepository`

## 2. 目的

指定メールアドレスのユーザーに対して OTP を発行し、OTP 要求レコードを保存する。

## 3. リクエスト

### 3.1 Body

```json
{
  "email": "buyer@demo.local"
}
```

### 3.2 項目詳細

- `email`
  - 型: `string`
  - 必須
  - Service 内で `Trim()` と `ToLowerInvariant()` により正規化される

## 4. レスポンス

### 4.1 正常系

Status: `200 OK`

```json
{
  "otpRequestId": "7ef70a9f-ee95-4647-8192-3e165ae92137",
  "email": "buyer@demo.local",
  "devOtpCode": "718985",
  "expiresAtUtc": "2026-03-15T11:25:37.622576Z"
}
```

### 4.2 レスポンス項目

- `otpRequestId`
  - 発行した OTP 要求の ID
- `email`
  - 正規化後のユーザーメールアドレス
- `devOtpCode`
  - 開発用に返している OTP
- `expiresAtUtc`
  - OTP の有効期限

## 5. 処理詳細

### 5.1 Controller

1. `RequestOtpRequest` を受け取る
2. `AuthService.RequestOtpAsync(request)` を呼び出す
3. 戻り値を `Ok(...)` で返す

### 5.2 Service

1. `request.Email` を trim + lower で正規化
2. 正規化後の値が空なら `400 Bad Request`
3. `UserRepository.FindByEmailAsync(normalizedEmail)` を呼ぶ
4. ユーザーが存在しない、または `IsActive = false` なら `404 Not Found`
5. 以下の内容で `OtpRequest` を生成
   - `Id = Guid.NewGuid()`
   - `AccountId = user.AccountId`
   - `UserId = user.Id`
   - `Code = 6 桁乱数`
   - `RequestedAtUtc = DateTime.UtcNow`
   - `ExpiresAtUtc = UtcNow + 5分`
6. `OtpRequestRepository.AddAsync(otpRequest)` を呼び DB 登録
7. `RequestOtpResponse` を生成して返却

### 5.3 Repository / SQL

#### UserRepository.FindByEmailAsync

用途:

- email でユーザー 1 件を検索

SQL 条件:

- `lower(email) = lower(@email)`
- `LIMIT 1`

#### OtpRequestRepository.AddAsync

用途:

- `otp_requests` へ新規レコードを登録

INSERT 項目:

- `id`
- `account_id`
- `user_id`
- `code`
- `requested_at_utc`
- `expires_at_utc`
- `consumed_at_utc`

## 6. バリデーション

- email が空文字でないこと
- 対象ユーザーが存在すること
- 対象ユーザーが有効であること

## 7. エラー

- `400 Bad Request`
  - `"Email is required."`
- `404 Not Found`
  - `"Active user not found for the supplied email."`

## 8. 備考

- `devOtpCode` は学習用・開発用の仕様
- 本番運用では OTP をレスポンスへ含めない
