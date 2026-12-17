import { Component, input } from '@angular/core';

/** The Fonti mark: three sources run into one channel that ends in one record. */
@Component({
  selector: 'fn-fonti-mark',
  templateUrl: './fonti-mark.html',
  styleUrl: './fonti-mark.scss',
})
export class FontiMark {
  readonly tone = input<'brand' | 'muted' | 'mono'>('brand');
}
