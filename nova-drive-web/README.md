## Nova Drive Web

Mobile-first Next.js frontend that demonstrates the NovaDrive backend flow.

### Included in this first implementation slice

- Dark default premium UI with neon blue accent styling
- Authentication flow
- Passenger registration/login pages
- Role-gated routing (Passenger and Admin)
- Passenger ride flow screens:
  - Request ride with coordinate input and OpenStreetMap preview
  - Update status transitions (Requested/InProgress/Completed/Cancelled)
  - Trigger pay-now flow with optional discount code
- Passenger support screen:
  - Create ticket endpoint integration
  - Explicit role restriction demonstration
- Admin screens:
  - Overview dashboard
  - Users CRUD (list/create/delete)
  - Discount code CRUD (list/create/delete)
  - Pulse monitoring (SignalR-first + REST fallback)

### Environment

Copy .env.example to .env.local and adjust if needed.

```bash
NEXT_PUBLIC_API_BASE_URL=http://localhost:5147
NEXT_PUBLIC_SIGNALR_HUB_URL=http://localhost:5147/pulse-hub
```

### Run

```bash
npm install
npm run dev
```

Open http://localhost:3000.

### Backend prerequisites

1. Start PostgreSQL and MongoDB from NovaDrive.Api/compose.yaml.
2. Start NovaDrive.Api so endpoints are available on port 5147.
3. Optional: start pulse simulator for live telemetry events.

### Demo credentials

- Admin seed:
  - Email: admin@novadrive.local
  - Password: Admin123!

Passenger account can be created from the register page.

### Verification

```bash
npm run lint
npm run build
```

### Notes

- This is milestone 1 of the full-flow implementation.
- Next milestones will add remaining admin modules (maintenance, support management, vehicle creation), GraphQL screen, and improved UX messaging around 401/403 paths.
