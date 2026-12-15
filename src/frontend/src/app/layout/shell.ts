import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { Brand } from '../shared/brand';
import { Icon } from '../shared/icon';
@Component({
  selector: 'app-shell',
  imports: [RouterLink, RouterLinkActive, RouterOutlet, Brand, Icon],
  template: ` <a class="skip-link" href="#main">К содержимому</a>
    <div class="app-shell">
      <aside class="sidebar">
        <a routerLink="/scans" class="sidebar-brand" aria-label="Equipment Scanner — на главную"
          ><app-brand
        /></a>
        <div class="nav-section-label">РАБОЧЕЕ ПРОСТРАНСТВО</div>
        <nav aria-label="Основная навигация">
          <a routerLink="/scans" routerLinkActive="active" class="nav-link"
            ><app-icon name="scan" /> Сканирования <app-icon name="chevron"
          /></a>
          <a routerLink="/equipment" routerLinkActive="active" class="nav-link"
            ><app-icon name="box" /> Оборудование <app-icon name="chevron"
          /></a>
          @if (auth.user()?.isAdmin) {
            <div class="nav-section-label admin-nav-label">СПРАВОЧНИКИ</div>
            <a routerLink="/equipment-types" routerLinkActive="active" class="nav-link"
              ><app-icon name="file" /> Типы оборудования</a
            >
            <a routerLink="/production-objects" routerLinkActive="active" class="nav-link"
              ><app-icon name="box" /> Объекты добычи</a
            >
          }
        </nav>
        <div class="sidebar-note">
          <div class="sidebar-note-mark"><app-icon name="box" /></div>
          <p>Оборудование.<br />Всё начинается с кода.</p>
          <span>Распознавание маркировки<br />объектов добычи нефти</span>
        </div>
        <div class="sidebar-bottom"><span class="small-square"></span> Личный кабинет</div>
      </aside>
      <div class="main-area">
        <header class="topbar">
          <span class="topbar-label">Система распознавания оборудования</span>
          <div class="user-menu">
            <span class="avatar">{{ auth.user()?.email?.charAt(0)?.toUpperCase() }}</span><span
              class="user-email"
              >{{ auth.user()?.email }}</span
            ><button
              class="icon-button"
              type="button"
              (click)="auth.logout()"
              aria-label="Выйти из аккаунта"
              title="Выйти"
            >
              <app-icon name="logout" />
            </button>
          </div>
        </header>
        <main class="workspace" id="main"><router-outlet /></main>
        <footer class="workspace-footer">
          <span>Equipment Scanner</span><span>Распознавание. Идентификация. Оборудование.</span>
        </footer>
      </div>
    </div>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Shell {
  readonly auth = inject(AuthService);
}
