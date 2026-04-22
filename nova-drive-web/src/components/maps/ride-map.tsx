"use client";

import { useMemo } from "react";
import { MapContainer, Marker, TileLayer } from "react-leaflet";
import { DivIcon, LatLng, LatLngExpression } from "leaflet";
import { useMapEvents } from "react-leaflet";

function createPinHtml(colorVariable: string, label: string) {
  return `
    <div style="position: relative; width: 34px; height: 48px; color: ${colorVariable}; filter: drop-shadow(0 6px 10px rgba(0, 0, 0, 0.45));">
      <svg width="34" height="48" viewBox="0 0 48 64" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
        <path fill="currentColor" d="M24 2C13.5 2 5 10.5 5 21c0 14.8 19 41 19 41s19-26.2 19-41C43 10.5 34.5 2 24 2Z"/>
        <circle cx="24" cy="21" r="9" fill="white" fill-opacity="0.95"/>
      </svg>
      <span style="position: absolute; top: 14px; left: 50%; transform: translateX(-50%); font-size: 10px; font-weight: 700; font-family: var(--font-geist-sans, sans-serif); color: rgba(6, 14, 29, 0.82);">${label}</span>
    </div>
  `;
}

function MapClickHandler({ onMapClick }: { onMapClick?: (latlng: LatLng) => void }) {
  useMapEvents({
    click(event) {
      onMapClick?.(event.latlng);
    },
  });

  return null;
}

export function RideMap({
  pickup,
  destination,
  onMapClick,
}: {
  pickup: LatLngExpression;
  destination: LatLngExpression;
  onMapClick?: (latlng: LatLng) => void;
}) {
  const pickupIcon = useMemo(
    () =>
      new DivIcon({
        className: "",
        html: createPinHtml("var(--primary)", "P"),
        iconSize: [34, 48],
        iconAnchor: [17, 46],
      }),
    [],
  );

  const destinationIcon = useMemo(
    () =>
      new DivIcon({
        className: "",
        html: createPinHtml("var(--chart-2)", "D"),
        iconSize: [34, 48],
        iconAnchor: [17, 46],
      }),
    [],
  );

  return (
    <MapContainer
      center={pickup}
      zoom={10}
      style={{ height: "280px", width: "100%" }}
      className="rounded-xl border border-border/70"
      scrollWheelZoom
    >
      <TileLayer
        attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
        url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
      />
      <MapClickHandler onMapClick={onMapClick} />
      <Marker position={pickup} icon={pickupIcon} />
      <Marker position={destination} icon={destinationIcon} />
    </MapContainer>
  );
}
