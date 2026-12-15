import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { ScansService } from '../core/scans.service';
import { Icon } from './icon';
@Component({
  selector: 'app-scan-photo',
  imports: [Icon],
  template: `@if (url()) {
      <img [src]="url()" [alt]="alt()" />
    } @else if (failed()) {
      <div class="photo-fallback"><app-icon name="file" /><span>Фотография недоступна</span></div>
    } @else {
      <div class="photo-fallback">
        <span class="spinner"></span><span>Загружаем фотографию…</span>
      </div>
    }`,
  styles:
    ':host{display:flex;align-items:center;justify-content:center;min-height:320px;width:100%;height:100%}img{display:block;max-width:100%;width:100%;max-height:560px;height:100%;object-fit:contain}.photo-fallback{display:flex;align-items:center;gap:12px;color:var(--muted);padding:24px;font-size:14px}',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ScanPhoto {
  readonly scanId = input.required<string>();
  readonly alt = input('Загруженная фотография');
  readonly url = signal<string | null>(null);
  readonly failed = signal(false);
  private readonly api = inject(ScansService);
  constructor() {
    effect((onCleanup) => {
      const id = this.scanId();
      this.url.set(null);
      this.failed.set(false);
      let objectUrl: string | undefined;
      const subscription = this.api.photo(id).subscribe({
        next: (blob) => {
          objectUrl = URL.createObjectURL(blob);
          this.url.set(objectUrl);
        },
        error: () => this.failed.set(true),
      });
      onCleanup(() => {
        subscription.unsubscribe();
        if (objectUrl) URL.revokeObjectURL(objectUrl);
      });
    });
  }
}
