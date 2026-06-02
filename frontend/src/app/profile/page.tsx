"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { LogOut, Mail, UserRound } from "lucide-react";
import { getCurrentUser, logout } from "@/entities/auth/api";
import { AvatarUploader } from "@/features/media-files/avatar-uploader";
import { Button } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";

export default function ProfilePage() {
  const router = useRouter();
  const userQuery = useQuery({
    queryKey: ["auth", "me"],
    queryFn: getCurrentUser,
    retry: false,
  });

  useEffect(() => {
    const status = (userQuery.error as { response?: { status?: number } } | null)?.response?.status;
    if (status === 401) {
      router.replace("/login");
    }
  }, [router, userQuery.error]);

  async function handleLogout() {
    await logout();
    router.replace("/login");
    router.refresh();
  }

  if (userQuery.isLoading) {
    return <div className="px-4 py-8 text-sm text-muted-foreground md:px-0">Завантаження профілю...</div>;
  }

  if (!userQuery.data) {
    return <div className="px-4 py-8 text-sm text-muted-foreground md:px-0">Потрібен вхід.</div>;
  }

  return (
    <div className="mx-auto max-w-2xl px-4 py-8 md:px-0">
      <AvatarUploader
        className="mb-5"
        initials={getInitials(userQuery.data.firstName, userQuery.data.lastName)}
        ownerId={userQuery.data.id}
        ownerType="user"
        title="Аватар профілю"
      />
      <Card>
        <CardHeader className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
          <div>
            <CardTitle>Профіль</CardTitle>
            <CardDescription>Дані поточної сесії з cookie-auth.</CardDescription>
          </div>
          <Button onClick={handleLogout} variant="outline">
            <LogOut aria-hidden size={16} />
            Вийти
          </Button>
        </CardHeader>
        <CardContent className="space-y-3">
          <div className="flex items-center gap-3 rounded-md border border-border p-3">
            <UserRound aria-hidden className="text-muted-foreground" size={18} />
            <span>{userQuery.data.firstName} {userQuery.data.lastName}</span>
          </div>
          <div className="flex items-center gap-3 rounded-md border border-border p-3">
            <Mail aria-hidden className="text-muted-foreground" size={18} />
            <span>{userQuery.data.email}</span>
          </div>
        </CardContent>
      </Card>
    </div>
  );
}

function getInitials(firstName: string, lastName: string) {
  return `${firstName.at(0) ?? ""}${lastName.at(0) ?? ""}`.toUpperCase() || "VM";
}
