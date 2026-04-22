"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { useAuth } from "@/components/auth/auth-provider";
import { Protected } from "@/components/auth/protected";

export default function DashboardPage() {
  const router = useRouter();
  const { user } = useAuth();

  useEffect(() => {
    if (!user) {
      return;
    }

    if (user.role === "Admin") {
      router.replace("/admin");
      return;
    }

    router.replace("/passenger");
  }, [router, user]);

  return (
    <Protected>
      <main className="flex min-h-screen items-center justify-center p-6 text-muted-foreground">Routing to your workspace...</main>
    </Protected>
  );
}
