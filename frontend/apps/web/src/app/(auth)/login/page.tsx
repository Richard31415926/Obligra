"use client";

import { ArrowRight, Building2, CalendarClock, ShieldCheck, Users2, Workflow } from "lucide-react";
import { useState } from "react";
import { useRouter } from "next/navigation";
import { useForm, useWatch } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { useAuth } from "@/lib/auth-context";
import { cn } from "@/lib/utils";

const schema = z.object({
  email: z.string().email(),
  password: z.string().min(8),
});

type FormValues = z.infer<typeof schema>;

const roleLaunchMap = {
  PLATFORM_ADMIN: "/oversight",
  LEGAL_MANAGER: "/oversight",
  PROCUREMENT_MANAGER: "/oversight",
  REVIEWER: "/oversight/evidence-reviews",
  READ_ONLY_AUDITOR: "/oversight/audit",
  CONTRACT_OWNER: "/operations",
  OBLIGATION_OWNER: "/operations",
} as const;

const demoPersonas = [
  {
    email: "admin@obligra.demo",
    role: "PLATFORM_ADMIN",
    label: "Platform Admin",
    summary: "Configuration, audit visibility, reminder rules, feature flags",
  },
  {
    email: "legal.manager@obligra.demo",
    role: "LEGAL_MANAGER",
    label: "Legal Manager",
    summary: "Contract activation, policy review, renewal governance",
  },
  {
    email: "procurement.manager@obligra.demo",
    role: "PROCUREMENT_MANAGER",
    label: "Procurement Manager",
    summary: "Vendor obligations, service failures, remediation oversight",
  },
  {
    email: "contract.owner@obligra.demo",
    role: "CONTRACT_OWNER",
    label: "Contract Owner",
    summary: "Operational ownership, assignments, milestone tracking",
  },
  {
    email: "obligation.owner@obligra.demo",
    role: "OBLIGATION_OWNER",
    label: "Obligation Owner",
    summary: "Progress updates, evidence submission, exception requests",
  },
  {
    email: "reviewer@obligra.demo",
    role: "REVIEWER",
    label: "Reviewer",
    summary: "Evidence decisioning, remediation routing, review history",
  },
  {
    email: "auditor@obligra.demo",
    role: "READ_ONLY_AUDITOR",
    label: "Read-Only Auditor",
    summary: "Read-only access to timeline, status, evidence, and audit trail",
  },
] as const;

const platformSignals = [
  {
    label: "Workflow depth",
    value: "Evidence review, exceptions, recurrence, renewals",
    icon: Workflow,
  },
  {
    label: "Ownership model",
    value: "Legal, procurement, contract, obligation, reviewer, audit",
    icon: Users2,
  },
  {
    label: "Risk timing",
    value: "Notice deadlines, overdue pressure, service credit exposure",
    icon: CalendarClock,
  },
  {
    label: "Control posture",
    value: "Server-side workflow rules and persisted audit history",
    icon: ShieldCheck,
  },
] as const;

export default function LoginPage() {
  const router = useRouter();
  const { login } = useAuth();
  const [error, setError] = useState<string | null>(null);

  const form = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      email: "admin@obligra.demo",
      password: "Obligra!2026",
    },
  });

  const selectedEmail = useWatch({ control: form.control, name: "email" });

  const applyPersona = (email: string) => {
    form.setValue("email", email, { shouldDirty: true, shouldValidate: true });
    form.setValue("password", "Obligra!2026", { shouldDirty: true, shouldValidate: true });
    setError(null);
  };

  const onSubmit = async (values: FormValues) => {
    setError(null);

    try {
      const session = await login(values.email, values.password);
      const launchRole = session.user.roles.find((role) => role in roleLaunchMap);
      const nextPath = launchRole ? roleLaunchMap[launchRole as keyof typeof roleLaunchMap] : "/operations";
      router.push(nextPath);
    } catch (submissionError) {
      const message = submissionError instanceof Error ? submissionError.message : "Login failed";
      setError(message);
    }
  };

  return (
    <div className="min-h-screen bg-transparent px-4 py-4 sm:px-6 lg:px-8 lg:py-8">
      <div className="mx-auto flex max-w-[1580px] flex-col gap-4">
        <header className="panel flex flex-wrap items-center justify-between gap-4 px-6 py-4">
          <div className="flex items-center gap-4">
            <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-blue-600 text-sm font-semibold text-white">OB</div>
            <div>
              <p className="text-sm font-semibold text-slate-900">Obligra</p>
              <p className="text-xs text-slate-500">Contract Obligation Operations Platform</p>
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-2 text-xs text-slate-600">
            <span className="rounded-full border border-border bg-slate-50 px-3 py-1.5">Environment: Demo</span>
            <span className="rounded-full border border-border bg-slate-50 px-3 py-1.5">Tenant: Enterprise Sandbox</span>
            <span className="rounded-full border border-blue-200 bg-blue-50 px-3 py-1.5 text-blue-700">Access model: Role scoped</span>
          </div>
        </header>

        <div className="grid gap-4 xl:grid-cols-[1.18fr_0.82fr]">
          <section className="space-y-4">
            <div className="panel overflow-hidden top-rule">
              <div className="border-b border-border px-6 py-5">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <div>
                    <p className="headline-kicker">Platform Scope</p>
                    <h1 className="display-title mt-2 text-[2rem] leading-tight text-slate-900">Enterprise contract operations, not document storage.</h1>
                    <p className="mt-3 max-w-3xl text-sm leading-7 text-slate-600">
                      Obligra tracks what must be performed under contracts, who owns each obligation, what evidence is required,
                      where deadlines are drifting, and when renewal or breach exposure requires intervention.
                    </p>
                  </div>
                  <div className="rounded-xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm text-slate-700">
                    <p className="section-label">Tenant profile</p>
                    <p className="mt-2 font-medium text-slate-900">Mid-market enterprise</p>
                    <p className="mt-1 text-xs text-slate-500">Legal, procurement, finance, compliance, vendor governance</p>
                  </div>
                </div>
              </div>

              <div className="grid gap-4 px-6 py-5 lg:grid-cols-[0.92fr_1.08fr]">
                <div className="space-y-3">
                  <div className="rounded-xl border border-border bg-slate-50 px-4 py-4">
                    <p className="section-label">Operational coverage</p>
                    <div className="mt-3 space-y-3">
                      {platformSignals.map((signal) => {
                        const Icon = signal.icon;
                        return (
                          <div key={signal.label} className="flex items-start gap-3 rounded-lg border border-slate-200 bg-white px-3 py-3">
                            <div className="mt-0.5 rounded-lg bg-blue-50 p-2 text-blue-700">
                              <Icon className="h-4 w-4" />
                            </div>
                            <div>
                              <p className="text-sm font-medium text-slate-900">{signal.label}</p>
                              <p className="mt-1 text-sm leading-6 text-slate-600">{signal.value}</p>
                            </div>
                          </div>
                        );
                      })}
                    </div>
                  </div>
                </div>

                <div className="rounded-xl border border-border bg-white">
                  <div className="border-b border-border px-4 py-4">
                    <div className="flex items-center justify-between gap-3">
                      <div>
                        <p className="section-label">Demo Accounts</p>
                        <p className="mt-2 text-sm text-slate-600">Select a role profile to preload credentials and route into the matching workspace.</p>
                      </div>
                      <div className="rounded-lg border border-border bg-slate-50 p-2 text-slate-500">
                        <Building2 className="h-4 w-4" />
                      </div>
                    </div>
                  </div>

                  <div className="divide-y divide-border">
                    {demoPersonas.map((persona) => (
                      <button
                        key={persona.email}
                        type="button"
                        onClick={() => applyPersona(persona.email)}
                        className={cn(
                          "flex w-full items-start justify-between gap-4 px-4 py-4 text-left transition",
                          selectedEmail === persona.email ? "bg-blue-50" : "hover:bg-slate-50",
                        )}
                      >
                        <div>
                          <div className="flex flex-wrap items-center gap-2">
                            <p className="text-sm font-medium text-slate-900">{persona.label}</p>
                            <span className="rounded-full border border-slate-200 bg-white px-2 py-0.5 font-mono text-[10px] text-slate-500">{persona.role}</span>
                          </div>
                          <p className="mt-1 text-xs text-slate-500">{persona.email}</p>
                          <p className="mt-2 text-sm leading-6 text-slate-600">{persona.summary}</p>
                        </div>
                        <ArrowRight className={cn("mt-1 h-4 w-4", selectedEmail === persona.email ? "text-blue-700" : "text-slate-400")} />
                      </button>
                    ))}
                  </div>
                </div>
              </div>
            </div>
          </section>

          <section>
            <div className="panel overflow-hidden top-rule sticky top-4">
              <div className="border-b border-border px-6 py-5">
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <p className="headline-kicker">Secure Access</p>
                    <h2 className="mt-2 text-[1.75rem] font-semibold tracking-[-0.03em] text-slate-900">Workspace Sign-In</h2>
                    <p className="mt-3 text-sm leading-7 text-slate-600">
                      Execution and management surfaces stay distinct, while authentication, workflow rules, and audit history remain shared.
                    </p>
                  </div>
                  <span className="rounded-full border border-blue-200 bg-blue-50 px-3 py-1.5 text-[11px] font-semibold uppercase tracking-[0.12em] text-blue-700">
                    live demo
                  </span>
                </div>
              </div>

              <div className="px-6 py-5">
                <div className="grid gap-3 sm:grid-cols-2">
                  {demoPersonas.slice(0, 4).map((persona) => (
                    <button
                      key={persona.email}
                      type="button"
                      onClick={() => applyPersona(persona.email)}
                      className={cn(
                        "rounded-xl border px-4 py-3 text-left transition",
                        selectedEmail === persona.email ? "border-blue-200 bg-blue-50" : "border-border bg-white hover:bg-slate-50",
                      )}
                    >
                      <p className="text-sm font-medium text-slate-900">{persona.label}</p>
                      <p className="mt-1 font-mono text-[11px] text-slate-500">{persona.email}</p>
                    </button>
                  ))}
                </div>

                <form className="mt-6 space-y-4" onSubmit={form.handleSubmit(onSubmit)}>
                  <div className="space-y-2">
                    <label className="section-label" htmlFor="email">
                      Work Email
                    </label>
                    <Input
                      id="email"
                      autoComplete="email"
                      className="h-11"
                      placeholder="name@obligra.demo"
                      {...form.register("email")}
                    />
                    {form.formState.errors.email ? <p className="text-xs text-rose-600">{form.formState.errors.email.message}</p> : null}
                  </div>

                  <div className="space-y-2">
                    <div className="flex items-center justify-between gap-2">
                      <label className="section-label" htmlFor="password">
                        Password
                      </label>
                      <p className="font-mono text-[11px] text-slate-500">All demo users: Obligra!2026</p>
                    </div>
                    <Input id="password" type="password" autoComplete="current-password" className="h-11" {...form.register("password")} />
                    {form.formState.errors.password ? (
                      <p className="text-xs text-rose-600">{form.formState.errors.password.message}</p>
                    ) : null}
                  </div>

                  {error ? (
                    <div className="rounded-lg border border-rose-200 bg-rose-50 px-4 py-3 text-sm leading-6 text-rose-700">
                      {error}
                    </div>
                  ) : null}

                  <Button type="submit" className="h-11 w-full" disabled={form.formState.isSubmitting}>
                    {form.formState.isSubmitting ? "Signing in..." : "Enter Workspace"}
                  </Button>
                </form>

                <div className="mt-6 grid gap-3 md:grid-cols-3">
                  <div className="rounded-xl border border-border bg-slate-50 px-4 py-4">
                    <p className="section-label">Execution surface</p>
                    <p className="mt-2 text-sm leading-6 text-slate-600">Status updates, cycle handling, evidence submission, exception requests.</p>
                  </div>
                  <div className="rounded-xl border border-border bg-slate-50 px-4 py-4">
                    <p className="section-label">Management surface</p>
                    <p className="mt-2 text-sm leading-6 text-slate-600">Review queues, risk dashboards, renewal posture, audit controls.</p>
                  </div>
                  <div className="rounded-xl border border-border bg-slate-50 px-4 py-4">
                    <p className="section-label">Audit posture</p>
                    <p className="mt-2 text-sm leading-6 text-slate-600">Decisions, comments, timestamps, actors, and history remain persisted.</p>
                  </div>
                </div>
              </div>
            </div>
          </section>
        </div>
      </div>
    </div>
  );
}
