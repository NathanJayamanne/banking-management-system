# Architecture notes

BankWeb is an ASP.NET Core MVC presentation layer that uses HTTP requests to access BankApi. BankApi provides the application API and uses Entity Framework Core to access SQLite.

## Data model

- User: demonstration profile details and user account association.
- Account: bank account attributes and balances.
- Transaction: financial activity linked to an account.
- AdminAction: administrative activity and audit information.

Database migrations are retained. Seed routines create generated test data on startup. No real customers or saved databases are included.

## Scope

The team implemented the overall banking workflows; Nathan's documented responsibilities focused on user profiles, data seeding, validation, transaction history views, user administration and login/session workflow. This is a local educational prototype, not a secure banking product.
