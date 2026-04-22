"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Protected } from "@/components/auth/protected";
import { AppShell } from "@/components/layout/app-shell";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { apiClient } from "@/lib/api-client";
import type { SupportTicketResponse } from "@/lib/types";

const priorityFlow: Record<string, string> = {
  Low: "Medium",
  Medium: "High",
  High: "Critical",
  Critical: "Low",
};

const statusFlow: Record<string, string> = {
  Open: "InProgress",
  InProgress: "Resolved",
  Resolved: "Open",
};

export default function AdminSupportTicketsPage() {
  const queryClient = useQueryClient();

  const listQuery = useQuery({
    queryKey: ["admin-support"],
    queryFn: () => apiClient.get<SupportTicketResponse[]>("/admin/support-tickets"),
  });

  const updatePriorityMutation = useMutation({
    mutationFn: (input: { id: number; priority: string }) =>
      apiClient.put<SupportTicketResponse>(
        `/admin/support-tickets/${input.id}/priority?priority=${encodeURIComponent(input.priority)}`,
      ),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin-support"] }),
  });

  const updateStatusMutation = useMutation({
    mutationFn: (input: { id: number; status: string }) =>
      apiClient.put<SupportTicketResponse>(`/admin/support-tickets/${input.id}/status?status=${encodeURIComponent(input.status)}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin-support"] }),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => apiClient.delete<void>(`/admin/support-tickets/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin-support"] }),
  });

  return (
    <Protected allowedRoles={["Admin"]}>
      <AppShell title="Support Ticket Operations">
        <Card className="glass-card">
          <CardHeader>
            <CardTitle>Support Queue</CardTitle>
            <CardDescription>
              Demonstrates GET /admin/support-tickets and admin mutation endpoints for priority/status/delete.
            </CardDescription>
          </CardHeader>
          <CardContent>
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>ID</TableHead>
                  <TableHead>Passenger</TableHead>
                  <TableHead>Subject</TableHead>
                  <TableHead>Priority</TableHead>
                  <TableHead>Status</TableHead>
                  <TableHead>Actions</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {listQuery.data?.map((ticket) => (
                  <TableRow key={ticket.id}>
                    <TableCell>{ticket.id}</TableCell>
                    <TableCell>{ticket.passenger?.fullName ?? ticket.passengerId}</TableCell>
                    <TableCell>{ticket.subject}</TableCell>
                    <TableCell>
                      <Badge variant="outline">{ticket.priority}</Badge>
                    </TableCell>
                    <TableCell>
                      <Badge variant="outline">{ticket.status}</Badge>
                    </TableCell>
                    <TableCell>
                      <div className="flex flex-wrap gap-2">
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() =>
                            updatePriorityMutation.mutate({ id: ticket.id, priority: priorityFlow[ticket.priority] ?? "Low" })
                          }
                          disabled={updatePriorityMutation.isPending}
                        >
                          Next Priority
                        </Button>
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() =>
                            updateStatusMutation.mutate({ id: ticket.id, status: statusFlow[ticket.status] ?? "Open" })
                          }
                          disabled={updateStatusMutation.isPending}
                        >
                          Next Status
                        </Button>
                        <Button
                          size="sm"
                          variant="destructive"
                          onClick={() => deleteMutation.mutate(ticket.id)}
                          disabled={deleteMutation.isPending}
                        >
                          Delete
                        </Button>
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      </AppShell>
    </Protected>
  );
}
