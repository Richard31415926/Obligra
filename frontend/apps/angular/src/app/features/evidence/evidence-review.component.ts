import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { EvidenceSubmission } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({
  selector: 'app-evidence-review',
  imports: [DatePipe, ReactiveFormsModule, RouterLink, StatusPillComponent],
  templateUrl: './evidence-review.component.html',
  styleUrl: './evidence-review.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EvidenceReviewComponent {
  readonly queue = signal<EvidenceSubmission[]>([]);
  readonly selectedId = signal('');
  // Derive the current submission from the queue instead of keeping a separate copy.
  readonly selected = computed(() => this.queue().find((item) => item.id === this.selectedId()) ?? null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly form = new FormGroup({
    decision: new FormControl<'Approved' | 'Rejected'>('Approved', { nonNullable: true }),
    notes: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(5)] }),
    rejectionReason: new FormControl('', { nonNullable: true }),
  });

  constructor(private readonly api: ApiService) { this.load(); }

  load(): void {
    this.loading.set(true); this.error.set('');
    this.api.evidenceQueue().subscribe({
      next: (items) => { this.queue.set(items); if (!items.some((item) => item.id === this.selectedId())) this.selectedId.set(items[0]?.id ?? ''); this.loading.set(false); },
      error: (error: Error) => { this.error.set(error.message); this.loading.set(false); },
    });
  }

  // Submit the decision and rationale to the API, where evidence rules are enforced.
  review(): void {
    // Resolve the selection at submission time because a queue refresh may have removed it.
    const selected = this.selected();
    if (!selected || this.form.invalid) { this.form.markAllAsTouched(); return; }
    const value = this.form.getRawValue();
    if (value.decision === 'Rejected' && !value.rejectionReason.trim()) { this.error.set('A rejection reason is required.'); return; }
    this.saving.set(true); this.error.set(''); this.message.set('');
    // Wait for the server decision before treating the submission as reviewed.
    this.api.reviewEvidence(selected.id, value.decision, value.notes, value.rejectionReason || undefined)
      .pipe(finalize(() => this.saving.set(false))).subscribe({
        next: () => { this.message.set(`${value.decision} decision persisted for ${selected.fileName}.`); this.form.reset({ decision: 'Approved', notes: '', rejectionReason: '' }); this.load(); },
        error: (error: Error) => this.error.set(error.message),
      });
  }
}

