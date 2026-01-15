# AuthService (Signature-based JWT Auth)

A minimal **signature-based authentication** microservice built with **ASP.NET Core (.NET 8)**.
It serves as a practical portfolio example of an auth flow for a **multiplayer Unity game**.

Core idea: a client proves **key ownership** by signing a short-lived **challenge (nonce)**.
On success, the service issues **JWT access + refresh tokens** and **creates/updates a user account**
record in **Firebase/Firestore**.

**Integration example:**  
`Unity Client → Game Server → AuthService → Game Server → Unity Client`

> Portfolio note: this repository contains no game code/assets and no private infrastructure details.

---

## EN — Why it exists

Instead of username/password:
- the server issues a one-time **challenge (nonce)** with TTL
- the client **signs** the nonce using its private key
- the service **verifies** the signature (Ed25519)
- returns **JWT access + refresh tokens**
- the rest of the backend uses standard JWT authorization

On first successful login the service creates a **user account** (keyed by `userId` / public key),
and on subsequent logins it updates `lastLoginUtc`.

---

## EN — Features

- Challenge/nonce flow with **TTL** and **one-time use** (replay protection)
- **Ed25519** signature verification against the nonce
- Short-lived **JWT access token**
- **Refresh token rotation** with **SHA-256 hashed** storage in Firestore
- Firebase/Firestore storage:
  - user record: `userId`, `createdAtUtc`, `lastLoginUtc`
  - refresh token: `refreshTokenHash`, `refreshTokenExpiresAtUtc`

---

## EN — API (high level)

1. `POST /auth/challenge` → returns `{ challengeId, nonce, expiresAtUtc }`
2. Client signs `nonce`
3. `POST /auth/login` → verifies challenge + signature → returns `{ accessToken, refreshToken }`
4. `POST /auth/refresh` → rotates refresh token → returns a new token pair

---

## EN — Configuration / Local run

- JWT settings (issuer/audience/secret, lifetimes)
- Firebase credentials (service account json) loaded via configuration/environment

---

# RU — Описание

**AuthService** — минимальный микросервис **signature-based** авторизации на **ASP.NET Core (.NET 8)**.
Это портфолио-пример того, как можно построить auth flow для **мультиплеерной Unity-игры**.

Идея простая: клиент подтверждает **владение ключом**, подписывая одноразовый **challenge (nonce)**.
После успешной проверки сервис выдаёт **JWT access + refresh** и создаёт/обновляет запись пользователя
в **Firebase/Firestore**.

**Пример интеграции:**  
`Unity Client → Game Server → AuthService → Game Server → Unity Client`

> Примечание: репозиторий не содержит кода игры/ассетов и приватных деталей инфраструктуры.

---

## RU — Зачем он нужен

Вместо классической авторизации (username/password):
- сервер выдаёт одноразовый **challenge (nonce)** с TTL
- клиент **подписывает** nonce приватным ключом
- микросервис **проверяет подпись** (Ed25519)
- выдаёт **JWT access + refresh**
- дальше вся экосистема работает по обычной JWT-авторизации

При первом логине сервис создаёт пользователя (ключ — `userId`/public key), при последующих — обновляет `lastLoginUtc`.

---

## RU — Что реализовано

- **Challenge/nonce flow** с TTL и одноразовым использованием (защита от replay)
- Валидация **Ed25519** подписи по nonce
- Короткоживущий **JWT access token**
- **Refresh token rotation**: refresh токены в базе хранятся не в открытом виде, а как **SHA-256 hash**
- Firebase/Firestore как простое хранилище:
  - user record: `userId`, `createdAtUtc`, `lastLoginUtc`
  - refresh token: `refreshTokenHash`, `refreshTokenExpiresAtUtc`

---

## RU — Как работает (по шагам)

1) `POST /auth/challenge` → `{challengeId, nonce, expiresAtUtc}`  
2) Клиент подписывает `nonce`  
3) `POST /auth/login` → отправляем `challengeId` + подпись  
4) Микросервис:
   - проверяет, что challenge валиден/не истёк/не использован
   - проверяет подпись
   - создаёт пользователя при первом логине или обновляет `lastLoginUtc`
   - выдаёт `{accessToken, refreshToken}`
5) Когда access token истёк → `POST /auth/refresh` и получаем новую пару токенов (rotation)
