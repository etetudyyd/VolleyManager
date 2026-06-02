"use client";

import { FormEvent, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { LogOut, Mail, Save, Shield, UserRound } from "lucide-react";
import { getCurrentUser, logout, updateCurrentUser } from "@/entities/auth/api";
import { AvatarUploader } from "@/features/media-files/avatar-uploader";
import { Button } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { Input } from "@/shared/components/ui/input";

export default function ProfilePage() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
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

  useEffect(() => {
    if (!userQuery.data) {
      return;
    }

    setFirstName(userQuery.data.firstName);
    setLastName(userQuery.data.lastName);
  }, [userQuery.data]);

  const updateMutation = useMutation({
    mutationFn: () => updateCurrentUser({ firstName: firstName.trim(), lastName: lastName.trim() }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["auth", "me"] });
    },
  });

  async function handleLogout() {
    await logout();
    router.replace("/login");
    router.refresh();
  }

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    updateMutation.mutate();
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
          <div className="flex items-center gap-3 rounded-md border border-border p-3">
            <Shield aria-hidden className="text-muted-foreground" size={18} />
            <span>{userQuery.data.roles.join(", ") || "User"}</span>
          </div>
          <form className="grid gap-3 pt-3" onSubmit={onSubmit}>
            <div className="grid gap-2 sm:grid-cols-2">
              <Input onChange={(event) => setFirstName(event.target.value)} placeholder="Ім'я" value={firstName} />
              <Input onChange={(event) => setLastName(event.target.value)} placeholder="Прізвище" value={lastName} />
            </div>
            {updateMutation.error instanceof Error ? (
              <p className="text-sm text-danger">{updateMutation.error.message}</p>
            ) : null}
            {updateMutation.isSuccess ? (
              <p className="text-sm text-success">Профіль оновлено.</p>
            ) : null}
            <Button disabled={updateMutation.isPending || !firstName.trim() || !lastName.trim()} type="submit">
              <Save aria-hidden />
              Зберегти профіль
            </Button>
          </form>
        </CardContent>
      </Card>
    </div>
  );
}

function getInitials(firstName: string, lastName: string) {
  return `${firstName.at(0) ?? ""}${lastName.at(0) ?? ""}`.toUpperCase() || "VM";
}
