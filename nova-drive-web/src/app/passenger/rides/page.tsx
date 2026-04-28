"use client";

import dynamic from "next/dynamic";
import { FormEvent, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { LatLng } from "leaflet";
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
import type { RideResponse } from "@/lib/types";

const RideMap = dynamic(() => import("@/components/maps/ride-map").then((m) => m.RideMap), { ssr: false });

const defaultPickup = { lat: 50.8503, lng: 4.3517 };
const defaultDestination = { lat: 51.2194, lng: 4.4025 };

export default function PassengerRidesPage() {
  const queryClient = useQueryClient();
  const [pickupLat, setPickupLat] = useState(String(defaultPickup.lat));
  const [pickupLng, setPickupLng] = useState(String(defaultPickup.lng));
  const [destinationLat, setDestinationLat] = useState(String(defaultDestination.lat));
  const [destinationLng, setDestinationLng] = useState(String(defaultDestination.lng));
  const [vehicleType, setVehicleType] = useState<"Standard" | "Van" | "Luxury">("Standard");
  const [nextMapSelection, setNextMapSelection] = useState<"pickup" | "destination">("pickup");
  const [selectedRideId, setSelectedRideId] = useState<number | null>(null);
  const [discountCode, setDiscountCode] = useState("");
  const [bankTransactionReference, setBankTransactionReference] = useState("BANK-TX-DEMO");

  const ridesQuery = useQuery({
    queryKey: ["rides"],
    queryFn: () => apiClient.get<RideResponse[]>("/passenger/rides"),
  });

  const selectedRide = useMemo(
    () => ridesQuery.data?.find((ride) => ride.id === selectedRideId) ?? null,
    [ridesQuery.data, selectedRideId],
  );

  const createRideMutation = useMutation({
    mutationFn: () =>
      apiClient.post<RideResponse>("/passenger/rides", {
        passengerId: 0,
        pickupLocationLatitude: Number(pickupLat),
        pickupLocationLongitude: Number(pickupLng),
        destinationLocationLatitude: Number(destinationLat),
        destinationLocationLongitude: Number(destinationLng),
        vehicleType
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["rides"] }),
  });

  const updateStatusMutation = useMutation({
    mutationFn: (input: { id: number; status: "InProgress" | "Completed" | "Cancelled" }) =>
      apiClient.put<RideResponse>(`/passenger/rides/${input.id}/status`, { status: input.status }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["rides"] }),
  });

  const payNowMutation = useMutation({
    mutationFn: (rideId: number) =>
      apiClient.post<RideResponse>(`/passenger/rides/${rideId}/pay-now`, {
        currency: "EUR",
        discountCode: discountCode || undefined,
        bankTransactionReference,
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["rides"] }),
  });

  function submitRide(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    createRideMutation.mutate();
  }

  function onMapClick(latlng: LatLng) {
    const lat = latlng.lat.toFixed(6);
    const lng = latlng.lng.toFixed(6);

    if (nextMapSelection === "pickup") {
      setPickupLat(lat);
      setPickupLng(lng);
      setNextMapSelection("destination");
      return;
    }

    setDestinationLat(lat);
    setDestinationLng(lng);
    setNextMapSelection("pickup");
  }

  return (
    <Protected allowedRoles={["Passenger"]}>
      <AppShell title="Passenger Ride Flow">
        <div className="grid gap-4 lg:grid-cols-[1.1fr,0.9fr]">
          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Request Ride</CardTitle>
              <CardDescription>Coordinate-based booking with OpenStreetMap preview.</CardDescription>
            </CardHeader>
            <CardContent>
              <form className="space-y-4" onSubmit={submitRide}>
                <div className="grid gap-3 sm:grid-cols-2">
                  <div className="space-y-2">
                    <Label>Pickup Latitude</Label>
                    <Input value={pickupLat} onChange={(event) => setPickupLat(event.target.value)} />
                  </div>
                  <div className="space-y-2">
                    <Label>Pickup Longitude</Label>
                    <Input value={pickupLng} onChange={(event) => setPickupLng(event.target.value)} />
                  </div>
                  <div className="space-y-2">
                    <Label>Destination Latitude</Label>
                    <Input value={destinationLat} onChange={(event) => setDestinationLat(event.target.value)} />
                  </div>
                  <div className="space-y-2">
                    <Label>Destination Longitude</Label>
                    <Input value={destinationLng} onChange={(event) => setDestinationLng(event.target.value)} />
                  </div>
                </div>

                <div className="space-y-2">
                  <Label>Requested Vehicle Type</Label>
                  <Select
                    value={vehicleType}
                    onValueChange={(value) => setVehicleType((value ?? "Standard") as "Standard" | "Van" | "Luxury")}
                  >
                    <SelectTrigger>
                      <SelectValue placeholder="Select Vehicle Type" />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="Standard">Standard (Base Price 1x)</SelectItem>
                      <SelectItem value="Van">Van (Multiplier 1.5x)</SelectItem>
                      <SelectItem value="Luxury">Luxury (Multiplier 2.2x)</SelectItem>
                    </SelectContent>
                  </Select>
                </div>

                <RideMap
                  pickup={[Number(pickupLat) || defaultPickup.lat, Number(pickupLng) || defaultPickup.lng]}
                  destination={[
                    Number(destinationLat) || defaultDestination.lat,
                    Number(destinationLng) || defaultDestination.lng,
                  ]}
                  onMapClick={onMapClick}
                />

                <div className="rounded-lg border border-border/70 bg-background/70 p-3 text-sm text-muted-foreground">
                  Click anywhere on the map to set <span className="font-semibold text-primary">{nextMapSelection}</span> location,
                  then click again for the other point.
                </div>

                <div className="grid gap-2 sm:grid-cols-2">
                  <Button
                    type="button"
                    variant={nextMapSelection === "pickup" ? "default" : "outline"}
                    onClick={() => setNextMapSelection("pickup")}
                  >
                    Next click sets Pickup
                  </Button>
                  <Button
                    type="button"
                    variant={nextMapSelection === "destination" ? "default" : "outline"}
                    onClick={() => setNextMapSelection("destination")}
                  >
                    Next click sets Destination
                  </Button>
                </div>

                <Button className="w-full" disabled={createRideMutation.isPending} type="submit">
                  {createRideMutation.isPending ? "Submitting..." : "Request Ride"}
                </Button>
                {createRideMutation.isError && (
                  <div className="mt-2 rounded bg-destructive/10 p-2 text-sm text-destructive border border-destructive/20 text-center">
                    Error: {String(createRideMutation.error)}
                  </div>
                )}
              </form>
            </CardContent>
          </Card>

          <Card className="glass-card">
            <CardHeader>
              <CardTitle>Payment Step</CardTitle>
              <CardDescription>Finalize pending payments after completion.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              <div className="space-y-2">
                <Label>Discount Code</Label>
                <Input value={discountCode} onChange={(event) => setDiscountCode(event.target.value)} placeholder="SUMMER24" />
              </div>
              <div className="space-y-2">
                <Label>Bank Transaction Reference</Label>
                <Input
                  value={bankTransactionReference}
                  onChange={(event) => setBankTransactionReference(event.target.value)}
                />
              </div>
              <div className="rounded-lg border border-border/70 bg-background/70 p-3 text-sm text-muted-foreground">
                Select a ride below, move it to Completed, then click Pay Now.
              </div>
              {selectedRide && (
                <Button
                  className="w-full"
                  disabled={payNowMutation.isPending || selectedRide.status !== "Completed"}
                  onClick={() => payNowMutation.mutate(selectedRide.id)}
                >
                  Pay Now for Ride #{selectedRide.id}
                </Button>
              )}
              {(payNowMutation.error || updateStatusMutation.error || createRideMutation.error) && (
                <Textarea
                  value={String(
                    payNowMutation.error || updateStatusMutation.error || createRideMutation.error || "Unknown error",
                  )}
                  readOnly
                  className="min-h-28"
                />
              )}
            </CardContent>
          </Card>
        </div>

        <Card className="glass-card mt-4">
          <CardHeader>
            <CardTitle>Ride Lifecycle</CardTitle>
            <CardDescription>Requested → InProgress → Completed → Pay Now</CardDescription>
          </CardHeader>
          <CardContent>
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>ID</TableHead>
                  <TableHead>Status</TableHead>
                  <TableHead>Vehicle</TableHead>
                  <TableHead>Payment</TableHead>
                  <TableHead>Actions</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {ridesQuery.data?.map((ride) => (
                  <TableRow key={ride.id} onClick={() => setSelectedRideId(ride.id)} className="cursor-pointer">
                    <TableCell>#{ride.id}</TableCell>
                    <TableCell>
                      <Badge variant="outline">{ride.status}</Badge>
                    </TableCell>
                    <TableCell>{ride.vehicleId}</TableCell>
                    <TableCell>{ride.payment ? `${ride.payment.amount} ${ride.payment.currency} (${ride.payment.status})` : "-"}</TableCell>
                    <TableCell>
                      <div className="flex flex-wrap gap-2">
                        <Button
                          size="sm"
                          variant="outline"
                          disabled={ride.status !== "Requested" || updateStatusMutation.isPending}
                          onClick={() => updateStatusMutation.mutate({ id: ride.id, status: "InProgress" })}
                        >
                          In Progress
                        </Button>
                        <Button
                          size="sm"
                          variant="outline"
                          disabled={ride.status !== "InProgress" || updateStatusMutation.isPending}
                          onClick={() => updateStatusMutation.mutate({ id: ride.id, status: "Completed" })}
                        >
                          Complete
                        </Button>
                        <Button
                          size="sm"
                          variant="destructive"
                          disabled={ride.status === "Completed" || ride.status === "Cancelled" || updateStatusMutation.isPending}
                          onClick={() => updateStatusMutation.mutate({ id: ride.id, status: "Cancelled" })}
                        >
                          Cancel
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
