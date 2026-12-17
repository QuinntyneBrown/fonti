import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
const states = {
  done: { text: 'Done', icon: 'check' },
  now: { text: 'In progress', icon: 'clock' },
  wait: { text: 'Waiting', icon: 'chevron-right' },
  failed: { text: 'Failed', icon: 'x' },
} as const;
export interface GenerationStep {
  state: keyof typeof states;
  label: string;
}

@Component({
  selector: 'fn-generation-steps',
  imports: [Icon],
  templateUrl: './generation-steps.html',
  styleUrl: './generation-steps.scss',
})
export class GenerationSteps {
  readonly steps = input.required<readonly GenerationStep[]>();
  protected readonly states = states;
}
