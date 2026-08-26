import { Component, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="auth-container">
      <div class="auth-card">
        <div class="brand-header">
          <div class="brand-logo">✨</div>
          <h1>Create Account</h1>
          <p class="subtitle">Join and edit documents concurrently in real-time</p>
        </div>

        <div *ngIf="errorMessage()" class="alert-box error">
          {{ errorMessage() }}
        </div>

        <form (ngSubmit)="onSubmit()">
          <div class="form-group">
            <label for="displayName">Full Name</label>
            <input
              type="text"
              id="displayName"
              [(ngModel)]="displayName"
              name="displayName"
              placeholder="Alice Doe"
              required
              [disabled]="isLoading()"
            />
          </div>

          <div class="form-group">
            <label for="email">Email Address</label>
            <input
              type="email"
              id="email"
              [(ngModel)]="email"
              name="email"
              placeholder="name@company.com"
              required
              [disabled]="isLoading()"
            />
          </div>

          <div class="form-group">
            <label for="password">Password</label>
            <input
              type="password"
              id="password"
              [(ngModel)]="password"
              name="password"
              placeholder="At least 6 characters"
              required
              [disabled]="isLoading()"
            />
          </div>

          <button type="submit" class="btn-primary" [disabled]="isLoading() || !email || !password || !displayName">
            <span *ngIf="!isLoading()">Sign Up</span>
            <span *ngIf="isLoading()">Creating account...</span>
          </button>
        </form>

        <div class="auth-footer">
          Already have an account? <a routerLink="/login">Sign In</a>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .auth-container {
      min-height: 100vh;
      display: flex;
      align-items: center;
      justify-content: center;
      background: #0f172a;
      padding: 1.5rem;
      font-family: system-ui, -apple-system, sans-serif;
    }
    .auth-card {
      width: 100%;
      max-width: 420px;
      background: #1e293b;
      border: 1px solid #334155;
      border-radius: 12px;
      padding: 2.5rem;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.5);
    }
    .brand-header {
      text-align: center;
      margin-bottom: 2rem;
    }
    .brand-logo {
      font-size: 2.5rem;
      margin-bottom: 0.5rem;
    }
    h1 {
      color: #f8fafc;
      font-size: 1.5rem;
      font-weight: 700;
      margin: 0;
    }
    .subtitle {
      color: #94a3b8;
      font-size: 0.875rem;
      margin-top: 0.5rem;
    }
    .form-group {
      margin-bottom: 1.25rem;
    }
    label {
      display: block;
      color: #cbd5e1;
      font-size: 0.875rem;
      font-weight: 500;
      margin-bottom: 0.5rem;
    }
    input {
      width: 100%;
      box-sizing: border-box;
      padding: 0.75rem 1rem;
      background: #0f172a;
      border: 1px solid #334155;
      border-radius: 8px;
      color: #f8fafc;
      font-size: 0.95rem;
      outline: none;
      transition: border-color 0.2s;
    }
    input:focus {
      border-color: #38bdf8;
      box-shadow: 0 0 0 1px #38bdf8;
    }
    .btn-primary {
      width: 100%;
      padding: 0.75rem 1rem;
      background: #0284c7;
      color: white;
      border: none;
      border-radius: 8px;
      font-weight: 600;
      cursor: pointer;
      font-size: 0.95rem;
      transition: background 0.2s;
      margin-top: 0.5rem;
    }
    .btn-primary:hover:not(:disabled) {
      background: #0369a1;
    }
    .btn-primary:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }
    .alert-box {
      padding: 0.75rem 1rem;
      border-radius: 8px;
      font-size: 0.875rem;
      margin-bottom: 1.25rem;
    }
    .alert-box.error {
      background: rgba(239, 68, 68, 0.15);
      border: 1px solid #ef4444;
      color: #fca5a5;
    }
    .auth-footer {
      text-align: center;
      margin-top: 1.75rem;
      color: #94a3b8;
      font-size: 0.875rem;
    }
    .auth-footer a {
      color: #38bdf8;
      text-decoration: none;
      font-weight: 500;
    }
    .auth-footer a:hover {
      text-decoration: underline;
    }
  `]
})
export class RegisterComponent {
  public displayName = '';
  public email = '';
  public password = '';
  public isLoading = signal(false);
  public errorMessage = signal<string | null>(null);

  constructor(private authService: AuthService, private router: Router) {}

  public onSubmit(): void {
    if (!this.email || !this.password || !this.displayName) return;

    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.authService.register({
      email: this.email,
      password: this.password,
      displayName: this.displayName
    }).subscribe({
      next: () => {
        this.router.navigate(['/dashboard']);
      },
      error: (err) => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.detail || 'Failed to create account. Please check your details.');
      }
    });
  }
}
