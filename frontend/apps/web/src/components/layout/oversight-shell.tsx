"use client";
// Keep portfolio and approval navigation distinct from operational execution.

import Link from "next/link";
import { usePathname } from "next/navigation";
import { Bell, Eye, FileBarChart2, Gavel, LayoutDashboard, LogOut, RotateCw } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { useAuth } from "@/lib/auth-context";

const nav = [
  { href: "/oversight", label: "Risk Dashboard", icon: LayoutDashboard, permission: "dashboard.read" },
  { href: "/oversight/evidence-reviews", label: "Evidence Reviews", icon: Eye, permission: "evidence.review" },
  { href: "/oversight/exceptions", label: "Exceptions", icon: Gavel, permission: "exceptions.review" },
  { href: "/oversight/renewals", label: "Renewals", icon: RotateCw, permission: "renewals.read" },
  { href: "/oversight/audit", label: "Audit & History", icon: FileBarChart2, permission: "audit.read" },
  { href: "/operations/notifications", label: "Notifications", icon: Bell, permission: "notifications.read" },
];

export function OversightShell({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const { state, logout, hasPermission } = useAuth();

  const filteredNav = nav.filter((item) => hasPermission(item.permission));

  return (
    <div className="app-shell">
      <div className="mx-auto grid max-w-[1700px] grid-cols-12 gap-4 px-4 py-4 sm:px-6 lg:py-6">
        <aside className="col-span-12 lg:col-span-3 xl:col-span-2">
          <div className="panel sticky top-4 overflow-hidden">
            <div className="border-b border-border bg-slate-900 px-5 py-4 text-white">
              <div className="flex items-center gap-3">
                <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-white text-sm font-semibold text-slate-900">OB</div>
                <div>
                  <p className="text-sm font-semibold">Obligra</p>
                  <p className="text-xs text-slate-300">Oversight Console</p>
                </div>
              </div>
              <div className="mt-4 rounded-xl border border-slate-700 bg-slate-800 px-3 py-3 text-xs leading-5 text-slate-200">
                Portfolio risk, renewal exposure, audit replay, and reviewer control points.
              </div>
            </div>

            <div className="px-3 py-3">
              <p className="px-2 text-[11px] font-semibold uppercase tracking-[0.12em] text-slate-500">Governance menu</p>
              <nav className="mt-3 space-y-1.5">
                {filteredNav.map((item) => {
                  const active = pathname === item.href || pathname.startsWith(`${item.href}/`);
                  const Icon = item.icon;
                  return (
                    <Link
                      key={item.href}
                      href={item.href}
                      className={cn(
                        "flex items-center gap-3 rounded-xl border px-3 py-3 text-sm transition",
                        active
                          ? "border-slate-900 bg-slate-900 text-white"
                          : "border-transparent text-slate-600 hover:border-border hover:bg-slate-50 hover:text-slate-900",
                      )}
                    >
                      <Icon className="h-4 w-4" />
                      {item.label}
                    </Link>
                  );
                })}
              </nav>
            </div>

            <div className="border-t border-border px-4 py-4">
              <p className="text-sm font-medium text-slate-900">{state?.user.fullName}</p>
              <p className="mt-1 text-xs leading-5 text-slate-500">{state?.user.roles.join(" • ")}</p>
              <div className="mt-3 grid grid-cols-2 gap-2 text-xs">
                <div className="rounded-lg border border-border bg-slate-50 px-3 py-2 text-slate-600">
                  Mode
                  <p className="mt-1 font-medium text-slate-900">Oversight</p>
                </div>
                <div className="rounded-lg border border-border bg-slate-50 px-3 py-2 text-slate-600">
                  Audit
                  <p className="mt-1 font-medium text-slate-900">Persisted</p>
                </div>
              </div>
              <Button className="mt-4 w-full justify-start" variant="ghost" onClick={logout}>
                <LogOut className="h-4 w-4" /> Sign Out
              </Button>
            </div>
          </div>
        </aside>

        <main className="col-span-12 lg:col-span-9 xl:col-span-10">
          <div className="panel mb-4 flex flex-wrap items-center justify-between gap-3 px-5 py-4">
            <div>
              <p className="text-[11px] font-semibold uppercase tracking-[0.12em] text-slate-500">Management Console</p>
              <p className="mt-1 text-sm text-slate-600">Oversight surface for legal, procurement, platform administration, and audit-facing roles.</p>
            </div>
            <div className="flex items-center gap-2 text-xs text-slate-600">
              <span className="rounded-full border border-border bg-slate-50 px-3 py-1.5">Portfolio: Active</span>
              <span className="rounded-full border border-border bg-slate-50 px-3 py-1.5">Controls: Enforced</span>
            </div>
          </div>
          <div className="pb-10">{children}</div>
        </main>
      </div>
    </div>
  );
}
