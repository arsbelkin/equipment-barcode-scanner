import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import {
  EMPTY,
  Subject,
  catchError,
  exhaustMap,
  startWith,
  switchMap,
  takeWhile,
  timer,
} from 'rxjs';
import { apiError } from '../../core/api-error';
import { Scan, ScanStatus, isPending } from '../../core/models';
import { ScansService } from '../../core/scans.service';
import { Icon } from '../../shared/icon';
import { StatusBadge } from '../../shared/status-badge';
import { fileSize } from '../../shared/format';

@Component({
  imports: [DatePipe, RouterLink, Icon, StatusBadge],
  templateUrl: './scans-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ScansPage {
  private readonly api = inject(ScansService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh = new Subject<void>();
  readonly scans = signal<Scan[]>([]);
  readonly loading = signal(true);
  readonly listError = signal('');
  readonly uploadError = signal('');
  readonly uploading = signal(false);
  readonly dragging = signal(false);
  readonly file = signal<File | null>(null);
  readonly preview = signal<string | null>(null);
  readonly search = signal('');
  readonly status = signal('');
  readonly fileSize = fileSize;
  readonly filtered = computed(() =>
    this.scans().filter(
      (scan) =>
        (!this.status() || scan.status === this.status()) &&
        `${scan.name} ${scan.originalFileName}`
          .toLocaleLowerCase('ru')
          .includes(this.search().toLocaleLowerCase('ru').trim()),
    ),
  );
  readonly processingCount = computed(() => this.scans().filter(isPending).length);
  readonly statusOptions: { value: ScanStatus; label: string }[] = [
    { value: 'Uploaded', label: 'Ожидает обработки' },
    { value: 'Queued', label: 'Распознаётся' },
    { value: 'Completed', label: 'Распознано' },
    { value: 'NotRecognized', label: 'Код не распознан' },
    { value: 'Failed', label: 'Ошибка' },
  ];

  constructor() {
    this.refresh
      .pipe(
        startWith(undefined),
        switchMap(() => {
          this.loading.set(true);
          this.listError.set('');
          return timer(0, 5000).pipe(
            exhaustMap(() => this.api.list()),
            takeWhile((scans) => scans.some(isPending), true),
            catchError((error) => {
              this.listError.set(apiError(error));
              this.loading.set(false);
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((scans) => {
        this.scans.set(scans);
        this.loading.set(false);
      });
    this.destroyRef.onDestroy(() => this.revokePreview());
  }

  reload(): void {
    this.refresh.next();
  }
  choose(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files?.[0]) this.select(input.files[0]);
    input.value = '';
  }
  drop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    if (this.uploading()) return;
    if (event.dataTransfer?.files.length !== 1) {
      this.uploadError.set('Выберите одну фотографию для сканирования.');
      return;
    }
    this.select(event.dataTransfer.files[0]);
  }
  select(file: File): void {
    if (this.uploading()) return;
    this.uploadError.set('');
    if (
      !/\.(jpe?g|png)$/i.test(file.name) ||
      (file.type && !['image/jpeg', 'image/png', 'application/octet-stream'].includes(file.type))
    ) {
      this.uploadError.set('Поддерживаются только фотографии JPEG и PNG.');
      return;
    }
    if (file.size === 0) {
      this.uploadError.set('Файл пуст. Выберите другую фотографию.');
      return;
    }
    if (file.size > 10 * 1024 * 1024) {
      this.uploadError.set('Максимальный размер фотографии — 10 МБ.');
      return;
    }
    this.revokePreview();
    this.file.set(file);
    this.preview.set(URL.createObjectURL(file));
  }
  clear(): void {
    if (!this.uploading()) {
      this.revokePreview();
      this.file.set(null);
      this.uploadError.set('');
    }
  }
  upload(): void {
    const file = this.file();
    if (!file || this.uploading()) return;
    this.uploading.set(true);
    this.uploadError.set('');
    this.api
      .upload(file)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (scan) => void this.router.navigate(['/scans', scan.id]),
        error: (error) => {
          this.uploadError.set(apiError(error));
          this.uploading.set(false);
        },
      });
  }
  private revokePreview(): void {
    const url = this.preview();
    if (url) URL.revokeObjectURL(url);
    this.preview.set(null);
  }
}
