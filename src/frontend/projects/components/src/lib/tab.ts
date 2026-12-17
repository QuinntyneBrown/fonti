import { Component, input, viewChild, booleanAttribute, TemplateRef } from '@angular/core';

@Component({ selector: 'fn-tab', template: `<ng-template><ng-content /></ng-template>` })
export class Tab {
  readonly label = input.required<string>();
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly content = viewChild.required(TemplateRef);
}
