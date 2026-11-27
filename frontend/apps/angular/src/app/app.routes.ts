import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login.component').then((module) => module.LoginComponent),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell.component').then((module) => module.ShellComponent),
    children: [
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
