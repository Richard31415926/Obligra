import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { ManagementDashboard } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { MetricCardComponent } from '../../shared/metric-card.component';

@Component({
  selector: 'app-risk-dashboard',
  imports: [CurrencyPipe, DecimalPipe, MetricCardComponent],
  templateUrl: './risk-dashboard.component.html',
  styleUrl: './risk-dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RiskDashboardComponent {
  readonly data = signal<ManagementDashboard | null>(null);
  readonly error = signal('');
  // Normalize chart widths against a nonzero maximum, even for an empty dashboard.
  readonly maxCategory = computed(() => Math.max(1, ...(this.data()?.obligationsByCategory.map((item) => item.count) ?? [1])));
  readonly maxOwner = computed(() => Math.max(1, ...(this.data()?.obligationsByOwner.map((item) => item.openCount) ?? [1])));
  readonly exposureTotal = computed(() => this.data()?.counterpartyExposure.reduce((sum, item) => sum + item.serviceCreditExposure, 0) ?? 0);

  constructor(private readonly api: ApiService) {
    this.load();
  }

  load(): void {
    this.error.set('');
    this.api.managementDashboard().subscribe({
      next: (data) => this.data.set(data),
      error: (error: Error) => this.error.set(error.message),
    });
  }

  percent(value: number, max: number): number {
    return Math.max(4, Math.round((value / max) * 100));
  }
}

