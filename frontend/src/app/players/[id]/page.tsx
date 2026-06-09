"use client";

import Link from "next/link";
import { useParams } from "next/navigation";
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, CalendarDays, IdCard, Shield, Trophy, UserRound, UsersRound } from "lucide-react";

import { playersApi } from "@/entities/players/api";
import { teamsApi } from "@/entities/teams/api";
import { AvatarThumbnail } from "@/features/media-files/avatar-thumbnail";
import { Badge } from "@/shared/components/ui/badge";
import { ButtonLink } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { EmptyState } from "@/shared/components/ui/empty-state";
import { ErrorPanel } from "@/shared/components/ui/error-panel";
import { formatDate } from "@/shared/lib/format";
import { cn } from "@/shared/lib/utils";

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

const TOURNAMENT_STATUS_LABELS: Record<string, string> = {
  Draft: "Чернетка",
  RegistrationOpen: "Реєстрація відкрита",
  RegistrationClosed: "Реєстрація закрита",
  InProgress: "Триває",
  Completed: "Завершено",
  Archived: "Архів",
};

type ProfileTab = "details" | "tournaments";

export default function PlayerProfilePage() {
  const params = useParams<{ id: string }>();
  const playerId = params.id;
  const [activeTab, setActiveTab] = useState<ProfileTab>("details");

  const playerQuery = useQuery({
    queryKey: ["players", "details", playerId],
    queryFn: () => playersApi.getPlayer(playerId),
    retry: false,
  });

  const tournamentsQuery = useQuery({
    queryKey: ["players", "played-tournaments", playerId],
    queryFn: () => teamsApi.getPlayerTournaments(playerId),
    enabled: activeTab === "tournaments",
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

      <div className="flex flex-wrap gap-2 border-b border-border">
        <TabButton active={activeTab === "details"} onClick={() => setActiveTab("details")}>
          <UserRound aria-hidden />
          Інформація
        </TabButton>
        <TabButton active={activeTab === "tournaments"} onClick={() => setActiveTab("tournaments")}>
          <Trophy aria-hidden />
          Зіграні турніри
        </TabButton>
      </div>

      {activeTab === "details" ? (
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
      ) : (
        <Card>
          <CardHeader>
            <CardTitle>Зіграні турніри</CardTitle>
            <CardDescription>Турніри, де команда гравця має завершені матчі.</CardDescription>
          </CardHeader>
          <CardContent>
            {tournamentsQuery.isLoading ? (
              <p className="text-sm text-muted-foreground">Завантаження турнірів...</p>
            ) : null}

            {tournamentsQuery.isError ? (
              <ErrorPanel message={tournamentsQuery.error instanceof Error ? tournamentsQuery.error.message : "Не вдалося завантажити турніри гравця"} />
            ) : null}

            {!tournamentsQuery.isLoading && !tournamentsQuery.isError && tournamentsQuery.data?.length === 0 ? (
              <EmptyState title="Зіграних турнірів ще немає" description="Після завершених матчів турніри з'являться в цьому списку." />
            ) : null}

            <div className="grid gap-3">
              {tournamentsQuery.data?.map((tournament) => (
                <Link
                  className="rounded-md border border-border p-4 transition-colors hover:bg-muted/50"
                  href={`/tournaments/${tournament.slug}`}
                  key={`${tournament.tournamentId}-${tournament.teamId}`}
                >
                  <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                    <div className="min-w-0">
                      <h2 className="break-words text-base font-semibold">{tournament.title}</h2>
                      <div className="mt-2 flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
                        <span className="inline-flex items-center gap-1">
                          <UsersRound aria-hidden className="size-4" />
                          {tournament.teamName}
                        </span>
                        <span>
                          {formatDate(tournament.startsAt)} - {formatDate(tournament.endsAt)}
                        </span>
                      </div>
                    </div>
                    <div className="flex shrink-0 flex-wrap gap-2">
                      <Badge variant={tournament.status === "Completed" || tournament.status === "Archived" ? "success" : "outline"}>
                        {labelTournamentStatus(tournament.status)}
                      </Badge>
                      <Badge variant="secondary">{tournament.completedMatchesCount} матчів</Badge>
                    </div>
                  </div>
                </Link>
              ))}
            </div>
          </CardContent>
        </Card>
      )}
    </div>
  );
}

function TabButton({
  active,
  children,
  onClick,
}: {
  active: boolean;
  children: React.ReactNode;
  onClick: () => void;
}) {
  return (
    <button
      className={cn(
        "inline-flex h-10 items-center gap-2 border-b-2 px-3 text-sm font-medium transition-colors",
        active
          ? "border-primary text-foreground"
          : "border-transparent text-muted-foreground hover:text-foreground",
      )}
      onClick={onClick}
      type="button"
    >
      {children}
    </button>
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

function labelTournamentStatus(status: string) {
  return TOURNAMENT_STATUS_LABELS[status] ?? status;
}

function getInitials(firstName: string, lastName: string) {
  return `${firstName.at(0) ?? ""}${lastName.at(0) ?? ""}`.toUpperCase() || "VM";
}
