import Link from "next/link";
import { ArrowRight, Radar, ShieldCheck, UserRound } from "lucide-react";
import { buttonVariants } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { cn } from "@/lib/utils";

export default function Home() {
  return (
    <main className="mx-auto flex min-h-screen w-full max-w-6xl flex-col justify-center px-4 py-10 sm:px-6">
      <section className="glass-card neon-ring rounded-3xl border border-border/80 p-6 sm:p-8">
        <p className="mb-2 text-xs font-semibold uppercase tracking-[0.2em] text-primary">Full automated taxi service without drivers</p>
        <h1 className="max-w-3xl text-3xl font-semibold leading-tight text-foreground sm:text-5xl">
          Nova Drive
        </h1>
        <p className="mt-4 max-w-2xl text-sm text-muted-foreground sm:text-base">
          This console visualizes authentication, role-restricted operations, ride lifecycle, two-step payments,
          support tickets, admin CRUD modules, GraphQL, and live Pulse telemetry.
        </p>

        <div className="mt-6 flex flex-wrap gap-3">
          <Link href="/auth/login" className={cn(buttonVariants({ variant: "default" }), "gap-2") }>
            Enter Console
            <ArrowRight className="size-4" />
          </Link>
          <Link href="/auth/register" className={buttonVariants({ variant: "outline" })}>
            Register Passenger
          </Link>
        </div>

        <div className="mt-8 grid gap-4 sm:grid-cols-3">
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="flex items-center gap-2 text-base">
                <UserRound className="size-4 text-primary" />
                Passenger Flow
              </CardTitle>
              <CardDescription>Book rides, update status, pay now, open support tickets.</CardDescription>
            </CardHeader>
            <CardContent className="text-xs text-muted-foreground">
              Includes coordinate-based booking and pending-to-succeeded payment transitions.
            </CardContent>
          </Card>
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="flex items-center gap-2 text-base">
                <ShieldCheck className="size-4 text-primary" />
                Admin Flow
              </CardTitle>
              <CardDescription>Users, discount codes, maintenance, support operations.</CardDescription>
            </CardHeader>
            <CardContent className="text-xs text-muted-foreground">
              Full role-gated management modules mapped to your Minimal API endpoints.
            </CardContent>
          </Card>
          <Card className="glass-card">
            <CardHeader className="pb-2">
              <CardTitle className="flex items-center gap-2 text-base">
                <Radar className="size-4 text-primary" />
                Pulse Realtime
              </CardTitle>
              <CardDescription>SignalR-first telemetry and diagnostics feed monitoring.</CardDescription>
            </CardHeader>
            <CardContent className="text-xs text-muted-foreground">
              Live feed plus REST snapshot fallback to keep your demo deterministic.
            </CardContent>
          </Card>
        </div>
      </section>
    </main>
  );
}
