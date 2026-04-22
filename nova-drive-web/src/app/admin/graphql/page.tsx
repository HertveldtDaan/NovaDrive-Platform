"use client";

import { FormEvent, useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Textarea } from "@/components/ui/textarea";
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

const defaultQuery = `query {
  vehicles(order: { buildYear: DESC }) {
    id
    vin
    licensePlate
    model
    vehicleType
    buildYear
    isActive
  }
}`;

export default function AdminGraphQlPage() {
  const [query, setQuery] = useState(defaultQuery);

  const runQueryMutation = useMutation({
    mutationFn: () => apiClient.post<GraphQlResponse>("/graphql", { query }),
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    runQueryMutation.mutate();
  }

  const vehicles = runQueryMutation.data?.data?.vehicles ?? [];
  const errors = runQueryMutation.data?.errors ?? [];

  return (
    <Protected allowedRoles={["Admin"]}>
      <AppShell title="GraphQL Vehicle Query">
        <div className="grid gap-4 lg:grid-cols-[0.9fr,1.1fr]">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>GraphQL Playground</CardTitle>
              <CardDescription>POST /graphql with role-protected bearer token.</CardDescription>
            </CardHeader>
            <CardContent>
              <form onSubmit={submit} className="space-y-3">
                <Textarea className="min-h-64" value={query} onChange={(event) => setQuery(event.target.value)} />
                <Button className="w-full" disabled={runQueryMutation.isPending}>
                  {runQueryMutation.isPending ? "Running Query..." : "Run Query"}
                </Button>
              </form>
            </CardContent>
          </Card>

          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Result</CardTitle>
              <CardDescription>Vehicle projection from GraphQL server.</CardDescription>
            </CardHeader>
            <CardContent>
              {errors.length > 0 && (
                <div className="mb-3 rounded-lg border border-destructive/60 bg-destructive/10 p-3 text-sm text-destructive">
                  {errors.map((error) => error.message).join("\n")}
                </div>
              )}

              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>ID</TableHead>
                    <TableHead>Model</TableHead>
                    <TableHead>Plate</TableHead>
                    <TableHead>Type</TableHead>
                    <TableHead>Year</TableHead>
                    <TableHead>Active</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {vehicles.map((vehicle) => (
                    <TableRow key={vehicle.id}>
                      <TableCell>{vehicle.id}</TableCell>
                      <TableCell>{vehicle.model}</TableCell>
                      <TableCell>{vehicle.licensePlate}</TableCell>
                      <TableCell>{vehicle.vehicleType}</TableCell>
                      <TableCell>{vehicle.buildYear}</TableCell>
                      <TableCell>{vehicle.isActive ? "Yes" : "No"}</TableCell>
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
