import type {
  AuditLogItem,
  AuthResponse,
  ContractDetail,
  ContractListItem,
  EvidenceReviewHistoryItem,
  EvidenceSubmission,
  ExceptionRequestItem,
  ManagementDashboard,
  NotificationItem,
  ObligationDetail,
  ObligationListItem,
  OperationsWorkspace,
  PagedResponse,
  RenewalListItem,
  RenewalReview,
  UserAdmin,
} from "./types";

const API_BASE = "";

type RequestOptions = {
  method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  body?: unknown;
  token?: string;
  accept?: string;
};

async function apiFetch<T>(path: string, options: RequestOptions = {}): Promise<T> {
  let response: Response;

  try {
    response = await fetch(`${API_BASE}${path}`, {
      method: options.method ?? "GET",
      headers: {
        ...(options.accept ? { Accept: options.accept } : {}),
        ...(options.body ? { "Content-Type": "application/json" } : {}),
        ...(options.token ? { Authorization: `Bearer ${options.token}` } : {}),
      },
      body: options.body ? JSON.stringify(options.body) : undefined,
      cache: "no-store",
    });
  } catch {
    throw new Error("The web app could not reach the Obligra API. Check that both the web and API services are running.");
  }

  if (!response.ok) {
    const payload = await response.json().catch(() => ({}));
    throw new Error(
      payload.detail ??
      payload.title ??
      payload.message ??
      `Request failed: ${response.status}`,
    );
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const contentType = response.headers.get("content-type") ?? "";
  if (contentType.includes("text/csv")) {
    return (await response.text()) as T;
  }

  return (await response.json()) as T;
}

// Centralize API calls for the Next.js client rather than duplicating request logic in pages.
export const api = {
  login(email: string, password: string) {
    return apiFetch<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: { email, password },
    });
  },

  contracts(token: string, params: URLSearchParams) {
    return apiFetch<PagedResponse<ContractListItem>>(`/api/contracts?${params.toString()}`, {
      token,
    });
  },

  contract(token: string, id: string) {
    return apiFetch<ContractDetail>(`/api/contracts/${id}`, { token });
  },

  activateContract(token: string, id: string, approvalNotes: string) {
    return apiFetch<void>(`/api/contracts/${id}/activate`, {
      token,
      method: "POST",
      body: { approvalNotes },
    });
  },

  exportContracts(token: string, params: URLSearchParams) {
    return apiFetch<string>(`/api/contracts/export?${params.toString()}`, {
      token,
      accept: "text/csv",
    });
  },

  obligations(token: string, params: URLSearchParams) {
    return apiFetch<PagedResponse<ObligationListItem>>(`/api/obligations?${params.toString()}`, {
      token,
    });
  },

  obligation(token: string, id: string) {
    return apiFetch<ObligationDetail>(`/api/obligations/${id}`, { token });
  },

  updateObligationStatus(token: string, id: string, status: string, notes: string) {
    return apiFetch<void>(`/api/obligations/${id}/status`, {
      token,
      method: "PATCH",
      body: { status, notes },
    });
  },

  addObligationComment(token: string, id: string, body: string) {
    return apiFetch<void>(`/api/obligations/${id}/comments`, {
      token,
      method: "POST",
      body: { body },
    });
  },

  managementDashboard(token: string) {
    return apiFetch<ManagementDashboard>("/api/dashboard/management", { token });
  },

  operationsDashboard(token: string) {
    return apiFetch<OperationsWorkspace>("/api/dashboard/operations", { token });
  },

  evidenceSubmissions(
    token: string,
    params: URLSearchParams,
  ) {
    return apiFetch<PagedResponse<EvidenceSubmission>>(`/api/evidence/submissions?${params.toString()}`, {
      token,
    });
  },

  evidenceQueue(token: string) {
    return apiFetch<EvidenceSubmission[]>("/api/evidence/submissions/pending", { token });
  },

  submitEvidence(
    token: string,
    payload: {
      obligationId: string;
      obligationCycleId?: string;
      notes: string;
      evidenceUri: string;
      fileName: string;
      mimeType: string;
    },
  ) {
    return apiFetch<{ id: string }>("/api/evidence/submissions", {
      token,
      method: "POST",
      body: payload,
    });
  },

  reviewEvidence(token: string, id: string, decision: "Approved" | "Rejected", notes: string, rejectionReason?: string) {
    return apiFetch<void>(`/api/evidence/submissions/${id}/review`, {
      token,
      method: "POST",
      body: { decision, notes, rejectionReason },
    });
  },

  evidenceReviewHistory(token: string, id: string) {
    return apiFetch<EvidenceReviewHistoryItem[]>(`/api/evidence/submissions/${id}/reviews`, { token });
  },

  exceptionRequests(token: string, params: URLSearchParams) {
    return apiFetch<PagedResponse<ExceptionRequestItem>>(`/api/exceptions?${params.toString()}`, {
      token,
    });
  },

  createExceptionRequest(
    token: string,
    payload: {
      obligationId: string;
      obligationCycleId?: string;
      type: "Extension" | "TemporaryWaiver" | "PermanentWaiver";
      requestedDueDate?: string;
      justification: string;
    },
  ) {
    return apiFetch<{ id: string }>("/api/exceptions", {
      token,
      method: "POST",
      body: payload,
    });
  },

  reviewException(
    token: string,
    id: string,
    payload: {
      decision: "Approved" | "Rejected";
      decisionNotes: string;
      approvedDueDate?: string;
      expiresAt?: string;
    },
  ) {
    return apiFetch<void>(`/api/exceptions/${id}/review`, {
      token,
      method: "POST",
      body: payload,
    });
  },

  renewals(token: string, params: URLSearchParams) {
    return apiFetch<PagedResponse<RenewalListItem>>(`/api/renewals?${params.toString()}`, { token });
  },

  updateRenewal(
    token: string,
    id: string,
    payload: {
      negotiationStatus: string;
      riskNotes: string;
      nextAction: string;
      renewalOwnerUserId?: string;
    },
  ) {
    return apiFetch<void>(`/api/renewals/${id}`, {
      token,
      method: "PUT",
      body: payload,
    });
  },

  renewalReviews(token: string, id: string) {
    return apiFetch<RenewalReview[]>(`/api/renewals/${id}/reviews`, { token });
  },

  addRenewalReview(token: string, id: string, outcome: string, notes: string) {
    return apiFetch<void>(`/api/renewals/${id}/reviews`, {
      token,
      method: "POST",
      body: { outcome, notes },
    });
  },

  notifications(token: string, params: URLSearchParams) {
    return apiFetch<PagedResponse<NotificationItem>>(`/api/notifications?${params.toString()}`, {
      token,
    });
  },

  markNotificationRead(token: string, id: string) {
    return apiFetch<void>(`/api/notifications/${id}/read`, {
      token,
      method: "POST",
    });
  },

  markAllNotificationsRead(token: string) {
    return apiFetch<void>("/api/notifications/mark-all-read", {
      token,
      method: "POST",
    });
  },

  refreshRisk(token: string) {
    return apiFetch<{ updated: number }>("/api/admin/tasks/refresh-risk", {
      token,
      method: "POST",
    });
  },

  users(token: string) {
    return apiFetch<UserAdmin[]>("/api/admin/users", { token });
  },

  auditLogs(token: string, params: URLSearchParams) {
    return apiFetch<PagedResponse<AuditLogItem>>(`/api/audit?${params.toString()}`, { token });
  },
};
