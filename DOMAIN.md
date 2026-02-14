# Domain Modeling – MoneyFellows Hiring Quest

This document explains the domain modeling decisions, aggregates, invariants, and events used in the system.

---

## 🧩 Bounded Contexts

The system is split into two bounded contexts:

1. Transactions Context  
2. Payments Context  

Each context owns its data, rules, and lifecycle. Communication between contexts happens via domain events.

---

## 🟦 Transactions Context

### Aggregate Root: Transaction

A Transaction represents a financial intent created by a user before any payment is executed.

### Invariants
- A transaction starts in Draft state
- Only Draft transactions can be modified
- A transaction must contain at least one item before submission
- Total amount must be greater than zero
- A completed transaction cannot be cancelled
- Payment confirmation requires the transaction to be Submitted

### State Machine

Draft → Submitted → Completed  
Draft → Cancelled  
Submitted → Cancelled (only if payment not confirmed)

### Aggregate Responsibilities
- Manage transaction items
- Calculate total amount
- Enforce transaction lifecycle rules
- Emit domain events when business state changes

### Domain Events
- TransactionSubmittedDomainEvent  
  Emitted when a valid transaction is submitted.  
  This event triggers payment creation in the Payments context.

---

## 🟩 Payments Context

### Aggregate Root: Payment

A Payment represents the execution of a financial transaction.  
It is created only after a transaction is submitted.

### Invariants
- A payment is always associated with a submitted transaction
- A payment can be confirmed or failed only once
- Payment lifecycle is independent from transaction internals

### State Machine

Pending → Confirmed  
Pending → Failed  

### Aggregate Responsibilities
- Represent payment intent
- Track payment status
- Emit payment result events

### Domain Events
- PaymentConfirmed  
  Indicates that the payment was successfully completed.
- PaymentFailed  
  Indicates that the payment attempt failed.

These events are consumed by the Transactions context to update transaction state.

---

## 🔄 Event-Driven Consistency

The system uses asynchronous messaging to maintain consistency between bounded contexts.

### Reliability Strategy
- Outbox Pattern is used to persist events atomically with database changes
- Inbox Pattern ensures idempotent event consumption
- At-least-once delivery with safe handling

---

## 🔗 Correlation IDs

Correlation IDs are generated at the API boundary and propagated through:
- HTTP requests
- Domain events
- Message headers

This enables full traceability across services.

---

## ⚖️ Trade-offs & Notes

- Eventual consistency is preferred over distributed transactions
- Aggregates enforce strong consistency internally
- Explicit application use cases improve clarity and testability
- The model is designed to be extensible for future financial modules

---

## ✅ Summary

This domain model reflects real-world fintech constraints:
- Clear bounded contexts
- Strong domain invariants
- Reliable event-driven communication
- Production-ready architectural patterns