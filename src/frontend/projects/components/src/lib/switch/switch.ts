import { Component, input, model, booleanAttribute } from '@angular/core';

@Component({
  selector: 'fn-switch',
  templateUrl: './switch.html',
  styleUrl: './switch.scss',
})
export class Switch {
  readonly checked = model(false);
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly name = input('');
  /** The ID of the text that explains the switch, such as its help. */
  readonly describedBy = input<string | null>(null);
}
