import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { OperationsWorkspace } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { MetricCardComponent } from '../../shared/metric-card.component';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({
  selector: 'app-operations-dashboard',
  imports: [DatePipe, RouterLink, MetricCardComponent, StatusPillComponent],
  templateUrl: './operations-dashboard.component.html',
  styleUrl: './operations-dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
// Present operational work queues separately from the management portfolio view.
export class OperationsDashboardComponent {
  readonly data = signal<OperationsWorkspace | null>(null);
  readonly error = signal('');

  constructor(private readonly api: ApiService) {
    this.load();
  }

  load(): void {
    this.error.set('');
    this.api.operationsDashboard().subscribe({
      next: (data) => this.data.set(data),
      error: (error: Error) => this.error.set(error.message),
    });
  }
}

