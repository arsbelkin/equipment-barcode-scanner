import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  EMPTY,
  Subject,
  catchError,
  debounceTime,
  distinctUntilChanged,
  forkJoin,
  map,
  startWith,
  switchMap,
  tap,
} from 'rxjs';
import { AuthService } from '../../core/auth.service';
import { apiError } from '../../core/api-error';
import { EquipmentService } from '../../core/equipment.service';
import { Equipment, EquipmentType, ProductionObject } from '../../core/models';
import { Icon } from '../../shared/icon';

@Component({
  imports: [RouterLink, ReactiveFormsModule, Icon],
  templateUrl: './equipment-list-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EquipmentListPage {
  private readonly api = inject(EquipmentService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly refresh = new Subject<void>();
  readonly auth = inject(AuthService);
  readonly items = signal<Equipment[]>([]);
  readonly types = signal<EquipmentType[]>([]);
  readonly objects = signal<ProductionObject[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly typeId = signal('');
  readonly objectId = signal('');
  readonly query = signal('');
  readonly search = new FormControl('', { nonNullable: true });
  readonly typeFilter = new FormControl('', { nonNullable: true });
  readonly objectFilter = new FormControl('', { nonNullable: true });
  readonly filtered = computed(() => {
    const query = this.query().toLocaleLowerCase('ru').trim();
    return this.items().filter((item) =>
      `${item.name} ${item.code}`.toLocaleLowerCase('ru').includes(query),
    );
  });
  constructor() {
    this.search.valueChanges
      .pipe(debounceTime(250), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((q) => this.setFilter('q', q));
    this.typeFilter.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe((value) => this.setFilter('equipmentTypeId', value));
    this.objectFilter.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe((value) => this.setFilter('productionObjectId', value));
    this.route.queryParamMap
      .pipe(
        tap((params) => {
          this.query.set(params.get('q') ?? '');
          this.search.setValue(this.query(), { emitEvent: false });
          this.typeId.set(params.get('equipmentTypeId') ?? '');
          this.objectId.set(params.get('productionObjectId') ?? '');
          this.typeFilter.setValue(this.typeId(), { emitEvent: false });
          this.objectFilter.setValue(this.objectId(), { emitEvent: false });
        }),
        map((params) => ({
          equipmentTypeId: params.get('equipmentTypeId') ?? '',
          productionObjectId: params.get('productionObjectId') ?? '',
        })),
        distinctUntilChanged(
          (a, b) =>
            a.equipmentTypeId === b.equipmentTypeId &&
            a.productionObjectId === b.productionObjectId,
        ),
        switchMap((filter) =>
          this.refresh.pipe(
            startWith(undefined),
            switchMap(() => {
              this.loading.set(true);
              this.error.set('');
              return forkJoin({
                items: this.api.list(filter),
                types: this.api.types(),
                objects: this.api.objects(),
              }).pipe(
                catchError((error) => {
                  this.error.set(apiError(error));
                  this.loading.set(false);
                  return EMPTY;
                }),
              );
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((data) => {
        this.items.set(data.items);
        this.types.set(data.types);
        this.objects.set(data.objects);
        this.loading.set(false);
      });
  }
  setFilter(key: string, value: string): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { [key]: value || null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
  reset(): void {
    void this.router.navigate([], { relativeTo: this.route, queryParams: {}, replaceUrl: true });
  }
  reload(): void {
    this.refresh.next();
  }
}
