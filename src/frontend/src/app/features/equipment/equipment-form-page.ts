import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormArray,
  FormBuilder,
  FormControl,
  FormGroup,
  FormRecord,
  ReactiveFormsModule,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { EquipmentService } from '../../core/equipment.service';
import { Equipment, EquipmentSave, EquipmentType, ProductionObject } from '../../core/models';
import { Icon } from '../../shared/icon';
import { FieldError } from '../../shared/field-error';
import {
  CODE_PATTERN,
  PARAMETER_FIELDS,
  ParameterField,
  catalogError,
  nonBlank,
  nullableText,
  singleLine,
} from './catalog-fields';

type CustomKind = 'number' | 'text' | 'boolean' | 'null';
type CustomRow = FormGroup<{
  key: FormControl<string>;
  kind: FormControl<CustomKind>;
  value: FormControl<string>;
}>;
type Parameters = Equipment['parameters'];

@Component({
  imports: [RouterLink, ReactiveFormsModule, Icon, FieldError],
  templateUrl: './equipment-form-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EquipmentFormPage {
  private readonly api = inject(EquipmentService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder).nonNullable;
  readonly id = this.route.snapshot.paramMap.get('id');
  readonly backScan = this.route.snapshot.queryParamMap.get('scan');
  readonly prefilledCode = !this.id && this.route.snapshot.queryParamMap.has('code');
  readonly types = signal<EquipmentType[]>([]);
  readonly objects = signal<ProductionObject[]>([]);
  readonly fields = signal<ParameterField[]>([]);
  readonly typeCode = signal('');
  readonly loading = signal(true);
  readonly loadError = signal('');
  readonly error = signal('');
  readonly saving = signal(false);
  readonly knownParameters = new FormRecord<FormControl<number | null>>({});
  readonly customParameters = new FormArray<CustomRow>([], (control) => {
    const keys = (control as FormArray<CustomRow>).controls.map((row) =>
      row.controls.key.value.trim(),
    );
    return new Set(keys).size !== keys.length ? { duplicate: true } : null;
  });
  readonly form = this.fb.group({
    code: [
      this.route.snapshot.queryParamMap.get('code') ?? '',
      [nonBlank, Validators.maxLength(50), Validators.pattern(CODE_PATTERN)],
    ],
    name: ['', [nonBlank, Validators.maxLength(150)]],
    equipmentTypeId: ['', Validators.required],
    productionObjectId: ['', Validators.required],
    manufacturer: ['', [singleLine, Validators.maxLength(100)]],
    model: ['', [singleLine, Validators.maxLength(100)]],
    serialNumber: ['', [singleLine, Validators.maxLength(100)]],
    location: ['', [singleLine, Validators.maxLength(250)]],
    description: ['', [singleLine, Validators.maxLength(1000)]],
  });
  constructor() {
    this.form.controls.equipmentTypeId.valueChanges.pipe(takeUntilDestroyed()).subscribe((id) => {
      const current = this.parametersValue();
      this.configureParameters(this.types().find((type) => type.id === id)?.code ?? '', current);
    });
    this.load();
  }
  load(): void {
    this.loading.set(true);
    this.loadError.set('');
    forkJoin({
      types: this.api.types(),
      objects: this.api.objects(),
      item: this.id ? this.api.get(this.id) : of(null),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (data) => {
          this.types.set(data.types);
          this.objects.set(data.objects);
          if (data.item) {
            const item = data.item;
            this.form.patchValue(
              {
                code: item.code,
                name: item.name,
                equipmentTypeId: item.equipmentType.id,
                productionObjectId: item.productionObject.id,
                manufacturer: item.manufacturer ?? '',
                model: item.model ?? '',
                serialNumber: item.serialNumber ?? '',
                location: item.location ?? '',
                description: item.description ?? '',
              },
              { emitEvent: false },
            );
            this.configureParameters(item.equipmentType.code, item.parameters);
          }
          this.loading.set(false);
        },
        error: (error) => {
          this.loadError.set(catalogError(error));
          this.loading.set(false);
        },
      });
  }
  private configureParameters(code: string, values: Parameters = {}): void {
    this.typeCode.set(code.toUpperCase());
    this.fields.set(PARAMETER_FIELDS[this.typeCode()] ?? []);
    for (const key of Object.keys(this.knownParameters.controls))
      this.knownParameters.removeControl(key);
    this.knownParameters.clearValidators();
    this.customParameters.clear();
    for (const field of this.fields()) {
      const number: ValidatorFn = (control) => {
        if (control.value === null || control.value === '') return null;
        const value = Number(control.value);
        return !Number.isFinite(value) ||
          (field.allowZero ? value < 0 : value <= 0) ||
          (field.integer && (!Number.isInteger(value) || value > 2_147_483_647))
          ? { number: true }
          : null;
      };
      this.knownParameters.addControl(
        field.key,
        new FormControl(
          typeof values[field.key] === 'number' ? (values[field.key] as number) : null,
          { validators: [...(field.required ? [Validators.required] : []), number] },
        ),
      );
    }
    if (this.typeCode() === 'PRESSURESENSOR')
      this.knownParameters.setValidators((control) => {
        const min = control.get('minPressureMPa')?.value,
          max = control.get('maxPressureMPa')?.value;
        return min !== null && max !== null && max <= min ? { pressureRange: true } : null;
      });
    if (!this.fields().length)
      for (const [key, value] of Object.entries(values)) this.addCustom(key, value);
    this.knownParameters.updateValueAndValidity();
  }
  addCustom(key = '', value: string | number | boolean | null = ''): void {
    if (this.customParameters.length >= 32) return;
    const kind: CustomKind =
      value === null
        ? 'null'
        : typeof value === 'string'
          ? 'text'
          : typeof value === 'boolean'
            ? 'boolean'
            : 'number';
    const row: CustomRow = new FormGroup(
      {
        key: new FormControl(key, {
          nonNullable: true,
          validators: [nonBlank, Validators.maxLength(64)],
        }),
        kind: this.fb.control<CustomKind>(kind),
        value: new FormControl(value === null ? '' : String(value), {
          nonNullable: true,
          validators: [
            (control) => (String(control.value).includes('\0') ? { invalidText: true } : null),
          ],
        }),
      },
      {
        validators: (control) => {
          const kind = control.get('kind')?.value,
            value = control.get('value')?.value ?? '';
          if (kind === 'number' && (!String(value).trim() || !Number.isFinite(Number(value))))
            return { number: true };
          if (kind === 'boolean' && value !== 'true' && value !== 'false') return { boolean: true };
          return null;
        },
      },
    );
    this.customParameters.push(row);
  }
  private parametersValue(): Parameters {
    if (this.fields().length)
      return Object.fromEntries(
        Object.entries(this.knownParameters.getRawValue()).filter(([, value]) => value !== null),
      );
    return Object.fromEntries(
      this.customParameters
        .getRawValue()
        .map((row) => [
          row.key.trim(),
          row.kind === 'null'
            ? null
            : row.kind === 'number'
              ? Number(row.value)
              : row.kind === 'boolean'
                ? row.value === 'true'
                : row.value,
        ]),
    );
  }
  submit(): void {
    this.form.markAllAsTouched();
    this.knownParameters.markAllAsTouched();
    this.customParameters.markAllAsTouched();
    this.error.set('');
    if (
      this.form.invalid ||
      this.knownParameters.invalid ||
      this.customParameters.invalid ||
      this.saving() ||
      !this.typeCode()
    )
      return;
    const value = this.form.getRawValue();
    const dto: EquipmentSave = {
      ...value,
      code: value.code.trim().toUpperCase(),
      name: value.name.trim(),
      manufacturer: nullableText(value.manufacturer),
      model: nullableText(value.model),
      serialNumber: nullableText(value.serialNumber),
      location: nullableText(value.location),
      description: nullableText(value.description),
      parameters: this.parametersValue(),
    };
    this.saving.set(true);
    const request = this.id ? this.api.update(this.id, dto) : this.api.create(dto);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (item) =>
        void this.router.navigate(['/equipment', item.id], {
          queryParams: this.backScan ? { scan: this.backScan } : {},
        }),
      error: (error) => {
        this.error.set(catalogError(error, this.form));
        this.saving.set(false);
      },
    });
  }
}
