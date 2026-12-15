import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

const paths: Record<string, string> = {
  scan: 'M8 3H3v5m13-5h5v5M3 16v5h5m8 0h5v-5M8 8h3v3H8zm5 0h3v3h-3zm-5 5h3v3H8zm5 0h3v3h-3z',
  upload: 'M12 16V3m-5 5 5-5 5 5M4 16v4a1 1 0 0 0 1 1h14a1 1 0 0 0 1-1v-4',
  arrow: 'M4 12h16m-6-6 6 6-6 6',
  back: 'M20 12H4m6-6-6 6 6 6',
  clock: 'M12 8v5l3 2M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0',
  check: 'm5 12 4 4L19 6',
  alert: 'm12 3 10 18H2L12 3zm0 6v5m0 3v.1',
  close: 'm6 6 12 12M6 18 18 6',
  file: 'M14 2H5v20h14V7l-5-5zm0 0v6h5M8 13h8m-8 4h5',
  box: 'm12 3 9 5-9 5-9-5 9-5zm-9 5v9l9 5 9-5V8m-9 5v9M7.5 5.5l9 5',
  logout: 'M9 4H4v16h5m0-8h12m-5-5 5 5-5 5',
  eye: 'M2 12s4-7 10-7 10 7 10 7-4 7-10 7-10-7-10-7zm13 0a3 3 0 1 1-6 0 3 3 0 0 1 6 0',
  refresh: 'M20 7v5h-5m-11 5v-5h5m10-4a8 8 0 0 0-14-2m0 10a8 8 0 0 0 14 2',
  trash: 'M3 6h18M9 6V3h6v3M5 6l1 15h12l1-15M10 10v7m4-7v7',
  edit: 'm16 3 5 5-12 12H4v-5L16 3zm-3 3 5 5',
  search: 'm16 16 5 5M18 10a8 8 0 1 1-16 0 8 8 0 0 1 16 0',
  copy: 'M9 9h12v12H9zm6-4V3H3v12h2',
  chevron: 'm9 5 7 7-7 7',
};
@Component({
  selector: 'app-icon',
  template:
    '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path [attr.d]="path()" /></svg>',
  styles:
    ':host{display:inline-flex;width:1.25rem;height:1.25rem;flex:none}svg{width:100%;height:100%}',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Icon {
  readonly name = input('scan');
  readonly path = computed(() => paths[this.name()] ?? paths['scan']);
}
