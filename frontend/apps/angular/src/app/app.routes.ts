import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';

// Lazy-load each workspace feature rather than putting every screen in the initial bundle.
export const routes: Routes = [
  { path: 'accept-invitation', loadComponent: () => import('./features/workflows/account-access.component').then(m => m.AcceptInvitationComponent) },
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login.component').then((module) => module.LoginComponent),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell.component').then((module) => module.ShellComponent),
    children: [
      { path: 'workflows/:action', loadComponent: () => import('./features/workflows/workflow-form.component').then(m => m.WorkflowFormComponent) },
      { path: 'evidence-register', loadComponent: () => import('./features/workflows/workflow-register.component').then(m => m.WorkflowRegisterComponent) },
      { path: 'exceptions', loadComponent: () => import('./features/workflows/workflow-register.component').then(m => m.WorkflowRegisterComponent) },
      { path: 'audit', loadComponent: () => import('./features/workflows/workflow-register.component').then(m => m.WorkflowRegisterComponent) },
      { path: 'administration', loadComponent: () => import('./features/workflows/account-access.component').then(m => m.AdministrationComponent) },
      {
        path: 'operations',
        loadComponent: () =>
          import('./features/dashboard/operations-dashboard.component').then(
            (module) => module.OperationsDashboardComponent,
          ),
      },
      {
        path: 'oversight',
        loadComponent: () =>
          import('./features/dashboard/risk-dashboard.component').then(
            (module) => module.RiskDashboardComponent,
          ),
      },
      {
        path: 'contracts',
        loadComponent: () =>
          import('./features/contracts/contracts-list.component').then(
            (module) => module.ContractsListComponent,
          ),
      },
      {
        path: 'contracts/:id',
        loadComponent: () =>
          import('./features/contracts/contract-detail.component').then(
            (module) => module.ContractDetailComponent,
          ),
      },
      {
        path: 'obligations',
        loadComponent: () =>
          import('./features/obligations/obligations-list.component').then(
            (module) => module.ObligationsListComponent,
          ),
      },
      {
        path: 'obligations/:id',
        loadComponent: () =>
          import('./features/obligations/obligation-detail.component').then(
            (module) => module.ObligationDetailComponent,
          ),
      },
      {
        path: 'evidence',
        loadComponent: () =>
          import('./features/evidence/evidence-review.component').then(
            (module) => module.EvidenceReviewComponent,
          ),
      },
      {
        path: 'renewals',
        loadComponent: () =>
          import('./features/renewals/renewals.component').then(
            (module) => module.RenewalsComponent,
          ),
      },
      {
        path: 'notifications',
        loadComponent: () =>
          import('./features/notifications/notifications.component').then(
            (module) => module.NotificationsComponent,
          ),
      },
      { path: '', pathMatch: 'full', redirectTo: 'operations' },
    ],
  },
  { path: '**', redirectTo: '' },
];
