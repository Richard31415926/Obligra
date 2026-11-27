import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ContractListItem, PagedResponse } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({
  selector: 'app-contracts-list',
  imports: [DatePipe, ReactiveFormsModule, StatusPillComponent],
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
  ) {
    this.search.valueChanges
      .pipe(debounceTime(350), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => { this.page.set(1); this.load(); });
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set('');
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
    const next = this.page() + direction;
    if (next < 1 || next > (this.result()?.totalPages ?? 1)) return;
    this.page.set(next);
    this.load();
  }

  open(id: string): void {
    void this.router.navigate(['/contracts', id]);
  }
}

