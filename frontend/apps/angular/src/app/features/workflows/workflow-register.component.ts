import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { AuthSessionService } from '../../core/services/auth-session.service';
import { AuditItem, EvidenceSubmission, ExceptionRequestItem } from '../../core/models/api.models';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({
  imports: [DatePipe, RouterLink, StatusPillComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-heading"><div><div class="eyebrow">Operations register</div><h1 class="page-title">{{ title }}</h1></div>
      @if (mode === 'evidence-register') { <div><a class="button secondary" routerLink="/obligations">Choose an obligation</a>
        @if (session.hasPermission('evidence.review')) { <a class="button" routerLink="/evidence">Open review queue</a> }</div> }
    </div>
    @if (error()) { <p class="alert" role="alert">{{ error() }}</p> }
    @if (busy()) { <p class="empty">Loading records…</p> }
    <section class="panel table-scroll">
      @if (mode === 'evidence-register') {
        <table class="data-table"><thead><tr><th>Evidence</th><th>Obligation</th><th>Submitted</th><th>Review</th><th>History</th></tr></thead><tbody>
        @for (row of evidence(); track row.id) { <tr>
          <td><strong>{{ row.fileName }}</strong><div>{{ row.evidenceUri }}</div></td>
          <td><a [routerLink]="['/obligations', row.obligationId]">{{ row.obligationTitle }}</a></td>
          <td>{{ row.submittedBy }} · {{ row.submittedAt | date:'mediumDate' }}</td>
          <td><app-status-pill [value]="row.reviewStatus" /></td>
          <td><button class="button secondary" type="button" (click)="history(row)">Review history</button></td>
        </tr> } @empty { <tr><td colspan="5">No evidence records on this page.</td></tr> }
        </tbody></table>
      } @else if (mode === 'exceptions') {
        <table class="data-table"><thead><tr><th>Request</th><th>Rationale</th><th>Due date</th><th>Status</th><th>Decision</th></tr></thead><tbody>
        @for (row of exceptions(); track row.id) { <tr>
          <td><a [routerLink]="['/obligations', row.obligationId]">{{ row.obligationTitle }}</a><div>{{ row.type }} · {{ row.requestedBy }}</div></td>
          <td>{{ row.justification }}</td><td>{{ row.originalDueDate }} → {{ row.newDueDate || row.requestedDueDate || '—' }}</td>
          <td><app-status-pill [value]="row.status" /></td>
          <td>@if (row.status === 'Pending' && session.hasPermission('exceptions.review')) {
            <a [routerLink]="['/workflows', 'review-exception']" [queryParams]="{id: row.id}">Review</a>
          } @else { {{ row.decisionNotes || '—' }} }</td>
        </tr> } @empty { <tr><td colspan="5">No exception requests on this page.</td></tr> }
        </tbody></table>
      } @else {
        <table class="data-table"><thead><tr><th>Recorded</th><th>Actor</th><th>Action</th><th>Resource</th><th>Correlation</th></tr></thead><tbody>
        @for (row of events(); track row.id) {
          <tr><td>{{ row.occurredAt | date:'medium' }}</td><td>{{ row.actorName || 'System' }}</td><td>{{ row.actionType }}</td>
          <td>{{ row.targetResourceType }}<div>{{ row.targetResourceId }}</div></td><td>{{ row.correlationId }}</td></tr>
        } @empty { <tr><td colspan="5">No audit events on this page.</td></tr> }
        </tbody></table>
      }
    </section>
    <p class="pagination"><button class="button secondary" type="button" [disabled]="page() <= 1 || busy()" (click)="load(page()-1)">Previous</button>
      Page {{ page() }} of {{ pages() }} <button class="button secondary" type="button" [disabled]="page() >= pages() || busy()" (click)="load(page()+1)">Next</button></p>
    @if (selection()) {
      <section class="panel history"><h2>{{ selection() }}</h2>
      @for (item of reviews(); track item.id) { <p><strong>{{ item.decision }} · {{ item.reviewerName }}</strong><br>{{ item.notes || item.rejectionReason || 'No rationale recorded.' }}</p> }
      @empty { <p>No decisions on record.</p> }
      </section>
    }
  `,
  styles: [`.pagination, .page-heading a { margin: .75rem .25rem; } .history { padding:1rem; } td div { overflow-wrap:anywhere; }`],
})
export class WorkflowRegisterComponent {
  readonly session = inject(AuthSessionService);
  private readonly api = inject(ApiService);
  readonly mode = inject(ActivatedRoute).snapshot.routeConfig?.path;
  readonly title = this.mode === 'exceptions' ? 'Exceptions & Waivers' : this.mode === 'audit' ? 'Audit Trail' : 'Evidence Register';
  readonly evidence = signal<EvidenceSubmission[]>([]);
  readonly exceptions = signal<ExceptionRequestItem[]>([]);
  readonly events = signal<AuditItem[]>([]);
  readonly page = signal(1);
  readonly pages = signal(1);
  readonly error = signal('');
  readonly busy = signal(false);
  readonly selection = signal('');
  private selectedEvidenceId = '';
  readonly reviews = signal<{ id: string; reviewerName: string; decision: string; notes: string; rejectionReason?: string }[]>([]);

  constructor() { this.load(1); }

  load(page: number): void {
    this.busy.set(true); this.error.set('');
    const complete = (result: { page: number; totalPages: number }) => {
      this.page.set(result.page); this.pages.set(Math.max(result.totalPages, 1)); this.busy.set(false);
    };
    const error = (e: Error) => { this.error.set(e.message); this.busy.set(false); };
    if (this.mode === 'audit') this.api.audit(page).subscribe({ next: r => { this.events.set(r.items); complete(r); }, error });
    else if (this.mode === 'exceptions') this.api.exceptions(page).subscribe({ next: r => { this.exceptions.set(r.items); complete(r); }, error });
    else this.api.evidenceRegister(page).subscribe({ next: r => { this.evidence.set(r.items); complete(r); }, error });
  }

  history(row: EvidenceSubmission): void {
    this.selectedEvidenceId = row.id; this.selection.set(row.fileName); this.reviews.set([]);
    this.api.evidenceHistory(row.id).subscribe({
      next: items => { if (this.selectedEvidenceId === row.id) this.reviews.set(items); },
      error: (e: Error) => this.error.set(e.message),
    });
  }
}
