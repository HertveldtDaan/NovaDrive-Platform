"use client";

import { FormEvent, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { apiClient } from "@/lib/api-client";
import type { MaintenanceResponse } from "@/lib/types";

export default function AdminMaintenancePage() {
  const queryClient = useQueryClient();
  const [vehicleId, setVehicleId] = useState("1");
  const [serviceDate, setServiceDate] = useState(new Date().toISOString());
  const [description, setDescription] = useState("Routine check");
  const [technicianName, setTechnicianName] = useState("Tech Nova");
  const [cost, setCost] = useState("125");
  const [nextServiceMileage, setNextServiceMileage] = useState("50000");

  const listQuery = useQuery({
    queryKey: ["admin-maintenance"],
    queryFn: () => apiClient.get<MaintenanceResponse[]>("/admin/maintenances"),
  });

  const createMutation = useMutation({
    mutationFn: () =>
      apiClient.post<MaintenanceResponse>("/admin/maintenances", {
        vehicleId: Number(vehicleId),
        serviceDate,
        description,
        technicianName,
        cost: Number(cost),
        nextServiceMileage: Number(nextServiceMileage),
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin-maintenance"] }),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => apiClient.delete<void>(`/admin/maintenances/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin-maintenance"] }),
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    createMutation.mutate();
  }

  return (
    <Protected allowedRoles={["Admin"]}>
      <AppShell title="Maintenance Operations">
        <div className="grid gap-4 lg:grid-cols-[0.9fr,1.1fr]">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Create Maintenance</CardTitle>
              <CardDescription>POST /admin/maintenances</CardDescription>
            </CardHeader>
            <CardContent>
              <form className="space-y-3" onSubmit={submit}>
                <div className="space-y-2">
                  <Label>Vehicle ID</Label>
                  <Input value={vehicleId} onChange={(event) => setVehicleId(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Service Date (ISO)</Label>
                  <Input value={serviceDate} onChange={(event) => setServiceDate(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Description</Label>
                  <Input value={description} onChange={(event) => setDescription(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Technician Name</Label>
                  <Input value={technicianName} onChange={(event) => setTechnicianName(event.target.value)} required />
                </div>
                <div className="grid grid-cols-2 gap-3">
                  <div className="space-y-2">
                    <Label>Cost</Label>
                    <Input value={cost} onChange={(event) => setCost(event.target.value)} required />
                  </div>
                  <div className="space-y-2">
                    <Label>Next Service Mileage</Label>
                    <Input
                      value={nextServiceMileage}
                      onChange={(event) => setNextServiceMileage(event.target.value)}
                      required
                    />
                  </div>
                </div>
                <Button type="submit" className="w-full" disabled={createMutation.isPending}>
                  {createMutation.isPending ? "Creating..." : "Create Maintenance"}
                </Button>
                {createMutation.isError && (
                  <div className="mt-2 rounded bg-destructive/10 p-2 text-sm text-destructive border border-destructive/20 text-center">
                    {String(createMutation.error)}
                  </div>
                )}
              </form>
            </CardContent>
          </Card>

          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Maintenance Logs</CardTitle>
              <CardDescription>GET + DELETE maintenance flow</CardDescription>
            </CardHeader>
            <CardContent>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>ID</TableHead>
                    <TableHead>Vehicle</TableHead>
                    <TableHead>Date</TableHead>
                    <TableHead>Description</TableHead>
                    <TableHead>Action</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {listQuery.data?.map((item) => (
                    <TableRow key={item.id}>
                      <TableCell>{item.id}</TableCell>
                      <TableCell>{item.vehicleId}</TableCell>
                      <TableCell>{new Date(item.serviceDate).toLocaleDateString()}</TableCell>
                      <TableCell>{item.description}</TableCell>
                      <TableCell>
                        <Button
                          size="sm"
                          variant="destructive"
                          onClick={() => deleteMutation.mutate(item.id)}
                          disabled={deleteMutation.isPending}
                        >
                          Delete
                        </Button>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>
        </div>
      </AppShell>
    </Protected>
  );
}
