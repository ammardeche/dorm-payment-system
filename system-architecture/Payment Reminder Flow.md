# Payment Reminder Flow

How the hourly job, the services, the repositories and the notification fit together in the dormitory system.

## 1. The map: who calls whom

Read from top to bottom. The API project decides when to run. The Core project decides what to do. The Data project talks to the database.

- **✅** already built
- **⬅ Ticket D / E** still to build
- **Proposed:** a new method in PaymentService does the reminder work for one reservation

```mermaid
flowchart TD
  subgraph API["API project: WHEN and HOW it runs"]
    BG["PaymentBackgroundService<br/>every hour and at startup<br/>CreateScope gives a fresh DbContext"]
  end
  subgraph CORE["Core project: WHAT to do (business rules)"]
    JOB["PaymentJob.RunDailyAsync"]
    PS["PaymentService<br/>EnsureMonthlyPaymentsAsync ✅<br/>MarkOverduePaymentsAsync ✅<br/>SendRemindersForReservation ⬅ Ticket E"]
    RULES["PaymentRules<br/>ShouldSendReminder ✅"]
    NS["NotificationService<br/>SendReminderNotificationAsync ⬅ Ticket D"]
    UOW["IUnitOfWork<br/>ExecuteInTransactionAsync"]
  end
  subgraph DATA["Data project: talks to the database"]
    RR["ReservationRepository<br/>GetAllActiveStudentReservations ✅"]
    PR["PaymentRepository<br/>GetOverduePaymentsWithStudent ✅<br/>UpdatePayment"]
    NR["NotificationRepository<br/>CreateNotification"]
  end
  DB[("SQL Server<br/>Reservations, Payments, Notifications")]
  APP["Student mobile app<br/>reads its own notifications"]

  BG -->|"new scope, gets PaymentJob"| JOB
  JOB -->|"1. active reservations"| RR
  JOB -->|"2. per reservation and at the end"| PS
  PS --> PR
  PS -->|"should we remind?"| RULES
  PS -->|"send reminder"| NS
  PS -->|"both saves in one transaction"| UOW
  NS --> NR
  RR --> DB
  PR --> DB
  NR --> DB
  DB -->|"student opens the app"| APP
```

## 2. One hourly run, with real data

Reservation 10 has two overdue payments (October and November) and was never reminded. Notice the transaction: the notification and the new date are saved together, or not at all.

```mermaid
sequenceDiagram
  participant BG as BackgroundService
  participant J as PaymentJob
  participant PS as PaymentService
  participant PR as PaymentRepository
  participant R as PaymentRules
  participant NS as NotificationService
  participant DB as Database
  BG->>J: RunDailyAsync (new scope)
  J->>PS: send reminders for reservation 10
  PS->>PR: GetOverduePaymentsWithStudent 10
  PR->>DB: payments + reservation + student
  DB-->>PR: Oct and Nov payments, LastReminderSentAt is NULL
  PR-->>PS: 2 payments
  loop each payment
    PS->>R: ShouldSendReminder (NULL, today, 7)
    R-->>PS: true
    Note over PS,DB: start one transaction
    PS->>NS: recipient = student.UserId, building = payment.BuildingId
    NS->>DB: INSERT Notification (sender = NULL, type = PaymentReminder)
    PS->>PR: UpdatePayment (LastReminderSentAt = today)
    PR->>DB: UPDATE Payments
    Note over PS,DB: commit, both saved or none
  end
  Note over BG,DB: next hour, ShouldSendReminder returns false (0 days passed)
  Note over BG,DB: 7 days later it returns true and the student gets a new reminder
```
