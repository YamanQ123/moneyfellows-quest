# MoneyFellows Hiring Quest – Event-Driven Financial Platform

This repository contains a mini event-driven backend platform designed as part of the **MoneyFellows Senior Backend Engineer (.NET)** hiring quest.

The system models financial **Transactions** and **Payments** using:
- Clean Architecture
- Domain-Driven Design (DDD)
- Event-Driven Architecture with RabbitMQ
- Reliable messaging using the Outbox / Inbox patterns

---

## 🧱 Architecture Overview

The solution is split into **two independently deployable microservices**:

### 1️⃣ Transactions Service
Responsible for:
- Creating and managing transactions
- Enforcing transaction business rules
- Publishing `TransactionSubmitted` events

### 2️⃣ Payments Service
Responsible for:
- Creating payment intents for submitted transactions
- Confirming or failing payments
- Publishing `PaymentConfirmed` / `PaymentFailed` events

Each service follows **Clean Architecture**:
