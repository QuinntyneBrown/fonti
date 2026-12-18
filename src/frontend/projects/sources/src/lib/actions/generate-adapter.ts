import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import { ActionRefused, GenerationDto, GenerationStep as Step, SourceDetailsDto, SourcesApi } from '@fonti/api';
import { Alert, ButtonDirective, Dialog, GenerationStep, GenerationSteps } from '@fonti/components';

/** How often the dialog asks how generation is going, in milliseconds. */
export const GENERATION_POLL_MS = 1000;

const STEPS = [
  'Record a fixture from one live request',
  'Write the adapter',
  'Write its test from the fixture',
  'Check what the adapter may do',
  'Run the test',
] as const;

/** Where each reported step is in STEPS. Writing the adapter also writes its test. */
const AT: Record<Step, number> = { record: 0, write: 1, check: 3, test: 4 };

/** Has the agent write an adapter, and shows each step as it starts (L2-013). */
@Component({
  selector: 'fn-generate-adapter',
  imports: [Alert, ButtonDirective, Dialog, GenerationSteps],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './generate-adapter.html',
})
export class GenerateAdapter {
  private readonly api = inject(SourcesApi);

  readonly source = input.required<SourceDetailsDto>();
  readonly open = model(false);
  /** Generation ended, so the source may have a new adapter. */
  readonly finished = output<void>();

  protected readonly generation = signal<GenerationDto | null>(null);
  protected readonly starting = signal(false);
  /** Why it couldn't start: what Fonti said, or null if it didn't answer. */
  protected readonly refused = signal<string | null | undefined>(undefined);
  private timer?: ReturnType<typeof setTimeout>;

  protected readonly running = computed(() => this.starting() || !!this.generation()?.running);
  protected readonly endedState = computed(() => {
    const g = this.generation();
    return !g || g.running ? null : g.registered ? 'registered' : 'failed';
  });
  protected readonly host = computed(() => new URL(this.source().line.url).host);

  protected readonly heading = computed(() => {
    const name = this.source().line.name;
    if (this.endedState() === 'registered') return 'Adapter registered';
    if (this.endedState() === 'failed') return 'Adapter not registered';
    return this.running() ? `Generate an adapter for ${name}` : `Generate an adapter for ${name}?`;
  });

  protected readonly steps = computed<GenerationStep[]>(() => {
    const g = this.generation();
    const at = g?.step ? AT[g.step] : -1;
    return STEPS.map((label, i) => ({
      label,
      state: !g
        ? 'wait'
        : g.registered
          ? 'done'
          : i < at
            ? 'done'
            : i === at
              ? g.running
                ? 'now'
                : 'failed'
              : 'wait',
    }));
  });

  /** Why it wasn't registered, as the alert says it. */
  protected readonly failure = computed(() => {
    const g = this.generation();
    if (!g || g.running || g.registered) return null;
    if (g.error) return { heading: 'Couldn’t generate an adapter.', problems: [g.error] };
    return {
      heading:
        g.step === 'check'
          ? 'The adapter didn’t pass the safety check, so it wasn’t registered.'
          : g.step === 'test'
            ? 'The test failed, so the adapter wasn’t registered.'
            : 'The agent wrote no adapter that works, so none was registered.',
      problems: g.problems.slice(0, 3),
    };
  });

  constructor() {
    effect(() => {
      if (this.open()) untracked(() => void this.resume());
      else clearTimeout(this.timer);
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  protected async generate(): Promise<void> {
    this.starting.set(true);
    this.refused.set(undefined);
    try {
      this.show(await this.api.generate(this.source().line.id));
    } catch (problem) {
      this.refused.set(problem instanceof ActionRefused ? problem.reason : null);
    } finally {
      this.starting.set(false);
    }
  }

  /** A generation that is already running carries on in the dialog. */
  private async resume(): Promise<void> {
    this.generation.set(null);
    this.refused.set(undefined);
    try {
      const running = await this.api.generation(this.source().line.id);
      if (running?.running) this.show(running);
    } catch {
      // The dialog offers to generate one, which says if Fonti doesn't answer.
    }
  }

  private show(generation: GenerationDto): void {
    const was = this.generation()?.running;
    this.generation.set(generation);
    clearTimeout(this.timer);
    if (generation.running) this.timer = setTimeout(() => void this.poll(), GENERATION_POLL_MS);
    else if (was !== false) this.finished.emit();
  }

  private async poll(): Promise<void> {
    if (!this.open()) return;
    try {
      const generation = await this.api.generation(this.source().line.id);
      if (generation) {
        this.show(generation);
        return;
      }
    } catch {
      // Asks again on the next tick.
    }
    this.timer = setTimeout(() => void this.poll(), GENERATION_POLL_MS);
  }
}
