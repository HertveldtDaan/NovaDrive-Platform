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
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { cn } from "@/lib/utils";
import { apiClient } from "@/lib/api-client";
import type { AdminVehicleCreateResponse, VehicleType } from "@/lib/types";

interface GraphQlVehicle {
  id: number;
  vin: string;
  licensePlate: string;
  model: string;
  vehicleType: string;
  buildYear: number;
  isActive: boolean;
}

interface GraphQlResponse {
  data?: {
    vehicles?: GraphQlVehicle[];
  };
  errors?: Array<{ message: string }>;
}

const VEHICLES_QUERY = `query {
  vehicles(order: { model: ASC }) {
    id
    vin
    licensePlate
    model
    vehicleType
    buildYear
    isActive
  }
}`;

export default function AdminVehiclesPage() {
  const queryClient = useQueryClient();
  const [vin, setVin] = useState("1HGCM82633A123456");
  const [licensePlate, setLicensePlate] = useState("ND-001");
  const [model, setModel] = useState("Nova One");
  const [vehicleType, setVehicleType] = useState<VehicleType>("Standard");
  const [buildYear, setBuildYear] = useState("2024");
  const [isActive, setIsActive] = useState("true");
  
  const [editingId, setEditingId] = useState<number | null>(null);
  const [editVin, setEditVin] = useState("");
  const [editLicensePlate, setEditLicensePlate] = useState("");
  const [editModel, setEditModel] = useState("");
  const [editVehicleType, setEditVehicleType] = useState<VehicleType>("Standard");
  const [editBuildYear, setEditBuildYear] = useState("");
  const [editIsActive, setEditIsActive] = useState("true");

  const fleetQuery = useQuery({
    queryKey: ["admin-vehicles-graphql"],
    queryFn: () => apiClient.post<GraphQlResponse>("/graphql", { query: VEHICLES_QUERY }),
  });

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
      queryClient.invalidateQueries({ queryKey: ["admin-vehicles-graphql"] });
      setVin("1HGCM82633A123456");
      setLicensePlate("ND-001");
      setModel("Nova One");
      setVehicleType("Standard");
      setBuildYear("2024");
      setIsActive("true");
    },
  });

  const updateMutation = useMutation({
    mutationFn: (id: number) =>
      apiClient.put<AdminVehicleCreateResponse>(`/admin/vehicles/${id}`, {
        vin: editVin,
        licensePlate: editLicensePlate,
        model: editModel,
        vehicleType: editVehicleType,
        buildYear: Number(editBuildYear),
        isActive: editIsActive === "true",
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["active-vehicle-ids"] });
      queryClient.invalidateQueries({ queryKey: ["admin-vehicles-graphql"] });
      setEditingId(null);
      setEditVin("");
      setEditLicensePlate("");
      setEditModel("");
      setEditVehicleType("Standard");
      setEditBuildYear("");
      setEditIsActive("true");
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => apiClient.delete<void>(`/admin/vehicles/${id}`),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["active-vehicle-ids"] });
      queryClient.invalidateQueries({ queryKey: ["admin-vehicles-graphql"] });
    },
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    createMutation.mutate();
  }

  function startEdit(vehicle: GraphQlVehicle) {
    setEditingId(vehicle.id);
    setEditVin(vehicle.vin);
    setEditLicensePlate(vehicle.licensePlate);
    setEditModel(vehicle.model);
    setEditVehicleType(vehicle.vehicleType as VehicleType);
    setEditBuildYear(vehicle.buildYear.toString());
    setEditIsActive(vehicle.isActive ? "true" : "false");
  }

  function cancelEdit() {
    setEditingId(null);
  }

  function submitEdit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (editingId !== null) {
      updateMutation.mutate(editingId);
    }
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
                <Button type="submit" className="w-full" disabled={createMutation.isPending}>
                  {createMutation.isPending ? "Creating..." : "Create Vehicle"}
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
              <CardTitle>Fleet Management</CardTitle>
              <CardDescription>GraphQL Fleet Overview</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              {fleetQuery.isError || (fleetQuery.data?.errors && fleetQuery.data.errors.length > 0) ? (
                <div className="rounded-lg border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
                  Failed to load vehicles from GraphQL endpoint.
                  {fleetQuery.data?.errors?.map((error, idx) => (
                    <div key={idx} className="mt-1">{error.message}</div>
                  ))}
                </div>
              ) : fleetQuery.isPending ? (
                <div className="py-4 text-sm text-muted-foreground animate-pulse">
                  Loading vehicle fleet...
                </div>
              ) : (
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>ID</TableHead>
                      <TableHead>VIN</TableHead>
                      <TableHead>Plate</TableHead>
                      <TableHead>Model</TableHead>
                      <TableHead>Type</TableHead>
                      <TableHead>Year</TableHead>
                      <TableHead>Status</TableHead>
                      <TableHead>Actions</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {fleetQuery.data?.data?.vehicles?.map((vehicle) => (
                      <TableRow key={vehicle.id} className={editingId === vehicle.id ? "bg-blue-50/30" : ""}>
                        <TableCell>{vehicle.id}</TableCell>
                        <TableCell className="font-mono text-xs">{editingId === vehicle.id ? <Input value={editVin} onChange={(e) => setEditVin(e.target.value)} className="text-xs" /> : vehicle.vin}</TableCell>
                        <TableCell className="font-medium">{editingId === vehicle.id ? <Input value={editLicensePlate} onChange={(e) => setEditLicensePlate(e.target.value)} /> : vehicle.licensePlate}</TableCell>
                        <TableCell>{editingId === vehicle.id ? <Input value={editModel} onChange={(e) => setEditModel(e.target.value)} /> : vehicle.model}</TableCell>
                        <TableCell>
                          {editingId === vehicle.id ? (
                            <Select value={editVehicleType} onValueChange={(value) => setEditVehicleType(value as VehicleType)}>
                              <SelectTrigger className="w-24">
                                <SelectValue />
                              </SelectTrigger>
                              <SelectContent>
                                <SelectItem value="Standard">Standard</SelectItem>
                                <SelectItem value="Van">Van</SelectItem>
                                <SelectItem value="Luxury">Luxury</SelectItem>
                              </SelectContent>
                            </Select>
                          ) : (
                            <Badge variant="outline">{vehicle.vehicleType}</Badge>
                          )}
                        </TableCell>
                        <TableCell>{editingId === vehicle.id ? <Input value={editBuildYear} onChange={(e) => setEditBuildYear(e.target.value)} className="w-20" /> : vehicle.buildYear}</TableCell>
                        <TableCell>
                          {editingId === vehicle.id ? (
                            <Select value={editIsActive} onValueChange={(value) => setEditIsActive(value ?? "true")}>
                              <SelectTrigger className="w-24">
                                <SelectValue />
                              </SelectTrigger>
                              <SelectContent>
                                <SelectItem value="true">Active</SelectItem>
                                <SelectItem value="false">Inactive</SelectItem>
                              </SelectContent>
                            </Select>
                          ) : vehicle.isActive ? (
                            <Badge className="bg-emerald-500/10 text-emerald-500 border-emerald-500/20">
                              Active
                            </Badge>
                          ) : (
                            <Badge variant="secondary">Inactive</Badge>
                          )}
                        </TableCell>
                        <TableCell className="space-x-2">
                          {editingId === vehicle.id ? (
                            <>
                              <Button
                                size="sm"
                                variant="default"
                                onClick={() => submitEdit({ preventDefault: () => {} } as FormEvent<HTMLFormElement>)}
                                disabled={updateMutation.isPending}
                              >
                                {updateMutation.isPending ? "Saving..." : "Save"}
                              </Button>
                              <Button
                                size="sm"
                                variant="outline"
                                onClick={cancelEdit}
                                disabled={updateMutation.isPending}
                              >
                                Cancel
                              </Button>
                              {updateMutation.isError && (
                                <div className="mt-1 text-xs text-destructive">
                                  {String(updateMutation.error)}
                                </div>
                              )}
                            </>
                          ) : (
                            <>
                              <Button
                                size="sm"
                                variant="outline"
                                onClick={() => startEdit(vehicle)}
                              >
                                Edit
                              </Button>
                              <Button
                                size="sm"
                                variant="destructive"
                                onClick={() => deleteMutation.mutate(vehicle.id)}
                                disabled={deleteMutation.isPending}
                              >
                                {deleteMutation.isPending ? "Deleting..." : "Delete"}
                              </Button>
                            </>
                          )}
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              )}
            </CardContent>
          </Card>
        </div>
      </AppShell>
    </Protected>
  );
}
