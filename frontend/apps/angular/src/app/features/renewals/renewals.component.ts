import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { PagedResponse, RenewalListItem } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({ selector: 'app-renewals', imports: [DatePipe, StatusPillComponent], templateUrl: './renewals.component.html', styleUrl: './renewals.component.scss', changeDetection: ChangeDetectionStrategy.OnPush })
export class RenewalsComponent {
  readonly result = signal<PagedResponse<RenewalListItem> | null>(null);
  readonly status = signal(''); readonly error = signal(''); readonly loading = signal(true);
  constructor(private readonly api: ApiService) { this.load(); }
  load(): void { this.loading.set(true); this.api.renewals({ page: 1, pageSize: 100, status: this.status() }).subscribe({ next: (result) => { this.result.set(result); this.loading.set(false); }, error: (error: Error) => { this.error.set(error.message); this.loading.set(false); } }); }
  filter(status: string): void { this.status.set(status); this.load(); }
}

