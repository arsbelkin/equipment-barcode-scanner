import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
@Component({
  imports: [RouterLink],
  template:
    '<div class="empty-state card"><span class="eyebrow">404</span><h1>Страница не найдена</h1><p>Возможно, адрес изменился или в нём опечатка.</p><a class="button primary" routerLink="/scans">К сканированиям</a></div>',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotFoundPage {}
