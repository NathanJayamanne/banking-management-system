# Full-Stack Banking Management System

A Curtin University distributed computing group project (2025) exploring a REST API, MVC web application and relational database through simulated banking workflows. This is a coursework demonstration, not a real banking service.

## Project overview

The system separates its backend API from the web interface. BankApi handles data models, database access and banking operations; BankWeb provides account, user and administrative screens. SQLite stores demonstration accounts, users, transactions and audit records.

## Architecture

```mermaid
flowchart LR
    U[Browser] --> W[BankWeb - ASP.NET Core MVC]
    W -->|HTTP requests and JSON| A[BankApi - REST API]
    A --> E[Entity Framework Core]
    E --> D[(SQLite)]
```

| Component | Technology | Purpose |
|---|---|---|
| BankApi | C#, ASP.NET Core Web API, .NET 6 | CRUD APIs, banking operations and data access |
| BankWeb | C#, ASP.NET Core MVC, .NET 6, Razor | User and administrative interfaces |
| Database | EF Core, SQLite | Users, accounts, transactions and administrative audit records |

## System features

- Account and user CRUD, user search and profile management.
- Deposits, withdrawals, transfers and transaction history.
- Administrative user management, transaction views and audit records.
- Session-based demonstration login with a 60-minute idle timeout.
- Database migrations and automatic generation of demonstration records.
- Five seeded users by default and 10–25 generated transactions per account.

These are system-level features developed by a three-person coursework team. The figures describe test data, not real customers or financial activity.

## My contribution

My recorded contribution to the assignment was 33.33%. My main responsibilities included:

- User profile API and CRUD operations.
- User entity schema and user-to-account relationships with EF Core.
- User data seeding, validation and error-handling.
- Web interfaces for transaction history and user management.
- Session/login/logout workflow and API integration testing.

The underlying transaction processing was shared team work; the above describes my individual areas of contribution as recorded in my assignment report.

## Running locally

**For isolated demonstration use only. Never use real financial or personal data.**

Prerequisites: .NET 6 SDK and a compatible IDE such as Visual Studio. The original framework target is retained for reproducibility.

1. Open `BankApi.sln` and restore NuGet dependencies.
2. Start BankApi using its HTTPS development profile (configured address: `https://localhost:7006`).
3. Start BankWeb using its HTTPS development profile (configured address: `https://localhost:7292`).
4. On startup the API applies its EF Core migrations and seeds a fresh SQLite database.
5. Explore the application using synthetic demonstration records in a local, isolated environment.

The original app uses development-only authentication and session handling. The project must not be deployed to a public server. These steps were derived from source inspection, not verified with a fresh build.

## Limitations and future improvements

The current login flow identifies users by email and does not verify a password. The coursework includes a simple SHA-256 password hashing helper, which is not suitable for production password storage. Proper authentication and authorization, salted adaptive password hashing, secure configuration, validation and security testing would be required before any real-world use.

The package replaces the hardcoded seed password with an explicitly non-production placeholder, preserves the other application source, and omits saved databases, compiled files, IDE artifacts, submission declarations and original Git history. Vendored frontend assets and their existing license notices are retained.

## Author

Nathan Jayamanne | Curtin University | Perth, Western Australia

[GitHub profile](https://github.com/NathanJayamanne)
