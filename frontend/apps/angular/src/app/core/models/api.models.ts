// Mirror the API response shapes used by the Angular client.
export type ContractStatus = 'Draft' | 'PendingApproval' | 'Active' | 'Suspended' | 'Expired' | 'Terminated' | 'Archived';
export type RiskTier = 'Low' | 'Medium' | 'High' | 'Critical';
export type ObligationStatus = 'Draft' | 'Active' | 'InProgress' | 'AwaitingEvidence' | 'UnderReview' | 'Satisfied' | 'Overdue' | 'AtRisk' | 'Breached' | 'Waived' | 'Closed';
export type EvidenceReviewStatus = 'Pending' | 'Approved' | 'Rejected';

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface AuthUser {
  id: string;
  fullName: string;
  email: string;
  department: string;
  roles: string[];
  permissions: string[];
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: AuthUser;
}

export interface ContractListItem {
  id: string;
  contractNumber: string;
  title: string;
  counterpartyName: string;
  contractType: string;
  status: ContractStatus;
  riskTier: RiskTier;
  effectiveDate: string;
  expirationDate: string;
  ownerName: string;
  openObligations: number;
  overdueObligations: number;
  updatedAt: string;
}

export interface ContractDetail {
  ownerUserId: string;
  id: string;
  contractNumber: string;
  title: string;
  contractType: string;
  status: ContractStatus;
  riskTier: RiskTier;
  counterpartyName: string;
  governingRegion: string;
  effectiveDate: string;
  expirationDate: string;
  autoRenew: boolean;
  noticePeriodDays: number;
  renewalTerms: string;
  ownerName: string;
  summary: string;
  renewalRiskNotes?: string;
  tags: { name: string; category: string; colorHex: string }[];
  versions: { versionNumber: number; isCurrent: boolean; changeSummary: string; createdAt: string }[];
  documents: { id: string; fileName: string; documentType: string; mimeType: string; uploadedAt: string }[];
  timeline: { timestamp: string; type: string; actorName: string; description: string }[];
  obligations: { id: string; title: string; status: ObligationStatus; dueDate?: string; ownerName: string }[];
  serviceCreditEvents: { id: string; eventDate: string; amount: number; isBreachExposure: boolean; severity: string; description: string }[];
}

export interface AuditItem {
  id: string;
  actorName: string;
  actionType: string;
  targetResourceType: string;
  targetResourceId: string;
  occurredAt: string;
  correlationId: string;
}

export interface RecordOption { id: string; name: string }
export interface WorkflowCatalog { owners: RecordOption[]; counterparties: RecordOption[] }

export interface ObligationListItem {
  id: string;
  title: string;
  contractTitle: string;
  counterpartyName: string;
  category: string;
  status: ObligationStatus;
  ownerName: string;
  dueDate?: string;
  requiresEvidence: boolean;
  isBlocked: boolean;
  severityScore: number;
  impactScore: number;
}

export interface ObligationDetail {
  id: string;
  contractId: string;
  contractTitle: string;
  title: string;
  description: string;
  category: string;
  status: ObligationStatus;
  ownerName: string;
  reviewerName?: string;
  dueDate?: string;
  isRecurring: boolean;
  recurrenceRule?: string;
  requiresEvidence: boolean;
  severityScore: number;
  impactScore: number;
  failureImpact?: string;
  successCriteria?: string;
  cycles: { id: string; label: string; periodStart: string; periodEnd: string; dueDate: string; status: ObligationStatus; riskScore: number }[];
  dependencies: { dependencyId: string; predecessorId: string; predecessorTitle: string; predecessorStatus: ObligationStatus; isHardBlock: boolean }[];
  comments: { id: string; body: string; createdBy: string; createdAt: string }[];
  timeline: { timestamp: string; event: string; actor: string; details: string }[];
}

export interface EvidenceSubmission {
  id: string;
  obligationId: string;
  obligationTitle: string;
  submittedBy: string;
  submittedAt: string;
  fileName: string;
  evidenceUri: string;
  reviewStatus: EvidenceReviewStatus;
  currentReviewer?: string;
}

export interface ExceptionRequestItem {
  id: string;
  obligationId: string;
  obligationTitle: string;
  type: string;
  status: string;
  originalDueDate: string;
  requestedDueDate?: string;
  newDueDate?: string;
  requestedBy: string;
  approverName?: string;
  justification: string;
  decisionNotes?: string;
  createdAt: string;
}

export interface ManagementDashboard {
  upcomingDueCount: number;
  overdueCount: number;
  atRiskCount: number;
  evidenceBacklogCount: number;
  renewalNoticeCount: number;
  satisfactionRate: number;
  obligationsByCategory: { category: string; count: number }[];
  obligationsByOwner: { ownerName: string; openCount: number }[];
  counterpartyExposure: { counterpartyName: string; atRiskObligations: number; serviceCreditExposure: number }[];
  serviceCreditTrend: { label: string; value: number }[];
}

export interface OperationsWorkspace {
  myDueSoonCount: number;
  myOverdueCount: number;
  pendingEvidenceReviews: number;
  openExceptionRequests: number;
  nextItems: { obligationId: string; title: string; contractTitle: string; dueDate?: string; status: ObligationStatus }[];
}

export interface RenewalListItem {
  id: string;
  contractId: string;
  contractTitle: string;
  counterpartyName: string;
  noticeDeadline: string;
  renewalWindowStart: string;
  renewalWindowEnd: string;
  autoRenew: boolean;
  negotiationStatus: string;
  renewalOwnerName: string;
  daysUntilNotice: number;
  riskNotes: string;
}

export interface NotificationItem {
  id: string;
  type: string;
  title: string;
  message: string;
  resourceType: string;
  resourceId: string;
  isRead: boolean;
  createdAt: string;
  dueAt?: string;
}

