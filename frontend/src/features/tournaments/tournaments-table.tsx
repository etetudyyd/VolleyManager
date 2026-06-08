"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { AlertCircleIcon, ArrowUpRight, Pencil, Plus, RefreshCw, Search, Trash2, X } from "lucide-react";
import { z } from "zod";

import { CreateTournamentRequest, TournamentListItem } from "@/entities/tournaments/types";
import { tournamentsApi } from "@/entities/tournaments/api";
import { getCurrentUser } from "@/entities/auth/api";
import { isAdmin } from "@/entities/auth/roles";
import { AvatarThumbnail } from "@/features/media-files/avatar-thumbnail";
import { Badge } from "@/shared/components/ui/badge";
import { Button } from "@/shared/components/ui/button";
import { EmptyState } from "@/shared/components/ui/empty-state";
import { Input } from "@/shared/components/ui/input";
import { ConfirmDialog } from "@/shared/components/ui/confirm-dialog";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/shared/components/ui/sheet";
import { StatusBadge } from "@/shared/components/ui/status-badge";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/shared/components/ui/table";
import { TableShell } from "@/shared/components/ui/table-shell";
import { formatDate } from "@/shared/lib/format";
import {
  setFilterSearch,
  setFilterSortBy,
  setFilterSortDirection,
  setFilterStatus,
  useGetTournamentsFilter,
} from "./model/tournaments-filter-store";
import { useTournamentsList } from "./model/use-tournaments-table";
import { useCreateTournament } from "./model/use-create-tournament";
import { useUpdateTournament } from "./model/use-update-tournament";
import { useDeleteTournament } from "./model/use-delete-tournament";
import { useSyncTournamentStatuses } from "./model/use-sync-tournament-statuses";
import { useUpdateTournamentStatus } from "./model/use-update-tournament-status";

type TournamentFieldName = "title" | "description" | "startsAt" | "endsAt" | "registrationDeadline" | "maxTeams" | "maxPlayersPerTeam" | "maxGroupsPerTeam" | "tournamentType" | "registrationFee";
type TournamentFieldErrors = Partial<Record<TournamentFieldName, string>>;

const STATUS_OPTIONS = [
  { label: "Усі статуси", value: "all" },
  { label: "Чернетка", value: "Draft" },
  { label: "Реєстрація", value: "RegistrationOpen" },
  { label: "Реєстрацію закрито", value: "RegistrationClosed" },
  { label: "Триває", value: "InProgress" },
  { label: "Завершено", value: "Completed" },
  { label: "Архів", value: "Archived" },
];

const SORT_OPTIONS = [
  { label: "Дата старту", value: "startsAt" },
  { label: "Назва", value: "title" },
  { label: "Статус", value: "status" },
];

const TOURNAMENT_TYPE_OPTIONS = [
  { label: "Мікс", value: "MIX" },
  { label: "Чоловічий", value: "MEN" },
  { label: "Жіночий", value: "WOMEN" },
];

const TITLE_MAX_LENGTH = 160;
const MIN_TEAMS = 4;
const MIN_PLAYERS_PER_TEAM = 5;
const MAX_PLAYERS_PER_TEAM = 11;
const MIN_GROUPS_PER_TEAM = 1;
const MAX_GROUPS_PER_TEAM = 4;

const dateTimeSchema = z.string().min(1, "Заповніть дату й час.").refine((value) => !Number.isNaN(new Date(value).getTime()), "Введіть коректну дату й час.");

const createTournamentSchema = z.object({
  title: z.string().trim().min(1, "Введіть назву турніру.").max(TITLE_MAX_LENGTH, `Назва має бути не довше ${TITLE_MAX_LENGTH} символів.`),
  description: z.string().trim().optional(),
  startsAt: dateTimeSchema,
  endsAt: dateTimeSchema,
  registrationDeadline: dateTimeSchema,
  maxTeams: z.number().int().min(MIN_TEAMS, `Мінімум ${MIN_TEAMS} команди.`),
  maxPlayersPerTeam: z.number().int().min(MIN_PLAYERS_PER_TEAM, `Мінімум ${MIN_PLAYERS_PER_TEAM} гравців.`).max(MAX_PLAYERS_PER_TEAM, `Максимум ${MAX_PLAYERS_PER_TEAM} гравців.`),
  maxGroupsPerTeam: z.number().int().min(MIN_GROUPS_PER_TEAM, `Мінімум ${MIN_GROUPS_PER_TEAM} група.`).max(MAX_GROUPS_PER_TEAM, `Максимум ${MAX_GROUPS_PER_TEAM} групи.`),
  tournamentType: z.enum(["MIX", "MEN", "WOMEN"]),
  registrationFee: z.number().min(0, "Внесок не може бути від'ємним."),
}).refine(
  (value) => new Date(value.startsAt) < new Date(value.endsAt),
  { message: "Дата старту має бути раніше дати завершення.", path: ["startsAt"] },
).refine(
  (value) => new Date(value.registrationDeadline) < new Date(value.startsAt),
  { message: "Дедлайн реєстрації має бути раніше старту турніру.", path: ["registrationDeadline"] },
);

const EMPTY_FORM: CreateTournamentRequest = {
  title: "",
  description: "",
  startsAt: "",
  endsAt: "",
  registrationDeadline: "",
  maxTeams: 8,
  maxPlayersPerTeam: MAX_PLAYERS_PER_TEAM,
  maxGroupsPerTeam: MIN_GROUPS_PER_TEAM,
  tournamentType: "MIX",
  registrationFee: 0,
};

function getTournamentFieldErrors(error: z.ZodError): TournamentFieldErrors {
  const fieldErrors = error.flatten().fieldErrors;

  return {
    title: fieldErrors.title?.[0],
    description: fieldErrors.description?.[0],
    startsAt: fieldErrors.startsAt?.[0],
    endsAt: fieldErrors.endsAt?.[0],
    registrationDeadline: fieldErrors.registrationDeadline?.[0],
    maxTeams: fieldErrors.maxTeams?.[0],
    maxPlayersPerTeam: fieldErrors.maxPlayersPerTeam?.[0],
    maxGroupsPerTeam: fieldErrors.maxGroupsPerTeam?.[0],
    tournamentType: fieldErrors.tournamentType?.[0],
    registrationFee: fieldErrors.registrationFee?.[0],
  };
}

function FieldError({ message }: { message?: string }) {
  return message ? <p className="text-xs text-danger">{message}</p> : null;
}

export function TournamentsTable() {
  const filters = useGetTournamentsFilter();
  const [form, setForm] = useState<CreateTournamentRequest>(EMPTY_FORM);
  const [fieldErrors, setFieldErrors] = useState<TournamentFieldErrors>({});
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [editingTournamentId, setEditingTournamentId] = useState<string | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<TournamentListItem | null>(null);

  const { tournaments, totalItems, isPending, error, isError, cursorRef, isFetchingNextPage } =
    useTournamentsList(filters);
  const currentUserQuery = useQuery({ queryKey: ["auth", "me"], queryFn: getCurrentUser, retry: false });
  const canCreateTournament = isAdmin(currentUserQuery.data);

  const createMutation = useCreateTournament();
  const updateMutation = useUpdateTournament();
  const deleteMutation = useDeleteTournament();
  const syncStatusesMutation = useSyncTournamentStatuses();
  const updateStatusMutation = useUpdateTournamentStatus();

  const hasActiveFilters = Boolean(filters.search || filters.status);
  const isCreateFormIncomplete = !form.title.trim() || !form.startsAt || !form.endsAt || !form.registrationDeadline || !form.tournamentType || form.maxTeams <= 0 || form.maxPlayersPerTeam <= 0 || form.maxGroupsPerTeam <= 0 || form.registrationFee < 0;
  const isEditing = Boolean(editingTournamentId);

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFieldErrors({});

    const parsed = createTournamentSchema.safeParse(form);

    if (!parsed.success) {
      setFieldErrors(getTournamentFieldErrors(parsed.error));
      return;
    }

    const payload = toApiPayload(parsed.data);

    if (editingTournamentId) {
      updateMutation.updateTournament(
        { id: editingTournamentId, payload },
        {
          onSuccess: () => {
            closeForm();
          },
        },
      );
      return;
    }

    createMutation.createTournament(payload, {
      onSuccess: () => {
        closeForm();
      },
    });
  }

  function openCreateForm() {
    setForm(EMPTY_FORM);
    setFieldErrors({});
    setEditingTournamentId(null);
    setIsCreateOpen(true);
  }

  async function openEditForm(tournament: TournamentListItem) {
    setFieldErrors({});
    const details = await tournamentsApi.getTournamentDetails(tournament.slug);
    setEditingTournamentId(details.id);
    setForm({
      title: details.title,
      description: details.description ?? "",
      startsAt: toDateTimeLocal(details.startsAt),
      endsAt: toDateTimeLocal(details.endsAt),
      registrationDeadline: toDateTimeLocal(details.registrationDeadline),
      maxTeams: details.maxTeams,
      maxPlayersPerTeam: details.maxPlayersPerTeam,
      maxGroupsPerTeam: details.maxGroupsPerTeam,
      tournamentType: details.tournamentType,
      registrationFee: details.registrationFee,
    });
    setIsCreateOpen(true);
  }

  function closeForm() {
    setForm(EMPTY_FORM);
    setFieldErrors({});
    setEditingTournamentId(null);
    setIsCreateOpen(false);
  }

  return (
    <TableShell title="Турніри" description="Публічні та службові турніри з фільтрами, сортуванням, створенням і дозавантаженням.">
      <div className="grid gap-3 border-b border-border bg-card px-4 py-4 md:px-5">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="grid flex-1 gap-3 md:grid-cols-[minmax(240px,1fr)_180px_170px_150px]">
            <label className="relative">
              <span className="sr-only">Пошук</span>
              <Search aria-hidden className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
              <Input className="pl-9" onChange={(event) => setFilterSearch(event.target.value)} placeholder="Пошук за назвою або slug" value={filters.search} />
            </label>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setFilterStatus(event.target.value === "all" ? undefined : event.target.value)} value={filters.status ?? "all"}>
              {STATUS_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setFilterSortBy(event.target.value)} value={filters.sortBy}>
              {SORT_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setFilterSortDirection(event.target.value as "asc" | "desc")} value={filters.sortDirection}>
              <option value="asc">За зростанням</option>
              <option value="desc">За спаданням</option>
            </select>
          </div>
          {canCreateTournament ? (
            <div className="flex flex-wrap gap-2">
              <Button onClick={() => syncStatusesMutation.syncTournamentStatuses()} type="button" variant="outline">
                <RefreshCw aria-hidden />
                Синхронізувати
              </Button>
              <Button onClick={openCreateForm} type="button">
                <Plus aria-hidden />
                Новий турнір
              </Button>
            </div>
          ) : null}
        </div>
        {hasActiveFilters ? (
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-sm text-muted-foreground">Активні фільтри:</span>
            {filters.search ? (
              <Badge className="gap-1" variant="outline">
                Пошук: {filters.search}
                <button className="rounded-sm p-0.5 hover:bg-muted" onClick={() => setFilterSearch("")} type="button">
                  <X aria-hidden className="size-3" />
                  <span className="sr-only">Очистити пошук</span>
                </button>
              </Badge>
            ) : null}
            {filters.status ? (
              <Badge className="gap-1" variant="outline">
                Статус: {STATUS_OPTIONS.find((item) => item.value === filters.status)?.label}
                <button className="rounded-sm p-0.5 hover:bg-muted" onClick={() => setFilterStatus(undefined)} type="button">
                  <X aria-hidden className="size-3" />
                  <span className="sr-only">Очистити статус</span>
                </button>
              </Badge>
            ) : null}
          </div>
        ) : null}
      </div>

      <Sheet open={isCreateOpen} onOpenChange={(open) => (open ? setIsCreateOpen(true) : closeForm())}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-xl">
          <SheetHeader>
            <SheetTitle>{isEditing ? "Редагувати турнір" : "Новий турнір"}</SheetTitle>
            <SheetDescription>Заповніть параметри турніру.</SheetDescription>
          </SheetHeader>
          
          <form className="grid gap-3 px-6 pb-6" noValidate onSubmit={onSubmit}>
            <label className="grid gap-1">
              <Input aria-invalid={Boolean(fieldErrors.title)} onChange={(event) => setForm((value) => ({ ...value, title: event.target.value }))} placeholder="Назва турніру" value={form.title} />
              <FieldError message={fieldErrors.title} />
            </label>
            <label className="grid gap-1">
              <Input aria-invalid={Boolean(fieldErrors.description)} onChange={(event) => setForm((value) => ({ ...value, description: event.target.value }))} placeholder="Опис, необов'язково" value={form.description ?? ""} />
              <FieldError message={fieldErrors.description} />
            </label>
            <div className="grid gap-2 sm:grid-cols-3">
              <label className="grid gap-1 text-xs text-muted-foreground">Старт<Input aria-invalid={Boolean(fieldErrors.startsAt)} onChange={(event) => setForm((value) => ({ ...value, startsAt: event.target.value }))} type="datetime-local" value={form.startsAt} /><FieldError message={fieldErrors.startsAt} /></label>
              <label className="grid gap-1 text-xs text-muted-foreground">Фініш<Input aria-invalid={Boolean(fieldErrors.endsAt)} onChange={(event) => setForm((value) => ({ ...value, endsAt: event.target.value }))} type="datetime-local" value={form.endsAt} /><FieldError message={fieldErrors.endsAt} /></label>
              <label className="grid gap-1 text-xs text-muted-foreground">Дедлайн<Input aria-invalid={Boolean(fieldErrors.registrationDeadline)} onChange={(event) => setForm((value) => ({ ...value, registrationDeadline: event.target.value }))} type="datetime-local" value={form.registrationDeadline} /><FieldError message={fieldErrors.registrationDeadline} /></label>
            </div>
            <div className="grid gap-2 sm:grid-cols-4">
              <label className="grid gap-1 text-xs text-muted-foreground">Команд<Input aria-invalid={Boolean(fieldErrors.maxTeams)} min={MIN_TEAMS} onChange={(event) => setForm((value) => ({ ...value, maxTeams: Number(event.target.value) }))} placeholder="Команд" type="number" value={form.maxTeams} /><FieldError message={fieldErrors.maxTeams} /></label>
              <label className="grid gap-1 text-xs text-muted-foreground">Макс гравців у команді<Input aria-invalid={Boolean(fieldErrors.maxPlayersPerTeam)} max={MAX_PLAYERS_PER_TEAM} min={MIN_PLAYERS_PER_TEAM} onChange={(event) => setForm((value) => ({ ...value, maxPlayersPerTeam: Number(event.target.value) }))} placeholder="Гравців" type="number" value={form.maxPlayersPerTeam} /><FieldError message={fieldErrors.maxPlayersPerTeam} /></label>
              <label className="grid gap-1 text-xs text-muted-foreground">Групп<Input aria-invalid={Boolean(fieldErrors.maxGroupsPerTeam)} max={MAX_GROUPS_PER_TEAM} min={MIN_GROUPS_PER_TEAM} onChange={(event) => setForm((value) => ({ ...value, maxGroupsPerTeam: Number(event.target.value) }))} placeholder="Груп" type="number" value={form.maxGroupsPerTeam} /><FieldError message={fieldErrors.maxGroupsPerTeam} /></label>
              <label className="grid gap-1 text-xs text-muted-foreground">Внесок<Input aria-invalid={Boolean(fieldErrors.registrationFee)} min={0} onChange={(event) => setForm((value) => ({ ...value, registrationFee: Number(event.target.value) }))} placeholder="Внесок" type="number" value={form.registrationFee} /><FieldError message={fieldErrors.registrationFee} /></label>
            </div>
            <label className="grid gap-1">
              <select aria-invalid={Boolean(fieldErrors.tournamentType)} className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm aria-invalid:border-danger" onChange={(event) => setForm((value) => ({ ...value, tournamentType: event.target.value }))} value={form.tournamentType}>
                {TOURNAMENT_TYPE_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
              </select>
              <FieldError message={fieldErrors.tournamentType} />
            </label>
            <Button disabled={createMutation.isPending || updateMutation.isPending || isCreateFormIncomplete} type="submit">
              {isEditing ? <Pencil aria-hidden /> : <Plus aria-hidden />}
              {isEditing ? "Зберегти турнір" : "Створити турнір"}
            </Button>
          </form>
        </SheetContent>
      </Sheet>

      <ConfirmDialog
        description={deleteTarget ? `Турнір "${deleteTarget.title}" буде видалено. Цю дію не можна скасувати.` : ""}
        isPending={deleteMutation.isPending}
        onConfirm={() => {
          if (!deleteTarget) {
            return;
          }

          deleteMutation.deleteTournament(deleteTarget.id, {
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
        title="Видалити турнір?"
      />

      {isError ? (
        <div className="border-b border-border px-4 py-4 md:px-5">
          <div className="flex items-start gap-3 rounded-lg border border-danger/30 bg-danger/10 p-4 text-danger">
            <AlertCircleIcon aria-hidden className="mt-0.5 size-5" />
            <div>
              <p className="font-medium">Не вдалося завантажити турніри</p>
              <p className="mt-1 text-sm">{error?.message ?? "Спробуйте оновити сторінку."}</p>
            </div>
          </div>
        </div>
      ) : null}

      {isPending ? (
        <div className="grid min-h-96 place-items-center px-4 py-16 text-muted-foreground">Завантаження турнірів...</div>
      ) : tournaments.length === 0 ? (
        <EmptyState description={hasActiveFilters ? "Змініть пошук або статус, щоб побачити інші турніри." : "Створіть перший турнір."} title="Турніри не знайдено" />
      ) : (
        <>
          <div className="flex items-center justify-between border-b border-border px-4 py-3 text-sm text-muted-foreground md:px-5">
            <span>Показано <span className="font-semibold text-foreground">{tournaments.length}</span> з {totalItems}</span>
          </div>
          <Table className="min-w-[820px]">
            <TableHeader className="bg-muted/70">
              <TableRow>
                <TableHead>Назва</TableHead>
                <TableHead>Slug</TableHead>
                <TableHead>Статус</TableHead>
                <TableHead>Дати</TableHead>
                <TableHead className="text-right">Команд</TableHead>
                <TableHead className="w-36 text-right">Дії</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {tournaments.map((tournament) => (
                <TableRow key={tournament.id}>
                  <TableCell>
                    <div className="flex min-w-0 items-center gap-3">
                      <AvatarThumbnail
                        alt={tournament.title}
                        fallback={getInitials(tournament.title)}
                        ownerId={tournament.id}
                        ownerType="tournament"
                      />
                      <span className="min-w-0 font-medium">{tournament.title}</span>
                    </div>
                  </TableCell>
                  <TableCell className="font-mono text-xs text-muted-foreground">{tournament.slug}</TableCell>
                  <TableCell>
                    {canCreateTournament ? (
                      <select
                        className="focus-ring h-8 rounded-4xl border border-input bg-input/30 px-2 text-xs"
                        disabled={updateStatusMutation.isPending}
                        onChange={(event) => updateStatusMutation.updateTournamentStatus({ tournamentId: tournament.id, status: event.target.value })}
                        value={tournament.status}
                      >
                        {STATUS_OPTIONS.filter((option) => option.value !== "all").map((option) => (
                          <option key={option.value} value={option.value}>{option.label}</option>
                        ))}
                      </select>
                    ) : (
                      <StatusBadge status={tournament.status} />
                    )}
                  </TableCell>
                  <TableCell className="text-muted-foreground">{formatDate(tournament.startsAt)} - {formatDate(tournament.endsAt)}</TableCell>
                  <TableCell className="text-right">{tournament.maxTeams}</TableCell>
                  <TableCell className="text-right">
                    <div className="flex justify-end gap-2">
                      <Button asChild size="icon-sm" variant="outline">
                        <Link href={`/tournaments/${tournament.slug}`} title="Відкрити турнір">
                          <ArrowUpRight aria-hidden />
                          <span className="sr-only">Відкрити турнір</span>
                        </Link>
                      </Button>
                      {canCreateTournament ? (
                        <>
                          <Button onClick={() => openEditForm(tournament)} size="icon-sm" type="button" variant="outline">
                            <Pencil aria-hidden />
                            <span className="sr-only">Редагувати</span>
                          </Button>
                          <Button onClick={() => setDeleteTarget(tournament)} size="icon-sm" type="button" variant="destructive">
                            <Trash2 aria-hidden />
                            <span className="sr-only">Видалити</span>
                          </Button>
                        </>
                      ) : null}
                    </div>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </>
      )}

      <div ref={cursorRef} className="border-t border-border px-4 py-5 text-center text-sm text-muted-foreground">
        {isFetchingNextPage ? "Завантаження наступних турнірів..." : " "}
      </div>
    </TableShell>
  );
}

function getInitials(title: string) {
  const words = title.split(/\s+/).filter(Boolean);
  return words
    .slice(0, 2)
    .map((word) => word.at(0))
    .join("")
    .toUpperCase() || "VM";
}

function toApiPayload(payload: CreateTournamentRequest): CreateTournamentRequest {
  return {
    ...payload,
    title: payload.title.trim(),
    description: payload.description?.trim() || null,
    startsAt: new Date(payload.startsAt).toISOString(),
    endsAt: new Date(payload.endsAt).toISOString(),
    registrationDeadline: new Date(payload.registrationDeadline).toISOString(),
  };
}

function toDateTimeLocal(value: string) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return "";
  }

  const offsetMs = date.getTimezoneOffset() * 60_000;
  return new Date(date.getTime() - offsetMs).toISOString().slice(0, 16);
}
