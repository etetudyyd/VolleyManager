"use client";

import { FormEvent, useMemo, useState } from "react";
import { useQueries, useQuery, useQueryClient } from "@tanstack/react-query";
import { CalendarPlus, Plus, Save } from "lucide-react";

import { CreateMatchPayload, GenerateMatchesPayload, matchesQueryOptions } from "@/entities/matches/api";
import { Match } from "@/entities/matches/types";
import { teamsApi } from "@/entities/teams/api";
import { TournamentTeam } from "@/entities/teams/types";
import { getCurrentUser } from "@/entities/auth/api";
import { isAdmin } from "@/entities/auth/roles";
import { Button } from "@/shared/components/ui/button";
import { EmptyState } from "@/shared/components/ui/empty-state";
import { Input } from "@/shared/components/ui/input";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/shared/components/ui/sheet";
import { StatusBadge } from "@/shared/components/ui/status-badge";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/shared/components/ui/table";
import { TableShell } from "@/shared/components/ui/table-shell";
import { formatDateTime, shortId } from "@/shared/lib/format";
import TeamsItemSelector from "@/widgets/teams/teams-item-selector";
import TournamentItemSelector from "@/widgets/tournaments/tournaments-item-selector";
import { useMatchesTable } from "./model/use-matches-table";
import { useCreateMatch } from "./model/use-create-match";
import { useGenerateMatches } from "./model/use-generate-matches";
import { useUpdateMatchScore } from "./model/use-update-match-score";

const STATUS_OPTIONS = [
  { label: "Усі статуси", value: "" },
  { label: "Заплановано", value: "Scheduled" },
  { label: "Триває", value: "InProgress" },
  { label: "Завершено", value: "Completed" },
  { label: "Перенесено", value: "Postponed" },
  { label: "Скасовано", value: "Cancelled" },
];

const SORT_OPTIONS = [
  { label: "Дата матчу", value: "scheduledAt" },
  { label: "Локація", value: "court" },
  { label: "Статус", value: "status" },
];

const EMPTY_FORM: CreateMatchPayload = {
  tournamentId: "",
  homeTournamentTeamId: "",
  awayTournamentTeamId: "",
  scheduledAt: null,
  court: "Школа №232",
};

const EMPTY_GENERATE_FORM: GenerateMatchesPayload = {
  tournamentId: "",
  startAt: "",
  groupsCount: 1,
  matchDurationMinutes: 50,
  court: "Школа №232",
};

export function MatchesTable() {
  const queryClient = useQueryClient();
  const [status, setStatus] = useState("");
  const [sortBy, setSortBy] = useState("scheduledAt");
  const [sortDirection, setSortDirection] = useState<"asc" | "desc">("asc");
  const [form, setForm] = useState<CreateMatchPayload>(EMPTY_FORM);
  const [generateForm, setGenerateForm] = useState<GenerateMatchesPayload>(EMPTY_GENERATE_FORM);
  const [scoreMatch, setScoreMatch] = useState<Match | null>(null);
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [isGenerateOpen, setIsGenerateOpen] = useState(false);
  const [isScoreOpen, setIsScoreOpen] = useState(false);
  const [setsText, setSetsText] = useState("1:25:20\n2:25:18\n3:25:22");
  const [message, setMessage] = useState<string | null>(null);

  const { matches, totalItems, isPending, isError, error, cursorRef, isFetchingNextPage } =
    useMatchesTable({
      status: status || undefined,
      pageSize: 20,
      sortBy,
      sortDirection,
    });
  const currentUserQuery = useQuery({ queryKey: ["auth", "me"], queryFn: getCurrentUser, retry: false });
  const tournamentIds = useMemo(
    () => Array.from(new Set(matches.map((match) => match.tournamentId))).sort(),
    [matches],
  );
  const teamQueries = useQueries({
    queries: tournamentIds.map((tournamentId) => ({
      queryKey: ["teams", "matches-table-names", tournamentId],
      queryFn: () => teamsApi.getTeams({ tournamentId, pageSize: 100, sortBy: "name", sortDirection: "asc" }),
      staleTime: 60_000,
    })),
  });
  const canManageMatches = isAdmin(currentUserQuery.data);
  const teamNames = useMemo(
    () => new Map(teamQueries.flatMap((query) => query.data?.items ?? []).map((team) => [team.id, team.name])),
    [teamQueries],
  );

  const invalidate = () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] });

  const createMutation = useCreateMatch();
  const generateMutation = useGenerateMatches();
  const scoreMutation = useUpdateMatchScore();

  const mutationError =
    createMutation.error instanceof Error
      ? createMutation.error.message
      : generateMutation.error instanceof Error
        ? generateMutation.error.message
        : scoreMutation.error instanceof Error
          ? scoreMutation.error.message
          : null;
  const isCreateFormIncomplete = !form.tournamentId.trim() || !form.homeTournamentTeamId.trim() || !form.awayTournamentTeamId.trim();
  const isGenerateFormIncomplete = !generateForm.tournamentId.trim()
    || !generateForm.startAt.trim()
    || generateForm.groupsCount <= 0
    || (generateForm.matchDurationMinutes !== null
      && generateForm.matchDurationMinutes !== undefined
      && generateForm.matchDurationMinutes <= 0);
  const isScoreFormIncomplete = !scoreMatch || !setsText.trim();

  function onCreate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage(null);
    createMutation.createMatch(
      {
        tournamentId: form.tournamentId.trim(),
        homeTournamentTeamId: form.homeTournamentTeamId.trim(),
        awayTournamentTeamId: form.awayTournamentTeamId.trim(),
        scheduledAt: form.scheduledAt ? new Date(form.scheduledAt).toISOString() : null,
        court: form.court?.trim() || null,
      },
      {
        onSuccess: async () => {
          setForm(EMPTY_FORM);
          setIsCreateOpen(false);
          setMessage("Матч створено.");
          await invalidate();
        },
      },
    );
  }

  function onGenerate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage(null);

    generateMutation.generateMatches(
      {
        tournamentId: generateForm.tournamentId.trim(),
        startAt: new Date(generateForm.startAt).toISOString(),
        groupsCount: generateForm.groupsCount,
        matchDurationMinutes: generateForm.matchDurationMinutes,
        court: generateForm.court?.trim() || null,
      },
      {
        onSuccess: async (matches) => {
          setGenerateForm(EMPTY_GENERATE_FORM);
          setIsGenerateOpen(false);
          setMessage(`Згенеровано матчів: ${matches.length}.`);
          await invalidate();
        },
      },
    );
  }

  function onScore(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage(null);
    if (!scoreMatch) {
      return;
    }

    scoreMutation.updateMatchScore(
      { matchId: scoreMatch.id, payload: { sets: parseSets(setsText) } },
      {
        onSuccess: async () => {
          setScoreMatch(null);
          setIsScoreOpen(false);
          setMessage("Рахунок оновлено.");
          await invalidate();
        },
      },
    );
  }

  function openScore(match: Match) {
    setScoreMatch(match);
    setIsScoreOpen(true);
  }

  return (
    <TableShell title="Матчі" description="Календар матчів, створення і швидке внесення рахунку по сетах.">
      <div className="grid gap-3 border-b border-border bg-card px-4 py-4 md:px-5">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="grid gap-3 md:grid-cols-[160px_160px_140px]">
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setStatus(event.target.value)} value={status}>
              {STATUS_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setSortBy(event.target.value)} value={sortBy}>
              {SORT_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setSortDirection(event.target.value as "asc" | "desc")} value={sortDirection}>
              <option value="asc">За зростанням</option>
              <option value="desc">За спаданням</option>
            </select>
          </div>
          {canManageMatches ? (
            <div className="flex flex-wrap gap-2">
              <Button onClick={() => setIsGenerateOpen(true)} type="button" variant="secondary">
                <CalendarPlus aria-hidden />
                Згенерувати
              </Button>
              <Button onClick={() => setIsCreateOpen(true)} type="button">
                <Plus aria-hidden />
                Новий матч
              </Button>
            </div>
          ) : null}
        </div>
        {message ? <p className="text-sm text-success">{message}</p> : null}
        {mutationError ? <p className="text-sm text-danger">{mutationError}</p> : null}
      </div>

      <Sheet open={isCreateOpen} onOpenChange={setIsCreateOpen}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
          <SheetHeader>
            <SheetTitle>Новий матч</SheetTitle>
            <SheetDescription>Заплануйте матч між двома командами турніру.</SheetDescription>
          </SheetHeader>
          <form className="grid gap-3 px-6 pb-6" onSubmit={onCreate}>
            <TournamentItemSelector
              selectedItemsIds={form.tournamentId ? [form.tournamentId] : []}
              onTournamentChange={(itemIds) =>
                setForm((value) => ({
                  ...value,
                  tournamentId: itemIds[itemIds.length - 1] ?? "",
                  homeTournamentTeamId: "",
                  awayTournamentTeamId: "",
                }))
              }
            />
            <TeamsItemSelector
              selectedItemsIds={form.homeTournamentTeamId ? [form.homeTournamentTeamId] : []}
              excludeItemsIds={form.awayTournamentTeamId ? [form.awayTournamentTeamId] : []}
              tournamentId={form.tournamentId || undefined}
              disabled={!form.tournamentId}
              onTeamChange={(itemIds) =>
                setForm((value) => ({ ...value, homeTournamentTeamId: itemIds[itemIds.length - 1] ?? "" }))
              }
              placeholder="Оберіть домашню команду"
            />
            <TeamsItemSelector
              selectedItemsIds={form.awayTournamentTeamId ? [form.awayTournamentTeamId] : []}
              excludeItemsIds={form.homeTournamentTeamId ? [form.homeTournamentTeamId] : []}
              tournamentId={form.tournamentId || undefined}
              disabled={!form.tournamentId}
              onTeamChange={(itemIds) =>
                setForm((value) => ({ ...value, awayTournamentTeamId: itemIds[itemIds.length - 1] ?? "" }))
              }
              placeholder="Оберіть гостьову команду"
            />
            <div className="grid gap-2 sm:grid-cols-2">
              <Input onChange={(event) => setForm((value) => ({ ...value, scheduledAt: event.target.value || null }))} type="datetime-local" value={form.scheduledAt ?? ""} />
              <Input onChange={(event) => setForm((value) => ({ ...value, court: event.target.value || null }))} placeholder="Локація" value={form.court ?? ""} />
            </div>
            <Button disabled={createMutation.isPending || isCreateFormIncomplete} type="submit">
              <Plus aria-hidden />
              Створити матч
            </Button>
          </form>
        </SheetContent>
      </Sheet>

      <Sheet open={isGenerateOpen} onOpenChange={setIsGenerateOpen}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
          <SheetHeader>
            <SheetTitle>Генерація матчів</SheetTitle>
            <SheetDescription>Створіть груповий розклад round-robin для команд турніру.</SheetDescription>
          </SheetHeader>
          <form className="grid gap-3 px-6 pb-6" onSubmit={onGenerate}>
            <TournamentItemSelector
              selectedItemsIds={generateForm.tournamentId ? [generateForm.tournamentId] : []}
              onTournamentChange={(itemIds) =>
                setGenerateForm((value) => ({
                  ...value,
                  tournamentId: itemIds[itemIds.length - 1] ?? "",
                }))
              }
            />
            <Input
              onChange={(event) => setGenerateForm((value) => ({ ...value, startAt: event.target.value }))}
              type="datetime-local"
              value={generateForm.startAt}
            />
            <div className="grid gap-2 sm:grid-cols-2">
              <Input
                min={1}
                onChange={(event) =>
                  setGenerateForm((value) => ({ ...value, groupsCount: Number(event.target.value) || 1 }))
                }
                placeholder="Кількість груп"
                type="number"
                value={generateForm.groupsCount}
              />
              <Input
                min={10}
                onChange={(event) =>
                  setGenerateForm((value) => ({
                    ...value,
                    matchDurationMinutes: event.target.value ? Number(event.target.value) : null,
                  }))
                }
                placeholder="Тривалість, хв"
                type="number"
                value={generateForm.matchDurationMinutes ?? ""}
              />
            </div>
            <Input
              onChange={(event) => setGenerateForm((value) => ({ ...value, court: event.target.value || null }))}
              placeholder="Локація"
              value={generateForm.court ?? ""}
            />
            <Button disabled={generateMutation.isPending || isGenerateFormIncomplete} type="submit" variant="secondary">
              <CalendarPlus aria-hidden />
              Згенерувати розклад
            </Button>
          </form>
        </SheetContent>
      </Sheet>

      <Sheet open={isScoreOpen} onOpenChange={setIsScoreOpen}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
          <SheetHeader>
            <SheetTitle>Рахунок матчу</SheetTitle>
            <SheetDescription>Формат: номер сету:очки команди A:очки команди B.</SheetDescription>
          </SheetHeader>
          <form className="grid gap-3 px-6 pb-6" onSubmit={onScore}>
            <Input readOnly placeholder="Оберіть матч у таблиці" value={scoreMatch ? shortId(scoreMatch.id) : ""} />
            <textarea className="focus-ring min-h-24 rounded-lg border border-input bg-input/30 px-3 py-2 text-sm" onChange={(event) => setSetsText(event.target.value)} value={setsText} />
            <Button disabled={scoreMutation.isPending || isScoreFormIncomplete} type="submit" variant="secondary">
              <Save aria-hidden />
              Зберегти рахунок
            </Button>
          </form>
        </SheetContent>
      </Sheet>

      {isPending ? (
        <div className="grid min-h-80 place-items-center text-muted-foreground">Завантаження матчів...</div>
      ) : isError ? (
        <div className="p-4 text-danger">{error?.message ?? "Помилка завантаження."}</div>
      ) : matches.length === 0 ? (
        <EmptyState title="Матчі не знайдено" description="Змініть фільтри або створіть матч." />
      ) : (
        <>
          <div className="border-b border-border px-4 py-3 text-sm text-muted-foreground md:px-5">
            Показано <span className="font-semibold text-foreground">{matches.length}</span> з {totalItems}
          </div>
          <Table className="min-w-[1040px]">
            <TableHeader className="bg-muted/70">
              <TableRow>
                <TableHead>Дата</TableHead>
                <TableHead>Команди</TableHead>
                <TableHead>Майданчик</TableHead>
                <TableHead>Статус</TableHead>
                <TableHead className="text-right">Сети</TableHead>
                <TableHead>Рахунок сетів</TableHead>
                <TableHead>Переможець</TableHead>
                {canManageMatches ? <TableHead className="w-28 text-right">Дії</TableHead> : null}
              </TableRow>
            </TableHeader>
            <TableBody>
              {matches.map((match) => (
                <TableRow key={match.id}>
                  <TableCell className="text-muted-foreground">{formatDateTime(match.scheduledAt)}</TableCell>
                  <TableCell>
                    <div className="max-w-72 space-y-1 text-sm font-medium">
                      <p className="break-words">{getTeamName(teamNames, match.homeTournamentTeamId)}</p>
                      <p className="break-words text-muted-foreground">{getTeamName(teamNames, match.awayTournamentTeamId)}</p>
                    </div>
                  </TableCell>
                  <TableCell>{match.court ?? "Не вказано"}</TableCell>
                  <TableCell><StatusBadge status={match.status} /></TableCell>
                  <TableCell className="text-right font-semibold">{match.homeSetsWon}:{match.awaySetsWon}</TableCell>
                  <TableCell className="font-mono text-xs text-muted-foreground">{formatSetScores(match)}</TableCell>
                  <TableCell className="text-sm text-muted-foreground">
                    {match.winnerTournamentTeamId ? getTeamName(teamNames, match.winnerTournamentTeamId) : "Ще немає"}
                  </TableCell>
                  {canManageMatches ? (
                    <TableCell className="text-right">
                      <Button onClick={() => openScore(match)} size="sm" variant="outline">Рахунок</Button>
                    </TableCell>
                  ) : null}
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </>
      )}

      <div ref={cursorRef} className="border-t border-border px-4 py-5 text-center text-sm text-muted-foreground">
        {isFetchingNextPage ? "Завантаження наступних матчів..." : " "}
      </div>
    </TableShell>
  );
}

function parseSets(value: string) {
  const sets = value
    .split(/\r?\n/)
    .map((line) => line.trim())
    .filter(Boolean)
    .map((line) => {
      const [setNumber, homePoints, awayPoints] = line.split(":").map(Number);

      if (!setNumber || Number.isNaN(homePoints) || Number.isNaN(awayPoints)) {
        throw new Error("Невірний формат рахунку.");
      }

      return { setNumber, homePoints, awayPoints };
    });

  if (sets.length === 0) {
    throw new Error("Додайте хоча б один сет.");
  }

  return sets;
}

function formatSetScores(match: Match) {
  if (match.sets.length === 0) {
    return "Ще немає";
  }

  return match.sets
    .slice()
    .sort((first, second) => first.setNumber - second.setNumber)
    .map((set) => `${set.homePoints}:${set.awayPoints}`)
    .join(", ");
}

function getTeamName(teams: ReadonlyMap<string, TournamentTeam["name"]>, teamId: string) {
  return teams.get(teamId) ?? `Команда ${shortId(teamId)}`;
}
