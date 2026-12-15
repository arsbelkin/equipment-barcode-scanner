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
import { Equipment } from '../../core/models';
import { EquipmentService } from '../../core/equipment.service';
import { Icon } from '../../shared/icon';
import { AuthService } from '../../core/auth.service';
import { PARAMETER_FIELDS, objectTypeLabel } from './catalog-fields';

const PARAMETER_LABELS: Record<string, [string, string]> = Object.fromEntries(
  Object.values(PARAMETER_FIELDS)
    .flat()
    .map((field) => [field.key, [field.label, field.unit]]),
);
@Component({
  imports: [RouterLink, Icon],
  templateUrl: './equipment-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EquipmentPage {
  private readonly api = inject(EquipmentService);
  private readonly route = inject(ActivatedRoute);
  private readonly refresh = new Subject<void>();
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  readonly auth = inject(AuthService);
  readonly deleteDialog = viewChild<ElementRef<HTMLDialogElement>>('deleteDialog');
  readonly deleting = signal(false);
  readonly deleteError = signal('');
  readonly objectType = objectTypeLabel;
  readonly equipment = signal<Equipment | null>(null);
  readonly error = signal('');
  readonly loading = signal(true);
  readonly backScan = this.route.snapshot.queryParamMap.get('scan');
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
          this.equipment.set(null);
          this.loading.set(true);
          this.error.set('');
          return this.api.get(id).pipe(
            catchError((error) => {
              this.error.set(apiError(error));
              this.loading.set(false);
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((equipment) => {
        this.equipment.set(equipment);
        this.loading.set(false);
      });
  }
  reload(): void {
    this.refresh.next();
  }
  confirmDelete(): void {
    this.deleteError.set('');
    this.deleteDialog()?.nativeElement.showModal();
  }
  delete(): void {
    const item = this.equipment();
    if (!item || this.deleting()) return;
    this.deleting.set(true);
    this.deleteError.set('');
    this.api
      .delete(item.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deleteDialog()?.nativeElement.close();
          void this.router.navigate(['/equipment']);
        },
        error: (error) => {
          this.deleteError.set(apiError(error));
          this.deleting.set(false);
        },
      });
  }
  parameters(item: Equipment): { name: string; value: string; unit: string }[] {
    return Object.entries(item.parameters).map(([key, value]) => ({
      name: PARAMETER_LABELS[key]?.[0] ?? key,
      unit: PARAMETER_LABELS[key]?.[1] ?? '',
      value:
        value === null
          ? '—'
          : typeof value === 'boolean'
            ? value
              ? 'Да'
              : 'Нет'
            : typeof value === 'number'
              ? value.toLocaleString('ru', { maximumFractionDigits: 6 })
              : value,
    }));
  }
}
