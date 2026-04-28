"use client";

import { useMemo, useState } from "react";
// SignalR removed: using REST snapshot and polling only
import { useQuery } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { env } from "@/lib/env";
import { apiClient } from "@/lib/api-client";
import type { PulseDiagnostic, PulseSnapshot, PulseTelemetry } from "@/lib/types";

// Live event types removed (SignalR disabled)

export default function AdminMonitoringPage() {
  const [vehicleId, setVehicleId] = useState("1");
  const [signalrStatus] = useState("Disabled");

  const snapshotQuery = useQuery({
    queryKey: ["pulse-snapshot", vehicleId],
    queryFn: () => apiClient.get<PulseSnapshot>(`/admin/pulse/snapshot/${vehicleId}`),
    enabled: Boolean(vehicleId),
  });

  const telemetryQuery = useQuery({
    queryKey: ["pulse-telemetry", vehicleId],
    queryFn: () => apiClient.get<PulseTelemetry[]>(`/admin/pulse/telemetry/${vehicleId}?count=10`),
    enabled: Boolean(vehicleId),
    refetchInterval: 15000,
  });

  const diagnosticsQuery = useQuery({
    queryKey: ["pulse-diagnostics", vehicleId],
    queryFn: () => apiClient.get<PulseDiagnostic[]>(`/admin/pulse/diagnostics/${vehicleId}?count=10`),
    enabled: Boolean(vehicleId),
    refetchInterval: 15000,
  });
  const latestTelemetry = snapshotQuery.data?.latestTelemetry;

  return (
    <Protected allowedRoles={["Admin"]}>
      <AppShell title="Vehicle Monitoring">
        <div className="grid gap-4 lg:grid-cols-[0.7fr,1.3fr]">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Vehicle Controls</CardTitle>
              <CardDescription>REST snapshot</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              <div className="space-y-2">
                <Label>Vehicle ID</Label>
                <Input value={vehicleId} onChange={(event) => setVehicleId(event.target.value)} />
              </div>
              <div className="rounded-lg border border-border/70 p-3 text-sm text-muted-foreground">
                Latest telemetry source: REST Snapshot
              </div>
            </CardContent>
          </Card>

          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Latest Snapshot</CardTitle>
              <CardDescription>/admin/pulse/snapshot/{vehicleId}</CardDescription>
            </CardHeader>
            <CardContent className="grid gap-3 sm:grid-cols-2">
              <div className="rounded-lg border border-border/70 p-3">
                <p className="text-xs text-muted-foreground">Speed</p>
                <p className="text-2xl font-semibold text-primary">{latestTelemetry?.speedKph ?? 0} km/h</p>
              </div>
              <div className="rounded-lg border border-border/70 p-3">
                <p className="text-xs text-muted-foreground">Battery</p>
                <p className="text-2xl font-semibold text-primary">{latestTelemetry?.batteryPercentage ?? 0}%</p>
              </div>
              <div className="rounded-lg border border-border/70 p-3 sm:col-span-2">
                <p className="text-xs text-muted-foreground">Coordinates</p>
                <p className="text-sm text-foreground">
                  {latestTelemetry?.latitude ?? "-"}, {latestTelemetry?.longitude ?? "-"}
                </p>
              </div>
            </CardContent>
          </Card>
        </div>

        <div className="mt-4 grid gap-4 lg:grid-cols-2">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Telemetry Feed</CardTitle>
              <CardDescription>REST list</CardDescription>
            </CardHeader>
            <CardContent className="space-y-2 text-sm">
              {(telemetryQuery.data ?? []).map((event, idx) => (
                <div key={`${event.timestampUtc}-${idx}`} className="rounded-lg border border-border/70 p-2">
                  <div className="flex items-center justify-between">
                    <span>{event.vehicleId}</span>
                    <Badge variant="outline">{new Date(event.timestampUtc).toLocaleTimeString()}</Badge>
                  </div>
                  <p className="text-muted-foreground">{event.speedKph} km/h | {event.batteryPercentage}% battery</p>
                </div>
              ))}
            </CardContent>
          </Card>

          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Diagnostic Feed</CardTitle>
              <CardDescription>Criticality and sensor stream</CardDescription>
            </CardHeader>
            <CardContent className="space-y-2 text-sm">
              {(diagnosticsQuery.data ?? []).map((event, idx) => (
                <div key={`${event.timestampUtc}-${idx}`} className="rounded-lg border border-border/70 p-2">
                  <div className="flex items-center justify-between">
                    <span>{event.sensorType}</span>
                    <Badge variant={event.severity === "Critical" ? "destructive" : "outline"}>{event.severity}</Badge>
                  </div>
                  <p className="text-muted-foreground">{event.errorCode}</p>
                </div>
              ))}
            </CardContent>
          </Card>
        </div>
      </AppShell>
    </Protected>
  );
}
