"use client";

import { FormEvent, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { apiClient } from "@/lib/api-client";
import type { UserResponse } from "@/lib/types";

export default function AdminUsersPage() {
  const queryClient = useQueryClient();
  const [email, setEmail] = useState("new.admin@example.com");
  const [passwordHash, setPasswordHash] = useState("Demo123!");
  const [role, setRole] = useState<"Passenger" | "Admin">("Admin");

  const usersQuery = useQuery({
    queryKey: ["admin-users"],
    queryFn: () => apiClient.get<UserResponse[]>("/admin/users"),
  });

  const createMutation = useMutation({
    mutationFn: () =>
      apiClient.post<UserResponse>("/admin/users", {
        email,
        passwordHash,
        role,
        lastLoginAt: new Date().toISOString(),
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin-users"] }),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => apiClient.delete<void>(`/admin/users/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin-users"] }),
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    createMutation.mutate();
  }

  return (
    <Protected allowedRoles={["Admin"]}>
      <AppShell title="Admin User Management">
        <div className="grid gap-4 lg:grid-cols-[0.8fr,1.2fr]">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Create User</CardTitle>
              <CardDescription>POST /admin/users</CardDescription>
            </CardHeader>
            <CardContent>
              <form onSubmit={submit} className="space-y-3">
                <div className="space-y-2">
                  <Label>Email</Label>
                  <Input value={email} onChange={(event) => setEmail(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Password Hash Field</Label>
                  <Input value={passwordHash} onChange={(event) => setPasswordHash(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Role</Label>
                  <div className="grid grid-cols-2 gap-2">
                    <Button type="button" variant={role === "Admin" ? "default" : "outline"} onClick={() => setRole("Admin")}>
                      Admin
                    </Button>
                    <Button
                      type="button"
                      variant={role === "Passenger" ? "default" : "outline"}
                      onClick={() => setRole("Passenger")}
                    >
                      Passenger
                    </Button>
                  </div>
                </div>
                <Button type="submit" className="w-full" disabled={createMutation.isPending}>
                  Create User
                </Button>
              </form>
            </CardContent>
          </Card>

          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Users</CardTitle>
              <CardDescription>GET /admin/users</CardDescription>
            </CardHeader>
            <CardContent>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>ID</TableHead>
                    <TableHead>Email</TableHead>
                    <TableHead>Role</TableHead>
                    <TableHead>Action</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {usersQuery.data?.map((user) => (
                    <TableRow key={user.id}>
                      <TableCell>{user.id}</TableCell>
                      <TableCell>{user.email}</TableCell>
                      <TableCell>
                        <Badge variant="outline">{user.role}</Badge>
                      </TableCell>
                      <TableCell>
                        <Button
                          size="sm"
                          variant="destructive"
                          onClick={() => deleteMutation.mutate(user.id)}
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
