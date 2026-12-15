import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
@Component({
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template:
    '<section class="card empty-state"><span class="eyebrow">ДОСТУП ОГРАНИЧЕН</span><h1>Нужны права администратора</h1><p>Просматривать каталог можно в разделе оборудования.</p><a routerLink="/equipment" class="button primary">Открыть каталог</a></section>',
})
export class ForbiddenPage {}
