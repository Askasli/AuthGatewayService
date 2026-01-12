# AuthService

A minimal wallet-based authentication microservice built with **ASP.NET Core (.NET 8)**.
I use it as a practical example of an auth flow for a **multiplayer Unity game**.

The core idea: a player proves wallet ownership by signing a short-lived **challenge (nonce)**.
On success, the service issues **JWT access token + refresh token** and **creates/updates a user account**
record in **Firebase/Firestore**.

**Integration used in the project:**  
`Unity Client → Game Server → WalletAuthService → Game Server → Unity Client`

# EN — Why it exists

Instead of username/password:
- the server requests a one-time **challenge (nonce)** with TTL
- the client **signs** the nonce with the wallet
- the service **verifies** the signature
- returns **JWT access + refresh tokens**
- the rest of the backend works with standard JWT authorization

On first successful login the service creates a **user account** (keyed by wallet address),
and on subsequent logins it updates `lastLoginUtc`.

# EN — Features

- Challenge/nonce flow with **TTL** and **one-time use** (replay protection)
- **Ed25519** signature verification against the nonce
- Short-lived **JWT access token**
- **Refresh token rotation** with **SHA-256 hashed** storage in Firestore
- Firebase/Firestore storage:
  - user record: `walletAddress`, `createdAtUtc`, `lastLoginUtc`
  - refresh token: `refreshTokenHash`, `refreshTokenExpiresAtUtc`

# EN — API (high level)

1. `POST /auth/challenge` → returns `{ challengeId, nonce, expiresAtUtc }`
2. Client signs `nonce`
3. `POST /auth/login` → verifies challenge + signature → returns `{ accessToken, refreshToken }`
4. `POST /auth/refresh` → rotates refresh token → returns a new token pair

# EN — Configuration / Local run

- JWT settings (issuer/audience/secret, lifetimes)
- Firebase credentials (service account json) loaded via configuration/environment

------------------------------------------------------------------------------------------------------------------------------------------------------------

# RU — Описание
**WalletAuthService** - Идея простая: пользователь подтверждает владение кошельком, подписывая одноразовый challenge (nonce).
После успешной проверки сервис выдаёт JWT access token + refresh token и создаёт/обновляет учетную запись
пользователя в Firebase/Firestore.

# Зачем он нужен
Вместо классической авторизации:
- сервер запрашивает одноразовый **challenge (nonce)** с TTL
- клиент **подписывает** nonce кошельком
- микросервис **проверяет подпись**
- выдаёт **JWT access + refresh**
- дальше клиент ходит в API по JWT

Это удобно, когда идентичность привязана к кошельку или внешнему провайдеру, а основная игра/бекенд работает по обычной JWT авторизации.

# Что реализовано
- **Challenge/nonce flow** с TTL и одноразовым использованием (защита от replay)
- Валидация **Ed25519** подписи по nonce
- **JWT access token** (короткоживущий)
- **Refresh token rotation**: refresh токены в базе не хранятся в открытую — только **SHA-256 hash**
- Firebase/Firestore как простое хранилище:
  - user record (wallet, createdAt, lastLogin)
  - refresh hash + expiresAt

# Как работает (по шагам)
1) `POST /auth/challenge` → получаем `{challengeId, nonce, expiresAtUtc}`  
2) Клиент подписывает `nonce` кошельком  
3) `POST /auth/login` → отправляем подпись + `challengeId`  
4) Микросервис:
   - проверяет, что challenge валиден/не истёк/не использован
   - проверяет подпись
   - создаёт пользователя при первом логине или обновляет `lastLogin`
   - выдаёт `{accessToken, refreshToken}`
5) Когда access token истёк → `POST /auth/refresh` и получаем новую пару токенов (rotation)