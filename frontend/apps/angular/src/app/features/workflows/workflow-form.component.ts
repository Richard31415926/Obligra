import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable, finalize, firstValueFrom } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { AuthSessionService } from '../../core/services/auth-session.service';
import { RecordOption } from '../../core/models/api.models';

type Value = string | boolean | number;
type Field = { key: string; label: string; kind: string; required?: boolean; options?: string[]; lookup?: 'owners' | 'counterparties' | 'cycles' };
const field = (key: string, label: string, kind = 'text', required = true): Field => ({ key, label, kind, required });
const choice = (key: string, label: string, options: string[], required = true): Field => ({ ...field(key, label, 'select', required), options });
const lookup = (key: string, label: string, from: Field['lookup'], required = true): Field => ({ ...field(key, label, 'select', required), lookup: from });
const contractFields = [
  field('title', 'Title'), lookup('ownerUserId', 'Owner', 'owners'), field('effectiveDate', 'Effective date', 'date'),
  field('expirationDate', 'Expiration date', 'date'), choice('riskTier', 'Risk', ['Low', 'Medium', 'High', 'Critical']),
  field('governingRegion', 'Jurisdiction'), field('renewalTerms', 'Renewal terms', 'textarea'), field('noticePeriodDays', 'Notice days', 'number'),
  field('autoRenew', 'Auto-renew', 'checkbox', false), field('summary', 'Summary', 'textarea', false),
];
const forms: Record<string, { title: string; permission: string; fields: Field[] }> = {
  'new-contract': { title: 'Create draft contract', permission: 'contracts.write', fields: [
    field('contractNumber', 'Contract number'), lookup('counterpartyId', 'Counterparty', 'counterparties'),
    choice('contractType', 'Agreement type', ['MasterServiceAgreement','StatementOfWork','PurchaseAgreement','DataProcessingAgreement','PartnershipAgreement','LicensingAgreement','SupportAgreement']), ...contractFields] },
  'edit-contract': { title: 'Edit contract', permission: 'contracts.write', fields: [
    choice('status', 'Status', ['Draft','PendingApproval','Active','Suspended','Expired','Terminated','Archived']), ...contractFields] },
  'activate': { title: 'Activate contract', permission: 'contracts.activate', fields: [field('approvalNotes', 'Approval notes', 'textarea')] },
  'draft-obligation': { title: 'Add draft obligation', permission: 'obligations.assign', fields: [
    field('title', 'Title'), field('description', 'Commitment', 'textarea'), lookup('ownerUserId', 'Owner', 'owners'),
    choice('category', 'Category', ['Sla','Reporting','Payment','Notice','Certification','Insurance','ServiceLevel','Security','Governance','Regulatory']),
    field('dueDate', 'Due date', 'date'), choice('frequency', 'Recurrence', ['Monthly','Quarterly','Annual'], false),
    field('requiresEvidence', 'Evidence required', 'checkbox', false)] },
  'assign': { title: 'Assign obligation owner', permission: 'obligations.assign', fields: [lookup('assignedUserId', 'New owner', 'owners')] },
  'submit-evidence': { title: 'Submit evidence', permission: 'evidence.submit', fields: [
    lookup('obligationCycleId', 'Reporting cycle', 'cycles', false), field('evidenceUri', 'Evidence URI (HTTPS or S3)', 'url'),
    field('fileName', 'File name'), field('mimeType', 'MIME type'), field('notes', 'Evidence notes', 'textarea', false)] },
  'request-exception': { title: 'Request an exception', permission: 'exceptions.request', fields: [
    lookup('obligationCycleId', 'Affected cycle', 'cycles', false),
    choice('type', 'Exception type', ['Extension','TemporaryWaiver','PermanentWaiver']),
    field('requestedDueDate', 'Proposed due date', 'date', false), field('justification', 'Justification', 'textarea')] },
  'review-exception': { title: 'Decide exception request', permission: 'exceptions.review', fields: [
    choice('decision', 'Decision', ['Approved','Rejected']), field('approvedDueDate', 'Approved due date (extensions)', 'date', false),
    field('expiresAt', 'Waiver expiry (UTC)', 'date', false), field('decisionNotes', 'Rationale', 'textarea')] },
  'edit-renewal': { title: 'Update renewal', permission: 'renewals.write', fields: [
    choice('negotiationStatus', 'Negotiation status', ['NotStarted','Planned','InNegotiation','Renewed','Terminated','Escalated']),
    field('riskNotes', 'Risk notes', 'textarea', false), field('nextAction', 'Next action', 'textarea', false)] },
  'renewal-review': { title: 'Record renewal review', permission: 'renewals.write', fields: [field('outcome', 'Outcome'), field('notes', 'Review notes', 'textarea')] },
};

@Component({
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-heading"><div><div class="eyebrow">Obligra workflow</div><h1 class="page-title">{{ spec?.title ?? 'Unknown action' }}</h1>
      @if (recordName()) { <p class="page-copy">{{ recordName() }}</p> }</div>
      <a class="button secondary" [routerLink]="back">Back to record</a></div>
    @if (error()) { <p class="alert" role="alert">{{ error() }}</p> }
    @if (saved()) { <p class="success-message" role="status">Saved successfully. <a [routerLink]="back">View the updated record</a></p> }
    @if (spec && allowed && ready() && !saved()) {
      <form class="panel workflow-form" #editor="ngForm" (ngSubmit)="submit(editor)">
        @if (action === 'submit-evidence') { <p class="page-copy">Register a reference to evidence you already store. Obligra does not fetch or upload the file here.</p> }
        @for (item of spec.fields; track item.key) {
          <div class="field">
            <label [for]="item.key">{{ item.label }}{{ item.required ? ' *' : '' }}</label>
            @if (item.kind === 'select') {
              <select class="select" [id]="item.key" [name]="item.key" [(ngModel)]="values[item.key]" [required]="required(item)">
                <option value="">{{ required(item) ? 'Select an option' : 'Not specified' }}</option>
                @for (opt of options(item); track opt.id) { <option [value]="opt.id">{{ opt.name }}</option> }
              </select>
            } @else if (item.kind === 'textarea') {
              <textarea class="textarea" [id]="item.key" [name]="item.key" [required]="item.required ?? false" [(ngModel)]="values[item.key]" maxlength="4000"></textarea>
            } @else if (item.kind === 'checkbox') {
              <input type="checkbox" [id]="item.key" [name]="item.key" [(ngModel)]="values[item.key]">
            } @else {
              <input class="input" [id]="item.key" [name]="item.key" [type]="item.kind" [required]="item.required ?? false" [(ngModel)]="values[item.key]" maxlength="254">
            }
          </div>
        }
        <button class="button" type="submit" [disabled]="busy() || editor.invalid">{{ busy() ? 'Saving…' : spec.title }}</button>
      </form>
    }
  `,
  styles: [`.workflow-form { display:grid; gap:1rem; max-width:44rem; padding:1.25rem; } .workflow-form .button { justify-self:start; }`],
})
export class WorkflowFormComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(ApiService);
  private readonly session = inject(AuthSessionService);
  readonly action = this.route.snapshot.paramMap.get('action') ?? '';
  readonly id = this.route.snapshot.queryParamMap.get('id') ?? '';
  readonly spec = forms[this.action];
  readonly allowed = !!this.spec && this.session.hasPermission(this.spec.permission);
  readonly ready = signal(false);
  readonly busy = signal(false);
  readonly saved = signal(false);
  readonly error = signal('');
  readonly recordName = signal('');
  private readonly recurring = signal(false);
  values: Record<string, Value> = {};
  records: Record<'owners' | 'counterparties' | 'cycles', RecordOption[]> = { owners: [], counterparties: [], cycles: [] };
  back: string | string[] = '/contracts';

  constructor() {
    if (this.action.includes('renewal')) this.back = '/renewals';
    else if (this.action === 'review-exception') this.back = '/exceptions';
    else if (['assign','submit-evidence','request-exception'].includes(this.action)) this.back = ['/obligations', this.id];
    else if (this.id) this.back = ['/contracts', this.id];

    if (!this.allowed || (!this.id && this.action !== 'new-contract')) { this.error.set('This action is not available for this account or record.'); return; }
    this.values = Object.fromEntries(this.spec.fields.map(f => [f.key, f.kind === 'checkbox' ? false : '']));
    if (this.action === 'new-contract') Object.assign(this.values, { noticePeriodDays: 60, riskTier: 'Medium' });
    if (this.action === 'submit-evidence') this.values['mimeType'] = 'application/pdf';
    void this.load();
  }

  private async load(): Promise<void> {
    try {
      if (this.spec.fields.some(f => f.lookup === 'owners' || f.lookup === 'counterparties')) {
        const { owners, counterparties } = await firstValueFrom(this.api.catalog());
        Object.assign(this.records, { owners, counterparties });
      }
      if (this.action === 'edit-contract') {
        const contract = await firstValueFrom(this.api.contract(this.id));
        this.recordName.set(contract.title);
        for (const item of this.spec.fields) {
          const value = contract[item.key as keyof typeof contract];
          if (typeof value === 'string' || typeof value === 'number' || typeof value === 'boolean') this.values[item.key] = value;
        }
      }
      if (this.spec.fields.some(f => f.lookup === 'cycles')) {
        const obligation = await firstValueFrom(this.api.obligation(this.id));
        this.recordName.set(obligation.title);
        this.recurring.set(obligation.isRecurring);
        this.records.cycles = obligation.cycles.map(c => ({ id: c.id, name: c.label }));
        if (this.action === 'submit-evidence' && obligation.isRecurring) {
          if (!this.records.cycles.length) throw new Error('Generate a reporting cycle before submitting evidence.');
        }
      }
      if (this.action === 'edit-renewal') {
        const query = await firstValueFrom(this.api.renewals({ pageSize: 100 }));
        const renewal = query.items.find(item => item.id === this.id);
        if (renewal) Object.assign(this.values, { negotiationStatus: renewal.negotiationStatus, riskNotes: renewal.riskNotes ?? '' });
      }
      this.ready.set(true);
    } catch (error) { this.error.set((error as Error).message); }
  }

  options(item: Field): RecordOption[] {
    return item.lookup ? this.records[item.lookup] : (item.options ?? []).map(value => ({ id: value, name: value }));
  }

  required(item: Field): boolean {
    return !!item.required || (item.key === 'obligationCycleId' && this.action === 'submit-evidence' && this.recurring());
  }

  submit(editor: NgForm): void {
    if (editor.invalid || this.busy() || !this.allowed) return;
    const payload = Object.fromEntries(Object.entries(this.values).filter(([,value]) => value !== ''));
    this.error.set('');
    let request: Observable<unknown>;
    switch (this.action) {
      case 'new-contract':
        request = this.api.createContract({ ...payload, noticePeriodDays: Number(payload['noticePeriodDays']) }); break;
      case 'edit-contract':
        request = this.api.updateContract(this.id, { ...payload, noticePeriodDays: Number(payload['noticePeriodDays']) }); break;
      case 'activate': request = this.api.activateContract(this.id, String(payload['approvalNotes'])); break;
      case 'draft-obligation': request = this.api.addDraftObligation(this.id, payload); break;
      case 'assign': request = this.api.assignObligation(this.id, String(payload['assignedUserId'])); break;
      case 'submit-evidence': request = this.api.submitEvidence({ ...payload, obligationId: this.id }); break;
      case 'request-exception': request = this.api.requestException({ ...payload, obligationId: this.id }); break;
      case 'review-exception':
        if (payload['expiresAt']) payload['expiresAt'] += 'T00:00:00Z';
        request = this.api.reviewException(this.id, payload); break;
      case 'edit-renewal': request = this.api.updateRenewal(this.id, payload); break;
      case 'renewal-review': request = this.api.addRenewalReview(this.id, payload); break;
      default: return;
    }
    this.busy.set(true);
    request.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: (value) => {
        if (this.action === 'new-contract') this.back = ['/contracts', (value as { id: string }).id];
        this.saved.set(true);
      },
      error: (error: Error) => this.error.set(error.message),
    });
  }
}
