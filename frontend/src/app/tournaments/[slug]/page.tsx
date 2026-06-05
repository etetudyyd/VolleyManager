import type { Metadata } from "next";
import { ArrowLeft, CalendarClock, Clock3, MapPin, Swords } from "lucide-react";
import { getMatches, getTournamentDetails, getTournamentTeams } from "@/shared/api/client";
import type { Match, TournamentTeam } from "@/shared/api/types";
import { AvatarThumbnail } from "@/features/media-files/avatar-thumbnail";
import { TournamentAvatarUploader } from "@/features/media-files/tournament-avatar-uploader";
import { TournamentRegistrationPanel } from "@/features/tournament-teams/tournament-registration-panel";
import { formatDate, formatDateTime, formatMoney, shortId } from "@/shared/lib/format";
import { Badge } from "@/shared/components/ui/badge";
import { ButtonLink } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { EmptyState } from "@/shared/components/ui/empty-state";
import { ErrorPanel } from "@/shared/components/ui/error-panel";
import { StatusBadge } from "@/shared/components/ui/status-badge";

export const metadata: Metadata = {
  title: "Деталі турніру",
};

export default async function TournamentDetailsPage({
  params,
}: {
  params: Promise<{ slug: string }>;
}) {
  const { slug } = await params;

  try {
    const tournament = await getTournamentDetails(slug);
    const [matches, teams] = await Promise.all([
      getMatches({
        tournamentId: tournament.id,
        pageSize: "80",
        sortBy: "scheduledAt",
        sortDirection: "asc",
      }),
      getTournamentTeams({
        tournamentId: tournament.id,
        pageSize: "80",
        sortBy: "name",
        sortDirection: "asc",
      }),
    ]);

    const plannedMatches = matches.items.filter((match) => match.status === "Scheduled");
    const groupedMatches = groupMatchesByDate(matches.items);
    const teamNames = new Map(teams.items.map((team) => [team.id, team.name]));

    return (
      <div className="space-y-5 px-4 md:px-0">
        <section className="rounded-lg border border-border bg-surface shadow-panel">
          <div className="border-b border-border p-4 md:p-5">
            <ButtonLink className="mb-4" href="/tournaments" size="sm" variant="outline">
              <ArrowLeft aria-hidden size={16} />
              До турнірів
            </ButtonLink>
            <div className="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
              <div className="flex min-w-0 flex-col gap-4 sm:flex-row sm:items-center">
                <AvatarThumbnail
                  alt={tournament.title}
                  className="size-20 text-lg"
                  fallback={getInitials(tournament.title)}
                  ownerId={tournament.id}
                  ownerType="tournament"
                />
                <div className="min-w-0">
                  <h1 className="text-2xl font-semibold tracking-normal md:text-3xl">{tournament.title}</h1>
                  <p className="mt-1 font-mono text-sm text-muted-foreground">{tournament.slug}</p>
                </div>
              </div>
              <StatusBadge status={tournament.status} />
            </div>
            {tournament.description ? (
              <p className="mt-4 max-w-3xl text-sm leading-6 text-muted-foreground">{tournament.description}</p>
            ) : null}
            <TournamentAvatarUploader
              className="mt-4"
              initials={getInitials(tournament.title)}
              ownerId={tournament.id}
              title="Аватар турніру"
            />
          </div>
          <dl className="grid gap-px bg-border sm:grid-cols-2 lg:grid-cols-3">
            <Info label="Дата проведення" value={formatDateTime(tournament.startsAt)} />
            <Info label="Дедлайн реєстрації" value={formatDateTime(tournament.registrationDeadline)} />
            <Info label="Максимум команд" value={String(tournament.maxTeams)} />
            <Info label="Груп" value={String(tournament.maxGroupsPerTeam)} />
            <Info label="Тип" value={tournament.tournamentType} />
            <Info label="Внесок" value={formatMoney(tournament.registrationFee)} />
        
          </dl>
        </section>

        <TournamentRegistrationPanel
          maxTeams={tournament.maxTeams}
          registrationDeadline={tournament.registrationDeadline}
          tournamentId={tournament.id}
        />

        <section className="grid gap-5 lg:grid-cols-[minmax(0,1fr)_380px]">
          <Card>
            <CardHeader className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
              <div>
                <CardTitle>Розклад турніру</CardTitle>
                <CardDescription>Усі матчі цього турніру, згруповані за датою.</CardDescription>
              </div>
              <Badge variant="outline">{matches.totalCount} матчів</Badge>
            </CardHeader>
            <CardContent className="space-y-4">
              {groupedMatches.length > 0 ? (
                groupedMatches.map((group) => (
                  <div className="space-y-2" key={group.dateLabel}>
                    <div className="flex items-center gap-2 text-sm font-semibold">
                      <CalendarClock className="text-primary" size={16} />
                      {group.dateLabel}
                    </div>
                    <div className="grid gap-2">
                      {group.matches.map((match) => (
                        <ScheduleMatchCard key={match.id} match={match} teams={teamNames} />
                      ))}
                    </div>
                  </div>
                ))
              ) : (
                <EmptyState
                  title="Розклад ще порожній"
                  description="Коли матчі будуть створені, вони з'являться на сторінці турніру."
                />
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Заплановані матчі</CardTitle>
              <CardDescription>Матчі зі статусом Scheduled для швидкої підготовки.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              {plannedMatches.length > 0 ? (
                plannedMatches.map((match) => <PlannedMatchCard key={match.id} match={match} teams={teamNames} />)
              ) : (
                <div className="rounded-lg border border-dashed border-border p-4 text-sm text-muted-foreground">
                  Запланованих матчів поки немає.
                </div>
              )}
            </CardContent>
          </Card>
        </section>
      </div>
    );
  } catch (error) {
    return (
      <div className="px-4 md:px-0">
        <ErrorPanel message={error instanceof Error ? error.message : "Не вдалося завантажити турнір"} />
      </div>
    );
  }
}

function Info({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <div className="bg-surface p-4">
      <dt className="text-xs uppercase text-muted-foreground">{label}</dt>
      <dd className={`mt-1 text-sm font-medium ${mono ? "break-all font-mono text-xs" : ""}`}>{value}</dd>
    </div>
  );
}

function ScheduleMatchCard({ match, teams }: { match: Match; teams: ReadonlyMap<string, TournamentTeam["name"]> }) {
  const homeTeam = getTeamName(teams, match.homeTournamentTeamId);
  const awayTeam = getTeamName(teams, match.awayTournamentTeamId);

  return (
    <article className="rounded-lg border border-border p-3">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="space-y-1">
          <div className="flex items-center gap-2 text-sm font-medium">
            <Clock3 className="text-muted-foreground" size={15} />
            {formatDateTime(match.scheduledAt)}
          </div>
          <div className="flex items-center gap-2 text-sm text-muted-foreground">
            <Swords size={14} />
            <span className="min-w-0 break-words">
              {homeTeam} - {awayTeam}
            </span>
          </div>
        </div>
        <div className="flex items-center justify-between gap-3 sm:justify-end">
          <span className="inline-flex items-center gap-1 text-sm text-muted-foreground">
            <MapPin size={14} />
            {match.court ?? "Майданчик не вказано"}
          </span>
          <StatusBadge status={match.status} />
        </div>
      </div>
      {match.status === "Completed" ? (
        <div className="mt-3 grid gap-1 rounded-md bg-muted p-2 text-sm">
          <p className="font-semibold">Рахунок за сетами: {match.homeSetsWon}:{match.awaySetsWon}</p>
          <p className="font-mono text-xs text-muted-foreground">{formatSetScores(match)}</p>
        </div>
      ) : null}
    </article>
  );
}

function PlannedMatchCard({ match, teams }: { match: Match; teams: ReadonlyMap<string, TournamentTeam["name"]> }) {
  const homeTeam = getTeamName(teams, match.homeTournamentTeamId);
  const awayTeam = getTeamName(teams, match.awayTournamentTeamId);

  return (
    <article className="rounded-lg border border-border p-3">
      <p className="text-sm font-semibold">{formatDateTime(match.scheduledAt)}</p>
      <p className="mt-1 text-sm text-muted-foreground">
        {homeTeam} - {awayTeam}
      </p>
      <div className="mt-3 flex items-center justify-between gap-2">
        <span className="text-sm text-muted-foreground">{match.court ?? "Майданчик не вказано"}</span>
        <StatusBadge status={match.status} />
      </div>
    </article>
  );
}

function getTeamName(teams: ReadonlyMap<string, TournamentTeam["name"]>, teamId: string) {
  return teams.get(teamId) ?? `Команда ${shortId(teamId)}`;
}

function formatSetScores(match: Match) {
  if (match.sets.length === 0) {
    return "Детальний рахунок сетів ще не внесено";
  }

  return match.sets
    .slice()
    .sort((first, second) => first.setNumber - second.setNumber)
    .map((set) => `${set.homePoints}:${set.awayPoints}`)
    .join(", ");
}

function getInitials(title: string) {
  const words = title.split(/\s+/).filter(Boolean);
  return words
    .slice(0, 2)
    .map((word) => word.at(0))
    .join("")
    .toUpperCase() || "VM";
}

function groupMatchesByDate(matches: Match[]) {
  const groups = new Map<string, Match[]>();

  for (const match of matches) {
    const dateLabel = match.scheduledAt ? formatDate(match.scheduledAt) : "Без дати";
    groups.set(dateLabel, [...(groups.get(dateLabel) ?? []), match]);
  }

  return Array.from(groups, ([dateLabel, groupMatches]) => ({
    dateLabel,
    matches: groupMatches,
  }));
}
