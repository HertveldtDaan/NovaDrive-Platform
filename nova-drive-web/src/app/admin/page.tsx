"use client";

import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { apiClient } from "@/lib/api-client";
import type { DiscountCodeResponse, SupportTicketResponse, UserResponse } from "@/lib/types";

export default function AdminHomePage() {
  const usersQuery = useQuery({
    queryKey: ["admin-users"],
    queryFn: () => apiClient.get<UserResponse[]>("/admin/users"),
  });

  const ticketsQuery = useQuery({
    queryKey: ["admin-support"],
    queryFn: () => apiClient.get<SupportTicketResponse[]>("/admin/support-tickets"),
  });

  const maintenanceQuery = useQuery({
    queryKey: ["admin-maintenance"],
    queryFn: () => apiClient.get<unknown[]>("/admin/maintenances"),
  });

  const discountQuery = useQuery({
    queryKey: ["admin-discount"],
    queryFn: () => apiClient.get<DiscountCodeResponse[]>("/admin/discount-codes"),
  });

  return (
    <Protected allowedRoles={["Admin"]}>
      <AppShell title="Admin Overview">
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="text-sm">Users</CardTitle>
              <CardDescription>/admin/users</CardDescription>
            </CardHeader>
            <CardContent className="text-3xl font-semibold text-primary">{usersQuery.data?.length ?? 0}</CardContent>
          </Card>
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="text-sm">Support Tickets</CardTitle>
              <CardDescription>/admin/support-tickets</CardDescription>
            </CardHeader>
            <CardContent className="text-3xl font-semibold text-primary">{ticketsQuery.data?.length ?? 0}</CardContent>
          </Card>
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="text-sm">Discount Codes</CardTitle>
              <CardDescription>/admin/discount-codes</CardDescription>
            </CardHeader>
            <CardContent className="text-3xl font-semibold text-primary">{discountQuery.data?.length ?? 0}</CardContent>
          </Card>
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="text-sm">Maintenance Logs</CardTitle>
              <CardDescription>/admin/maintenances</CardDescription>
            </CardHeader>
            <CardContent className="text-3xl font-semibold text-primary">{maintenanceQuery.data?.length ?? 0}</CardContent>
          </Card>
        </div>

        <div className="mt-4 grid gap-3 md:grid-cols-4">
          <Link href="/admin/users" className="glass-card rounded-xl p-4 transition hover:border-primary/70">
            <h2 className="font-medium">User Management</h2>
            <p className="mt-1 text-sm text-muted-foreground">CRUD for passenger/admin/vehicle users.</p>
          </Link>
          <Link href="/admin/vehicles" className="glass-card rounded-xl p-4 transition hover:border-primary/70">
            <h2 className="font-medium">Vehicle Module</h2>
            <p className="mt-1 text-sm text-muted-foreground">Create vehicles and inspect active fleet IDs.</p>
          </Link>
          <Link href="/admin/maintenance" className="glass-card rounded-xl p-4 transition hover:border-primary/70">
            <h2 className="font-medium">Maintenance Module</h2>
            <p className="mt-1 text-sm text-muted-foreground">Create/list/delete maintenance operations.</p>
          </Link>
          <Link href="/admin/discount-codes" className="glass-card rounded-xl p-4 transition hover:border-primary/70">
            <h2 className="font-medium">Discount Management</h2>
            <p className="mt-1 text-sm text-muted-foreground">Create and remove promotional codes.</p>
          </Link>
          <Link href="/admin/support-tickets" className="glass-card rounded-xl p-4 transition hover:border-primary/70">
            <h2 className="font-medium">Support Ops</h2>
            <p className="mt-1 text-sm text-muted-foreground">Update priority/status and resolve ticket queue.</p>
          </Link>
          <Link href="/admin/graphql" className="glass-card rounded-xl p-4 transition hover:border-primary/70">
            <h2 className="font-medium">GraphQL</h2>
            <p className="mt-1 text-sm text-muted-foreground">Query vehicles using the /graphql endpoint.</p>
          </Link>
          <Link href="/admin/monitoring" className="glass-card rounded-xl p-4 transition hover:border-primary/70">
            <h2 className="font-medium">Pulse Monitoring</h2>
            <p className="mt-1 text-sm text-muted-foreground">SignalR + snapshot telemetry demonstration.</p>
          </Link>
        </div>
      </AppShell>
    </Protected>
  );
}
