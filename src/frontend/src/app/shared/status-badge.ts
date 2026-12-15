import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ScanStatus } from '../core/models';
export const STATUS_LABELS: Record<ScanStatus, string> = {
  Uploaded: 'Ожидает обработки',
  Queued: 'Распознаётся',
  Completed: 'Распознано',
  Failed: 'Ошибка',
  NotRecognized: 'Код не распознан',
};
@Component({
  selector: 'app-status-badge',
  template: '<span class="status-badge" [attr.data-status]="status()"><i></i>{{ label() }}</span>',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusBadge {
  readonly status = input.required<ScanStatus>();
  readonly label = computed(() => STATUS_LABELS[this.status()] ?? this.status());
}
