import { Component, output } from '@angular/core';
import { FormLayoutDirective } from './form-layout.directive';

@Component({
  selector: 'fn-form-layout',
  imports: [FormLayoutDirective],
  templateUrl: './form-layout.html',
  styleUrl: './form-layout.scss',
})
export class FormLayout {
  readonly submitted = output<void>();
}
