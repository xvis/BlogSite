# BlogSite Web

Angular single-page frontend for BlogSite.

## Structure

- `src/app/core/` contains cross-cutting authentication behavior: session state, route guard, and bearer-token interceptor.
- `src/app/features/auth/` contains registration and login screens and the authentication API service.
- `src/app/features/blogs/` contains blog search, creation, and management screens, plus the blog model and API service.
- `src/app/features/home/` contains the home screen.
- `src/app/app.routes.ts` wires feature screens to application routes; protected routes use the shared auth guard.
- `src/styles.scss` contains global styles; page-specific HTML/SCSS stays next to its page component.

Feature components depend on injectable services for API operations. Authentication token persistence and request decoration are centralized, rather than duplicated in each screen or API service.

## Development and build

From this directory, run `npm start` to start the development server, `npm test -- --watch=false` to execute tests once, or `npm run build` for a production build.

## Frontend verification

Vitest component/unit tests cover login, registration, blog creation, route protection, and auth-session behavior. `HttpTestingController` tests verify the authentication and blog API requests, while interceptor tests check that bearer credentials are only attached to API requests. End-to-end browser tests are not currently configured; they require selecting and adding a browser automation framework.
