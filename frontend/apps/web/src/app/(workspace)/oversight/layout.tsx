"use client";
// Wrap management routes in the oversight navigation and layout.

import { AuthGuard } from "@/components/workspace/auth-guard";
import { OversightShell } from "@/components/layout/oversight-shell";

export default function OversightLayout({ children }: { children: React.ReactNode }) {
  return (
    <AuthGuard>
      <OversightShell>{children}</OversightShell>
    </AuthGuard>
  );
}
