"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { useRouter } from "next/navigation";
import { useAuth } from "@/components/auth/auth-provider";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

export default function RegisterPage() {
  const router = useRouter();
  const { registerPassenger } = useAuth();
  const [fullName, setFullName] = useState("");
  const [homeAddress, setHomeAddress] = useState("");
  const [preferredPaymentMethod, setPreferredPaymentMethod] = useState("Card");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setLoading(true);

    try {
      await registerPassenger({
        email,
        password,
        fullName,
        homeAddress,
        preferredPaymentMethod,
      });
      router.push("/auth/login");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Registration failed.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className="mx-auto flex min-h-screen w-full max-w-md items-center px-4 py-10">
      <Card className="glass-card w-full">
        <CardHeader>
          <CardTitle className="text-2xl">Register Passenger</CardTitle>
          <CardDescription>Create a passenger profile for the ride flow demonstration.</CardDescription>
        </CardHeader>
        <CardContent>
          <form className="space-y-3" onSubmit={handleSubmit}>
            <div className="space-y-2">
              <Label htmlFor="fullName">Full name</Label>
              <Input id="fullName" value={fullName} onChange={(event) => setFullName(event.target.value)} required />
            </div>
            <div className="space-y-2">
              <Label htmlFor="homeAddress">Home address</Label>
              <Input
                id="homeAddress"
                value={homeAddress}
                onChange={(event) => setHomeAddress(event.target.value)}
                required
              />
            </div>
            <div className="space-y-2">
              <Label htmlFor="paymentMethod">Preferred payment method</Label>
              <Input
                id="paymentMethod"
                value={preferredPaymentMethod}
                onChange={(event) => setPreferredPaymentMethod(event.target.value)}
                required
              />
            </div>
            <div className="space-y-2">
              <Label htmlFor="email">Email</Label>
              <Input id="email" type="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
            </div>
            <div className="space-y-2">
              <Label htmlFor="password">Password</Label>
              <Input
                id="password"
                type="password"
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                required
              />
            </div>
            {error && <p className="text-sm text-destructive">{error}</p>}
            <Button className="w-full" disabled={loading} type="submit">
              Create Passenger Account
            </Button>
          </form>

          <p className="mt-4 text-sm text-muted-foreground">
            Already registered? <Link href="/auth/login" className="text-primary hover:underline">Go to login</Link>.
          </p>
        </CardContent>
      </Card>
    </main>
  );
}
