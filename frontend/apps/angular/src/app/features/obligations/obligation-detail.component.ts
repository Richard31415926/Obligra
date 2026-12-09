import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { ObligationDetail } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuthSessionService } from '../../core/services/auth-session.service';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({
  selector: 'app-obligation-detail',
  imports: [DatePipe, ReactiveFormsModule, RouterLink, StatusPillComponent],
  templateUrl: './obligation-detail.component.html',
  styleUrl: './obligation-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ObligationDetailComponent {
  readonly obligation = signal<ObligationDetail | null>(null);
  readonly error = signal('');
  readonly saving = signal(false);
  readonly message = signal('');
  readonly statusForm = new FormGroup({
    cycleId: new FormControl('', { nonNullable: true }),
    status: new FormControl('InProgress', { nonNullable: true, validators: [Validators.required] }),
    notes: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(5)] }),
  });
  readonly comment = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(2)] });
  private readonly id: string;

  constructor(route: ActivatedRoute, private readonly api: ApiService, readonly session: AuthSessionService) {
    this.id = route.snapshot.paramMap.get('id') ?? '';
    this.load();
  }

  load(): void {
    this.api.obligation(this.id).subscribe({
      next: (obligation) => { this.obligation.set(obligation); this.statusForm.controls.status.setValue(obligation.status); },
      error: (error: Error) => this.error.set(error.message),
    });
  }

  // Send the intended transition to the API and reload the server's resulting state.
  updateStatus(): void {
    if (this.statusForm.invalid) { this.statusForm.markAllAsTouched(); return; }
    this.saving.set(true); this.error.set(''); this.message.set('');
    const value = this.statusForm.getRawValue();
    // Reset the saving state in finalize on either success or failure; reload the record after a successful update.
    this.api.updateObligationStatus(this.id, value.status, value.notes, value.cycleId || undefined).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => { this.message.set('Status transition recorded in the audit timeline.'); this.statusForm.controls.notes.reset(); this.load(); },
      error: (error: Error) => this.error.set(error.message),
    });
  }

  addComment(): void {
    if (this.comment.invalid) return;
    this.saving.set(true);
    this.api.addObligationComment(this.id, this.comment.value).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => { this.comment.reset(); this.load(); },
      error: (error: Error) => this.error.set(error.message),
    });
  }
}

