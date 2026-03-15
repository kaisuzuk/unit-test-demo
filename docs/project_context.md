# project_context.md

Backend Architecture Learning Project Context

## Purpose

This project is a **learning-oriented backend system** designed to study software architecture patterns and testing strategies.

The implementation will intentionally start with a **fat MVC architecture**, and then gradually be refactored into:

1. Hexagonal Architecture
2. Functional Architecture
3. Functional Core / Imperative Shell

The goal is to understand how architecture affects:

* Testability
* Separation of concerns
* Maintainability
* Dependency management

This project will be implemented in:

* Language: **C#**
* Framework: **ASP.NET Core Web API**
* Database: **PostgreSQL (or SQL Server)**
* ORM: **Entity Framework Core**

---

# System Overview

This system simulates a **Retail Inventory & Purchase Order Management System**.

Each user belongs to an **account (tenant)**.

Authentication is performed using **OTP-based login**, which issues an **access token** containing:

* user_id
* account_id

All business data is scoped by **account_id**.

---

# Architecture Learning Roadmap

The project will evolve through these stages:

### Phase 1 — Fat MVC Architecture

Structure:

Controller
→ Service
→ Repository
→ DB

Characteristics:

* Large Service classes
* Multiple repositories used in single methods
* Business logic mixed with persistence
* Difficult unit testing

This is the **starting point intentionally**.

---

### Phase 2 — Hexagonal Architecture

Structure:

Controller
→ UseCase
→ Ports (Interfaces)
→ Adapters (Repositories)

Goals:

* Separate domain from infrastructure
* Depend on abstractions
* Improve testability

---

### Phase 3 — Functional Architecture

Structure:

UseCase (IO orchestration)
→ Pure Domain Logic
→ UseCase (IO)

Goals:

* Separate side effects from business logic
* Create pure functions

---

### Phase 4 — Functional Core / Imperative Shell

Structure:

Imperative Shell
→ Functional Core
→ Imperative Shell

Goals:

* All business rules become pure logic
* Infrastructure becomes outer layer

---

# Authentication Design

Authentication uses **OTP login**.

Flow:

1. Client requests OTP
2. Server generates OTP
3. OTP sent to user
4. Client submits OTP
5. Server verifies OTP
6. Server issues access token

Access token payload:

```
{
  user_id,
  account_id,
  exp
}
```

All APIs must read `user_id` and `account_id` from the token.

---

# Domain Model

## Core Business Entities

Order
OrderDetail
InventoryAdjustment

---

## Authentication Entities

User
OtpRequest
AccessToken

---

## Master Data

The system includes multiple master tables.

### Product Master

* product_id
* product_code
* product_name
* supplier_id
* unit_price
* is_active
* updated_at

---

### Warehouse Master

* warehouse_id
* warehouse_code
* warehouse_name
* address
* is_active
* updated_at

---

### Supplier Master

* supplier_id
* supplier_code
* supplier_name
* contact_name
* phone_number
* updated_at

---

### Order Reason Master

* reason_id
* reason_code
* reason_name
* sort_order
* updated_at

---

### Inventory Adjustment Reason Master

* reason_id
* reason_code
* reason_name
* adjustment_type
* sort_order
* updated_at

---

# API List

## Authentication APIs

POST /api/auth/otp/request
Request OTP code

POST /api/auth/otp/verify
Verify OTP and issue access token

POST /api/auth/logout
Invalidate token

GET /api/auth/me
Return authenticated user info

---

# Master CRUD APIs

Each master supports full CRUD.

### Product Master

GET /api/masters/products
GET /api/masters/products/{id}
POST /api/masters/products
PUT /api/masters/products/{id}
DELETE /api/masters/products/{id}

---

### Warehouse Master

GET /api/masters/warehouses
GET /api/masters/warehouses/{id}
POST /api/masters/warehouses
PUT /api/masters/warehouses/{id}
DELETE /api/masters/warehouses/{id}

---

### Supplier Master

GET /api/masters/suppliers
GET /api/masters/suppliers/{id}
POST /api/masters/suppliers
PUT /api/masters/suppliers/{id}
DELETE /api/masters/suppliers/{id}

---

### Order Reason Master

GET /api/masters/order-reasons
GET /api/masters/order-reasons/{id}
POST /api/masters/order-reasons
PUT /api/masters/order-reasons/{id}
DELETE /api/masters/order-reasons/{id}

---

### Inventory Adjustment Reason Master

GET /api/masters/inventory-adjust-reasons
GET /api/masters/inventory-adjust-reasons/{id}
POST /api/masters/inventory-adjust-reasons
PUT /api/masters/inventory-adjust-reasons/{id}
DELETE /api/masters/inventory-adjust-reasons/{id}

---

# Master Sync API

POST /api/masters/sync

Purpose:

Allow client to synchronize master data efficiently.

Client sends:

* client_datetime
* last_updated timestamps for each master

Server compares timestamps and returns only updated masters.

Example request:

```
{
  product_last_synced_at
  warehouse_last_synced_at
  supplier_last_synced_at
  order_reason_last_synced_at
  inventory_adjust_reason_last_synced_at
}
```

Response:

```
{
  products_changed
  warehouses_changed
  suppliers_changed
  order_reasons_changed
  inventory_adjust_reasons_changed
}
```

---

# Order APIs

GET /api/orders
List orders

GET /api/orders/{order_id}
Get order detail

POST /api/orders
Create order

PUT /api/orders/{order_id}
Update order

DELETE /api/orders/{order_id}
Delete order

POST /api/orders/{order_id}/confirm
Confirm order

---

# Inventory Adjustment APIs

GET /api/inventory-adjustments

GET /api/inventory-adjustments/{id}

POST /api/inventory-adjustments

PUT /api/inventory-adjustments/{id}

DELETE /api/inventory-adjustments/{id}

---

# Key Learning Targets

The following APIs intentionally tend to produce **fat services** and will be used as refactoring examples.

## Order Confirmation

POST /api/orders/{order_id}/confirm

This operation typically involves:

* user authorization
* order existence check
* status validation
* product validation
* warehouse validation
* supplier validation
* order status transition
* audit logging

This is ideal for refactoring exercises.

---

## Master Sync

POST /api/masters/sync

This API aggregates multiple repositories and often becomes large and complex.

---

## OTP Verification

POST /api/auth/otp/verify

Includes:

* OTP validation
* user lookup
* token generation
* expiration handling

This API contains multiple side effects and is suitable for functional refactoring.

---

# Initial Implementation Requirement

The **first implementation must intentionally follow a fat architecture**.

Structure:

Controllers
Services
Repositories
Entities

Example:

Controller
→ OrderService
→ Multiple repositories

Business logic may initially reside inside Service classes.

Refactoring into Hexagonal and Functional Architecture will occur later.

---

# Instruction for Codex

1. Implement the backend using **ASP.NET Core Web API**.
2. Follow the **fat MVC architecture first**.
3. Implement all APIs listed above.
4. Use **Entity Framework Core** for persistence.
5. Include authentication middleware that extracts:

* user_id
* account_id

from the access token.
6. Ensure account-level data isolation.
7. Prepare code structure so that it can later be refactored into Hexagonal Architecture.

---
