import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { catchError, Observable, throwError } from 'rxjs';
import {
  AuthResponse,
  ContractDetail,
  ContractListItem,
  EvidenceSubmission,
  ExceptionRequestItem,
  ManagementDashboard,
  NotificationItem,
  ObligationDetail,
  ObligationListItem,
  OperationsWorkspace,
  PagedResponse,
  RenewalListItem,
  AuditItem,
  WorkflowCatalog,
} from '../models/api.models';

export interface ListQuery {
  page?: number;
  pageSize?: number;
  search?: string;
  status?: string;
  riskTier?: string;
  sortBy?: string;
  sortDirection?: string;
}

@Injectable({ providedIn: 'root' })
// Keep the typed HTTP contract separate from feature components and their view state.
export class ApiService {
  constructor(private readonly http: HttpClient) {}

  login(email: string, password: string): Observable<AuthResponse> {
    return this.request(this.http.post<AuthResponse>('/api/auth/login', { email, password }));
  }

  operationsDashboard(): Observable<OperationsWorkspace> {
    return this.request(this.http.get<OperationsWorkspace>('/api/dashboard/operations'));
  }

  managementDashboard(): Observable<ManagementDashboard> {
    return this.request(this.http.get<ManagementDashboard>('/api/dashboard/management'));
  }

  contracts(query: ListQuery): Observable<PagedResponse<ContractListItem>> {
    return this.request(this.http.get<PagedResponse<ContractListItem>>('/api/contracts', { params: this.params(query) }));
  }

  contract(id: string): Observable<ContractDetail> {
    return this.request(this.http.get<ContractDetail>(`/api/contracts/${id}`));
  }

  obligations(query: ListQuery): Observable<PagedResponse<ObligationListItem>> {
    return this.request(this.http.get<PagedResponse<ObligationListItem>>('/api/obligations', { params: this.params(query) }));
  }

  obligation(id: string): Observable<ObligationDetail> {
    return this.request(this.http.get<ObligationDetail>(`/api/obligations/${id}`));
  }

  updateObligationStatus(id: string, status: string, notes: string, cycleId?: string): Observable<void> {
    return this.request(this.http.patch<void>(`/api/obligations/${id}/status`, { status, notes, cycleId }));
  }

  addObligationComment(id: string, body: string): Observable<void> {
    return this.request(this.http.post<void>(`/api/obligations/${id}/comments`, { body }));
  }

  evidenceQueue(): Observable<EvidenceSubmission[]> {
    return this.request(this.http.get<EvidenceSubmission[]>('/api/evidence/submissions/pending'));
  }

  reviewEvidence(id: string, decision: 'Approved' | 'Rejected', notes: string, rejectionReason?: string): Observable<void> {
    return this.request(this.http.post<void>(`/api/evidence/submissions/${id}/review`, { decision, notes, rejectionReason }));
  }

  exceptions(page = 1): Observable<PagedResponse<ExceptionRequestItem>> {
    return this.request(this.http.get<PagedResponse<ExceptionRequestItem>>('/api/exceptions', { params: this.params({ page, pageSize: 20 }) }));
  }

  renewals(query: ListQuery): Observable<PagedResponse<RenewalListItem>> {
    let params = this.params({ ...query, status: undefined });
    if (query.status) {
      params = params.set('negotiationStatus', query.status);
    }
    return this.request(this.http.get<PagedResponse<RenewalListItem>>('/api/renewals', { params }));
  }

  notifications(query: ListQuery): Observable<PagedResponse<NotificationItem>> {
    return this.request(this.http.get<PagedResponse<NotificationItem>>('/api/notifications', { params: this.params(query) }));
  }

  markNotificationRead(id: string): Observable<void> {
    return this.request(this.http.post<void>(`/api/notifications/${id}/read`, {}));
  }

  markAllNotificationsRead(): Observable<void> {
    return this.request(this.http.post<void>('/api/notifications/mark-all-read', {}));
  }

  catalog() { return this.request(this.http.get<WorkflowCatalog>('/api/workflow-catalog')); }
  createContract(body: object) { return this.request(this.http.post<{ id: string }>('/api/contracts', body)); }
  updateContract(id: string, body: object) { return this.request(this.http.put<void>(`/api/contracts/${id}`, body)); }
  activateContract(id: string, approvalNotes: string) {
    return this.request(this.http.post<void>(`/api/contracts/${id}/activate`, { approvalNotes }));
  }
  addDraftObligation(id: string, body: object) {
    return this.request(this.http.post<{ id: string }>(`/api/workflow-catalog/contracts/${id}/obligations`, body));
  }
  submitEvidence(body: object) { return this.request(this.http.post<{ id: string }>('/api/evidence/submissions', body)); }
  evidenceRegister(page: number) {
    return this.request(this.http.get<PagedResponse<EvidenceSubmission>>('/api/evidence/submissions', { params: this.params({ page }) }));
  }
  evidenceHistory(id: string) {
    return this.request(this.http.get<{ id: string; reviewerName: string; decision: string; notes: string; reviewedAt: string; rejectionReason?: string }[]>(`/api/evidence/submissions/${id}/reviews`));
  }
  requestException(body: object) { return this.request(this.http.post<{ id: string }>('/api/exceptions', body)); }
  reviewException(id: string, body: object) { return this.request(this.http.post<void>(`/api/exceptions/${id}/review`, body)); }
  assignObligation(id: string, assignedUserId: string) {
    return this.request(this.http.post<void>(`/api/obligations/${id}/assign`, { assignedUserId, isPrimary: true, assignmentRole: 'Owner' }));
  }
  generateCycles() { return this.request(this.http.post<{ created: number }>('/api/obligations/recurrence/generate', {})); }
  updateRenewal(id: string, body: object) { return this.request(this.http.put<void>(`/api/renewals/${id}`, body)); }
  addRenewalReview(id: string, body: object) { return this.request(this.http.post<{ id: string }>(`/api/renewals/${id}/reviews`, body)); }
  renewalReviews(id: string) {
    return this.request(this.http.get<{ id: string; reviewerName: string; outcome: string; notes: string; reviewedAt: string }[]>(`/api/renewals/${id}/reviews`));
  }
  audit(page: number) { return this.request(this.http.get<PagedResponse<AuditItem>>('/api/audit', { params: this.params({ page }) })); }
  exportContracts(query: ListQuery) {
    return this.request(this.http.get('/api/contracts/export', { params: this.params(query), responseType: 'blob' }));
  }
  invite(email: string, role: string) { return this.request(this.http.post<{ token: string }>('/api/invitations', { email, role })); }
  acceptInvite(token: string, fullName: string, password: string) {
    return this.request(this.http.post<void>('/api/invitations/accept', { token, fullName, password }));
  }
  logout(refreshToken: string) { return this.http.post<void>('/api/auth/logout', { refreshToken }); }
  users() { return this.request(this.http.get<{ id: string; fullName: string; email: string; roles: string[]; isActive: boolean }[]>('/api/admin/users')); }
  flags() { return this.request(this.http.get<{ key: string; description: string; isEnabled: boolean }[]>('/api/admin/feature-flags')); }
  updateFlag(key: string, isEnabled: boolean) { return this.request(this.http.put<void>(`/api/admin/feature-flags/${encodeURIComponent(key)}`, { isEnabled })); }
  refreshRisk() { return this.request(this.http.post<{ updated: number }>('/api/admin/tasks/refresh-risk', {})); }

  // Omit empty filters so the API can apply its default query behavior.
  private params(query: ListQuery): HttpParams {
    let params = new HttpParams();
    Object.entries(query).forEach(([key, value]) => {
      if (value !== undefined && value !== '') {
        params = params.set(key, String(value));
      }
    });
    return params;
  }

  // Translate API problem details into a consistent message for the UI.
  private request<T>(source: Observable<T>): Observable<T> {
    return source.pipe(
      catchError((error: HttpErrorResponse) => {
        const payload = error.error as { detail?: string; title?: string; message?: string } | null;
        const message = error.status === 429 ? 'Too many requests. Wait a moment before trying again.' :
          payload?.detail ?? payload?.title ?? payload?.message ??
          (error.status === 403 ? 'Your account is not allowed to perform this action.' : 'The request could not be completed.');
        return throwError(() => new Error(message));
      }),
    );
  }
}
