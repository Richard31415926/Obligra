import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ContractListItem, PagedResponse } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuthSessionService } from '../../core/services/auth-session.service';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({
  selector: 'app-contracts-list',
  imports: [DatePipe, ReactiveFormsModule, StatusPillComponent, RouterLink],
  templateUrl: './contracts-list.component.html',
  styleUrl: './contracts-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ContractsListComponent {
  private readonly destroyRef = inject(DestroyRef);
  readonly search = new FormControl('', { nonNullable: true });
  readonly result = signal<PagedResponse<ContractListItem> | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly page = signal(1);
  readonly status = signal('');
  readonly riskTier = signal('');
  readonly sortBy = signal('updatedAt');

  constructor(
    private readonly api: ApiService,
    private readonly router: Router,
    readonly session: AuthSessionService,
  ) {
    // Debounce typing, ignore repeated values, and return to page one when search changes.
    this.search.valueChanges
      .pipe(debounceTime(350), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => { this.page.set(1); this.load(); });
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set('');
    // Send page, filters and sort together so the server orders the full result set before slicing it.
    this.api.contracts({
      page: this.page(),
      pageSize: 15,
      search: this.search.value,
      status: this.status(),
      riskTier: this.riskTier(),
      sortBy: this.sortBy(),
      sortDirection: this.sortBy() === 'title' ? 'asc' : 'desc',
    }).subscribe({
      next: (result) => { this.result.set(result); this.loading.set(false); },
      error: (error: Error) => { this.error.set(error.message); this.loading.set(false); },
    });
  }

  applyFilters(status: string, riskTier: string, sortBy: string): void {
    this.status.set(status);
    this.riskTier.set(riskTier);
    this.sortBy.set(sortBy);
    this.page.set(1);
    this.load();
  }

  movePage(direction: number): void {
    // Use server pagination metadata to avoid requesting pages outside the response range.
    const next = this.page() + direction;
    if (next < 1 || next > (this.result()?.totalPages ?? 1)) return;
    this.page.set(next);
    this.load();
  }

  open(id: string): void {
    void this.router.navigate(['/contracts', id]);
  }

  exportCsv(): void {
    this.api.exportContracts({ search: this.search.value, status: this.status(), riskTier: this.riskTier(), sortBy: this.sortBy() }).subscribe({
      next: blob => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url; link.download = 'obligra-contracts.csv'; link.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
      },
      error: (e: Error) => this.error.set(e.message),
    });
  }
}

