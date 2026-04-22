"use client";

import { useEffect, useMemo, useState } from "react";
import * as signalR from "@microsoft/signalr";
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

interface LiveTelemetryEvent {
  vehicleId: string;
  timestampUtc: string;
  latitude: number;
  longitude: number;
  speedKph: number;
  batteryPercentage: number;
  hardwareTemperatureCelsius: number;
}

interface LiveDiagnosticEvent {
  vehicleId: string;
  timestampUtc: string;
  sensorType: string;
  errorCode: string;
  severity: string;
  rawDataJson: string;
}

export default function AdminMonitoringPage() {
  const [vehicleId, setVehicleId] = useState("1");
  const [liveTelemetry, setLiveTelemetry] = useState<LiveTelemetryEvent[]>([]);
  const [liveDiagnostics, setLiveDiagnostics] = useState<LiveDiagnosticEvent[]>([]);
  const [signalrStatus, setSignalrStatus] = useState("Connecting...");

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

  useEffect(() => {
    const connection = new signalR.HubConnectionBuilder()
      .withUrl(env.signalRHubUrl)
      .withAutomaticReconnect()
      .build();

    connection.on("TelemetryReceived", (event: LiveTelemetryEvent) => {
      setLiveTelemetry((prev) => [event, ...prev].slice(0, 15));
    });

    connection.on("DiagnosticReceived", (event: LiveDiagnosticEvent) => {
      setLiveDiagnostics((prev) => [event, ...prev].slice(0, 15));
    });

    connection
      .start()
      .then(() => setSignalrStatus("Connected"))
      .catch(() => setSignalrStatus("Unavailable (using REST fallback)"));

    return () => {
      connection.stop().catch(() => undefined);
    };
  }, []);

  const latestTelemetry = useMemo(() => liveTelemetry[0] ?? snapshotQuery.data?.latestTelemetry, [liveTelemetry, snapshotQuery.data]);

  return (
    <Protected allowedRoles={["Admin"]}>
      <AppShell title="Vehicle Monitoring">
        <div className="grid gap-4 lg:grid-cols-[0.7fr,1.3fr]">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Vehicle Controls</CardTitle>
              <CardDescription>SignalR-first with automatic REST snapshot fallback.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              <div className="space-y-2">
                <Label>Vehicle ID</Label>
                <Input value={vehicleId} onChange={(event) => setVehicleId(event.target.value)} />
              </div>
              <div className="rounded-lg border border-border/70 p-3 text-sm text-muted-foreground">
                SignalR Hub status: <span className="font-medium text-primary">{signalrStatus}</span>
              </div>
              <div className="rounded-lg border border-border/70 p-3 text-sm text-muted-foreground">
                Latest telemetry source: {liveTelemetry.length > 0 ? "Live SignalR" : "REST Snapshot"}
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
              <CardDescription>Live SignalR + REST list fallback</CardDescription>
            </CardHeader>
            <CardContent className="space-y-2 text-sm">
              {(liveTelemetry.length > 0 ? liveTelemetry : telemetryQuery.data ?? []).map((event, idx) => (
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
              {(liveDiagnostics.length > 0 ? liveDiagnostics : diagnosticsQuery.data ?? []).map((event, idx) => (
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
