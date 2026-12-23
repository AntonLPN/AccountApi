# Account API

An ASP.NET Core microservice for user accounts and identity management. The project demonstrates layered architecture, CQRS and asynchronous messaging with .NET 10.

## Architecture

- **Domain** — entities, value objects, domain events and repository contracts.
- **Application** — commands, queries, handlers and validation.
- **Infrastructure** — EF Core persistence, messaging, email and external integrations.
- **Contracts** — shared integration messages.
- **API** — HTTP controllers, middleware and application startup.

## Features

- Account registration, profile management and login.
- Email confirmation, password recovery and two-factor workflows.
- API key management and login/logout auditing.
- Asynchronous registration and notification workflows using MassTransit and RabbitMQ.
- PostgreSQL persistence through EF Core and Npgsql.
- Redis caching and MinIO object storage.
- Keycloak integration and SMTP email delivery.

## Technology stack

| Component | Technology |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core |
| Persistence | PostgreSQL, EF Core, Npgsql |
| Application | MediatR, FluentValidation |
| Messaging | MassTransit, RabbitMQ |
| Cache | Redis |
| Identity provider | Keycloak |
| Object storage | MinIO |
| Observability | Serilog, OpenTelemetry, Prometheus |
| Tests | xUnit, Moq, FluentAssertions |

## Project structure

```text
Account.Domain/          Domain entities and interfaces
Account.Application/     Commands, queries and handlers
Account.Infrastructure/  Persistence, consumers, sagas and integrations
Account.Contracts/       Integration message contracts
AccountApi/              ASP.NET Core host
AccountUnitTest/         Unit tests
```

## Local development

Install the .NET 10 SDK and Docker with Compose. Start the shared infrastructure from the repository root.

```bash
docker compose -f docker-compose.observability.yml up -d
```

Start the local SMTP test server.

```bash
docker compose up -d papercut
```

For a local Rider or CLI launch, check the connection string and service endpoints in `AccountApi/appsettings.Development.json`. The shared PostgreSQL instance exposes port 5432. The API can create its database on startup when the configured database user has permission.

```bash
dotnet restore AccountApi.sln
dotnet run --project AccountApi
```

Use the URL printed by ASP.NET Core to open Swagger in Development. The SMTP test inbox is available at [localhost:8082](http://localhost:8082).

### Docker API

The API container can be built with the main Compose file. Before starting it, ensure its `DbConfig__ConnectionString` points to the PostgreSQL service reachable from the Compose networks. With the shared infrastructure, the service name is `postgres`.

```bash
docker compose up -d --build api
```

### Tests

```bash
dotnet test AccountApi.sln
```

## License

Copyright © 2026. All rights reserved. This software is proprietary. Review the permitted uses in [LICENSE.md](LICENSE.md).
