import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { ObligationListItem, PagedResponse } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({
  selector: 'app-obligations-list',
  imports: [DatePipe, ReactiveFormsModule, StatusPillComponent],
  templateUrl: './obligations-list.component.html',
  styleUrl: './obligations-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
// Keep filters local but load matching rows and pagination metadata from the API.
export class ObligationsListComponent {
  private readonly destroyRef = inject(DestroyRef);
  readonly search = new FormControl('', { nonNullable: true });
  readonly result = signal<PagedResponse<ObligationListItem> | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly page = signal(1);
  readonly status = signal('');
  readonly sortBy = signal('dueDate');

  constructor(private readonly api: ApiService, private readonly router: Router) {
    this.search.valueChanges.pipe(debounceTime(350), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => { this.page.set(1); this.load(); });
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set('');
    this.api.obligations({ page: this.page(), pageSize: 15, search: this.search.value, status: this.status(), sortBy: this.sortBy(), sortDirection: 'asc' })
      .subscribe({
        next: (result) => { this.result.set(result); this.loading.set(false); },
        error: (error: Error) => { this.error.set(error.message); this.loading.set(false); },
      });
  }

  applyFilters(status: string, sortBy: string): void {
    this.status.set(status); this.sortBy.set(sortBy); this.page.set(1); this.load();
  }

  movePage(direction: number): void {
    const next = this.page() + direction;
    if (next < 1 || next > (this.result()?.totalPages ?? 1)) return;
    this.page.set(next); this.load();
  }

  open(id: string): void { void this.router.navigate(['/obligations', id]); }
}

