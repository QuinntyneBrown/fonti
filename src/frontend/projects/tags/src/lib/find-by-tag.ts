import { ChangeDetectionStrategy, Component, output } from '@angular/core';
import { ButtonDirective, ButtonLinkDirective, EmptyState } from '@fonti/components';

/**
 * The first tab of the Tags screen (L2-078). Finding records by their tags is a later requirement:
 * until it is built, this says so and points to what works today.
 */
@Component({
  selector: 'fn-find-by-tag',
  imports: [ButtonDirective, ButtonLinkDirective, EmptyState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fn-empty-state class="tag-soon" heading="Find by tag isn’t here yet" icon="tag">
      <p class="text-muted">
        Finding sources, jobs and campaigns by their tags comes next. For now, filter Sources by a tag, or keep your
        tags in order in Manage tags.
      </p>
      <div class="src-actions">
        <button fnButton variant="primary" (click)="manage.emit()">Manage tags</button>
        <a fnButton href="/sources">Go to sources</a>
      </div>
    </fn-empty-state>
  `,
  styles: `
    .tag-soon {
      display: block;
    }
    .src-actions {
      justify-content: center;
    }
  `,
})
export class FindByTag {
  /** The owner chose Manage tags. */
  readonly manage = output<void>();
}
