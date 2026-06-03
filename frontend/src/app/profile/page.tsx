"use client";

import { FormEvent, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { LogOut, Mail, Save, Shield, UserRound } from "lucide-react";
import { getCurrentUser, logout } from "@/entities/auth/api";
import { playersApi } from "@/entities/players/api";
import { AvatarUploader } from "@/features/media-files/avatar-uploader";
import { useUpdateCurrentPlayer } from "@/features/players/model/use-update-current-player";
import { Button } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { Input } from "@/shared/components/ui/input";

const POSITION_OPTIONS = [
  { label: "Пасуючий", value: "Setter" },
  { label: "Догравальник", value: "OutsideHitter" },
  { label: "Діагональний", value: "Opposite" },
  { label: "Центральний", value: "MiddleBlocker" },
  { label: "Ліберо", value: "Libero" },
  { label: "Універсал", value: "Universal" },
];

const GENDER_OPTIONS = [
  { label: "Чоловіча", value: "Male" },
  { label: "Жіноча", value: "Female" },
];

export default function ProfilePage() {
  const router = useRouter();
  const [birthDate, setBirthDate] = useState("");
  const [position, setPosition] = useState("");
  const [gender, setGender] = useState("");
  const [heightCm, setHeightCm] = useState("");
  const userQuery = useQuery({
    queryKey: ["auth", "me"],
    queryFn: getCurrentUser,
    retry: false,
  });
  const currentPlayerQuery = useQuery({
    queryKey: ["players", "me"],
    queryFn: playersApi.getCurrentPlayer,
    enabled: Boolean(userQuery.data),
    retry: false,
  });
  const updatePlayerMutation = useUpdateCurrentPlayer();

  useEffect(() => {
    const status = (userQuery.error as { response?: { status?: number } } | null)?.response?.status;
    if (status === 401) {
      router.replace("/login");
    }
  }, [router, userQuery.error]);

  useEffect(() => {
    if (!currentPlayerQuery.data) {
      return;
    }

    setBirthDate(currentPlayerQuery.data.birthDate ?? "");
    setPosition(currentPlayerQuery.data.position ?? "");
    setGender(currentPlayerQuery.data.gender ?? "");
    setHeightCm(currentPlayerQuery.data.heightCm?.toString() ?? "");
  }, [currentPlayerQuery.data]);

  async function handleLogout() {
    await logout();
    router.replace("/login");
    router.refresh();
  }

  function onPlayerSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!currentPlayerQuery.data) {
      return;
    }

    updatePlayerMutation.updateCurrentPlayer({
      firstName: currentPlayerQuery.data.firstName,
      lastName: currentPlayerQuery.data.lastName,
      birthDate: currentPlayerQuery.data.birthDate ?? birthDate,
      position,
      gender: currentPlayerQuery.data.gender ?? gender,
      heightCm: Number(heightCm),
    });
  }

  if (userQuery.isLoading) {
    return <div className="px-4 py-8 text-sm text-muted-foreground md:px-0">Завантаження профілю...</div>;
  }

  if (!userQuery.data) {
    return <div className="px-4 py-8 text-sm text-muted-foreground md:px-0">Потрібен вхід.</div>;
  }

  const birthDateLocked = Boolean(currentPlayerQuery.data?.birthDate);
  const genderLocked = Boolean(currentPlayerQuery.data?.gender);
  const today = new Date().toISOString().slice(0, 10);
  const playerProfileComplete = Boolean(currentPlayerQuery.data?.birthDate && currentPlayerQuery.data.position && currentPlayerQuery.data.gender && currentPlayerQuery.data.heightCm);
  const playerFormIncomplete = !isValidBirthDate(birthDate, today) || !position || !gender || !heightCm || Number(heightCm) < 100 || Number(heightCm) > 250;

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
            <CardDescription>Дані поточної сесії та профіль гравця.</CardDescription>
          </div>
          <Button onClick={handleLogout} variant="outline">
            <LogOut aria-hidden size={16} />
            Вийти
          </Button>
        </CardHeader>
        <CardContent className="space-y-3">
          {!playerProfileComplete ? (
            <div className="rounded-md border border-danger/40 bg-danger/10 p-3 text-sm text-danger">
              Заповніть дату народження, позицію, стать та зріст, щоб завершити профіль гравця.
            </div>
          ) : null}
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
          <div className="grid gap-3 pt-3">
            <div className="grid gap-2 sm:grid-cols-2">
              <Input disabled placeholder="Ім'я" value={userQuery.data.firstName} />
              <Input disabled placeholder="Прізвище" value={userQuery.data.lastName} />
            </div>
            <p className="text-xs text-muted-foreground">Ім'я та прізвище задані під час реєстрації і не змінюються.</p>
          </div>
        </CardContent>
      </Card>

      <Card className="mt-5">
        <CardHeader>
          <CardTitle>Дані гравця</CardTitle>
          <CardDescription>Ці поля потрібні після входу для участі в турнірах.</CardDescription>
        </CardHeader>
        <CardContent>
          <form className="grid gap-3" onSubmit={onPlayerSubmit}>
            {!birthDateLocked || !genderLocked ? (
              <div className="rounded-md border border-warning/30 bg-warning/10 p-3 text-sm text-warning">
                Дату народження та стать потрібно вказати коректно. Після збереження ці дані неможливо буде змінити.
              </div>
            ) : (
              <div className="rounded-md border border-border bg-muted/40 p-3 text-sm text-muted-foreground">
                Ім'я, дата народження та стать збережені і недоступні для редагування.
              </div>
            )}
            <Input
              disabled={birthDateLocked}
              max={today}
              min="1900-01-01"
              onChange={(event) => setBirthDate(event.target.value)}
              type="date"
              value={birthDate}
            />
            <select className="focus-ring h-9 rounded-md border border-input bg-input/30 px-3 text-sm" onChange={(event) => setPosition(event.target.value)} value={position}>
              <option value="">Оберіть позицію</option>
              {POSITION_OPTIONS.map((option) => (
                <option key={option.value} value={option.value}>{option.label}</option>
              ))}
            </select>
            <select
              className="focus-ring h-9 rounded-md border border-input bg-input/30 px-3 text-sm disabled:opacity-60"
              disabled={genderLocked}
              onChange={(event) => setGender(event.target.value)}
              value={gender}
            >
              <option value="">Оберіть стать</option>
              {GENDER_OPTIONS.map((option) => (
                <option key={option.value} value={option.value}>{option.label}</option>
              ))}
            </select>
            <Input max={250} min={100} onChange={(event) => setHeightCm(event.target.value)} placeholder="Зріст, см" type="number" value={heightCm} />
            {updatePlayerMutation.error ? <p className="text-sm text-danger">{updatePlayerMutation.error.message}</p> : null}
            {updatePlayerMutation.isSuccess ? <p className="text-sm text-success">Дані гравця оновлено.</p> : null}
            <Button disabled={updatePlayerMutation.isPending || playerFormIncomplete} type="submit">
              <Save aria-hidden />
              Зберегти дані гравця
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

function isValidBirthDate(value: string, today: string) {
  return Boolean(value) && value >= "1900-01-01" && value <= today;
}
