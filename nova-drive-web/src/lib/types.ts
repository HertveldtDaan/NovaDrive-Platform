export type UserRole = "Passenger" | "Admin" | "Vehicle";

export type RideStatus = "Requested" | "InProgress" | "Completed" | "Cancelled";
export type PaymentCurrency = "EUR" | "USD";
export type PaymentStatus = "Pending" | "Succeeded" | "Failed";
export type VehicleType = "Standard" | "Van" | "Luxury";
export type DiscountType = "Percentage" | "Flat";
export type SupportTicketPriority = "Low" | "Medium" | "High" | "Critical";
export type SupportTicketStatus = "Open" | "InProgress" | "Resolved";

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterPassengerRequest {
  email: string;
  password: string;
  fullName: string;
  homeAddress: string;
  preferredPaymentMethod: string;
}

export interface AuthMe {
  id: string;
  email: string;
  role: UserRole;
}

export interface RideRequestInput {
  passengerId: number;
  pickupLocationLatitude: number;
  pickupLocationLongitude: number;
  destinationLocationLatitude: number;
  destinationLocationLongitude: number;
}

export interface RideStatusUpdateInput {
  status: RideStatus;
}

export interface RidePayNowInput {
  currency?: PaymentCurrency;
  bankTransactionReference?: string;
  discountCode?: string;
}

export interface PaymentResponse {
  id: number;
  rideId: number;
  amount: number;
  currency: PaymentCurrency;
  status: PaymentStatus;
  bankTransactionReference?: string | null;
  paidAt?: string | null;
  appliedDiscountCode?: string | null;
}

export interface RideResponse {
  id: number;
  passengerId: number;
  vehicleId: number;
  pickupLocationLatitude: number;
  pickupLocationLongitude: number;
  destinationLocationLatitude: number;
  destinationLocationLongitude: number;
  status: RideStatus;
  requestedAt: string;
  startedAt?: string | null;
  completedAt?: string | null;
  payment?: PaymentResponse | null;
}

export interface SupportTicketInput {
  passengerId: number;
  subject: string;
  description: string;
  priority: SupportTicketPriority;
  status: SupportTicketStatus;
}

export interface SupportTicketResponse {
  id: number;
  passengerId: number;
  subject: string;
  description: string;
  priority: SupportTicketPriority;
  status: SupportTicketStatus;
  createdAt: string;
  passenger?: {
    id: number;
    fullName: string;
  } | null;
}

export interface DiscountCodeInput {
  code: string;
  type: DiscountType;
  value: number;
  expiryDate: string;
  minimumRideValue: number;
  active: boolean;
}

export interface DiscountCodeResponse {
  id: number;
  code: string;
  type: DiscountType;
  value: number;
  expiryDate: string;
  minimumRideValue: number;
  active: boolean;
}

export interface UserResponse {
  id: number;
  email: string;
  role: UserRole;
  lastLoginAt: string;
  createdAt: string;
  passengerProfile?: {
    id: number;
    userId: number;
    fullName: string;
    homeAddress: string;
    points: number;
    preferredPaymentMethod: string;
  } | null;
  vehicleProfile?: {
    id: number;
    userId: number;
    vin: string;
    licensePlate: string;
    model: string;
    vehicleType: VehicleType;
    buildYear: number;
    isActive: boolean;
  } | null;
}

export interface AdminVehicleCreateRequest {
  vin: string;
  licensePlate: string;
  model: string;
  vehicleType: VehicleType;
  buildYear: number;
  isActive: boolean;
}

export interface AdminVehicleCreateResponse {
  id: number;
  vin: string;
  licensePlate: string;
  model: string;
  vehicleType: VehicleType;
  buildYear: number;
  isActive: boolean;
}

export interface MaintenanceInput {
  vehicleId: number;
  serviceDate: string;
  description: string;
  technicianName: string;
  cost: number;
  nextServiceMileage: number;
}

export interface MaintenanceResponse {
  id: number;
  vehicleId: number;
  serviceDate: string;
  description: string;
  technicianName: string;
  cost: number;
  nextServiceMileage: number;
}

export interface PulseTelemetry {
  id: string;
  vehicleId: string;
  timestampUtc: string;
  latitude: number;
  longitude: number;
  speedKph: number;
  batteryPercentage: number;
  hardwareTemperatureCelsius: number;
}

export interface PulseDiagnostic {
  id: string;
  vehicleId: string;
  timestampUtc: string;
  sensorType: "Lidar" | "Radar" | "Camera";
  errorCode: string;
  severity: "Info" | "Warning" | "Critical";
  rawDataJson: string;
}

export interface PulseSnapshot {
  vehicleId: string;
  latestTelemetry?: PulseTelemetry | null;
  latestDiagnostic?: PulseDiagnostic | null;
  recentTelemetryCount: number;
  recentDiagnosticsCount: number;
}

export interface LoginResponse {
  tokenType?: string;
  accessToken: string;
  expiresIn: number;
  refreshToken?: string;
}
