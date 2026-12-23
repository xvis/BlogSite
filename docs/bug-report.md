# BlogSite implementation and verification report

Assessment reference: `CTS_assesment.pdf`
Last verified: 23 December 2026

| Finding | Impact | Resolution | Verification |
|---|---|---|---|
| Blog update REST endpoint was missing. | The documented update story could not be completed. | Added authenticated `PUT /api/v1.0/blogsite/user/blogs/update/{id}` with owner checks and the same content validation as create. | API lifecycle integration test covers success, invalid content, and wrong-owner/missing-resource behavior. |
| Identity and blog routes shared one API process and database. | Service and persistence boundaries were not demonstrated. | Added Auth and Blogs service roles, independent Compose deployments and SQL databases, plus YARP route separation. | Service-role integration tests verify route boundaries; Docker Compose configuration and all images build. |
| Blog writes had no append-only event record. | No history was available for create/update/delete operations. | Added transactional `BlogChangeEvents` snapshots and a migration that removes the user-table foreign key. | API lifecycle test asserts the ordered create/update/delete stream. |
| Search did not provide all documented URL forms or hide a reader's own posts. | The UI story and REST endpoint examples were incomplete. | Added category/date-range route aliases and filters a signed-in author's own content from discovery results. | Search integration tests cover aliases, date validation, author output, and a different signed-in reader. |
| No backup threshold, gateway protection, or deployment stack existed. | Operational rubric requirements were unmet. | Added a scheduled 10,000-blog SQL backup policy, rate limiting, structured errors/logging, security headers, health checks, and Compose packaging. | Backup policy boundary tests, Compose validation, and image builds pass. |
| Automated verification did not enforce the required coverage threshold. | Regressions could lower coverage without failing CI. | Added NUnit API HTTP tests, Angular HTTP tests, Coverlet reporting, and a CI check requiring at least 80% application-source line coverage. | Current coverage is reported by `python3 scripts/check_coverage.py`; generated migrations and compiler output are excluded. |

## Verification results

- .NET solution and integration/unit tests: **32 passed, 0 failed**.
- API application-source line coverage: **85.82%** (generated migration/build files excluded).
- Angular tests: **27 passed, 0 failed** across 10 test files, including component/unit and `HttpTestingController` API integration-style tests.
- Angular production build: **passed**.
- Docker Compose configuration validation: **passed**.
- Auth, Blogs, gateway, and web container image builds: **passed**.
- EF model snapshot check: **no pending model changes**.

## Operations and failure resolution

- API exceptions are logged with a trace identifier and returned as a sanitized problem response; inspect API container logs and use the trace ID to correlate a report.
- SQL backup errors are logged by the Blogs service. Confirm the blog database connection, the `/var/opt/mssql/backups` mount, and SQL Server write permissions before retrying.
- Compose requires `MSSQL_SA_PASSWORD` and `JWT_SIGNING_KEY` in `.env`; do not commit actual values.

## Migration and assessment caveats

- The split Auth/Blogs Compose stack uses new `BlogSiteIdentity` and `BlogSiteContent` databases. Existing rows in a former shared database are not automatically copied; back up and migrate legacy content before switching an existing installation.
- Blog writes append transactional events and update the SQL read projection. The current GET paths read that projection; there is not yet a replay command to rebuild it from the event stream.
- The 30-second fetch expectation is protected by category/date indexes, but has not been load-tested against the assessment's data volumes.
