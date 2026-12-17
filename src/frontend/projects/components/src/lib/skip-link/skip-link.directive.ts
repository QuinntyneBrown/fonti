import { Directive } from '@angular/core';

@Directive({ selector: 'a[fnSkipLink]', host: { class: 'skip-link' } })
export class SkipLinkDirective {}
