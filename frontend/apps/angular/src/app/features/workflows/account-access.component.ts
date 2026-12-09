import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable, finalize, map } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { AuthSessionService } from '../../core/services/auth-session.service';

@Component({
  imports: [FormsModule, RouterLink],
  template: `
    <main class="access-workflow">
      <div class="page-heading"><div><div class="eyebrow">Workspace access</div><h1 class="page-title">Accept invitation</h1>
        <p class="page-copy">Use the invitation provided by your administrator to activate your account.</p></div></div>
      @if (error()) { <p class="alert" role="alert">{{ error() }}</p> }
      @if (done()) { <p class="success-message" role="status">Account created. <a routerLink="/login">Sign in</a></p> }
      @else if (token) {
        <form class="panel" #form="ngForm" (ngSubmit)="accept(form)">
          <div class="field"><label for="fullName">Full name</label><input class="input" id="fullName" name="fullName" [(ngModel)]="fullName" required minlength="2" maxlength="100" autocomplete="name"></div>
          <div class="field"><label for="newPassword">New password</label><input class="input" id="newPassword" name="password" type="password" [(ngModel)]="password" required minlength="14" maxlength="72" autocomplete="new-password"><small>Use at least 14 characters.</small></div>
          <button class="button" type="submit" [disabled]="busy() || form.invalid">Activate account</button>
        </form>
      } @else { <p class="panel">Use a valid invitation link. <a routerLink="/login">Back to sign-in</a></p> }
    </main>
  `,
  styles: [`.access-workflow { max-width:38rem; margin:3rem auto; padding:1rem; } .panel { display:grid; gap:1rem; padding:1.5rem; } .button { justify-self:start; }`],
})
export class AcceptInvitationComponent {
  private readonly api = inject(ApiService);
  readonly token = new URLSearchParams(location.hash.slice(1)).get('token') ?? '';
  readonly busy = signal(false);
  readonly done = signal(false);
  readonly error = signal('');
  fullName = '';
  password = '';

  constructor() {
    // The fragment never reaches the server; remove it from the visible URL after reading it.
    if (location.hash) history.replaceState(history.state, '', location.pathname + location.search);
  }

  accept(form: NgForm): void {
    if (!this.token || form.invalid || this.busy()) return;
    this.busy.set(true); this.error.set('');
    this.api.acceptInvite(this.token, this.fullName, this.password).pipe(finalize(() => this.busy.set(false))).subscribe({
      next: () => { this.password = ''; this.done.set(true); },
      error: (e: Error) => this.error.set(e.message),
    });
  }
}

@Component({
  imports: [FormsModule],
  template: `
    <div class="page-heading"><div><div class="eyebrow">Platform administration</div><h1 class="page-title">Workspace Administration</h1>
      <p class="page-copy">Manage trusted workspace access. Anonymous self-registration is disabled.</p></div></div>
    @if (error()) { <p class="alert" role="alert">{{ error() }}</p> }
    @if (session.hasPermission('users.write')) {
      <form class="panel settings" #form="ngForm" (ngSubmit)="issue(form)">
        <h2>Invite a team member</h2>
        <div class="field"><label for="email">Work email</label><input class="input" id="email" type="email" name="email" [(ngModel)]="email" required email maxlength="254"></div>
        <div class="field"><label for="role">Workspace role</label><select class="select" id="role" name="role" [(ngModel)]="role">
          @for (option of roles; track option) { <option [value]="option">{{ option }}</option> }
        </select></div>
        <button class="button" type="submit" [disabled]="busy() || form.invalid">Generate invitation</button>
        @if (link()) { <div class="field"><label for="invitationLink">Private link, valid for 24 hours</label><input id="invitationLink" class="input" readonly [value]="link()"><small>Share privately with the intended recipient.</small></div> }
      </form>
      <section class="panel settings"><h2>Workspace accounts</h2>
        <div class="table-scroll"><table class="data-table"><thead><tr><th>Name</th><th>Email</th><th>Role</th><th>State</th></tr></thead><tbody>
          @for (user of users(); track user.id) { <tr><td>{{ user.fullName }}</td><td>{{ user.email }}</td><td>{{ user.roles.join(', ') }}</td><td>{{ user.isActive ? 'Active' : 'Inactive' }}</td></tr> }
        </tbody></table></div>
      </section>
      <section class="panel settings"><h2>Feature flags & maintenance</h2>
        @for (flag of flags(); track flag.key) { <div><button type="button" class="button secondary" [disabled]="busy()" (click)="toggle(flag.key,!flag.isEnabled)">{{flag.isEnabled ? 'Disable' : 'Enable'}} {{flag.key}}</button><p>{{flag.description}}</p></div> }
        <div><button type="button" class="button secondary" [disabled]="busy()" (click)="maintenance('cycles')">Generate recurrence cycles</button>
          <button type="button" class="button secondary" [disabled]="busy()" (click)="maintenance('risk')">Refresh renewal risk</button></div>
        @if (status()) { <p role="status">{{ status() }}</p> }
      </section>
    }
  `,
  styles: [`.settings { display:grid; gap:1rem; padding:1.25rem; margin-bottom:1rem; } .button { justify-self:start; margin-right:.5rem; }`],
})
export class AdministrationComponent {
  readonly session = inject(AuthSessionService);
  private readonly api = inject(ApiService);
  readonly roles = ['READ_ONLY_AUDITOR','OBLIGATION_OWNER','CONTRACT_OWNER','REVIEWER','LEGAL_MANAGER','PROCUREMENT_MANAGER'];
  readonly error = signal('');
  readonly status = signal('');
  readonly link = signal('');
  readonly busy = signal(false);
  readonly users = signal<{ id: string; fullName: string; email: string; roles: string[]; isActive: boolean }[]>([]);
  readonly flags = signal<{ key: string; description: string; isEnabled: boolean }[]>([]);
  email = '';
  role = this.roles[0];

  constructor() {
    if (!this.session.hasPermission('users.write')) { this.error.set('This area requires administrator access.'); return; }
    this.api.users().subscribe({ next: rows => this.users.set(rows), error: (e: Error) => this.error.set(e.message) });
    this.loadFlags();
  }

  private loadFlags() {
    this.api.flags().subscribe({ next: rows => this.flags.set(rows), error: (e: Error) => this.error.set(e.message) });
  }

  issue(form: NgForm): void {
    if (form.invalid || this.busy()) return;
    this.error.set(''); this.link.set(''); this.busy.set(true);
    this.api.invite(this.email.trim(), this.role).pipe(finalize(() => this.busy.set(false))).subscribe({
      next: ({ token }) => this.link.set(location.origin + '/accept-invitation#' + new URLSearchParams({ token })),
      error: (e: Error) => this.error.set(e.message),
    });
  }

  toggle(key: string, isEnabled: boolean): void {
    this.busy.set(true); this.error.set('');
    this.api.updateFlag(key, isEnabled).pipe(finalize(() => this.busy.set(false))).subscribe({
      next: () => this.loadFlags(), error: (e: Error) => this.error.set(e.message),
    });
  }

  maintenance(task: 'cycles' | 'risk'): void {
    this.busy.set(true); this.error.set(''); this.status.set('');
    const request: Observable<number> = task === 'cycles'
      ? this.api.generateCycles().pipe(map(result => result.created))
      : this.api.refreshRisk().pipe(map(result => result.updated));
    request.pipe(finalize(() => this.busy.set(false))).subscribe({
        next: count => this.status.set('Affected records: ' + count),
        error: (e: Error) => this.error.set(e.message),
      });
  }
}
