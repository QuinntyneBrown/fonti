import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { SettingsApi, SettingsDto, SettingsForm as SettingsValues, SettingsRefused } from '@fonti/api';
import {
  Alert,
  ButtonDirective,
  DescriptionList,
  EmptyState,
  FormField,
  Icon,
  PageHeader,
  SelectDirective,
  SettingsForm,
  Skeleton,
  TextFieldDirective,
  Toasts,
  clockTime,
} from '@fonti/components';
import { AgentSection } from './agent-section';

/** Each setting the screen changes: its key in the server's errors, its field's ID and its name in the error summary. */
const FIELDS = [
  { key: 'contact', id: 'settings-contact', name: 'Contact' },
  { key: 'delay', id: 'settings-delay', name: 'Time between requests to one site' },
  { key: 'max-requests-per-day', id: 'settings-requests', name: 'Requests a day for each campaign' },
  { key: 'model', id: 'settings-model', name: 'Model' },
  { key: 'max-tokens-per-day', id: 'settings-tokens', name: 'Tokens a day' },
] as const;

/**
 * The contact, request limits, language model and data folder. The server checks every value by
 * the rules of fonti config set, so this screen and the command never disagree (L2-061, L2-024, L2-046).
 */
@Component({
  selector: 'fn-settings-page',
  imports: [
    AgentSection,
    Alert,
    ButtonDirective,
    DescriptionList,
    EmptyState,
    FormField,
    Icon,
    PageHeader,
    SelectDirective,
    SettingsForm,
    Skeleton,
    TextFieldDirective,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './settings-page.html',
  styles: `
    fn-alert {
      display: block;
      margin-top: var(--space-6);
    }
    .settings-number {
      max-width: 12rem;
    }
  `,
})
export class SettingsPage {
  private readonly api = inject(SettingsApi);
  private readonly toasts = inject(Toasts);
  private readonly injector = inject(Injector);
  private readonly summary = viewChild('summary', { read: ElementRef });

  /** What config.json holds, or null while it loads. */
  protected readonly settings = signal<SettingsDto | null>(null);
  /** Why it couldn't be read, or undefined when it could. */
  protected readonly failed = signal<string | null | undefined>(undefined);
  protected readonly form = signal<SettingsValues>({ contact: '', delaySeconds: '', maxRequestsPerDay: '', model: '', maxTokensPerDay: '' });
  /** The rule each refused value broke, by setting key. */
  protected readonly errors = signal<Readonly<Record<string, string>>>({});
  protected readonly saving = signal(false);
  protected readonly saved = signal('');

  protected readonly fields = FIELDS;
  protected readonly refused = computed(() => FIELDS.filter((f) => this.errors()[f.key]));
  protected readonly summaryHeading = computed(() => {
    const n = this.refused().length;
    return n === 1 ? '1 thing to fix' : `${n} things to fix`;
  });
  protected readonly userAgent = computed(
    () => `An email or web address. Every request says ${this.settings()?.userAgent ?? 'Fonti'} (+${this.form().contact.trim() || 'your contact'}).`,
  );
  protected readonly subtitle = computed(() => {
    const s = this.settings();
    return s ? `Saved in ${s.file} on this computer` : '\u00a0';
  });
  protected readonly computer = computed(() => {
    const s = this.settings();
    if (!s) return [];
    return [
      { label: 'Data folder', value: `${s.dataFolder} · set FONTI_HOME to change it` },
      { label: 'Web interface', value: `${s.address} · this computer only` },
    ];
  });

  constructor() {
    void this.load();
  }

  protected error(key: string): string {
    return this.errors()[key] ?? '';
  }

  protected set(key: keyof SettingsValues, event: Event): void {
    const value = (event.target as HTMLInputElement | HTMLSelectElement).value;
    this.form.update((form) => ({ ...form, [key]: value }));
    this.saved.set('');
  }

  protected tryAgain(): void {
    this.failed.set(undefined);
    this.settings.set(null);
    void this.load();
  }

  protected async save(): Promise<void> {
    this.saving.set(true);
    this.saved.set('');
    try {
      this.show(await this.api.save(this.form()));
      this.errors.set({});
      // "a.m." and "p.m." already end the sentence.
      const at = clockTime(new Date().toISOString());
      this.saved.set(`Saved at ${at}${at.endsWith('.') ? '' : '.'} New requests use these settings.`);
    } catch (problem) {
      const refused = problem instanceof SettingsRefused ? problem : new SettingsRefused({});
      if (Object.keys(refused.errors).length) {
        this.errors.set(refused.errors);
        afterNextRender(() => this.summary()?.nativeElement.focus(), { injector: this.injector });
      } else {
        this.toasts.show(`Couldn’t save the settings. ${refused.reason ?? 'Fonti didn’t answer.'}`, 'danger');
      }
    } finally {
      this.saving.set(false);
    }
  }

  private show(settings: SettingsDto): void {
    this.settings.set(settings);
    this.form.set({
      contact: settings.contact ?? '',
      delaySeconds: String(settings.delaySeconds),
      maxRequestsPerDay: String(settings.maxRequestsPerDay),
      model: settings.model,
      maxTokensPerDay: String(settings.maxTokensPerDay),
    });
  }

  private async load(): Promise<void> {
    try {
      this.show(await this.api.get());
    } catch (problem) {
      this.failed.set(problem instanceof SettingsRefused ? problem.reason : null);
    }
  }
}
