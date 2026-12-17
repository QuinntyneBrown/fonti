import { Component, input } from '@angular/core';
import { FontiLogo } from './fonti-logo';

@Component({
  selector: 'fn-auth-page',
  imports: [FontiLogo],
  template: `<main id="main" class="adm-entry">
    <section>
      <header><fn-fonti-logo /></header>
      <div class="adm-entry__form">
        <h1>{{ heading() }}</h1>
        <ng-content />
      </div>
      <footer>{{ address() }} · this computer only</footer>
    </section>
    <aside class="entry-aside">
      <ng-content select="[aside]"
        ><p>Fonti runs on this computer.</p>
        <p>
          Start it with <code>fonti serve</code>. It prints a one-time link that signs this browser
          in.
        </p></ng-content
      >
    </aside>
  </main>`,
})
export class AuthPage {
  readonly address = input.required<string>();
  readonly heading = input.required<string>();
}
