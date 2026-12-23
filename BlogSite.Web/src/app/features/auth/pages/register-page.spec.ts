import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { AuthService } from '../data/auth.service';
import { RegisterPage } from './register-page';

describe('RegisterPage', () => {
  const authService = { register: vi.fn() };

  beforeEach(async () => {
    authService.register.mockReset();
    await TestBed.configureTestingModule({
      imports: [RegisterPage],
      providers: [provideRouter([]), { provide: AuthService, useValue: authService }],
    }).compileComponents();
  });

  it('does not submit invalid registration data', () => {
    const fixture = TestBed.createComponent(RegisterPage);
    fixture.componentInstance['submit']();

    expect(authService.register).not.toHaveBeenCalled();
    expect(fixture.componentInstance['registerForm'].controls.userName.touched).toBe(true);
  });

  it('submits valid data and displays success feedback', () => {
    authService.register.mockReturnValue(of({ id: 'user-id', userName: 'reader', email: 'reader@example.com' }));
    const fixture = TestBed.createComponent(RegisterPage);
    const page = fixture.componentInstance as any;
    page.registerForm.setValue({
      userName: 'reader',
      email: 'reader@example.com',
      password: 'reader123',
      confirmPassword: 'reader123',
    });

    page.submit();

    expect(authService.register).toHaveBeenCalledWith({
      userName: 'reader', email: 'reader@example.com', password: 'reader123',
    });
    expect(page.successMessage()).toContain('successfully');
    expect(page.registerForm.controls.userName.value).toBe('');
  });

  it('shows a useful error when registration fails', () => {
    authService.register.mockReturnValue(throwError(() => ({ error: { detail: 'Email is already registered.' } })));
    const fixture = TestBed.createComponent(RegisterPage);
    const page = fixture.componentInstance as any;
    page.registerForm.setValue({
      userName: 'reader',
      email: 'reader@example.com',
      password: 'reader123',
      confirmPassword: 'reader123',
    });

    page.submit();

    expect(page.errorMessage()).toBe('Email is already registered.');
  });
});
