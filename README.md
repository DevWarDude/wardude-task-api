# WarDude Task API

A RESTful task management API built with ASP.NET Core, Entity Framework Core and PostgreSQL, featuring authentication, resource-based authorization, automated testing and containerized deployment.

## Features

- User registration and bearer token authentication.
- Ownership-based authorization and user data isolation.
- Task creation, retrieval, modification and deletion.
- Searching, filtering, sorting and pagination.
- Request validation and standardized API responses.
- Global exception handling.
- IP-based and user-based rate limiting.
- PostgreSQL constraints and composite indexes.
- Interactive API documentation using OpenAPI and Scalar.
- Unit and integration testing with xUnit.
- Docker and Docker Compose support.
- GitHub Actions CI configuration.

## Technology Stack

| Technology | Purpose |
|---|---|
| C# | Programming language |
| .NET 10 | Application platform |
| ASP.NET Core Minimal APIs | REST API framework |
| Entity Framework Core | Object-relational mapping |
| PostgreSQL | Relational database |
| ASP.NET Core Identity | Authentication and user management |
| xUnit | Automated testing |
| Docker | Containerization |
| OpenAPI and Scalar | API documentation |
| GitHub Actions | Continuous integration |

## Architecture

The application follows a layered structure with separation between HTTP handling, application logic and database access.

```text
Client
  |
Middleware
  |
Endpoints
  |
Service Layer
  |
Entity Framework Core
  |
PostgreSQL
```

## Project Structure

```text
WarDudeTaskApi/
├── .github/workflows/
├── Data/
├── DTOs/
├── Endpoints/
├── ErrorHandling/
├── Mappings/
├── Migrations/
├── Models/
├── Services/
├── Validation/
├── tests/
│   └── WarDudeTaskApi.Tests/
├── Program.cs
├── WarDudeTaskApi.csproj
├── WarDudeTaskApi.sln
├── Dockerfile
└── compose.yaml
```

## Getting Started

### Prerequisites

- Docker Engine
- Docker Compose

Create an environment file with a generated database password:

```bash
if [ ! -f .env ]; then
    (umask 077; printf 'POSTGRES_PASSWORD=%s\n' \
        "$(openssl rand -hex 24)" > .env)
fi
```

Build the application:

```bash
docker compose build api
```

Start PostgreSQL:

```bash
docker compose up -d --wait db
```

Apply database migrations:

```bash
docker compose run --rm --no-deps api --migrate=true
```

Start the API:

```bash
docker compose up -d api
```

The application is accessible at `http://localhost:5064`.

## API Documentation

Interactive Scalar documentation:

```text
http://localhost:5064/scalar
```

OpenAPI specification:

```text
http://localhost:5064/openapi/v1.json
```

Documentation is exposed in the development environment.

## API Endpoints

### Authentication

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/auth/register` | Register a user |
| POST | `/api/auth/login` | Authenticate a user |
| POST | `/api/auth/refresh` | Refresh an access token |
| GET | `/api/auth/manage/info` | Retrieve account information |

### Task Management

All task endpoints require authentication.

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/tasks` | Retrieve owned tasks |
| GET | `/api/tasks/{id}` | Retrieve an owned task |
| POST | `/api/tasks` | Create a task |
| PUT | `/api/tasks/{id}` | Update an owned task |
| DELETE | `/api/tasks/{id}` | Delete an owned task |

### Filtering and Pagination

```http
GET /api/tasks?search=learn&isCompleted=false&sortBy=createdAt&sortOrder=desc&page=1&pageSize=10
```

### Authentication Header

```http
Authorization: Bearer <access_token>
```

## Security

The application implements password hashing through ASP.NET Core Identity, resource ownership verification, parameterized database queries, request validation, rate limiting and database-level integrity constraints.

Authenticated users can only access and modify their own tasks.

Access tokens are ASP.NET Core Identity bearer tokens rather than JWTs.

## Automated Testing

The project includes 12 automated test cases covering validation, authentication requirements, task ownership protection and rate limiting.

Integration tests run against a dedicated PostgreSQL test database rather than the development database.

With the isolated test database configured, run:

```bash
read -rsp "Test database password: " TEST_DB_PASSWORD
echo

PGPASSWORD="$TEST_DB_PASSWORD" \
ConnectionStrings__TaskDatabase="Host=127.0.0.1;Port=5432;Database=wardude_task_api_tests;Username=wardude_task_test_user" \
dotnet test WarDudeTaskApi.sln

unset TEST_DB_PASSWORD
```

## Continuous Integration

A GitHub Actions workflow is configured to restore dependencies, audit packages, build the solution and execute automated tests against a temporary PostgreSQL database.

## Production Considerations

The included Docker Compose configuration is intended for local development.

Production deployment requires additional configuration for HTTPS, secret management, database backups, monitoring, email delivery, persistent and protected authentication keys, and restricted database permissions.

## Project Objective

WarDude Task API was developed to demonstrate practical backend engineering principles, including secure API design, relational database management, separation of concerns, dependency injection, automated testing and containerized application development.
