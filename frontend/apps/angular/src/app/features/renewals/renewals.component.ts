import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PagedResponse, RenewalListItem } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuthSessionService } from '../../core/services/auth-session.service';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({ selector: 'app-renewals', imports: [DatePipe, StatusPillComponent, RouterLink], templateUrl: './renewals.component.html', styleUrl: './renewals.component.scss', changeDetection: ChangeDetectionStrategy.OnPush })
// Surface the notice deadline and negotiation state returned by the API.
export class RenewalsComponent {
  readonly result = signal<PagedResponse<RenewalListItem> | null>(null);
  readonly status = signal(''); readonly error = signal(''); readonly loading = signal(true);
  readonly selected = signal('');
  readonly reviews = signal<{ id: string; outcome: string; notes: string; reviewerName: string }[]>([]);
  constructor(private readonly api: ApiService, readonly session: AuthSessionService) { this.load(); }
  load(): void { this.loading.set(true); this.api.renewals({ page: 1, pageSize: 100, status: this.status() }).subscribe({ next: (result) => { this.result.set(result); this.loading.set(false); }, error: (error: Error) => { this.error.set(error.message); this.loading.set(false); } }); }
  filter(status: string): void { this.status.set(status); this.load(); }
  history(id: string): void {
    this.selected.set(id); this.reviews.set([]);
    this.api.renewalReviews(id).subscribe({
      next: items => { if (this.selected() === id) this.reviews.set(items); },
      error: (e: Error) => this.error.set(e.message),
    });
  }
}

