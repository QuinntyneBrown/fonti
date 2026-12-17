import { Directive } from '@angular/core';

@Directive({ selector: 'form[fnFormLayout]', host: { class: 'stack stack--lg' } })
export class FormLayoutDirective {}
