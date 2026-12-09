<div align="center">

# 🎟️ Event Management System API

**A production-oriented REST API for the full lifecycle of an event platform**  
*Discover → Register / Pay → Attend → Review*

<br/>

![.NET](https://img.shields.io/badge/.NET_8-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)
![EF Core](https://img.shields.io/badge/EF_Core_8-512BD4?style=for-the-badge&logo=nuget&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Redis](https://img.shields.io/badge/Redis-DC382D?style=for-the-badge&logo=redis&logoColor=white)
![JWT](https://img.shields.io/badge/JWT-000000?style=for-the-badge&logo=jsonwebtokens&logoColor=white)

![Stripe](https://img.shields.io/badge/Stripe-635BFF?style=for-the-badge&logo=stripe&logoColor=white)
![Cloudinary](https://img.shields.io/badge/Cloudinary-3448C5?style=for-the-badge&logo=cloudinary&logoColor=white)
![Google](https://img.shields.io/badge/Google_Sign--In-4285F4?style=for-the-badge&logo=google&logoColor=white)
![Hangfire](https://img.shields.io/badge/Hangfire-F58B3E?style=for-the-badge)
![Serilog](https://img.shields.io/badge/Serilog-3A3A3A?style=for-the-badge)
![QuestPDF](https://img.shields.io/badge/QuestPDF-E11D48?style=for-the-badge)

![Docker](https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white)
![Swagger](https://img.shields.io/badge/Swagger-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)
![Git](https://img.shields.io/badge/Git-F05032?style=for-the-badge&logo=git&logoColor=white)

[![Live API](https://img.shields.io/badge/Live_API-Swagger_UI-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)](https://event-management-system.runasp.net/swagger/index.html)
</div>

---

## 🧭 Overview (Table of Contents)

| Section | Description |
| :--- | :--- |
| [💡 About the Project](#-about-the-project) | Core concept, free vs. paid event mechanics, architectural patterns, and platform goals |
| [📁 Project Structure](#-project-structure) | Solution layout across Presentation, Business, and Data layers |
| [🎯 Main Business Flow](#-main-business-flow) | End-to-end visual workflow from login to post-event actions |
| [✨ Features & User Roles](#-features--user-roles) | Complete list of platform features and permissions (`Admin`, `Organizer`, `Attendee`) |
| [💳 Free vs. Paid Booking Flow](#-free-vs-paid-booking-flow) | Payment sequence diagram and Stripe webhook integration |
| [🔑 Authentication & Authorization](#-authentication--authorization) | JWT, Refresh Tokens, and Google OAuth authentication flow |
| [📋 Core Business Rules](#-core-business-rules) | Validation rules and protected event status lifecycle |
| [⚙️ Technical Highlights](#-technical-highlights) | Redis caching, Hangfire jobs, QuestPDF tickets, and Serilog |
| [🚀 Getting Started](#-getting-started) | Local setup and Docker Compose instructions |
| [🛣️ Possible Next Steps](#-possible-next-steps) | Potential areas for further development |

---

## 💡 About the Project

**Event Management System** is a production-ready, 3-tier RESTful backend API built with **ASP.NET Core 8** that bridges the gap between **Event Organizers** and **Attendees**, while giving **Admins** full governance over the platform.

Designed to mirror real-world ticketing platforms, the system handles the entire event journey—from event creation, media hosting, and smart discovery to secure checkout, automated PDF ticket generation, background email reminders, and post-event reviews.

- **Dual Ticketing Model (Free vs. Paid):** Every event operates as either **Free** or **Paid**. Free events allow instant direct registration with real-time capacity checks, whereas paid events enforce a strict transactional pipeline: **Order Creation → Stripe Checkout → Webhook Verification → Ticket Registration**.
- **Reliability & Payment Integrity:** A paid ticket is never issued based on client-side redirects. Instead, **Stripe Webhooks** act as the single source of truth, verifying cryptographic signatures and guaranteeing idempotent processing so duplicate events never create duplicate registrations.
- **Clean & Maintainable Engineering:** Built using **N-Tier Architecture**, **Repository & Unit of Work**, and the **Specification Pattern** to keep database queries composable and business logic cleanly decoupled. Combined with **Redis caching**, **Hangfire** background workers, and **Docker Compose**, the API is built for performance, resilience, and easy deployment.

---

## 📁 Project Structure

```text
Event-Management-System/
│
├── Business-Logic-Layer/        # Core domain logic & contracts
│   ├── DTO/                     # Request & response data transfer objects
│   ├── Exceptions/              # Custom domain exceptions mapped by middleware
│   ├── Mapping/                 # AutoMapper configuration profiles
│   └── Service/                 # Business services (Event, Order, Payment, PDF, Reminder, etc.)
│
├── Data-Access-Layer/           # Persistence & data patterns
│   ├── Database/                # EF Core DbContext, Fluent API configs, Migrations & Seed
│   ├── Models/                  # Domain entities & Enums
│   ├── Repository/              # Generic Repository, Unit of Work & Redis Cache Repository
│   └── Specifications/          # Specification pattern for clean, reusable queries
│
├── Presentation-Logic-Layer/    # API entry point & cross-cutting concerns
│   ├── Attributes/              # [CacheRedis] action filter
│   ├── Background/              # Hangfire recurring & background jobs
│   ├── Controllers/             # RESTful API endpoints
│   ├── Middleware/              # Global exception handling middleware
│   └── Program.cs               # DI container, middleware pipeline & startup seeding
│
└── docker-compose.yml           # Multi-container setup (API, SQL Server, Stripe CLI, Seq)
```

---

## 🎯 Main Business Flow

```mermaid
flowchart LR
    U([User]) --> AUTH["🔐 Auth<br/>(Email / Google)"]
    AUTH --> ROLE{User Role}

    ROLE -->|Admin| ADM["🛠️ Platform Control<br/>Users, Roles, Categories & All Orders"]
    ROLE -->|Organizer| ORG["📅 Event Management<br/>Create/Edit Events & Cloudinary Media"]
    ROLE -->|Attendee| DIS["🔍 Event Discovery<br/>Search, Filter, Wishlist & Reviews"]

    DIS --> TYPE{Event Type}
    TYPE -->|Free| REG["✅ Direct Registration"]
    TYPE -->|Paid| ORD["🛒 Create Order"] --> PAY["💳 Stripe Checkout"] --> WH["🔔 Webhook Confirmed"]

    REG --> DONE["🎟️ Active Ticket"]
    WH --> DONE

    DONE --> ACT1["📧 Confirmation Email"]
    DONE --> ACT2["📄 PDF Ticket Export"]
    DONE --> ACT3["⏰ 24h Reminder Job"]
```

---

## ✨ Features & User Roles

### ✨ Features
- **Authentication:** register, email confirmation, login, refresh tokens, logout, password reset, and Sign in with Google
- **Role-based authorization:** `Admin`, `Organizer`, `Attendee`
- **Events:** create / update / cancel / delete, image upload (Cloudinary), capacity limits, protected status lifecycle (`Scheduled → Completed / Canceled`)
- **Discovery:** search, category filter, sorting (name / price / date), pagination, upcoming events
- **Free registration** with capacity and duplicate checks
- **Paid ticketing:** Order → Stripe Checkout → webhook → automatic registration
- **PDF tickets:** export any registration as a branded PDF
- **Automatic reminders:** a recurring job emails attendees before their event
- **Reviews and Wishlist**
- **Email notifications** (confirmation, reset, registration, payment, reminder), all sent in the background
- **Redis caching** on public read endpoints
- **Structured logging** with Serilog + Seq
- **Docker Compose** stack with automatic migrations and seeding

### 👥 Role-Based Access Control (RBAC)

| Role | Responsibilities & Permissions |
| :--- | :--- |
| **Attendee** | Browse and filter events, register for free events, purchase paid tickets via Stripe, cancel pending orders, download A4 PDF tickets, manage personal wishlist, and submit event reviews. |
| **Organizer** | Create, update, and cancel **their own** events, upload/replace event banners via Cloudinary, and inspect attendee registration lists for their hosted events. |
| **Admin** | Full platform governance: manage user accounts, assign/revoke roles, create and update event categories, and monitor all system-wide events, orders, and registrations. |

*Note: All newly registered users (via Email or Google Sign-In) are automatically assigned the `Attendee` role by default, and strict ownership checks prevent organizers from modifying other organizers' events.*

---

## 💳 Free vs. Paid Booking Flow

- **Free Event:** `Register Request` → `Validate Status, Capacity & Duplicates` → `Create Registration` → `Enqueue Confirmation Email`
- **Paid Event:** `Create Order (Pending)` → `Create Stripe Checkout Session` → `User Completes Payment` → `Stripe Webhook Verified` → `Mark Order & Payment Paid` → `Create Registration & Enqueue Email`

```mermaid
sequenceDiagram
    autonumber
    actor A as Attendee
    participant API as Event API
    participant DB as SQL Server
    participant S as Stripe

    A->>API: POST /api/Order
    API->>DB: Create Order (Pending)
    A->>API: POST /api/Payment/CreateCheckoutSession/{orderId}
    API->>S: Create Checkout Session
    API->>DB: Save Payment (Pending)
    API-->>A: Checkout URL
    A->>S: Complete Payment
    S-->>API: Webhook (checkout.session.completed)
    API->>API: Verify Stripe Signature
    alt Already Processed
        API-->>S: 200 OK (Idempotent Ignore)
    else First Confirmation
        API->>DB: Update Payment & Order = Paid
        API->>DB: Create Registration
        API-->>A: Queue Confirmation Email
    end
```

---

## 🔑 Authentication & Authorization

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant API as Event API
    participant G as Google OAuth

    rect rgb(22, 27, 34)
        note over U,API: Standard Email & Password
        U->>API: Register
        API-->>U: Queue Confirmation Email
        U->>API: Confirm Email & Login
        API-->>U: JWT Access Token + Refresh Token
    end

    rect rgb(22, 27, 34)
        note over U,G: Google Sign-In
        U->>G: Authenticate
        G-->>U: Google ID Token
        U->>API: POST /api/Account/google
        API->>G: Validate Token
        API-->>U: JWT Access Token + Refresh Token
    end

    U->>API: RefreshToken
    API-->>U: Rotate Tokens (Revoke Old)
    U->>API: Logout
    API-->>U: Revoke Refresh Token
```

- **JWT & Refresh Token Rotation:** Short-lived **JWT** access tokens (2 hours default) are paired with database-persisted **Refresh Tokens** (7 days). Refreshing revokes the old token and issues a new pair, while logging out immediately invalidates active refresh tokens.
- **Google Sign-In Integration:** Validates Google ID tokens server-side (`Google.Apis.Auth`), seamlessly linking existing email accounts or provisioning new `Attendee` accounts with pre-confirmed emails.
- **Account Security:** Enforces unique email constraints, minimum 8-character password policies, email verification workflows, and secure token-based password resets.

---

## 📋 Core Business Rules

-## 📋 Core Business Rules

- **Events & Ownership:** Past, canceled, deleted, or full (`MaxAttendees` reached) events cannot be booked. Completed or canceled events are terminal states (cannot revert to `Scheduled`), and completed events cannot be canceled. Organizers can only modify or manage their own events.
- **Registrations & Access:** Strictly one registration per user per event. Direct registration endpoints reject paid events to enforce the payment pipeline, and users can only cancel their own registrations. Only the ticket owner or an `Admin` can export a registration PDF ticket.
- **Orders & Payments:** Orders are allowed only for upcoming, active paid events. Users cannot open duplicate pending orders for the same event or place an order for an event they are already registered for. Only the order owner can initiate checkout or cancel a pending order; paid orders cannot be canceled or deleted, and Stripe webhook processing is idempotent.
- **Reviews & Wishlist:** Users can maintain a wishlist of events without duplicate entries, and submit or manage reviews with ownership checks so users only edit or delete their own reviews.

---
## ⚙️ Technical Highlights

- **⚡ Distributed Redis Caching:** Public `GET` endpoints (events list, upcoming events, category feeds) are decorated with a custom `[CacheRedis]` action filter that builds deterministic cache keys from the route and sorted query parameters (10-minute TTL). Any write operation (`POST`, `PUT`, `DELETE`) automatically invalidates matching cache prefixes (`/api/Event*`, `/api/Category*`).
- **⏰ Background Jobs & Reminders (Hangfire):** All transactional emails (account confirmation, password reset, free registration, payment receipt, event reminders) are offloaded to **Hangfire** with SQL Server storage so API responses never block on SMTP latency. A recurring job (`send-event-reminders`) runs every 10 minutes to notify attendees 24 hours before event start times, using `ReminderSentAt` timestamps and concurrency locks to guarantee zero duplicate emails.
- **📄 Branded PDF Tickets (QuestPDF):** `GET /api/Registration/{id}/export-pdf` dynamically generates a clean, downloadable A4 ticket containing event metadata, pricing, registration ID, and attendee details—protected so only the ticket owner or an Admin can download it.
- **🧾 Structured Logging & Global Error Handling:** **Serilog** streams structured logs to the Console, daily rolling log files (`logs/app-<date>.log`), and **Seq** (`http://localhost:5342`). A centralized `ExceptionHandlingMiddleware` intercepts custom domain exceptions (`NotFoundException`, `BadRequestException`, `UnauthorizedException`, etc.) and maps them to consistent HTTP status codes and JSON payloads.

---

## 🚀 Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server & Redis
- Accounts/Keys for: **Stripe** (plus Stripe CLI for local webhook forwarding), **Cloudinary**, and **SMTP** (Google OAuth Client ID is optional).

### Option 1: Run with Docker Compose (Recommended)

1. Create a `.env` file in the root directory alongside `docker-compose.yml`:
   ```env
   ConnectionStrings__DefaultConnection=Server=db;Database=EventManagementSysDB;User Id=sa;Password=<YourStrongPassword>;TrustServerCertificate=True
   ConnectionStrings__Redis=host.docker.internal:6379
   JwtOptions__Key=<YourLongRandomSecretKey>
   Stripe__SecretKey=sk_test_...
   Stripe__WebhookSecret=whsec_...
   CloudinarySettings__CloudName=...
   CloudinarySettings__ApiKey=...
   CloudinarySettings__ApiSecret=...
   EmailSettings__SmtpUser=you@example.com
   EmailSettings__SmtpPassword=<AppPassword>
   SeedAdmin__Email=admin@example.com
   SeedAdmin__Password=<AdminPassword>
   ```

2. Ensure a Redis instance is running locally on port `6379` (`docker run -d --name redis -p 6379:6379 redis:7`), then launch the stack:
   ```bash
   docker compose up --build
   ```
   *On startup, the API waits for SQL Server healthchecks, automatically applies EF Core migrations, seeds the `Admin`, `Organizer`, and `Attendee` roles, and creates the default Admin user.*

### Option 2: Run Locally via CLI

1. **Clone & Configure User Secrets:**
   ```bash
   git clone https://github.com/MohamedEssam-2/Event-Management-System.git
   cd Event-Management-System/Presentation-Logic-Layer

   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<SqlConnectionString>"
   dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379"
   dotnet user-secrets set "JwtOptions:Key" "<LongRandomSecret>"
   dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
   dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."
   dotnet user-secrets set "CloudinarySettings:CloudName" "..."
   dotnet user-secrets set "CloudinarySettings:ApiKey" "..."
   dotnet user-secrets set "CloudinarySettings:ApiSecret" "..."
   dotnet user-secrets set "EmailSettings:SmtpUser" "you@example.com"
   dotnet user-secrets set "EmailSettings:SmtpPassword" "<AppPassword>"
   ```

2. **Apply Migrations & Run:**
   ```bash
   dotnet ef database update --project ../Data-Access-Layer --startup-project .
   dotnet run
   ```
   *Access Swagger UI at `/swagger` and Hangfire Dashboard at `/hangfire`.*

3. **Forward Local Stripe Webhooks:**
   ```bash
   stripe listen --events checkout.session.completed --forward-to https://localhost:7169/api/Payment/Webhook
   ```

---

## 🛣️ Possible Next Steps

Potential areas for further development include:
- Automated unit and integration test coverage for business rules and payment flows.
- More detailed observability, health checks, and production deployment configuration.
- Additional operational safeguards and deployment documentation.
- Implement automated refund workflows when an organizer cancels a paid event.
- Embed scannable QR codes into QuestPDF tickets with a check-in verification endpoint.

---

<div align="center">

**Mohamed Essam** — Backend .NET Developer

[![GitHub](https://img.shields.io/badge/GitHub-MohamedEssam--2-181717?style=flat-square&logo=github)](https://github.com/MohamedEssam-2)

*Built with ASP.NET Core 8 • EF Core • SQL Server • Redis • Hangfire • Stripe • Cloudinary • Docker*

</div>
