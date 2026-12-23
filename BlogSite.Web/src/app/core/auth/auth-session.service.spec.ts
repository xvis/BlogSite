import { TestBed } from '@angular/core/testing';
import { AuthSessionService } from './auth-session.service';

describe('AuthSessionService', () => {
  let service: AuthSessionService;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({});
    service = TestBed.inject(AuthSessionService);
  });

  it('stores the access token and exposes authenticated state', () => {
    service.establish('test-token');

    expect(sessionStorage.getItem('blogsite.accessToken')).toBe('test-token');
    expect(service.accessToken()).toBe('test-token');
    expect(service.isAuthenticated()).toBe(true);
  });

  it('clears the access token and authenticated state', () => {
    service.establish('test-token');

    service.clear();

    expect(sessionStorage.getItem('blogsite.accessToken')).toBeNull();
    expect(service.accessToken()).toBeNull();
    expect(service.isAuthenticated()).toBe(false);
  });
});
