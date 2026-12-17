import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-divider',
  templateUrl: './divider.html',
  styleUrl: './divider.scss',
})
export class Divider {
  readonly label = input('');
}
