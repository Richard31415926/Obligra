"use client";
// Present the current user's operational alerts and read-state controls.

import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { EmptyState } from "@/components/workspace/empty-state";
import { StatusPill } from "@/components/workspace/status-pill";
import { formatDate } from "@/lib/utils";
import { useAuth } from "@/lib/auth-context";
import { api } from "@/lib/api";

export default function OperationsNotificationsPage() {
  const { state } = useAuth();
  const queryClient = useQueryClient();

  const [unreadOnly, setUnreadOnly] = useState(false);
  const [page, setPage] = useState(1);

  const params = useMemo(() => {
    const next = new URLSearchParams();
    next.set("page", String(page));
    next.set("pageSize", "20");
    if (unreadOnly) {
      next.set("unreadOnly", "true");
    }
    return next;
  }, [page, unreadOnly]);

  const notificationsQuery = useQuery({
    queryKey: ["notifications", page, unreadOnly],
    queryFn: () => api.notifications(state?.token ?? "", params),
    enabled: Boolean(state?.token),
  });

  const markReadMutation = useMutation({
    mutationFn: (id: string) => api.markNotificationRead(state?.token ?? "", id),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["notifications"] });
    },
  });

  const markAllMutation = useMutation({
    mutationFn: () => api.markAllNotificationsRead(state?.token ?? ""),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["notifications"] });
    },
  });

  return (
    <div className="space-y-5">
      <div>
        <p className="headline-kicker">Operations</p>
        <h1 className="display-title text-4xl leading-none text-slate-900">Notification Center</h1>
        <p className="mt-1 text-sm text-slate-600">Due reminders, overdue alerts, evidence review requests, and renewal notices.</p>
      </div>

      <Card>
        <CardHeader>
          <div className="flex flex-wrap items-center justify-between gap-2">
            <CardTitle>Inbox</CardTitle>
            <div className="flex items-center gap-2">
              <label className="inline-flex items-center gap-2 rounded-md border border-border px-3 py-2 text-xs text-slate-600">
                <input
                  type="checkbox"
                  checked={unreadOnly}
                  onChange={(event) => {
                    setPage(1);
                    setUnreadOnly(event.target.checked);
                  }}
                />
                Unread only
              </label>

              <Button variant="secondary" onClick={() => markAllMutation.mutate()} disabled={markAllMutation.isPending}>
                Mark All Read
              </Button>
            </div>
          </div>
        </CardHeader>
        <CardContent>
          {notificationsQuery.isLoading ? <p className="text-sm text-muted-foreground">Loading notifications...</p> : null}
          {notificationsQuery.isError ? <p className="text-sm text-rose-600">Failed to load notifications.</p> : null}

          {notificationsQuery.data?.items.length ? (
            <div className="space-y-2">
              {notificationsQuery.data.items.map((item) => (
                <div key={item.id} className="rounded-lg border border-border/60 bg-slate-50 p-3">
                  <div className="flex flex-wrap items-start justify-between gap-2">
                    <div>
                      <p className="text-sm font-medium text-slate-900">{item.title}</p>
                      <p className="mt-1 text-xs text-slate-600">{item.message}</p>
                    </div>
                    <div className="flex items-center gap-2">
                      <StatusPill value={item.type} />
                      <StatusPill value={item.isRead ? "Approved" : "Pending"} />
                    </div>
                  </div>

                  <div className="mt-2 flex flex-wrap items-center justify-between gap-2 text-xs text-muted-foreground">
                    <p>
                      {formatDate(item.createdAt)}
                      {item.dueAt ? ` · Due ${formatDate(item.dueAt)}` : ""}
                      {` · ${item.resourceType} ${item.resourceId.slice(0, 8)}`}
                    </p>
                    {!item.isRead ? (
                      <Button variant="secondary" className="h-8" onClick={() => markReadMutation.mutate(item.id)}>
                        Mark Read
                      </Button>
                    ) : null}
                  </div>
                </div>
              ))}
            </div>
          ) : (
            !notificationsQuery.isLoading && <EmptyState title="No notifications" description="Your in-app reminders will appear here." />
          )}

          {notificationsQuery.data ? (
            <div className="mt-4 flex items-center justify-between text-sm text-slate-600">
              <p>
                Page {notificationsQuery.data.page} of {notificationsQuery.data.totalPages}
              </p>
              <div className="space-x-2">
                <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((current) => current - 1)}>
                  Previous
                </Button>
                <Button
                  variant="secondary"
                  disabled={page >= notificationsQuery.data.totalPages}
                  onClick={() => setPage((current) => current + 1)}
                >
                  Next
                </Button>
              </div>
            </div>
          ) : null}
        </CardContent>
      </Card>
    </div>
  );
}
