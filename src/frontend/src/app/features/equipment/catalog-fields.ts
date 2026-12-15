import { AbstractControl, FormGroup, ValidationErrors, ValidatorFn } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { apiError } from '../../core/api-error';

export interface ParameterField {
  key: string;
  label: string;
  unit: string;
  required: boolean;
  allowZero?: boolean;
  integer?: boolean;
}
export const PARAMETER_FIELDS: Record<string, ParameterField[]> = {
  PUMP: [
    { key: 'flowM3PerHour', label: 'Производительность', unit: 'м³/ч', required: true },
    { key: 'headMeters', label: 'Напор', unit: 'м', required: true },
    { key: 'powerKw', label: 'Мощность', unit: 'кВт', required: false },
  ],
  MOTOR: [
    { key: 'powerKw', label: 'Мощность', unit: 'кВт', required: true },
    { key: 'rpm', label: 'Частота вращения', unit: 'об/мин', required: true, integer: true },
  ],
  PRESSURESENSOR: [
    {
      key: 'minPressureMPa',
      label: 'Минимальное давление',
      unit: 'МПа',
      required: true,
      allowZero: true,
    },
    { key: 'maxPressureMPa', label: 'Максимальное давление', unit: 'МПа', required: true },
  ],
  TANK: [{ key: 'volumeM3', label: 'Объём', unit: 'м³', required: true }],
};
export const singleLine: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  typeof control.value === 'string' && /[\u0000-\u001f\u007f-\u009f]/.test(control.value)
    ? { controlCharacters: true }
    : null;
export const nonBlank: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  typeof control.value !== 'string' || !control.value.trim()
    ? { blank: true }
    : singleLine(control);
export const CODE_PATTERN = /^[A-Za-z0-9][A-Za-z0-9._-]*$/;
export const nullableText = (value: string): string | null => value.trim() || null;
export function catalogError(error: unknown, form?: FormGroup): string {
  const message = apiError(error, 'Проверьте заполненные поля.');
  if (error instanceof HttpErrorResponse && typeof error.error?.field === 'string') {
    const control = form?.get(error.error.field);
    if (control) {
      control.setErrors({ ...control.errors, server: message });
      control.markAsTouched();
    }
  }
  return message;
}
export function objectTypeLabel(type: string): string {
  return (
    (
      { WellPad: 'Кустовая площадка', BoosterPumpStation: 'Дожимная насосная станция' } as Record<
        string,
        string
      >
    )[type] ?? type
  );
}
export function objectTypeCode(type: string): string {
  return (
    (
      {
        'Кустовая площадка': 'WellPad',
        'Дожимная насосная станция': 'BoosterPumpStation',
      } as Record<string, string>
    )[type.trim()] ?? type.trim()
  );
}
