import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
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

const PARAMETER_LABELS: Record<string, [string, string]> = {
  flowM3PerHour: ['Производительность', 'м³/ч'],
  headMeters: ['Напор', 'м'],
  powerKw: ['Мощность', 'кВт'],
  rpm: ['Частота вращения', 'об/мин'],
  minPressureMPa: ['Минимальное давление', 'МПа'],
  maxPressureMPa: ['Максимальное давление', 'МПа'],
  volumeM3: ['Объём', 'м³'],
};
@Component({
  imports: [RouterLink, Icon],
  templateUrl: './equipment-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EquipmentPage {
  private readonly api = inject(EquipmentService);
  private readonly route = inject(ActivatedRoute);
  private readonly refresh = new Subject<void>();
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
  objectType(type: string): string {
    return (
      (
        { WellPad: 'Кустовая площадка', BoosterPumpStation: 'Дожимная насосная станция' } as Record<
          string,
          string
        >
      )[type] ?? type
    );
  }
}
