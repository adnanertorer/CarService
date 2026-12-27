# CarService — Next Generation Auto Repair Management

CarService is a modern, flexible, and scalable management system designed for small and medium-sized auto repair workshops.

Digitize your workshop.
Manage your business processes centrally and with full control.
Provides a solid foundation for the SaaS platforms of the future.

---

## Project Status

The project is under active development.

Domain and Application layers are largely complete.

Includes a basic authentication system based on Auth and JWT.


---

## Core Features
**Customer Management:** Track customer and vehicle information

**Maintenance & Repair Records:** Track operations, replaced parts, suppliers, and service history

**Account Management:** Manage payments and account balances

**Authorization:** Secure authentication infrastructure based on JWT

**Extensible Modular Structure:** Designed with future SaaS needs in mind

---

## Technology Stack
**Language & Platform:** C# (.NET 9)

**Architecture:** Modular Monolith

**CQRS:** Command & Query Responsibility Segregation Pattern

**Validation:** FluentValidation

**Paging:** High-performance pagination

**Response Handling:** Standardized Response Wrapper

**Mapping:** Manual Mapping Extension Methods

**Authentication:** JWT (JSON Web Token)

**Clean Code:** Layered structure following SOLID and Clean Architecture principles

**Database:** Postresql

**Messaging and streaming broker:** RabbitMQ

**Logging:** Elasticsearch - Serilog

**Caching:** Redis



## Setup & Contribution

For developers who want to contribute and develop the project:

```bash
git clone https://github.com/adnanertorer/CarService.git
```

## Vehicle Catalog (VeriApi.Pro)

For Docker Compose, save the key as `VERIAPI_API_KEY` in the local `.env` file.
When running the API outside Compose, use the `VeriApi__ApiKey` environment variable.

The backend caches the requested brand, model and engine/trim lists for one day across all tenants.
The vehicle forms filter catalog suggestions by model year and save the selected type's `tam_kod`
with the vehicle. They accept manual input when the catalog is unavailable or a vehicle is missing.

## Parts Catalogue (EmshCloud)

The sub-service form lists parts for the selected passenger-car model and engine
variant. Searches by part number or OE number show results with confirmed fitment.
Manual material entry is always available.

Create an [EmshCloud account](https://katalog.emshcloud.com/yonetim/kayit), select
**DEMO PAKET** under **Paketim**, and generate a key under **API Anahtarım**.
For Compose, set `EMSHCLOUD_API_KEY` in the local `.env` and recreate the API
container. Outside Compose, set the backend environment variable `EmshCloud__ApiKey`.
The backend sends it in the `X-API-Key` header.

## Visual Studio container debugging

Start the supporting services with `docker compose up -d postgres redis rabbitmq elasticsearch`,
then launch the `Container (Dockerfile)` profile. It joins the default `carservice_backend`
Compose network and uses the development credentials from your local configuration.

For DBeaver and other host-side database clients, use `127.0.0.1:55432` and the
database name and credentials from `.env`. Set `POSTGRES_HOST_PORT` in `.env`
to choose another host port. Containers connect to PostgreSQL on `postgres-db:5432`.

## Local secrets

Keep passwords, connection strings and signing keys out of `appsettings.Development.json`.
For local runs they live in .NET user secrets, which are stored outside the repository:

```bash
cd src/Adoroid.CarService.API
dotnet user-secrets set "ConnectionStrings:DefaultConnectionString" "Host=localhost;Port=5432;Username=...;Password=...;Database=CarServiceDb;"
dotnet user-secrets set "TokenOptions:SecurityKey" "<at least 32 random characters>"
dotnet user-secrets list
```

Keys that belong in user secrets: `ConnectionStrings:*`, `RabbitMq:Username`, `RabbitMq:Password`,
`RedisConfig:Password`, `MailConfig:MailPassword`, `ElasticConfig:UserName`, `ElasticConfig:Password`,
`TokenOptions:SecurityKey` and `MobileTokenOptions:SecurityKey`. User secrets are only loaded in the
`Development` environment; Docker Compose and other environments read the same keys from environment
variables (for example `TokenOptions__SecurityKey`), which Compose takes from the local `.env` file.
