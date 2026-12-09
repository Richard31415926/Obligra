// Group execution and oversight links while keeping session state in the auth service.
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthSessionService } from '../core/services/auth-session.service';
import { ApiService } from '../core/services/api.service';

interface NavItem {
  label: string;
  description: string;
  route: string;
  glyph: string;
  permission?: string;
}

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellComponent {
  readonly session = inject(AuthSessionService);
  readonly menuOpen = signal(false);
  readonly user = this.session.user;
  readonly initials = computed(() =>
    (this.user()?.fullName ?? 'Obligra User')
      .split(' ')
      .map((part) => part[0])
      .join('')
      .slice(0, 2),
  );

  readonly executionItems: NavItem[] = [
    { label: 'Workboard', description: 'Assigned execution queue', route: '/operations', glyph: 'W' },
    { label: 'Contracts', description: 'Portfolio records', route: '/contracts', glyph: 'C' },
    { label: 'Obligations', description: 'Due work and cycles', route: '/obligations', glyph: 'O' },
    { label: 'Evidence Register', description: 'Submissions and review history', route: '/evidence-register', glyph: 'E' },
    { label: 'Renewals', description: 'Notice window controls', route: '/renewals', glyph: 'R', permission: 'renewals.read' },
  ];

  readonly governanceItems: NavItem[] = [
    { label: 'Risk Dashboard', description: 'Portfolio oversight', route: '/oversight', glyph: 'D', permission: 'dashboard.read' },
    { label: 'Evidence Reviews', description: 'Decide pending submissions', route: '/evidence', glyph: 'V', permission: 'evidence.review' },
    { label: 'Exceptions', description: 'Extensions and waivers', route: '/exceptions', glyph: 'X' },
    { label: 'Audit Trail', description: 'Recorded decisions', route: '/audit', glyph: 'A', permission: 'audit.read' },
    { label: 'Administration', description: 'Accounts and workspace settings', route: '/administration', glyph: 'S', permission: 'users.write' },
    { label: 'Notifications', description: 'Operational signals', route: '/notifications', glyph: 'N' },
  ];

  constructor(private readonly router: Router, private readonly api: ApiService) {}

  visible(item: NavItem): boolean { return !item.permission || this.session.hasPermission(item.permission); }

  closeMenu(): void {
    this.menuOpen.set(false);
  }

  logout(): void {
    const refreshToken = this.session.session()?.refreshToken;
    if (!refreshToken) { this.finishLogout(); return; }
    this.api.logout(refreshToken).subscribe({ next: () => this.finishLogout(), error: () => this.finishLogout() });
  }

  private finishLogout(): void {
    this.session.clear();
    void this.router.navigate(['/login']);
  }
}
