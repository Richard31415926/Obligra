import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { AuthSessionService } from '../../core/services/auth-session.service';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent {
  readonly loading = signal(false);
  readonly error = signal('');
  readonly passwordVisible = signal(false);
  // Start with empty fields. Do not embed hosted account details in the client bundle.
  readonly form = new FormGroup({
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
    password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });

  constructor(
    private readonly api: ApiService,
    private readonly session: AuthSessionService,
    private readonly router: Router,
  ) {
    if (session.isAuthenticated()) {
      void router.navigate(['/operations']);
    }
  }

  submit(): void {
    if (this.form.invalid || this.loading()) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.error.set('');
    const { email, password } = this.form.getRawValue();
    this.api
      .login(email, password)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (response) => {
          this.session.establish(response);
          // Choose the initial workspace by role; routing does not grant permissions.
          const oversightRoles = ['PLATFORM_ADMIN', 'LEGAL_MANAGER', 'PROCUREMENT_MANAGER', 'REVIEWER'];
          const destination = response.user.roles.some((role) => oversightRoles.includes(role)) ? '/oversight' : '/operations';
          void this.router.navigate([destination]);
        },
        error: (error: Error) => this.error.set(error.message),
      });
  }
}

