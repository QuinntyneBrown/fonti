import { Component, input } from '@angular/core';

@Component({
  selector: 'fn-skeleton',
  templateUrl: './skeleton.html',
  styleUrl: './skeleton.scss',
})
export class Skeleton {
  readonly shape = input<'art' | 'circle' | 'rect' | 'row' | 'text' | 'title'>('text');
}
