import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
@Component({
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template:
    '<section class="card empty-state"><h1>Нужны права администратора</h1><a routerLink="/equipment" class="button primary">Открыть каталог</a></section>',
})
export class ForbiddenPage {}
