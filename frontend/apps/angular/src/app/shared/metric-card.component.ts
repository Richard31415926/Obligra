// Give dashboards a consistent presentation for a metric, label and visual emphasis.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-metric-card',
  template: `
    <article class="metric panel" [class.alerting]="tone() === 'danger'">
      <div class="label">{{ label() }}</div>
      <strong>{{ value() }}</strong>
      <p>{{ detail() }}</p>
    </article>
  `,
  styles: `
    .metric { box-shadow: none; min-height: 8.4rem; padding: 1rem; position: relative; overflow: hidden; }
    .metric::before { background: linear-gradient(90deg, var(--blue), var(--cyan)); content: ''; height: 3px; inset: 0 0 auto; position: absolute; }
    .metric.alerting::before { background: var(--red); }
    .label { color: #68758b; font-size: .67rem; font-weight: 800; letter-spacing: .13em; text-transform: uppercase; }
    strong { display: block; font-family: 'Manrope', sans-serif; font-size: 1.8rem; letter-spacing: -.05em; margin-top: .7rem; }
    p { color: var(--muted); font-size: .76rem; line-height: 1.45; margin: .2rem 0 0; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MetricCardComponent {
  readonly label = input.required<string>();
  readonly value = input.required<string | number>();
  readonly detail = input('Current portfolio');
  readonly tone = input<'default' | 'danger'>('default');
}

