import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ContractDetail } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuthSessionService } from '../../core/services/auth-session.service';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({
  selector: 'app-contract-detail',
  imports: [CurrencyPipe, DatePipe, RouterLink, StatusPillComponent],
  templateUrl: './contract-detail.component.html',
  styleUrl: './contract-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
// Show the contract and its related operational records from the detail endpoint.
export class ContractDetailComponent {
  readonly contract = signal<ContractDetail | null>(null);
  readonly error = signal('');
  private readonly id: string;

  constructor(route: ActivatedRoute, private readonly api: ApiService, readonly session: AuthSessionService) {
    this.id = route.snapshot.paramMap.get('id') ?? '';
    this.load();
  }

  load(): void {
    this.error.set('');
    this.api.contract(this.id).subscribe({
      next: (contract) => this.contract.set(contract),
      error: (error: Error) => this.error.set(error.message),
    });
  }
}

