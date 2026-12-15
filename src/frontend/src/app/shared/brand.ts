import { ChangeDetectionStrategy, Component } from '@angular/core';
import { Icon } from './icon';
@Component({
  selector: 'app-brand',
  imports: [Icon],
  template:
    '<span class="brand-symbol"><app-icon name="scan" /></span><span class="brand-wordmark">Equipment<span>Scanner</span></span>',
  styles:
    ':host{display:flex;align-items:center;gap:11px;color:inherit}.brand-symbol{display:grid;place-items:center;width:42px;height:42px;background:var(--accent);border-radius:12px;color:white}.brand-symbol app-icon{width:26px;height:26px}.brand-wordmark{font-size:17px;font-weight:650;letter-spacing:-.4px;line-height:1.18}.brand-wordmark>span{display:block;font-weight:400;letter-spacing:.1px;font-size:15px;opacity:.72}',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Brand {}
