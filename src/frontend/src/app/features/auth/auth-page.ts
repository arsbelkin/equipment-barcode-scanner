import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { apiError } from '../../core/api-error';
import { safeReturnUrl } from '../../core/auth.guard';
import { Brand } from '../../shared/brand';
import { Icon } from '../../shared/icon';

@Component({
  imports: [ReactiveFormsModule, RouterLink, Brand, Icon],
  templateUrl: './auth-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuthPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  readonly register = this.route.snapshot.data['register'] === true;
  readonly expired = this.route.snapshot.queryParamMap.get('reason') === 'expired';
  readonly returnUrl = safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
  readonly busy = signal(false);
  readonly error = signal('');
  readonly showPassword = signal(false);
  readonly form = inject(FormBuilder).nonNullable.group(
    {
      email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
      password: ['', [Validators.required, Validators.maxLength(128)]],
      password2: ['', this.register ? [Validators.required, Validators.maxLength(128)] : []],
    },
    {
      validators: (control) =>
        this.register && control.get('password')?.value !== control.get('password2')?.value
          ? { mismatch: true }
          : null,
    },
  );

  submit(): void {
    this.form.markAllAsTouched();
    this.error.set('');
    if (this.form.invalid || this.busy()) return;
    this.busy.set(true);
    const credentials = this.form.getRawValue();
    credentials.email = credentials.email.trim();
    const request = this.register ? this.auth.register(credentials) : this.auth.login(credentials);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () =>
        void this.router.navigateByUrl(
          safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl')),
        ),
      error: (error) => {
        this.error.set(apiError(error, 'Проверьте введённые данные.'));
        this.busy.set(false);
      },
    });
  }
}
