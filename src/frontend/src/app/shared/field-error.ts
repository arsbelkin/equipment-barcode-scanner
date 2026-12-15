import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { AbstractControl } from '@angular/forms';
@Component({
  selector: 'app-field-error',
  changeDetection: ChangeDetectionStrategy.Default,
  template: `@if (control().touched && control().invalid) {
    <span class="field-error">{{ message() }}</span>
  }`,
})
export class FieldError {
  readonly control = input.required<AbstractControl>();
  readonly label = input('Заполните поле корректно.');
  message(): string {
    const errors = this.control().errors;
    if (errors?.['server']) return errors['server'];
    if (errors?.['required'] || errors?.['blank']) return 'Заполните поле.';
    if (errors?.['maxlength']) return `Не более ${errors['maxlength'].requiredLength} символов.`;
    if (errors?.['controlCharacters'])
      return 'Введите значение без переносов строк и управляющих символов.';
    return this.label();
  }
}
