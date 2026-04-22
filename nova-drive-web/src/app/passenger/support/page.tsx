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
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Textarea } from "@/components/ui/textarea";
import { apiClient } from "@/lib/api-client";
import type { SupportTicketResponse } from "@/lib/types";

export default function PassengerSupportPage() {
  const queryClient = useQueryClient();
  const [subject, setSubject] = useState("Vehicle noise issue");
  const [description, setDescription] = useState("Rear wheel sound above 60km/h.");
  const [priority, setPriority] = useState<"Low" | "Medium" | "High" | "Critical">("Medium");

  const ticketsQuery = useQuery({
    queryKey: ["support-passenger-view"],
    queryFn: () => apiClient.get<SupportTicketResponse[]>("/admin/support-tickets"),
    retry: 0,
  });

  const createMutation = useMutation({
    mutationFn: () =>
      apiClient.post<SupportTicketResponse>("/support-tickets", {
        passengerId: 0,
        subject,
        description,
        priority,
        status: "Open",
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["support-passenger-view"] }),
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    createMutation.mutate();
  }

  return (
    <Protected allowedRoles={["Passenger"]}>
      <AppShell title="Passenger Support Flow">
        <div className="grid gap-4 lg:grid-cols-[0.8fr,1.2fr]">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Create Ticket</CardTitle>
              <CardDescription>Maps to POST /support-tickets (PassengerOnly).</CardDescription>
            </CardHeader>
            <CardContent>
              <form onSubmit={submit} className="space-y-3">
                <div className="space-y-2">
                  <Label>Subject</Label>
                  <Input value={subject} onChange={(event) => setSubject(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Description</Label>
                  <Textarea value={description} onChange={(event) => setDescription(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Priority</Label>
                  <Select value={priority} onValueChange={(value) => setPriority(value as typeof priority)}>
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="Low">Low</SelectItem>
                      <SelectItem value="Medium">Medium</SelectItem>
                      <SelectItem value="High">High</SelectItem>
                      <SelectItem value="Critical">Critical</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
                <Button className="w-full" disabled={createMutation.isPending}>
                  Create Ticket
                </Button>
              </form>
            </CardContent>
          </Card>

          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Role Restriction Demonstration</CardTitle>
              <CardDescription>
                Admin list endpoint call from passenger role should be forbidden. This proves role policies are enforced.
              </CardDescription>
            </CardHeader>
            <CardContent>
              {ticketsQuery.isError ? (
                <div className="rounded-lg border border-primary/50 bg-primary/10 p-3 text-sm text-primary">
                  Access blocked as expected for Passenger role.
                </div>
              ) : (
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>ID</TableHead>
                      <TableHead>Subject</TableHead>
                      <TableHead>Status</TableHead>
                      <TableHead>Priority</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {ticketsQuery.data?.map((ticket) => (
                      <TableRow key={ticket.id}>
                        <TableCell>{ticket.id}</TableCell>
                        <TableCell>{ticket.subject}</TableCell>
                        <TableCell>
                          <Badge variant="outline">{ticket.status}</Badge>
                        </TableCell>
                        <TableCell>{ticket.priority}</TableCell>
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
