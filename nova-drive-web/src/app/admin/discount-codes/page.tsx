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
import { apiClient } from "@/lib/api-client";
import type { DiscountCodeResponse } from "@/lib/types";

export default function AdminDiscountCodesPage() {
  const queryClient = useQueryClient();
  const [code, setCode] = useState("SUMMER24");
  const [type, setType] = useState<"Percentage" | "Flat">("Percentage");
  const [value, setValue] = useState("15");
  const [minimumRideValue, setMinimumRideValue] = useState("10");
  const [expiryDate, setExpiryDate] = useState("2026-12-31T23:59:59Z");

  const listQuery = useQuery({
    queryKey: ["admin-discount"],
    queryFn: () => apiClient.get<DiscountCodeResponse[]>("/admin/discount-codes"),
  });

  const createMutation = useMutation({
    mutationFn: () =>
      apiClient.post<DiscountCodeResponse>("/admin/discount-codes", {
        code,
        type,
        value: Number(value),
        expiryDate,
        minimumRideValue: Number(minimumRideValue),
        active: true,
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin-discount"] }),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => apiClient.delete<void>(`/admin/discount-codes/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin-discount"] }),
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    createMutation.mutate();
  }

  return (
    <Protected allowedRoles={["Admin"]}>
      <AppShell title="Discount Codes">
        <div className="grid gap-4 lg:grid-cols-[0.8fr,1.2fr]">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Create Code</CardTitle>
              <CardDescription>POST /admin/discount-codes</CardDescription>
            </CardHeader>
            <CardContent>
              <form className="space-y-3" onSubmit={submit}>
                <div className="space-y-2">
                  <Label>Code</Label>
                  <Input value={code} onChange={(event) => setCode(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Type</Label>
                  <Select value={type} onValueChange={(value) => setType(value as typeof type)}>
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="Percentage">Percentage</SelectItem>
                      <SelectItem value="Flat">Flat</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
                <div className="space-y-2">
                  <Label>Value</Label>
                  <Input value={value} onChange={(event) => setValue(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Minimum Ride Value</Label>
                  <Input value={minimumRideValue} onChange={(event) => setMinimumRideValue(event.target.value)} required />
                </div>
                <div className="space-y-2">
                  <Label>Expiry Date (UTC)</Label>
                  <Input value={expiryDate} onChange={(event) => setExpiryDate(event.target.value)} required />
                </div>
                <Button type="submit" className="w-full" disabled={createMutation.isPending}>
                  Create
                </Button>
              </form>
            </CardContent>
          </Card>

          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Existing Codes</CardTitle>
              <CardDescription>GET and DELETE flow</CardDescription>
            </CardHeader>
            <CardContent>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>ID</TableHead>
                    <TableHead>Code</TableHead>
                    <TableHead>Type</TableHead>
                    <TableHead>Value</TableHead>
                    <TableHead>Action</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {listQuery.data?.map((codeItem) => (
                    <TableRow key={codeItem.id}>
                      <TableCell>{codeItem.id}</TableCell>
                      <TableCell>{codeItem.code}</TableCell>
                      <TableCell>
                        <Badge variant="outline">{codeItem.type}</Badge>
                      </TableCell>
                      <TableCell>{codeItem.value}</TableCell>
                      <TableCell>
                        <Button
                          size="sm"
                          variant="destructive"
                          onClick={() => deleteMutation.mutate(codeItem.id)}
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
