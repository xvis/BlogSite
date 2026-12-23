import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AuthService } from '../data/auth.service';
import { LoginPage } from './login-page';

describe('LoginPage', () => {
  const authService = { login: vi.fn() };
  let router: Router;

  beforeEach(async () => {
    authService.login.mockReset();
    sessionStorage.clear();

    await TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authService },
      ],
    }).compileComponents();
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  });

  it('renders the email and password sign-in fields', () => {
    const fixture = TestBed.createComponent(LoginPage);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('#login-title')?.textContent).toContain('Welcome Back');
    expect(element.querySelector('input[formControlName="email"]')).toBeTruthy();
    expect(element.querySelector('input[formControlName="password"]')).toBeTruthy();
  });

  it('toggles password visibility', () => {
    const fixture = TestBed.createComponent(LoginPage);
    fixture.detectChanges();
    const component = fixture.componentInstance as any;

    component.togglePasswordVisibility();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('input[formControlName="password"]').type).toBe('text');
  });

  it('submits valid credentials and stores the access token', () => {
    authService.login.mockReturnValue(of({ accessToken: 'test-token', expiresAtUtc: '2026-12-23T00:00:00Z' }));
    const fixture = TestBed.createComponent(LoginPage);
    const component = fixture.componentInstance as any;
    component.loginForm.setValue({ email: 'reader@example.com', password: 'pass1234' });

    component.submit();

    expect(authService.login).toHaveBeenCalledWith({ email: 'reader@example.com', password: 'pass1234' });
    expect(sessionStorage.getItem('blogsite.accessToken')).toBe('test-token');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/my-blogs');
  });
});
