import { HttpClient } from '@angular/common/http';
import { Injectable, effect, inject, signal, untracked } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from './api-base-url';
import { LiveUpdates } from './live-updates';

/** GET /api/agent/status: the Claude Code agent and its queue (L2-090, L2-097). */
export interface AgentSettingsDto {
  agentQueue: 'here' | 'tutti';
  tuttiAddress: string;
  tuttiFallback: 'wait' | 'here';
}

export interface AgentStatusDto extends Partial<AgentSettingsDto> {
  tuttiStatus?: 'Online' | 'Offline' | 'Refusing Fonti' | null;
  remoteJob?: AgentJobDto | null;
  /** True while its last heartbeat is less than 35 seconds old. */
  online: boolean;
  /** When it last said it was there, or null if it never has. */
  lastSeen: string | null;
  claudeFound: boolean;
  claudePath: string | null;
  claudeVersion: string | null;
  /** The ID of the job it is running, such as agent_0012. */
  currentJob: string | null;
  queued: number;
  running: number;
}

export type AgentJobKind = 'search' | 'ask';
export type AgentJobStatus = 'queued' | 'running' | 'succeeded' | 'failed';

/** An agent job as the owner sees it: never its data, which can hold text from the web. */
export interface AgentJobDto {
  destination?: 'Here' | 'Tutti';
  executor?: 'Here' | 'Tutti' | null;
  fellBack?: boolean;
  id: string;
  kind: AgentJobKind;
  status: AgentJobStatus;
  attempts: number;
  queuedAt: string;
  startedAt: string | null;
  endedAt: string | null;
  /** The start of its answer or the reason it failed. */
  summary: string | null;
}

export interface AgentJobPageDto {
  total: number;
  page: number;
  pages: number;
  rows: AgentJobDto[];
}

/** The agent's status and jobs, for Settings and the live job banner (L2-097). */
@Injectable({ providedIn: 'root' })
export class AgentApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE_URL);

  status(): Promise<AgentStatusDto> {
    return firstValueFrom(this.http.get<AgentStatusDto>(`${this.base}/agent/status`));
  }

  saveSettings(settings: AgentSettingsDto): Promise<AgentStatusDto> {
    return firstValueFrom(this.http.post<AgentStatusDto>(`${this.base}/agent/settings`, settings));
  }

  jobs(page = 1): Promise<AgentJobPageDto> {
    return firstValueFrom(
      this.http.get<AgentJobPageDto>(`${this.base}/agent/jobs`, { params: { page } }),
    );
  }
}

/** How often the agent's status is read again, to see it go offline. Its heartbeat comes every 10 seconds. */
export const AGENT_STATUS_EVERY_MS = 15_000;

/**
 * What the agent is doing, for the live job banner (L2-097): its status, read again when the hub says
 * a job changed and every 15 seconds, and the last job that failed while this browser watched.
 */
@Injectable({ providedIn: 'root' })
export class AgentActivity {
  private readonly api = inject(AgentApi);
  private readonly live = inject(LiveUpdates);
  private timer?: ReturnType<typeof setInterval>;
  private watchers = 0;
  private seen = -1;

  /** Null until it is first read, or while Fonti doesn't answer. */
  readonly status = signal<AgentStatusDto | null>(null);
  readonly latest = signal<AgentJobDto | null>(null);
  private clearSuccess?: ReturnType<typeof setTimeout>;
  private request = 0;
  /** The last job that failed, until it is dismissed. */
  readonly failed = signal<AgentJobDto | null>(null);

  constructor() {
    effect(() => {
      const changes = this.live.agentJobs();
      const job = untracked(() => this.live.agentJob());
      if (changes === this.seen) return;
      this.seen = changes;
      clearTimeout(this.clearSuccess);
      this.latest.set(job);
      if (job?.status === 'succeeded') {
        this.clearSuccess = setTimeout(() => this.latest.set(null), 5000);
      }
      if (job?.status === 'failed') this.failed.set(job);
      if (this.watchers > 0) void this.read();
    });
  }

  /** Starts watching for a screen; call the returned function when it goes. */
  watch(): () => void {
    this.watchers++;
    if (this.watchers === 1) {
      void this.read();
      this.timer = setInterval(() => void this.read(), AGENT_STATUS_EVERY_MS);
    }

    return () => {
      this.watchers--;
      if (this.watchers === 0) clearInterval(this.timer);
    };
  }

  dismissFailure(): void {
    if (this.failed()) this.failed.set(null);
    else this.latest.set(null);
  }

  async save(settings: AgentSettingsDto): Promise<AgentStatusDto> {
    const saved = await this.api.saveSettings(settings);
    this.request++;
    this.status.set(saved);
    return saved;
  }

  private async read(): Promise<void> {
    const request = ++this.request;
    try {
      const status = await this.api.status();
      if (this.request === request) this.status.set(status);
    } catch {
      // The connection banner says when Fonti doesn't answer.
    }
  }
}
