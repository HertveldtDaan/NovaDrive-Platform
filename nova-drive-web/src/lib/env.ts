export const env = {
  apiBaseUrl: process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5147",
  signalRHubUrl: process.env.NEXT_PUBLIC_SIGNALR_HUB_URL ?? "http://localhost:5147/pulse-hub",
};
