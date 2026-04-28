"use client";

import React, { useState, useMemo } from "react";
import { useQuery } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { apiClient } from "@/lib/api-client";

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

function buildVehiclesQuery(filterType: string, statusFilter: string, sortField: string, sortOrder: string) {
  const args: string[] = [];
  const whereParts: string[] = [];

  if (filterType && filterType !== "All") {
    whereParts.push(`vehicleType: { eq: ${filterType} }`);
  }

  if (statusFilter === "available") {
    whereParts.push(`isActive: { eq: true }`);
  } else if (statusFilter === "unavailable") {
    whereParts.push(`isActive: { eq: false }`);
  }

  if (whereParts.length > 0) {
    args.push(`where: { ${whereParts.join(", ")} }`);
  }

  if (sortField) {
    args.push(`order: { ${sortField}: ${sortOrder} }`);
  }

  const argString = args.length > 0 ? `(${args.join(", ")})` : "";

  return `query { vehicles${argString} { id licensePlate model vehicleType buildYear isActive } }`;
}

export default function PassengerVehiclesPage() {
  const [filterType, setFilterType] = useState<string>("All");
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [sortField, setSortField] = useState<string>("model");
  const [sortOrder, setSortOrder] = useState<string>("ASC");

  const [applied, setApplied] = useState({ filterType: "All", statusFilter: "all", sortField: "model", sortOrder: "ASC" });

  const queryString = useMemo(() => buildVehiclesQuery(applied.filterType, applied.statusFilter, applied.sortField, applied.sortOrder), [applied]);

  const { data, isPending, isError } = useQuery({
    queryKey: ["passenger-vehicles", applied],
    queryFn: () => apiClient.post<GraphQlResponse>("/graphql", { query: queryString }),
  });

  const vehicles = data?.data?.vehicles ?? [];
  const errors = data?.errors ?? [];

  return (
    <Protected allowedRoles={["Passenger"]}>
      <AppShell title="Available Vehicles">
        <Card className="glass-card">
          <CardHeader>
            <CardTitle>Fleet Overview</CardTitle>
            <CardDescription>
              View the details of all our available vehicles.
            </CardDescription>
          </CardHeader>
          <CardContent>
            <div className="flex gap-2 flex-wrap mb-4">
              <div className="flex items-center gap-2">
                <span className="text-sm">Type</span>
                <Select value={filterType} onValueChange={(v) => setFilterType(v ?? "All")}>
                  <SelectTrigger className="w-36">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="All">All</SelectItem>
                    <SelectItem value="Standard">Standard</SelectItem>
                    <SelectItem value="Van">Van</SelectItem>
                    <SelectItem value="Luxury">Luxury</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div className="flex items-center gap-2">
                <span className="text-sm">Status</span>
                <Select value={statusFilter} onValueChange={(v) => setStatusFilter(v ?? "all")}>
                  <SelectTrigger className="w-36">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="all">All</SelectItem>
                    <SelectItem value="available">Available</SelectItem>
                    <SelectItem value="unavailable">Unavailable</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div className="flex items-center gap-2">
                <span className="text-sm">Sort</span>
                <Select value={sortField} onValueChange={(v) => setSortField(v ?? "model")}>
                  <SelectTrigger className="w-40">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="model">Model</SelectItem>
                    <SelectItem value="buildYear">Build Year</SelectItem>
                    <SelectItem value="licensePlate">License Plate</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div className="flex items-center gap-2">
                <span className="text-sm">Order</span>
                <Select value={sortOrder} onValueChange={(v) => setSortOrder(v ?? "ASC")}>
                  <SelectTrigger className="w-28">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="ASC">ASC</SelectItem>
                    <SelectItem value="DESC">DESC</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <button className="ml-auto rounded-md bg-primary px-3 py-1 text-white" onClick={() => setApplied({ filterType, statusFilter, sortField, sortOrder })}>
                Apply
              </button>
            </div>
            {isError || errors.length > 0 ? (
              <div className="rounded-lg border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
                Failed to load vehicles from GraphQL endpoint.
                {errors.map((error, idx) => (
                  <div key={idx} className="mt-1">{error.message}</div>
                ))}
              </div>
            ) : isPending ? (
              <div className="py-4 text-sm text-muted-foreground animate-pulse">
                Loading vehicle fleet...
              </div>
            ) : (
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>License Plate</TableHead>
                    <TableHead>Model</TableHead>
                    <TableHead>Type</TableHead>
                    <TableHead>Build Year</TableHead>
                    <TableHead>Status</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {vehicles.map((vehicle) => (
                    <TableRow key={vehicle.id}>
                      <TableCell className="font-medium">{vehicle.licensePlate}</TableCell>
                      <TableCell>{vehicle.model}</TableCell>
                      <TableCell>
                        <Badge variant="outline">{vehicle.vehicleType}</Badge>
                      </TableCell>
                      <TableCell>{vehicle.buildYear}</TableCell>
                      <TableCell>
                        {vehicle.isActive ? (
                          <Badge className="bg-emerald-500/10 text-emerald-500 hover:bg-emerald-500/20 border-emerald-500/20">
                            Available
                          </Badge>
                        ) : (
                          <Badge variant="secondary">Unavailable</Badge>
                        )}
                      </TableCell>
                    </TableRow>
                  ))}
                  {vehicles.length === 0 && (
                    <TableRow>
                      <TableCell colSpan={5} className="text-center py-6 text-muted-foreground">
                        No vehicles found in the fleet.
                      </TableCell>
                    </TableRow>
                  )}
                </TableBody>
              </Table>
            )}
          </CardContent>
        </Card>
      </AppShell>
    </Protected>
  );
}
