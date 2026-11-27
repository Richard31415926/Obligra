import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthSessionService } from '../core/services/auth-session.service';

interface NavItem {
  label: string;
  description: string;
  route: string;
  glyph: string;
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
    { label: 'Evidence', description: 'Submission decisions', route: '/evidence', glyph: 'E' },
    { label: 'Renewals', description: 'Notice window controls', route: '/renewals', glyph: 'R' },
  ];

  readonly governanceItems: NavItem[] = [
    { label: 'Risk Dashboard', description: 'Portfolio oversight', route: '/oversight', glyph: 'D' },
    { label: 'Notifications', description: 'Operational signals', route: '/notifications', glyph: 'N' },
  ];

  constructor(private readonly router: Router) {}

  closeMenu(): void {
    this.menuOpen.set(false);
  }

  logout(): void {
    this.session.clear();
    void this.router.navigate(['/login']);
  }
}
