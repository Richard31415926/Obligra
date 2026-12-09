"use client";
// Handle client-side session redirects; API policies remain the authorization boundary.

import { useEffect, type PropsWithChildren } from "react";
import { useRouter } from "next/navigation";
import { useAuth } from "@/lib/auth-context";

type AuthGuardProps = PropsWithChildren<{
  rolePrefix?: "PLATFORM_ADMIN" | "LEGAL_MANAGER" | "PROCUREMENT_MANAGER" | "CONTRACT_OWNER" | "OBLIGATION_OWNER" | "REVIEWER" | "READ_ONLY_AUDITOR";
  requiredPermission?: string;
}>;

export function AuthGuard({ children, rolePrefix, requiredPermission }: AuthGuardProps) {
  const router = useRouter();
  const { state, isLoading, hasPermission } = useAuth();

  useEffect(() => {
    if (isLoading) {
      return;
    }

    if (!state) {
      router.replace("/login");
      return;
    }

    if (rolePrefix && !state.user.roles.includes(rolePrefix)) {
      router.replace("/operations");
      return;
    }

    if (requiredPermission && !hasPermission(requiredPermission)) {
      router.replace("/operations");
    }
  }, [state, isLoading, rolePrefix, requiredPermission, hasPermission, router]);

  if (isLoading || !state) {
    return (
      <div className="flex min-h-[50vh] items-center justify-center text-sm text-muted-foreground">
        Loading workspace...
      </div>
    );
  }

  return <>{children}</>;
}
