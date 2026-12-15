import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  EMPTY,
  Subject,
  catchError,
  combineLatest,
  distinctUntilChanged,
  map,
  startWith,
  switchMap,
} from 'rxjs';
import { apiError } from '../../core/api-error';
import { Scan, isPending } from '../../core/models';
import { ScansService } from '../../core/scans.service';
import { Icon } from '../../shared/icon';
import { StatusBadge } from '../../shared/status-badge';
import { ScanPhoto } from '../../shared/scan-photo';
import { fileSize } from '../../shared/format';
import { AuthService } from '../../core/auth.service';

@Component({
  imports: [DatePipe, ReactiveFormsModule, RouterLink, Icon, StatusBadge, ScanPhoto],
  templateUrl: './scan-detail-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ScanDetailPage {
  readonly auth = inject(AuthService);
  private readonly api = inject(ScansService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh = new Subject<void>();
  readonly scan = signal<Scan | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly actionError = signal('');
  readonly editing = signal(false);
  readonly saving = signal(false);
  readonly deleting = signal(false);
  readonly copied = signal<number | null>(null);
  readonly nameControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(255)],
  });
  readonly deleteDialog = viewChild<ElementRef<HTMLDialogElement>>('deleteDialog');
  readonly fileSize = fileSize;
  readonly isPending = isPending;

  constructor() {
    combineLatest([
      this.route.paramMap.pipe(
        map((params) => params.get('id')!),
        distinctUntilChanged(),
      ),
      this.refresh.pipe(startWith(undefined)),
    ])
      .pipe(
        switchMap(([id]) => {
          this.loading.set(true);
          this.error.set('');
          if (this.scan()?.id !== id) {
            this.scan.set(null);
            this.editing.set(false);
          }
          return this.api.watch(id).pipe(
            catchError((error) => {
              this.error.set(apiError(error));
              this.loading.set(false);
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((scan) => {
        this.scan.set(scan);
        this.loading.set(false);
      });
  }
  reload(): void {
    this.refresh.next();
  }
  edit(): void {
    this.nameControl.setValue(this.scan()?.name ?? '');
    this.editing.set(true);
    this.actionError.set('');
  }
  saveName(): void {
    const scan = this.scan();
    const name = this.nameControl.value.trim();
    this.nameControl.markAsTouched();
    if (!scan || !name || this.nameControl.invalid || this.saving()) return;
    this.saving.set(true);
    this.actionError.set('');
    this.api
      .rename(scan.id, name)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.scan.update((current) => (current ? { ...current, name: updated.name } : updated));
          this.editing.set(false);
          this.saving.set(false);
        },
        error: (error) => {
          this.actionError.set(apiError(error));
          this.saving.set(false);
        },
      });
  }
  confirmDelete(): void {
    this.actionError.set('');
    this.deleteDialog()?.nativeElement.showModal();
  }
  delete(): void {
    const scan = this.scan();
    if (!scan || this.deleting()) return;
    this.deleting.set(true);
    this.actionError.set('');
    this.api
      .delete(scan.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deleteDialog()?.nativeElement.close();
          void this.router.navigate(['/scans']);
        },
        error: (error) => {
          this.actionError.set(apiError(error));
          this.deleting.set(false);
        },
      });
  }
  async copy(text: string, index: number): Promise<void> {
    try {
      await navigator.clipboard.writeText(text);
      this.copied.set(index);
    } catch {
      this.actionError.set('Не удалось скопировать код. Выделите текст и скопируйте вручную.');
    }
  }
}
