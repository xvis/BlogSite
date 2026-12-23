import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../data/auth.service';

function passwordsMatch(control: AbstractControl): ValidationErrors | null {
  const password = control.get('password')?.value;
  const confirmPassword = control.get('confirmPassword')?.value;
  return password === confirmPassword ? null : { passwordMismatch: true };
}

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-register-page',
  styleUrl: './register-page.scss',
  templateUrl: './register-page.html',
})
export class RegisterPage {
  private readonly formBuilder = inject(FormBuilder);
  private readonly authService = inject(AuthService);

  protected readonly isSubmitting = signal(false);
  protected readonly successMessage = signal('');
  protected readonly errorMessage = signal('');

  protected readonly registerForm = this.formBuilder.nonNullable.group({
    userName: ['', [Validators.required]],
    email: ['', [Validators.required, Validators.email, Validators.pattern(/\.com$/i)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.pattern(/^(?=.*[A-Za-z])(?=.*\d)[A-Za-z\d]+$/)]],
    confirmPassword: ['', [Validators.required]],
  }, { validators: passwordsMatch });

  protected submit(): void {
    this.registerForm.markAllAsTouched();
    this.successMessage.set('');
    this.errorMessage.set('');
    if (this.registerForm.invalid || this.isSubmitting()) {
      return;
    }

    const { userName, email, password } = this.registerForm.getRawValue();
    this.isSubmitting.set(true);
    this.authService.register({ userName, email, password }).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.successMessage.set('User registered successfully!');
        this.registerForm.reset();
      },
      error: (error: HttpErrorResponse) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(this.getErrorMessage(error));
      },
    });
  }

  private getErrorMessage(error: HttpErrorResponse): string {
    const validationErrors = error.error?.errors as Record<string, string[]> | undefined;
    const firstValidationError = validationErrors && Object.values(validationErrors).flat()[0];
    return firstValidationError ?? error.error?.detail ?? 'We could not create your account. Please try again.';
  }
}
