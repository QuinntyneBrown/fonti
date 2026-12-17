import { Component, input, viewChild, booleanAttribute, TemplateRef } from '@angular/core';

@Component({ selector: 'fn-tab', templateUrl: './tab.html', styleUrl: './tab.scss' })
export class Tab {
  readonly label = input.required<string>();
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly content = viewChild.required(TemplateRef);
}
