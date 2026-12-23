# BlogSite

BlogSite is an assessment implementation using .NET 10, SQL Server 2022, Angular 22, and a YARP API gateway. The gateway routes to separately deployed Identity and Blogs API service instances, each with its own SQL Server database.

## Run the complete container stack

Prerequisites: Docker Desktop with Compose and a copy of `.env.example` named `.env`.

1. Replace the local SQL password and JWT signing key in `.env` with unique random values. The JWT key must contain at least 32 bytes.
2. From the repository root, build and start SQL Server, the API, gateway, and Angular web app:

   ```sh
   docker compose up --build -d
   ```

   Each API service applies pending EF migrations to its own database at startup. The site is at `http://localhost:4200`, the gateway is at `http://localhost:5080`, and the service OpenAPI documents are at `http://localhost:5080/openapi/auth/v1.json` and `http://localhost:5080/openapi/blogs/v1.json`.

3. Stop the stack with `docker compose down`. The SQL data and generated backups use persistent volumes. Removing them with `docker compose down -v` permanently deletes both.

The SQL Server backup worker checks every five minutes. Once the blog count reaches 10,000, it makes a SQL Server full backup at most once per 24 hours in the mounted backup volume. In Compose, backup files are in the SQL Server container at `/var/opt/mssql/backups`.

## Local development

Prerequisites: .NET 10 SDK, Node.js 22, npm, and Docker Desktop.

1. Start only SQL Server with `docker compose up -d sqlserver`.
2. Set `ConnectionStrings:Identity` and `ConnectionStrings:Blogs` to separate SQL Server databases, set the shared JWT signing key/issuer/audience in User Secrets, and set `DatabaseBackup:Directory` to `/var/opt/mssql/backups` if the local SQL Server container should perform scheduled backups. Start one API process with `dotnet run --launch-profile http` for Auth at `http://localhost:5184`; start another with `dotnet run --launch-profile blogs` for Blogs at `http://localhost:5185`. The profiles set the service role. Set `Jwt:Issuer=BlogSite.API` and `Jwt:Audience=BlogSite.Web`. Pending migrations apply when each service starts.
3. Run the gateway from the repository root with `dotnet run --project BlogSite.Gateway`. It listens on `http://localhost:5080` and proxies identity and blog routes to their respective local service ports.
4. Run the frontend with `cd BlogSite.Web && npm ci && npm start`. Angular proxies `/api` requests through the gateway. The development app listens on `http://localhost:4200`.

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

Identity and Blogs are separate service instances and use separate SQL Server databases. Blog create/update/delete commands append immutable snapshot events to `BlogChangeEvents` in the same database transaction as the current blog read projection. The YARP gateway is their common entry point; no cross-database user joins are used.

## Backend structure

The backend follows a practical layered and feature-oriented layout that maps to the supplied architecture:

- `BlogSite.Gateway` is the common YARP entry point and routes requests to the Auth and Blogs service instances.
- `BlogSite.API/Api` contains service-role configuration, dependency-registration/composition extensions, and HTTP middleware.
- `BlogSite.API/Features/Auth` groups auth endpoints, request/response contracts, and registration validation; `Features/Blogs` groups blog endpoints, contracts, validation, and response mapping.
- `BlogSite.API/Domain` contains domain entities; `Infrastructure/Persistence` contains EF Core mappings; `Infrastructure` contains SQL backup operations and structured logging.
- `BlogSite.API/Migrations` contains EF-generated schema history; `BlogSite.API.Tests` contains API integration tests and focused unit tests.

The Auth and Blogs services are separately deployed and have separate database connections, as shown in the diagrams. They currently share the `BlogSite.API` project/assembly and one DbContext type, with service-role configuration limiting the endpoints each instance exposes. For larger-scale independent ownership and release cycles, split these into dedicated Auth and Blogs API/Infrastructure projects with service-specific DbContexts and migration sets; that broader project-level decomposition is not part of this source-organization refactor.

## Tests, coverage, and quality checks

```sh
dotnet test BlogSite.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"
python3 scripts/check_coverage.py
cd BlogSite.Web && npm test -- --no-watch && npm run build
```

Coverage excludes generated EF migration files and compiler-generated build output; CI fails if the remaining API source line coverage is below 80%. The GitHub Actions workflow runs backend/frontend tests, the Angular production build, coverage enforcement, and Compose configuration validation.

See [the bug and verification report](docs/bug-report.md) for implemented fixes and the latest local validation results.
