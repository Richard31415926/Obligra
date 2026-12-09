// Map status values to readable labels and presentation without changing business state.
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

@Component({
  selector: 'app-status-pill',
  template: '<span class="pill" [class]="tone()">{{ label() }}</span>',
  styles: `
    .pill { border: 1px solid; border-radius: 999px; display: inline-flex; font-size: .68rem; font-weight: 800; padding: .27rem .55rem; white-space: nowrap; }
    .neutral { background: #f3f6fa; border-color: #d6dde7; color: #536177; }
    .info { background: #eaf3ff; border-color: #b8d6ff; color: #0750b7; }
    .success { background: #e8f8f1; border-color: #b4e6ce; color: #0c754b; }
    .warning { background: #fff5dd; border-color: #f5d58a; color: #9a5600; }
    .danger { background: #fff0f3; border-color: #f3b7c4; color: #b72142; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusPillComponent {
  readonly value = input.required<string>();
  readonly label = computed(() => this.value().replace(/([a-z])([A-Z])/g, '$1 $2'));
  readonly tone = computed(() => {
    const value = this.value().toLowerCase();
    if (['active', 'satisfied', 'approved', 'renewed', 'closed'].some((item) => value.includes(item))) return 'success';
    if (['overdue', 'breached', 'critical', 'rejected', 'terminated'].some((item) => value.includes(item))) return 'danger';
    if (['risk', 'pending', 'evidence', 'negotiation', 'high', 'extension'].some((item) => value.includes(item))) return 'warning';
    if (['progress', 'review', 'planned', 'medium', 'notice'].some((item) => value.includes(item))) return 'info';
    return 'neutral';
  });
}

