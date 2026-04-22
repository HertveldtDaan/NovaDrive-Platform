"use client";

import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { apiClient } from "@/lib/api-client";
import type { RideResponse, SupportTicketResponse } from "@/lib/types";

export default function PassengerHomePage() {
  const ridesQuery = useQuery({
    queryKey: ["rides"],
    queryFn: () => apiClient.get<RideResponse[]>("/passenger/rides"),
  });

  const openTicketsQuery = useQuery({
    queryKey: ["support"],
    queryFn: () => apiClient.get<SupportTicketResponse[]>("/admin/support-tickets"),
    retry: 0,
  });

  const rideCount = ridesQuery.data?.length ?? 0;
  const pendingPaymentCount = ridesQuery.data?.filter((ride) => ride.payment?.status === "Pending").length ?? 0;

  return (
    <Protected allowedRoles={["Passenger"]}>
      <AppShell title="Passenger Overview">
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="text-sm">Total Rides</CardTitle>
              <CardDescription>Fetched from passenger ride endpoint.</CardDescription>
            </CardHeader>
            <CardContent className="text-3xl font-semibold text-primary">{rideCount}</CardContent>
          </Card>
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="text-sm">Pending Payments</CardTitle>
              <CardDescription>Complete pending rides using pay-now.</CardDescription>
            </CardHeader>
            <CardContent className="text-3xl font-semibold text-primary">{pendingPaymentCount}</CardContent>
          </Card>
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="text-sm">Support Visibility</CardTitle>
              <CardDescription>Passenger can create and view own tickets.</CardDescription>
            </CardHeader>
            <CardContent className="text-sm text-muted-foreground">
              Admin endpoint test response: {openTicketsQuery.isError ? "Forbidden as expected" : "Accessible"}
            </CardContent>
          </Card>
        </div>

        <div className="mt-4 grid gap-3 sm:grid-cols-2">
          <Link href="/passenger/rides" className="glass-card rounded-xl p-4 transition hover:border-primary/70">
            <h2 className="font-medium">Ride Flow</h2>
            <p className="mt-1 text-sm text-muted-foreground">Request ride, update status, and trigger two-step payment.</p>
          </Link>
          <Link href="/passenger/support" className="glass-card rounded-xl p-4 transition hover:border-primary/70">
            <h2 className="font-medium">Support Flow</h2>
            <p className="mt-1 text-sm text-muted-foreground">Create ticket and verify role-aware visibility.</p>
          </Link>
        </div>
      </AppShell>
    </Protected>
  );
}
