import { Component, input } from '@angular/core';
import { SkipLinkDirective } from './skip-link.directive';

@Component({
  selector: 'fn-skip-link',
  imports: [SkipLinkDirective],
  templateUrl: './skip-link.html',
  styleUrl: './skip-link.scss',
})
export class SkipLink {
  readonly target = input('#main');
}
