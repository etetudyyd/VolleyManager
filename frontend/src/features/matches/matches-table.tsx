"use client";

import { Fragment, FormEvent, useMemo, useState } from "react";
import { useQueries, useQuery } from "@tanstack/react-query";
import { CalendarPlus, Pencil, Plus, RefreshCw, RotateCw, Save, Trash2 } from "lucide-react";

import { CreateMatchPayload, GenerateMatchesPayload } from "@/entities/matches/api";
import { Match } from "@/entities/matches/types";
import { teamsApi } from "@/entities/teams/api";
import { TournamentTeam } from "@/entities/teams/types";
import { getCurrentUser } from "@/entities/auth/api";
import { isAdmin } from "@/entities/auth/roles";
import { Button } from "@/shared/components/ui/button";
import { ConfirmDialog } from "@/shared/components/ui/confirm-dialog";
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
import { useRotateGames } from "./model/use-rotate-games";
import { useSyncMatchStatuses } from "./model/use-sync-match-statuses";
import { useUpdateMatchStatus } from "./model/use-update-match-status";
import { useUpdateMatch } from "./model/use-update-match";
import { useDeleteMatch } from "./model/use-delete-match";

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
  includePlayoffTemplates: true,
  playoffTeamsCount: null,
};

const EMPTY_ROTATE_FORM = { firstMatchId: "", secondMatchId: "" };

export function MatchesTable() {
  const [status, setStatus] = useState("");
  const [selectedTournamentIds, setSelectedTournamentIds] = useState<string[]>([]);
  const [sortBy, setSortBy] = useState("scheduledAt");
  const [sortDirection, setSortDirection] = useState<"asc" | "desc">("asc");
  const [form, setForm] = useState<CreateMatchPayload>(EMPTY_FORM);
  const [editingMatch, setEditingMatch] = useState<Match | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Match | null>(null);
  const [generateForm, setGenerateForm] = useState<GenerateMatchesPayload>(EMPTY_GENERATE_FORM);
  const [scoreMatch, setScoreMatch] = useState<Match | null>(null);
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [isGenerateOpen, setIsGenerateOpen] = useState(false);
  const [isRotateOpen, setIsRotateOpen] = useState(false);
  const [rotateForm, setRotateForm] = useState(EMPTY_ROTATE_FORM);
  const [isScoreOpen, setIsScoreOpen] = useState(false);
  const [setsText, setSetsText] = useState("1:25:20\n2:25:18\n3:25:22");

  const { matches, totalItems, isPending, isError, error, cursorRef, isFetchingNextPage } =
    useMatchesTable({
      status: status || undefined,
      tournamentIds: selectedTournamentIds.length > 0 ? selectedTournamentIds : undefined,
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
  const sectionedMatches = useMemo(() => sortMatchesByStage(matches), [matches]);

  const createMutation = useCreateMatch();
  const generateMutation = useGenerateMatches();
  const scoreMutation = useUpdateMatchScore();
  const rotateMutation = useRotateGames();
  const syncStatusesMutation = useSyncMatchStatuses();
  const updateStatusMutation = useUpdateMatchStatus();
  const updateMatchMutation = useUpdateMatch();
  const deleteMatchMutation = useDeleteMatch();

  const isEditingMatch = Boolean(editingMatch);
  const isCreateFormIncomplete = !form.tournamentId.trim()
    || (!isEditingMatch && (!form.homeTournamentTeamId.trim() || !form.awayTournamentTeamId.trim()));
  const isGenerateFormIncomplete = !generateForm.tournamentId.trim()
    || !generateForm.startAt.trim()
    || generateForm.groupsCount <= 0
    || (generateForm.matchDurationMinutes !== null
      && generateForm.matchDurationMinutes !== undefined
      && generateForm.matchDurationMinutes <= 0);
  const isScoreFormIncomplete = !scoreMatch || !setsText.trim();
  const isRotateFormIncomplete = !rotateForm.firstMatchId || !rotateForm.secondMatchId || rotateForm.firstMatchId === rotateForm.secondMatchId;

  function onCreate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (editingMatch) {
      updateMatchMutation.updateMatch(
        {
          matchId: editingMatch.id,
          payload: {
            homeTournamentTeamId: form.homeTournamentTeamId.trim() || null,
            awayTournamentTeamId: form.awayTournamentTeamId.trim() || null,
            scheduledAt: form.scheduledAt ? new Date(form.scheduledAt).toISOString() : null,
            court: form.court?.trim() || null,
          },
        },
        {
          onSuccess: () => {
            closeMatchForm();
          },
        },
      );
      return;
    }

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
          closeMatchForm();
        },
      },
    );
  }

  function onGenerate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    generateMutation.generateMatches(
      {
        tournamentId: generateForm.tournamentId.trim(),
        startAt: new Date(generateForm.startAt).toISOString(),
        groupsCount: generateForm.groupsCount,
        matchDurationMinutes: generateForm.matchDurationMinutes,
        court: generateForm.court?.trim() || null,
        includePlayoffTemplates: generateForm.includePlayoffTemplates,
        playoffTeamsCount: generateForm.playoffTeamsCount,
      },
      {
        onSuccess: async () => {
          setGenerateForm(EMPTY_GENERATE_FORM);
          setIsGenerateOpen(false);
        },
      },
    );
  }

  function onScore(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!scoreMatch) {
      return;
    }

    scoreMutation.updateMatchScore(
      { matchId: scoreMatch.id, payload: { sets: parseSets(setsText) } },
      {
        onSuccess: async () => {
          setScoreMatch(null);
          setIsScoreOpen(false);
        },
      },
    );
  }

  function openScore(match: Match) {
    setScoreMatch(match);
    setIsScoreOpen(true);
  }

  function openCreateForm() {
    setEditingMatch(null);
    setForm(EMPTY_FORM);
    setIsCreateOpen(true);
  }

  function openEditForm(match: Match) {
    setEditingMatch(match);
    setForm({
      tournamentId: match.tournamentId,
      homeTournamentTeamId: match.homeTournamentTeamId ?? "",
      awayTournamentTeamId: match.awayTournamentTeamId ?? "",
      scheduledAt: toDateTimeLocal(match.scheduledAt),
      court: match.court ?? "",
    });
    setIsCreateOpen(true);
  }

  function closeMatchForm() {
    setForm(EMPTY_FORM);
    setEditingMatch(null);
    setIsCreateOpen(false);
  }

  function onRotate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    rotateMutation.rotateGames(
      {
        firstMatchId: rotateForm.firstMatchId,
        secondMatchId: rotateForm.secondMatchId,
      },
      {
        onSuccess: () => {
          setRotateForm(EMPTY_ROTATE_FORM);
          setIsRotateOpen(false);
        },
      },
    );
  }

  return (
    <TableShell title="Матчі" description="Календар матчів, створення і швидке внесення рахунку по сетах.">
      <div className="grid gap-3 border-b border-border bg-card px-4 py-4 md:px-5">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="grid gap-3 md:grid-cols-[minmax(240px,1fr)_160px_160px_140px]">
            <TournamentItemSelector
              selectedItemsIds={selectedTournamentIds}
              onTournamentChange={setSelectedTournamentIds}
            />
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
              <Button onClick={() => syncStatusesMutation.syncMatchStatuses()} type="button" variant="outline">
                <RefreshCw aria-hidden />
                Синхронізувати
              </Button>
              <Button onClick={() => setIsRotateOpen(true)} type="button" variant="outline">
                <RotateCw aria-hidden />
                Поміняти ігри
              </Button>
              <Button onClick={() => setIsGenerateOpen(true)} type="button" variant="secondary">
                <CalendarPlus aria-hidden />
                Згенерувати
              </Button>
              <Button onClick={openCreateForm} type="button">
                <Plus aria-hidden />
                Новий матч
              </Button>
            </div>
          ) : null}
        </div>
      </div>

      <Sheet open={isCreateOpen} onOpenChange={(open) => (open ? setIsCreateOpen(true) : closeMatchForm())}>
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
            <Button disabled={createMutation.isPending || updateMatchMutation.isPending || isCreateFormIncomplete} type="submit">
              <Plus aria-hidden />
              Створити матч
            </Button>
          </form>
        </SheetContent>
      </Sheet>

      <ConfirmDialog
        description={deleteTarget ? `Матч ${formatMatchOption(deleteTarget, teamNames)} буде видалено. Цю дію не можна скасувати.` : ""}
        isPending={deleteMatchMutation.isPending}
        onConfirm={() => {
          if (!deleteTarget) {
            return;
          }

          deleteMatchMutation.deleteMatch(deleteTarget.id, {
            onSuccess: () => {
              setDeleteTarget(null);
            },
          });
        }}
        onOpenChange={(open) => {
          if (!open) {
            setDeleteTarget(null);
          }
        }}
        open={Boolean(deleteTarget)}
        title="Видалити матч?"
      />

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
            <label className="flex items-center gap-2 text-sm">
              <input
                checked={Boolean(generateForm.includePlayoffTemplates)}
                onChange={(event) =>
                  setGenerateForm((value) => ({ ...value, includePlayoffTemplates: event.target.checked }))
                }
                type="checkbox"
              />
              Створити шаблони плейоф і фіналів
            </label>
            <Input
              min={2}
              onChange={(event) =>
                setGenerateForm((value) => ({
                  ...value,
                  playoffTeamsCount: event.target.value ? Number(event.target.value) : null,
                }))
              }
              placeholder="Команд у плейоф, напр. 8"
              type="number"
              value={generateForm.playoffTeamsCount ?? ""}
            />
            <Button disabled={generateMutation.isPending || isGenerateFormIncomplete} type="submit" variant="secondary">
              <CalendarPlus aria-hidden />
              Згенерувати розклад
            </Button>
          </form>
        </SheetContent>
      </Sheet>

      <Sheet open={isRotateOpen} onOpenChange={setIsRotateOpen}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
          <SheetHeader>
            <SheetTitle>Поміняти ігри місцями</SheetTitle>
            <SheetDescription>Дата та майданчик першої гри будуть поміняні з датою та майданчиком другої.</SheetDescription>
          </SheetHeader>
          <form className="grid gap-3 px-6 pb-6" onSubmit={onRotate}>
            <select
              className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm"
              onChange={(event) => setRotateForm((value) => ({ ...value, firstMatchId: event.target.value }))}
              value={rotateForm.firstMatchId}
            >
              <option value="">Перша гра</option>
              {matches.map((match) => (
                <option key={match.id} value={match.id}>
                  {formatMatchOption(match, teamNames)}
                </option>
              ))}
            </select>
            <select
              className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm"
              onChange={(event) => setRotateForm((value) => ({ ...value, secondMatchId: event.target.value }))}
              value={rotateForm.secondMatchId}
            >
              <option value="">Друга гра</option>
              {matches.map((match) => (
                <option key={match.id} value={match.id} disabled={match.id === rotateForm.firstMatchId}>
                  {formatMatchOption(match, teamNames)}
                </option>
              ))}
            </select>
            <Button disabled={rotateMutation.isPending || isRotateFormIncomplete} type="submit" variant="secondary">
              <RotateCw aria-hidden />
              Поміняти місцями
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
              {sectionedMatches.map((match, index) => (
                <Fragment key={match.id}>
                  {shouldShowStageHeader(sectionedMatches, match, index) ? (
                    <TableRow className="bg-muted/40 hover:bg-muted/40">
                      <TableCell colSpan={canManageMatches ? 8 : 7}>
                        <div className="flex items-center justify-between gap-3 py-1">
                          <span className="text-sm font-semibold text-foreground">{getStageSectionLabel(match.stage)}</span>
                          <span className="text-xs text-muted-foreground">{getStageSectionDescription(match.stage)}</span>
                        </div>
                      </TableCell>
                    </TableRow>
                  ) : null}
                  <TableRow>
                  <TableCell className="text-muted-foreground">{formatDateTime(match.scheduledAt)}</TableCell>
                  <TableCell>
                    <div className="max-w-72 space-y-1 text-sm font-medium">
                      <p className="break-words">{getTeamName(teamNames, match.homeTournamentTeamId, match.homePlaceholder)}</p>
                      <p className="break-words text-muted-foreground">{getTeamName(teamNames, match.awayTournamentTeamId, match.awayPlaceholder)}</p>
                      <p className="text-xs text-muted-foreground">{formatStage(match)}</p>
                    </div>
                  </TableCell>
                  <TableCell>{match.court ?? "Не вказано"}</TableCell>
                  <TableCell>
                    {canManageMatches ? (
                      <select
                        className="focus-ring h-8 rounded-4xl border border-input bg-input/30 px-2 text-xs"
                        disabled={updateStatusMutation.isPending}
                        onChange={(event) => updateStatusMutation.updateMatchStatus({ matchId: match.id, status: event.target.value })}
                        value={match.status}
                      >
                        {STATUS_OPTIONS.filter((option) => option.value).map((option) => (
                          <option key={option.value} value={option.value}>{option.label}</option>
                        ))}
                      </select>
                    ) : (
                      <StatusBadge status={match.status} />
                    )}
                  </TableCell>
                  <TableCell className="text-right font-semibold">{match.homeSetsWon}:{match.awaySetsWon}</TableCell>
                  <TableCell className="font-mono text-xs text-muted-foreground">{formatSetScores(match)}</TableCell>
                  <TableCell className="text-sm text-muted-foreground">
                    {match.winnerTournamentTeamId ? getTeamName(teamNames, match.winnerTournamentTeamId, null) : "Ще немає"}
                  </TableCell>
                  {canManageMatches ? (
                    <TableCell className="text-right">
                      <div className="flex justify-end gap-2">
                      <Button onClick={() => openScore(match)} size="sm" variant="outline">Рахунок</Button>
                        <Button onClick={() => openEditForm(match)} size="icon-sm" type="button" variant="outline">
                          <Pencil aria-hidden />
                          <span className="sr-only">Редагувати</span>
                        </Button>
                        <Button onClick={() => setDeleteTarget(match)} size="icon-sm" type="button" variant="destructive">
                          <Trash2 aria-hidden />
                          <span className="sr-only">Видалити</span>
                        </Button>
                      </div>
                    </TableCell>
                  ) : null}
                  </TableRow>
                </Fragment>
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

function sortMatchesByStage(matches: Match[]) {
  return matches
    .slice()
    .sort((first, second) => {
      const stageDiff = getStageSortOrder(first.stage) - getStageSortOrder(second.stage);
      if (stageDiff !== 0) {
        return stageDiff;
      }

      const firstTime = first.scheduledAt ? new Date(first.scheduledAt).getTime() : Number.MAX_SAFE_INTEGER;
      const secondTime = second.scheduledAt ? new Date(second.scheduledAt).getTime() : Number.MAX_SAFE_INTEGER;
      if (firstTime !== secondTime) {
        return firstTime - secondTime;
      }

      return (first.bracketPosition ?? 0) - (second.bracketPosition ?? 0);
    });
}

function shouldShowStageHeader(matches: Match[], match: Match, index: number) {
  return index === 0 || matches[index - 1]?.stage !== match.stage;
}

function getStageSortOrder(stage: string) {
  switch (stage) {
    case "Group":
      return 0;
    case "RoundOf16":
      return 1;
    case "QuarterFinal":
      return 2;
    case "SemiFinal":
      return 3;
    case "ThirdPlace":
      return 4;
    case "Final":
      return 5;
    default:
      return 99;
  }
}

function getStageSectionLabel(stage: string) {
  switch (stage) {
    case "RoundOf16":
      return "Плейоф: 1/8 фіналу";
    case "QuarterFinal":
      return "Плейоф: 1/4 фіналу";
    case "SemiFinal":
      return "Плейоф: півфінали";
    case "ThirdPlace":
      return "Матч за 3-4 місце";
    case "Final":
      return "Фінал";
    default:
      return "Груповий етап";
  }
}

function getStageSectionDescription(stage: string) {
  switch (stage) {
    case "Group":
      return "Матчі в групах";
    case "Final":
      return "Головний матч турніру";
    case "ThirdPlace":
      return "Окрема гра за бронзу";
    default:
      return "Ігри на вибування";
  }
}

function getTeamName(teams: ReadonlyMap<string, TournamentTeam["name"]>, teamId: string | null, placeholder: string | null) {
  if (!teamId) {
    return placeholder ?? "Буде визначено";
  }

  return teams.get(teamId) ?? `Команда ${shortId(teamId)}`;
}

function formatStage(match: Match) {
  const parts = [getStageLabel(match.stage)];
  if (match.roundNumber) {
    parts.push(`раунд ${match.roundNumber}`);
  }

  if (match.bracketPosition) {
    parts.push(`#${match.bracketPosition}`);
  }

  return parts.join(" · ");
}

function getStageLabel(stage: string) {
  switch (stage) {
    case "RoundOf16":
      return "1/8";
    case "QuarterFinal":
      return "1/4";
    case "SemiFinal":
      return "1/2";
    case "Final":
      return "Фінал";
    case "ThirdPlace":
      return "Матч за 3 місце";
    default:
      return "Група";
  }
}

function toDateTimeLocal(value: string | null) {
  if (!value) {
    return null;
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return null;
  }

  const offsetMs = date.getTimezoneOffset() * 60_000;
  return new Date(date.getTime() - offsetMs).toISOString().slice(0, 16);
}

function formatMatchOption(match: Match, teams: ReadonlyMap<string, TournamentTeam["name"]>) {
  return `${formatDateTime(match.scheduledAt)} · ${getTeamName(teams, match.homeTournamentTeamId, match.homePlaceholder)} vs ${getTeamName(teams, match.awayTournamentTeamId, match.awayPlaceholder)}`;
}
