"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Badge } from "@/components/ui/badge";
import { Button, buttonVariants } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { cn } from "@/lib/utils";
import { apiClient } from "@/lib/api-client";
import type { AdminVehicleCreateResponse, VehicleType } from "@/lib/types";

export default function AdminVehiclesPage() {
  const queryClient = useQueryClient();
  const [vin, setVin] = useState("1HGCM82633A123456");
  const [licensePlate, setLicensePlate] = useState("ND-001");
  const [model, setModel] = useState("Nova One");
  const [vehicleType, setVehicleType] = useState<VehicleType>("Standard");
  const [buildYear, setBuildYear] = useState("2024");
  const [isActive, setIsActive] = useState("true");

  const activeIdsQuery = useQuery({
    queryKey: ["active-vehicle-ids"],
    queryFn: () => apiClient.get<number[]>("/admin/vehicles/active-ids"),
  });

  const createMutation = useMutation({
    mutationFn: () =>
      apiClient.post<AdminVehicleCreateResponse>("/admin/vehicles", {
        vin,
        licensePlate,
        model,
        vehicleType,
        buildYear: Number(buildYear),
        isActive: isActive === "true",
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["active-vehicle-ids"] });
      setVin("");
      setLicensePlate("");
      setModel("");
    },
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    createMutation.mutate();
  }

  return (
    <Protected allowedRoles={["Admin"]}>
      <AppShell title="Vehicle Management">
        <div className="grid gap-4 lg:grid-cols-[0.9fr,1.1fr]">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Create Vehicle</CardTitle>
              <CardDescription>POST /admin/vehicles (AdminOnly)</CardDescription>
            </CardHeader>
            <CardContent>
              <form onSubmit={submit} className="space-y-3">
                <div className="space-y-2">
                  <Label>VIN</Label>
                  <Input value={vin} onChange={(event) => setVin(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>License Plate</Label>
                  <Input value={licensePlate} onChange={(event) => setLicensePlate(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Model</Label>
                  <Input value={model} onChange={(event) => setModel(event.target.value)} required />
                </div>
                <div className="grid grid-cols-2 gap-3">
                  <div className="space-y-2">
                    <Label>Vehicle Type</Label>
                    <Select value={vehicleType} onValueChange={(value) => setVehicleType((value ?? "Standard") as VehicleType)}>
                      <SelectTrigger>
                        <SelectValue />
                      </SelectTrigger>
                      <SelectContent>
                        <SelectItem value="Standard">Standard</SelectItem>
                        <SelectItem value="Van">Van</SelectItem>
                        <SelectItem value="Luxury">Luxury</SelectItem>
                      </SelectContent>
                    </Select>
                  </div>
                  <div className="space-y-2">
                    <Label>Build Year</Label>
                    <Input value={buildYear} onChange={(event) => setBuildYear(event.target.value)} required />
                  </div>
                </div>
                <div className="space-y-2">
                  <Label>Active</Label>
                  <Select value={isActive} onValueChange={(value) => setIsActive(value ?? "true")}>
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="true">Active</SelectItem>
                      <SelectItem value="false">Inactive</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
                <Button className="w-full" disabled={createMutation.isPending}>
                  {createMutation.isPending ? "Creating..." : "Create Vehicle"}
                </Button>
              </form>
            </CardContent>
          </Card>

          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Active Fleet IDs</CardTitle>
              <CardDescription>GET /admin/vehicles/active-ids</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              <div className="flex flex-wrap gap-2">
                {activeIdsQuery.data?.map((id) => (
                  <Badge key={id} variant="outline">
                    Vehicle #{id}
                  </Badge>
                ))}
                {!activeIdsQuery.data?.length && (
                  <span className="text-sm text-muted-foreground">No active vehicles detected.</span>
                )}
              </div>

              <div className="rounded-lg border border-border/70 bg-background/70 p-3 text-sm text-muted-foreground">
                Detailed vehicle listing is demonstrated through GraphQL endpoint integration.
              </div>

              <Link
                href="/admin/graphql"
                className={cn(buttonVariants({ variant: "outline" }), "w-full")}
              >
                Open GraphQL Vehicle View
              </Link>
            </CardContent>
          </Card>
        </div>
      </AppShell>
    </Protected>
  );
}
