"use client";
// Wrap execution routes in their shared workspace frame.

import { AuthGuard } from "@/components/workspace/auth-guard";
import { OperationsShell } from "@/components/layout/operations-shell";

export default function OperationsLayout({ children }: { children: React.ReactNode }) {
  return (
    <AuthGuard requiredPermission="obligations.read">
      <OperationsShell>{children}</OperationsShell>
    </AuthGuard>
  );
}
