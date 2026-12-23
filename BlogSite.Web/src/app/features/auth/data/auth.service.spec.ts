import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';

describe('AuthService HTTP integration', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts registration data to the registration endpoint', () => {
    const requestBody = { userName: 'reader', email: 'reader@example.com', password: 'reader123' };
    service.register(requestBody).subscribe();

    const request = http.expectOne('/api/v1.0/blogsite/user/register');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(requestBody);
    request.flush({ id: 'user-id', userName: requestBody.userName, email: requestBody.email });
  });

  it('posts login data and receives an access token', () => {
    const requestBody = { email: 'reader@example.com', password: 'reader123' };
    service.login(requestBody).subscribe((response) => expect(response.accessToken).toBe('test-token'));

    const request = http.expectOne('/api/v1.0/blogsite/user/login');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(requestBody);
    request.flush({ accessToken: 'test-token', expiresAtUtc: '2026-12-23T00:00:00Z' });
  });
});
