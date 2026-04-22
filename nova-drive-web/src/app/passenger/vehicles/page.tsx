"use client";

import { useQuery } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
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

export default function PassengerVehiclesPage() {
  const { data, isPending, isError } = useQuery({
    queryKey: ["passenger-vehicles"],
    queryFn: () => apiClient.post<GraphQlResponse>("/graphql", { query: VEHICLES_QUERY }),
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
                    <TableHead>VIN</TableHead>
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
                      <TableCell className="font-mono text-xs">{vehicle.vin}</TableCell>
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
                          <Badge variant="secondary">Maintenance</Badge>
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
