import { Injectable, signal } from '@angular/core';

const ACCESS_TOKEN_KEY = 'blogsite.accessToken';

@Injectable({ providedIn: 'root' })
export class AuthSessionService {
  private readonly accessTokenState = signal<string | null>(sessionStorage.getItem(ACCESS_TOKEN_KEY));
  readonly accessToken = this.accessTokenState.asReadonly();
  readonly isAuthenticated = () => this.accessTokenState() !== null;

  establish(accessToken: string): void {
    sessionStorage.setItem(ACCESS_TOKEN_KEY, accessToken);
    this.accessTokenState.set(accessToken);
  }

  clear(): void {
    sessionStorage.removeItem(ACCESS_TOKEN_KEY);
    this.accessTokenState.set(null);
  }
}
