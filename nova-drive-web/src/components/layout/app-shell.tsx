"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { CarFront, GitBranch, LogOut, ShieldCheck, Ticket, UserRound, Waves, Wrench } from "lucide-react";
import { useAuth } from "@/components/auth/auth-provider";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

const passengerNav = [
  { href: "/passenger", label: "Overview", icon: CarFront },
  { href: "/passenger/rides", label: "Rides", icon: Waves },
  { href: "/passenger/support", label: "Support", icon: Ticket },
  { href: "/passenger/vehicles", label: "Vehicles", icon: CarFront },
];

const adminNav = [
  { href: "/admin", label: "Overview", icon: ShieldCheck },
  { href: "/admin/users", label: "Users", icon: UserRound },
  { href: "/admin/vehicles", label: "Vehicles", icon: CarFront },
  { href: "/admin/maintenance", label: "Maintenance", icon: Wrench },
  { href: "/admin/support-tickets", label: "Support", icon: Ticket },
  { href: "/admin/discount-codes", label: "Discounts", icon: Ticket },
  { href: "/admin/monitoring", label: "Monitoring", icon: Waves },
];

export function AppShell({ children, title }: { children: React.ReactNode; title: string }) {
  const pathname = usePathname();
  const { logout, user } = useAuth();

  const nav = user?.role === "Admin" ? adminNav : passengerNav;

  return (
    <div className="mx-auto flex min-h-screen w-full max-w-6xl flex-col px-4 pb-8 pt-5 sm:px-6">
      <header className="glass-card neon-ring sticky top-4 z-20 mb-6 rounded-2xl p-3">
        <div className="flex items-center justify-between">
          <Link href="/dashboard" className="flex items-center gap-2">
            <div className="grid size-9 place-items-center rounded-xl bg-primary/30 text-primary">
              <CarFront className="size-5" />
            </div>
            <div>
              <p className="text-sm font-semibold tracking-wide text-primary neon-text">Nova Drive</p>
              <p className="text-[11px] text-muted-foreground">Backend Demonstration Console</p>
            </div>
          </Link>
          <Button onClick={logout} variant="outline" size="sm" className="gap-1">
            <LogOut className="size-4" />
            Logout
          </Button>
        </div>
        <nav className="mt-3 grid grid-cols-2 gap-2 sm:flex sm:flex-wrap">
          {nav.map((item) => (
            <Link
              key={item.href}
              href={item.href}
              className={cn(
                "flex items-center gap-2 rounded-xl border border-border/70 bg-background/60 px-3 py-2 text-xs font-medium text-muted-foreground transition",
                pathname.startsWith(item.href) && "border-primary/70 bg-primary/10 text-primary neon-ring",
              )}
            >
              <item.icon className="size-4" />
              {item.label}
            </Link>
          ))}
        </nav>
      </header>

      <main className="flex-1">
        <div className="mb-4 text-xl font-semibold text-foreground sm:text-2xl">{title}</div>
        {children}
      </main>
    </div>
  );
}
