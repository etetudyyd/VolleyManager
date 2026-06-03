"use client";

import { useParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, CalendarDays, IdCard, Shield, UserRound } from "lucide-react";

import { playersApi } from "@/entities/players/api";
import { AvatarThumbnail } from "@/features/media-files/avatar-thumbnail";
import { ButtonLink } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { ErrorPanel } from "@/shared/components/ui/error-panel";
import { formatDate } from "@/shared/lib/format";

const POSITION_LABELS: Record<string, string> = {
  Setter: "Зв'язуючий",
  OutsideHitter: "Догравальник",
  Opposite: "Діагональний",
  MiddleBlocker: "Центральний",
  Libero: "Ліберо",
  Universal: "Універсал",
};

const GENDER_LABELS: Record<string, string> = {
  Male: "Чоловіча",
  Female: "Жіноча",
};

export default function PlayerProfilePage() {
  const params = useParams<{ id: string }>();
  const playerId = params.id;

  const playerQuery = useQuery({
    queryKey: ["players", "details", playerId],
    queryFn: () => playersApi.getPlayer(playerId),
    retry: false,
  });

  if (playerQuery.isLoading) {
    return (
      <div className="px-4 py-8 text-sm text-muted-foreground md:px-0">
        Завантаження профілю гравця...
      </div>
    );
  }

  if (playerQuery.isError || !playerQuery.data) {
    return (
      <div className="px-4 md:px-0">
        <ErrorPanel message={playerQuery.error instanceof Error ? playerQuery.error.message : "Не вдалося завантажити профіль гравця"} />
      </div>
    );
  }

  const player = playerQuery.data;
  const fullName = `${player.lastName} ${player.firstName}`;

  return (
    <div className="mx-auto max-w-4xl space-y-5 px-4 py-8 md:px-0">
      <ButtonLink href="/players" size="sm" variant="outline">
        <ArrowLeft aria-hidden />
        До гравців
      </ButtonLink>

      <section className="rounded-lg border border-border bg-surface p-5 shadow-panel">
        <div className="flex flex-col gap-5 sm:flex-row sm:items-center">
          <AvatarThumbnail
            alt={fullName}
            className="size-24 text-xl"
            fallback={getInitials(player.firstName, player.lastName)}
            ownerId={player.userId}
            ownerType="user"
          />
          <div className="min-w-0">
            <p className="text-sm text-muted-foreground">Профіль гравця</p>
            <h1 className="mt-1 break-words text-3xl font-semibold tracking-normal">{fullName}</h1>
            <p className="mt-2 text-sm text-muted-foreground">
              {labelPosition(player.position)}
            </p>
          </div>
        </div>
      </section>

      <div className="grid gap-5 lg:grid-cols-[minmax(0,1fr)_320px]">
        <Card>
          <CardHeader>
            <CardTitle>Основна інформація</CardTitle>
            <CardDescription>Дані профілю, які використовуються в заявках і складах команд.</CardDescription>
          </CardHeader>
          <CardContent className="grid gap-3 sm:grid-cols-2">
            <Info icon={UserRound} label="Ім'я" value={player.firstName} />
            <Info icon={UserRound} label="Прізвище" value={player.lastName} />
            <Info icon={Shield} label="Позиція" value={labelPosition(player.position)} />
            <Info icon={UserRound} label="Стать" value={labelGender(player.gender)} />
            <Info icon={CalendarDays} label="Дата народження" value={player.birthDate ? formatDate(player.birthDate) : "Не вказано"} />
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Ідентифікатори</CardTitle>
            <CardDescription>Службові дані для адміністрування.</CardDescription>
          </CardHeader>
          <CardContent className="space-y-3">
            <Info icon={IdCard} label="Player ID" value={player.id} mono />
            <Info icon={IdCard} label="User ID" value={player.userId ?? "Не прив'язано"} mono />
          </CardContent>
        </Card>
      </div>
    </div>
  );
}

function Info({
  icon: Icon,
  label,
  value,
  mono,
}: {
  icon: typeof UserRound;
  label: string;
  value: string;
  mono?: boolean;
}) {
  return (
    <div className="flex min-w-0 items-start gap-3 rounded-md border border-border p-3">
      <Icon aria-hidden className="mt-0.5 size-4 shrink-0 text-muted-foreground" />
      <div className="min-w-0">
        <p className="text-xs uppercase text-muted-foreground">{label}</p>
        <p className={mono ? "mt-1 break-all font-mono text-xs" : "mt-1 break-words text-sm font-medium"}>{value}</p>
      </div>
    </div>
  );
}

function labelPosition(position: string | null | undefined) {
  return position ? POSITION_LABELS[position] ?? position : "Не вказано";
}

function labelGender(gender: string | null | undefined) {
  return gender ? GENDER_LABELS[gender] ?? gender : "Не вказано";
}

function getInitials(firstName: string, lastName: string) {
  return `${firstName.at(0) ?? ""}${lastName.at(0) ?? ""}`.toUpperCase() || "VM";
}
