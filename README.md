# BlogSite

BlogSite is an assessment implementation using .NET 10, SQL Server 2022, Angular 22, and a YARP API gateway. The Angular SPA sends requests through the gateway to independently deployed Auth and Blogs APIs. Each service has its own container, EF Core `DbContext`, migrations, and logical SQL Server database. The two databases currently run on one SQL Server instance in Docker Compose.

## Run the complete container stack

Prerequisites: Docker Desktop with Compose and a copy of `.env.example` named `.env`.

1. Replace the local SQL password and JWT signing key in `.env` with unique random values. The JWT key must contain at least 32 bytes.
2. From the repository root, build and start SQL Server, the Auth and Blogs services, the gateway, and the Angular web app:

   ```sh
   docker compose up --build -d
   ```

   The services apply their own pending EF migrations at startup. The site is at `http://localhost:4200`, the gateway is at `http://localhost:5080`, and the service OpenAPI documents are available at `http://localhost:5080/openapi/auth/v1.json` and `http://localhost:5080/openapi/blogs/v1.json`.

3. Stop the stack with `docker compose down`. SQL data and generated backups use persistent volumes. Removing them with `docker compose down -v` permanently deletes both.

The Blogs service checks every five minutes whether the database has reached 10,000 blogs and, if so, creates a SQL Server full backup no more than once per 24 hours. In Compose, backup files are stored in the shared volume mounted at `/var/opt/mssql/backups`.

## Local development

Prerequisites: .NET 10 SDK, Node.js 22, npm, and Docker Desktop.

1. Start SQL Server with `docker compose up -d sqlserver`.
2. Configure `ConnectionStrings:Identity` and `ConnectionStrings:Blogs` to point to separate databases, and set the same `Jwt:Key`, `Jwt:Issuer`, and `Jwt:Audience` for both API services. Do not commit secrets. Start Auth with `dotnet run --project BlogSite.Auth` and Blogs with `dotnet run --project BlogSite.Blogs`; set `ASPNETCORE_URLS` to distinct local ports (for example, `http://localhost:5184` and `http://localhost:5185`). Each service applies its own migrations on startup. Set `DatabaseBackup:Directory` for Blogs only if SQL Server backups are needed locally.
3. Run the gateway with `dotnet run --project BlogSite.Gateway`. Its default local destinations are Auth at `http://localhost:5184` and Blogs at `http://localhost:5185`; it listens on `http://localhost:5080`.
4. Run the frontend with `cd BlogSite.Web && npm ci && npm start`. The Angular development app listens on `http://localhost:4200` and proxies `/api` requests through the gateway.

For containerized deployment, set `MSSQL_SA_PASSWORD` and `JWT_SIGNING_KEY` as environment variables or in an untracked local `.env`. Never commit credentials.

## REST API

The gateway exposes the API under `/api/v1.0/blogsite`:

- `POST /user/register` registers a user; all fields are required, email must be a `.com` address, and password must be at least eight alphanumeric characters containing a letter and digit.
- `POST /user/login` returns a one-hour bearer token.
- `POST /user/blogs/add/{blogName}` creates a blog for the authenticated user; the name and category must be 20–200 and 20–100 characters respectively, and the article must have at least 1,000 words. Author and UTC creation time are assigned by the API.
- `GET /user/getall` lists only the authenticated user's blogs.
- `DELETE /user/delete/{blogName}` deletes only a blog owned by the authenticated user.
- `PUT /user/blogs/update/{id}` updates only a blog owned by the authenticated user and enforces the same content validation.
- `GET /blogs?category=...&from=...&to=...` searches by category and optional inclusive date bounds. `GET /blogs/info/{category}` and `GET /blogs/get/{category}/{durationFromRange}/{durationToRange}` are also supported.

Blog create, update, and delete commands append immutable event snapshots to `BlogChangeEvents` in the same database transaction as the current blog data. This is an event history alongside a current-state read model; event replay/rebuilding is not implemented. The Auth service issues JWTs, and Blogs validates them using the shared signing configuration; there are no cross-database user joins.

## Backend structure

- `BlogSite.Web` — Angular single-page client.
- `BlogSite.Gateway` — YARP common gateway, rate limiting, CORS, and routing to service clusters.
- `BlogSite.Auth` — user registration/login, JWT issuance, Identity persistence, health endpoints, OpenAPI, and its own migrations.
- `BlogSite.Blogs` — blog queries and commands, ownership checks, event snapshots, backup worker, health endpoints, OpenAPI, and its own migrations.
- `BlogSite.API.Tests` — backend unit and integration tests, including a workflow that obtains a token from Auth and uses it against Blogs.

Each microservice is an independently buildable and deployable project with its own container definition and database context. SQL Server is shared as infrastructure in the current Compose setup, while Auth and Blogs use distinct logical databases. The diagram's third microservice is not represented because the assessment implementation currently has two bounded services: Auth and Blogs.

## Tests, coverage, and quality checks

```sh
dotnet test BlogSite.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"
python3 scripts/check_coverage.py
cd BlogSite.Web && npm test -- --no-watch && npm run build
```

Coverage excludes generated EF migration files and compiler-generated build output; CI enforces an 80% backend line-coverage threshold. The GitHub Actions workflow runs backend tests, frontend tests/build, coverage enforcement, and Compose configuration validation.

See [the bug and verification report](docs/bug-report.md) for implemented fixes and local validation notes.
