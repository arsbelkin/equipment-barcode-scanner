import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin, map } from 'rxjs';
import { EquipmentService } from '../../core/equipment.service';
import { Equipment, EquipmentType, ProductionObject } from '../../core/models';
import { Icon } from '../../shared/icon';
import { FieldError } from '../../shared/field-error';
import {
  CODE_PATTERN,
  catalogError,
  nonBlank,
  nullableText,
  objectTypeCode,
  objectTypeLabel,
  singleLine,
} from '../equipment/catalog-fields';

type Entry = EquipmentType | ProductionObject;
@Component({
  imports: [ReactiveFormsModule, RouterLink, Icon, FieldError],
  templateUrl: './directory-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DirectoryPage {
  private readonly api = inject(EquipmentService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder).nonNullable;
  readonly isTypes = inject(ActivatedRoute).snapshot.data['directory'] === 'types';
  readonly title = this.isTypes ? 'Типы оборудования' : 'Объекты добычи';
  readonly entries = signal<Entry[]>([]);
  readonly equipment = signal<Equipment[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly actionError = signal('');
  readonly busy = signal(false);
  readonly editing = signal<Entry | null>(null);
  readonly deleting = signal<Entry | null>(null);
  readonly search = signal('');
  readonly filtered = computed(() =>
    this.entries().filter((item) =>
      `${item.code} ${item.name}`
        .toLocaleLowerCase('ru')
        .includes(this.search().trim().toLocaleLowerCase('ru')),
    ),
  );
  readonly editor = viewChild.required<ElementRef<HTMLDialogElement>>('editor');
  readonly deleteDialog = viewChild.required<ElementRef<HTMLDialogElement>>('deleteDialog');
  readonly objectTypeLabel = objectTypeLabel;
  readonly form = this.fb.group({
    code: [
      '',
      [nonBlank, Validators.maxLength(this.isTypes ? 32 : 50), Validators.pattern(CODE_PATTERN)],
    ],
    name: ['', [nonBlank, Validators.maxLength(this.isTypes ? 100 : 150)]],
    type: ['', this.isTypes ? [] : [nonBlank, Validators.maxLength(100)]],
    location: ['', this.isTypes ? [] : [nonBlank, Validators.maxLength(250)]],
    description: ['', [singleLine, Validators.maxLength(1000)]],
  });
  constructor() {
    this.load();
  }
  load(): void {
    this.loading.set(true);
    this.error.set('');
    forkJoin({ types: this.api.types(), objects: this.api.objects(), equipment: this.api.list() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (data) => {
          this.entries.set(this.isTypes ? data.types : data.objects);
          this.equipment.set(data.equipment);
          this.loading.set(false);
        },
        error: (error) => {
          this.error.set(catalogError(error));
          this.loading.set(false);
        },
      });
  }
  usageCount(id: string): number {
    return this.equipment().filter(
      (item) => (this.isTypes ? item.equipmentType.id : item.productionObject.id) === id,
    ).length;
  }
  asObject(item: Entry): ProductionObject {
    return item as ProductionObject;
  }
  edit(item: Entry | null = null): void {
    this.actionError.set('');
    this.editing.set(item);
    this.form.enable();
    this.form.reset({
      code: item?.code ?? '',
      name: item?.name ?? '',
      type: item && !this.isTypes ? objectTypeLabel(this.asObject(item).type) : '',
      location: item && !this.isTypes ? this.asObject(item).location : '',
      description: item && !this.isTypes ? (this.asObject(item).description ?? '') : '',
    });
    if (this.isTypes && item && this.usageCount(item.id)) this.form.controls.code.disable();
    this.editor().nativeElement.showModal();
  }
  save(): void {
    this.form.markAllAsTouched();
    this.actionError.set('');
    if (this.form.invalid || this.busy()) return;
    const value = this.form.getRawValue(),
      id = this.editing()?.id;
    const code = value.code.trim().toUpperCase(),
      name = value.name.trim();
    const objectDto = {
      code,
      name,
      type: objectTypeCode(value.type),
      location: value.location.trim(),
      description: nullableText(value.description),
    };
    const request = this.isTypes
      ? (id ? this.api.updateType(id, { code, name }) : this.api.createType({ code, name })).pipe(
          map((item) => item as Entry),
        )
      : (id ? this.api.updateObject(id, objectDto) : this.api.createObject(objectDto)).pipe(
          map((item) => item as Entry),
        );
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.busy.set(false);
        this.editor().nativeElement.close();
        this.load();
      },
      error: (error) => {
        this.actionError.set(catalogError(error, this.form));
        this.busy.set(false);
      },
    });
  }
  confirmDelete(item: Entry): void {
    this.deleting.set(item);
    this.actionError.set('');
    this.deleteDialog().nativeElement.showModal();
  }
  delete(): void {
    const item = this.deleting();
    if (!item || this.busy()) return;
    this.busy.set(true);
    this.actionError.set('');
    const request = this.isTypes ? this.api.deleteType(item.id) : this.api.deleteObject(item.id);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.busy.set(false);
        this.deleteDialog().nativeElement.close();
        this.load();
      },
      error: (error) => {
        this.actionError.set(catalogError(error));
        this.busy.set(false);
      },
    });
  }
}
