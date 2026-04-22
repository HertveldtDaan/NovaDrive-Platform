"use client";

import { createContext, useContext, useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { apiClient, ApiError } from "@/lib/api-client";
import { clearTokens, getAccessToken, setTokens } from "@/lib/storage";
import type { AuthMe, LoginRequest, LoginResponse, RegisterPassengerRequest, UserRole } from "@/lib/types";

interface AuthContextValue {
  user: AuthMe | null;
  token: string | null;
  loading: boolean;
  login: (input: LoginRequest) => Promise<void>;
  registerPassenger: (input: RegisterPassengerRequest) => Promise<void>;
  logout: () => void;
  isRole: (role: UserRole) => boolean;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const [user, setUser] = useState<AuthMe | null>(null);
  const [token, setToken] = useState<string | null>(() => getAccessToken());
  const [loading, setLoading] = useState<boolean>(() => Boolean(getAccessToken()));

  useEffect(() => {
    if (!token) {
      return;
    }

    apiClient
      .get<AuthMe>("/auth/me")
      .then((me) => setUser(me))
      .catch(() => {
        clearTokens();
        setToken(null);
        setUser(null);
      })
      .finally(() => setLoading(false));
  }, [token]);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      token,
      loading,
      login: async (input) => {
        const auth = await apiClient.post<LoginResponse>("/auth/login", input, { auth: false });
        setTokens(auth.accessToken, auth.refreshToken);
        setToken(auth.accessToken);

        try {
          const me = await apiClient.get<AuthMe>("/auth/me");
          setUser(me);
        } catch {
          clearTokens();
          setToken(null);
          setUser(null);
          throw new Error("Login succeeded but profile hydration failed.");
        }
      },
      registerPassenger: async (input) => {
        await apiClient.post("/auth/register-passenger", input, { auth: false });
      },
      logout: () => {
        clearTokens();
        setToken(null);
        setUser(null);
        router.push("/auth/login");
      },
      isRole: (role) => user?.role === role,
    }),
    [loading, router, token, user],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);

  if (!context) {
    throw new ApiError("useAuth must be used inside AuthProvider", 500, null);
  }

  return context;
}
