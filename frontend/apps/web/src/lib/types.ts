// Define the typed data contracts shared by the Next.js client.
export type ContractStatus =
  | "Draft"
  | "PendingApproval"
  | "Active"
  | "Suspended"
  | "Expired"
  | "Terminated"
  | "Archived";

export type RiskTier = "Low" | "Medium" | "High" | "Critical";

export type ObligationStatus =
  | "Draft"
  | "Active"
  | "InProgress"
  | "AwaitingEvidence"
  | "UnderReview"
  | "Satisfied"
  | "Overdue"
  | "AtRisk"
  | "Breached"
  | "Waived"
  | "Closed";

export type EvidenceReviewStatus = "Pending" | "Approved" | "Rejected";

export type ExceptionType = "Extension" | "TemporaryWaiver" | "PermanentWaiver";
export type ExceptionStatus = "Pending" | "Approved" | "Rejected" | "Expired" | "Revoked";
export type RenewalNegotiationStatus =
  | "NotStarted"
  | "Planned"
  | "InNegotiation"
  | "Renewed"
  | "Terminated"
  | "Escalated";

export type NotificationType =
  | "DueSoon"
  | "Overdue"
  | "EvidenceReviewRequest"
  | "EvidenceRejected"
  | "RenewalNotice"
  | "RiskEscalation"
  | "ExceptionDecision"
  | "Assignment";

export type PagedResponse<TItem> = {
  items: TItem[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};

export type AuthUser = {
  id: string;
  fullName: string;
  email: string;
  department: string;
  roles: string[];
  permissions: string[];
};

export type AuthResponse = {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: AuthUser;
};

export type ContractListItem = {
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
};

export type ContractDetail = {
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
  serviceCreditEvents: {
    id: string;
    eventDate: string;
    amount: number;
    isBreachExposure: boolean;
    severity: string;
    description: string;
  }[];
};

export type ObligationListItem = {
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
};

export type ObligationDetail = {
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
  cycles: {
    id: string;
    label: string;
    periodStart: string;
    periodEnd: string;
    dueDate: string;
    status: ObligationStatus;
    riskScore: number;
  }[];
  dependencies: {
    dependencyId: string;
    predecessorId: string;
    predecessorTitle: string;
    predecessorStatus: ObligationStatus;
    isHardBlock: boolean;
  }[];
  comments: { id: string; body: string; createdBy: string; createdAt: string }[];
  timeline: { timestamp: string; event: string; actor: string; details: string }[];
};

export type EvidenceSubmission = {
  id: string;
  obligationId: string;
  obligationTitle: string;
  submittedBy: string;
  submittedAt: string;
  fileName: string;
  evidenceUri: string;
  reviewStatus: EvidenceReviewStatus;
  currentReviewer?: string;
};

export type EvidenceReviewHistoryItem = {
  id: string;
  reviewerName: string;
  decision: EvidenceReviewStatus;
  notes: string;
  rejectionReason?: string;
  reviewedAt: string;
};

export type ExceptionRequestItem = {
  id: string;
  obligationId: string;
  obligationTitle: string;
  type: ExceptionType;
  status: ExceptionStatus;
  originalDueDate: string;
  requestedDueDate?: string;
  newDueDate?: string;
  requestedBy: string;
  approverName?: string;
  justification: string;
  decisionNotes?: string;
  createdAt: string;
};

export type ManagementDashboard = {
  upcomingDueCount: number;
  overdueCount: number;
  atRiskCount: number;
  evidenceBacklogCount: number;
  renewalNoticeCount: number;
  satisfactionRate: number;
  obligationsByCategory: { category: string; count: number }[];
  obligationsByOwner: { ownerName: string; openCount: number }[];
  counterpartyExposure: {
    counterpartyName: string;
    atRiskObligations: number;
    serviceCreditExposure: number;
  }[];
  serviceCreditTrend: { label: string; value: number }[];
};

export type OperationsWorkspace = {
  myDueSoonCount: number;
  myOverdueCount: number;
  pendingEvidenceReviews: number;
  openExceptionRequests: number;
  nextItems: {
    obligationId: string;
    title: string;
    contractTitle: string;
    dueDate?: string;
    status: ObligationStatus;
  }[];
};

export type RenewalListItem = {
  id: string;
  contractId: string;
  contractTitle: string;
  counterpartyName: string;
  noticeDeadline: string;
  renewalWindowStart: string;
  renewalWindowEnd: string;
  autoRenew: boolean;
  negotiationStatus: RenewalNegotiationStatus;
  renewalOwnerName: string;
  daysUntilNotice: number;
  riskNotes: string;
};

export type RenewalReview = {
  id: string;
  reviewerName: string;
  outcome: string;
  notes: string;
  reviewedAt: string;
};

export type NotificationItem = {
  id: string;
  type: NotificationType;
  title: string;
  message: string;
  resourceType: string;
  resourceId: string;
  isRead: boolean;
  createdAt: string;
  dueAt?: string;
};

export type AuditLogItem = {
  id: string;
  occurredAt: string;
  actionType: string;
  targetResourceType: string;
  targetResourceId: string;
  actorName?: string;
  correlationId: string;
  metadataJson: string;
};

export type UserAdmin = {
  id: string;
  fullName: string;
  email: string;
  department: string;
  isActive: boolean;
  lastLoginAt?: string;
  roles: string[];
};
