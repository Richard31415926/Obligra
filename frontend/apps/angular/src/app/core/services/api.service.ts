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

  updateObligationStatus(id: string, status: string, notes: string): Observable<void> {
    return this.request(this.http.patch<void>(`/api/obligations/${id}/status`, { status, notes }));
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

  exceptions(): Observable<PagedResponse<ExceptionRequestItem>> {
    return this.request(this.http.get<PagedResponse<ExceptionRequestItem>>('/api/exceptions', { params: this.params({ pageSize: 100 }) }));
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

  private params(query: ListQuery): HttpParams {
    let params = new HttpParams();
    Object.entries(query).forEach(([key, value]) => {
      if (value !== undefined && value !== '') {
        params = params.set(key, String(value));
      }
    });
    return params;
  }

  private request<T>(source: Observable<T>): Observable<T> {
    return source.pipe(
      catchError((error: HttpErrorResponse) => {
        const payload = error.error as { detail?: string; title?: string; message?: string } | null;
        const message = payload?.detail ?? payload?.title ?? payload?.message ?? 'The request could not be completed.';
        return throwError(() => new Error(message));
      }),
    );
  }
}
