"use client";

import { FormEvent, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Check, CreditCard, Pencil, Plus, Send, Trash2, X } from "lucide-react";

import { getCurrentUser } from "@/entities/auth/api";
import { isAdmin, isAuthenticated } from "@/entities/auth/roles";
import { playersApi } from "@/entities/players/api";
import { teamsApi, teamsQueryOptions } from "@/entities/teams/api";
import type { TournamentTeamJoinRequest, TournamentTeamRoster } from "@/entities/teams/types";
import { Badge } from "@/shared/components/ui/badge";
import { Button, ButtonLink } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { EmptyState } from "@/shared/components/ui/empty-state";
import { Input } from "@/shared/components/ui/input";
import { StatusBadge } from "@/shared/components/ui/status-badge";

type TournamentRegistrationPanelProps = {
  tournamentId: string;
  maxTeams: number;
  registrationDeadline: string;
};

export function TournamentRegistrationPanel({
  tournamentId,
  maxTeams,
  registrationDeadline,
}: TournamentRegistrationPanelProps) {
  const queryClient = useQueryClient();
  const [teamName, setTeamName] = useState("");
  const [editingTeamId, setEditingTeamId] = useState<string | null>(null);
  const [editingName, setEditingName] = useState("");
  const [message, setMessage] = useState<string | null>(null);

  const currentUserQuery = useQuery({ queryKey: ["auth", "me"], queryFn: getCurrentUser, retry: false });
  const currentUser = currentUserQuery.data;
  const authenticated = isAuthenticated(currentUser);
  const admin = isAdmin(currentUser);

  const currentPlayerQuery = useQuery({
    queryKey: ["players", "me"],
    queryFn: playersApi.getCurrentPlayer,
    enabled: authenticated,
    retry: false,
  });
  const rostersQuery = useQuery({
    queryKey: [teamsQueryOptions.baseKey, "rosters", tournamentId],
    queryFn: () => teamsApi.getRosters(tournamentId),
  });

  const currentPlayer = currentPlayerQuery.data;
  const registrationOpen = admin || new Date(registrationDeadline).getTime() > Date.now();
  const rosters = rostersQuery.data ?? [];
  const currentPlayerTeam = useMemo(
    () => rosters.find((team) => team.players.some((player) => player.playerId === currentPlayer?.id)),
    [currentPlayer?.id, rosters],
  );
  const canCreateTeam = authenticated && registrationOpen && (admin || (!currentPlayerTeam && currentPlayer?.id));

  const createTeamMutation = useMutation({
    mutationFn: () => teamsApi.createTeam({ tournamentId, name: teamName.trim(), captainPlayerId: null }),
    onSuccess: async () => {
      setTeamName("");
      setMessage("Команду зареєстровано.");
      await invalidateTeams();
    },
  });

  const requestMutation = useMutation({
    mutationFn: (teamId: string) => teamsApi.requestToJoin(teamId),
    onSuccess: async () => {
      setMessage("Запит на вступ відправлено капітану.");
      await invalidateTeams();
    },
  });

  const updateTeamMutation = useMutation({
    mutationFn: () => {
      if (!editingTeamId) {
        throw new Error("Оберіть команду.");
      }

      return teamsApi.updateTeam(editingTeamId, { name: editingName.trim() });
    },
    onSuccess: async () => {
      setEditingTeamId(null);
      setEditingName("");
      setMessage("Команду оновлено.");
      await invalidateTeams();
    },
  });

  const removePlayerMutation = useMutation({
    mutationFn: ({ teamId, playerId }: { teamId: string; playerId: string }) => teamsApi.removePlayer(teamId, playerId),
    onSuccess: invalidateTeams,
  });

  const paymentMutation = useMutation({
    mutationFn: ({ teamId, paymentStatus }: { teamId: string; paymentStatus: string }) =>
      teamsApi.updatePaymentStatus(teamId, { paymentStatus }),
    onSuccess: invalidateTeams,
  });

  async function invalidateTeams() {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
      queryClient.invalidateQueries({ queryKey: ["team-join-requests"] }),
    ]);
  }

  function onRegisterTeam(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage(null);
    createTeamMutation.mutate();
  }

  function startEditing(team: TournamentTeamRoster) {
    setEditingTeamId(team.teamId);
    setEditingName(team.teamName);
  }

  function isCaptain(team: TournamentTeamRoster) {
    return Boolean(currentPlayer?.id && team.captainPlayerId === currentPlayer.id);
  }

  function canManageTeam(team: TournamentTeamRoster) {
    return admin || isCaptain(team);
  }

  const actionError =
    createTeamMutation.error instanceof Error
      ? createTeamMutation.error.message
      : requestMutation.error instanceof Error
        ? requestMutation.error.message
        : updateTeamMutation.error instanceof Error
          ? updateTeamMutation.error.message
          : paymentMutation.error instanceof Error
            ? paymentMutation.error.message
            : removePlayerMutation.error instanceof Error
              ? removePlayerMutation.error.message
              : null;

  return (
    <Card>
      <CardHeader className="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
        <div>
          <CardTitle>Команди турніру</CardTitle>
          <CardDescription>
            Зареєстровано {rosters.length}/{maxTeams}.
          </CardDescription>
        </div>
        <Badge variant={registrationOpen ? "default" : "outline"}>
          {registrationOpen ? "Реєстрація відкрита" : "Дедлайн минув"}
        </Badge>
      </CardHeader>
      <CardContent className="space-y-4">
        {canCreateTeam ? (
          <form className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_auto]" onSubmit={onRegisterTeam}>
            <Input onChange={(event) => setTeamName(event.target.value)} placeholder="Назва команди" value={teamName} />
            <Button disabled={createTeamMutation.isPending || !teamName.trim()} type="submit">
              <Plus aria-hidden />
              Зареєструвати команду
            </Button>
          </form>
        ) : null}

        {!authenticated ? (
          <div className="flex flex-col gap-3 rounded-md border border-border p-3 text-sm text-muted-foreground sm:flex-row sm:items-center sm:justify-between">
            <span>Увійдіть або зареєструйтесь, щоб подати команду або запит на вступ.</span>
            <div className="flex gap-2">
              <ButtonLink href="/login" size="sm" variant="outline">
                Увійти
              </ButtonLink>
              <ButtonLink href="/register" size="sm">
                Реєстрація
              </ButtonLink>
            </div>
          </div>
        ) : null}

        {authenticated && !admin && !currentPlayerQuery.isLoading && !currentPlayer?.id ? (
          <p className="rounded-md border border-border p-3 text-sm text-muted-foreground">
            Щоб реєструвати команду або подавати заявку, спочатку заповніть профіль гравця.
          </p>
        ) : null}

        {message ? <p className="text-sm text-success">{message}</p> : null}
        {actionError ? <p className="text-sm text-danger">{actionError}</p> : null}

        {rostersQuery.isLoading ? <p className="text-sm text-muted-foreground">Завантаження команд...</p> : null}
        {!rostersQuery.isLoading && rosters.length === 0 ? (
          <EmptyState title="Команд ще немає" description="Коли команди зареєструються, їхні склади з'являться тут." />
        ) : null}

        <div className="grid gap-3">
          {rosters.map((team) => (
            <article className="rounded-lg border border-border p-4" key={team.teamId}>
              <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                <div className="min-w-0">
                  {editingTeamId === team.teamId ? (
                    <form
                      className="flex gap-2"
                      onSubmit={(event) => {
                        event.preventDefault();
                        updateTeamMutation.mutate();
                      }}
                    >
                      <Input onChange={(event) => setEditingName(event.target.value)} value={editingName} />
                      <Button disabled={!editingName.trim() || updateTeamMutation.isPending} size="icon-sm" type="submit">
                        <Check aria-hidden />
                      </Button>
                      <Button onClick={() => setEditingTeamId(null)} size="icon-sm" type="button" variant="outline">
                        <X aria-hidden />
                      </Button>
                    </form>
                  ) : (
                    <h3 className="break-words text-base font-semibold">{team.teamName}</h3>
                  )}
                  <div className="mt-2 flex flex-wrap gap-2">
                    <StatusBadge status={team.status} />
                    <Badge variant={team.paymentStatus === "Paid" ? "default" : "outline"}>
                      {getPaymentStatusLabel(team.paymentStatus)}
                    </Badge>
                  </div>
                </div>
                <div className="flex flex-wrap gap-2">
                  {authenticated && registrationOpen && !admin && !currentPlayerTeam && currentPlayer?.id ? (
                    <Button
                      disabled={requestMutation.isPending}
                      onClick={() => requestMutation.mutate(team.teamId)}
                      size="sm"
                      type="button"
                      variant="outline"
                    >
                      <Send aria-hidden />
                      Запит на вступ
                    </Button>
                  ) : null}
                  {canManageTeam(team) && registrationOpen ? (
                    <Button onClick={() => startEditing(team)} size="icon-sm" type="button" variant="outline">
                      <Pencil aria-hidden />
                    </Button>
                  ) : null}
                  {admin ? (
                    <Button
                      disabled={paymentMutation.isPending}
                      onClick={() =>
                        paymentMutation.mutate({
                          teamId: team.teamId,
                          paymentStatus: team.paymentStatus === "Paid" ? "Unpaid" : "Paid",
                        })
                      }
                      size="icon-sm"
                      type="button"
                      variant="outline"
                    >
                      <CreditCard aria-hidden />
                    </Button>
                  ) : null}
                </div>
              </div>

              <div className="mt-4 grid gap-2">
                {team.players.length > 0 ? (
                  team.players.map((player) => (
                    <div
                      className="flex items-center justify-between gap-3 rounded-md bg-muted/60 px-3 py-2 text-sm"
                      key={player.playerId}
                    >
                      <span>
                        {player.lastName} {player.firstName}
                        {player.isCaptain ? <span className="ml-2 text-xs text-muted-foreground">капітан</span> : null}
                      </span>
                      {canManageTeam(team) && registrationOpen && !player.isCaptain ? (
                        <Button
                          disabled={removePlayerMutation.isPending}
                          onClick={() => removePlayerMutation.mutate({ teamId: team.teamId, playerId: player.playerId })}
                          size="icon-xs"
                          type="button"
                          variant="destructive"
                        >
                          <Trash2 aria-hidden />
                        </Button>
                      ) : null}
                    </div>
                  ))
                ) : (
                  <p className="text-sm text-muted-foreground">Склад ще порожній.</p>
                )}
              </div>

              {canManageTeam(team) ? (
                <TeamJoinRequests
                  canAct={registrationOpen}
                  onChanged={invalidateTeams}
                  teamId={team.teamId}
                />
              ) : null}
            </article>
          ))}
        </div>
      </CardContent>
    </Card>
  );
}

function TeamJoinRequests({ canAct, onChanged, teamId }: { canAct: boolean; onChanged: () => Promise<void>; teamId: string }) {
  const queryClient = useQueryClient();
  const requestsQuery = useQuery({
    queryKey: ["team-join-requests", teamId],
    queryFn: () => teamsApi.getJoinRequests(teamId),
  });

  const approveMutation = useMutation({
    mutationFn: (requestId: string) => teamsApi.approveJoinRequest(requestId),
    onSuccess: invalidateRequests,
  });
  const rejectMutation = useMutation({
    mutationFn: (requestId: string) => teamsApi.rejectJoinRequest(requestId),
    onSuccess: invalidateRequests,
  });

  async function invalidateRequests() {
    await queryClient.invalidateQueries({ queryKey: ["team-join-requests", teamId] });
    await onChanged();
  }

  const requests = requestsQuery.data?.filter((request) => request.status === "Pending") ?? [];

  if (requestsQuery.isLoading) {
    return <p className="mt-4 text-sm text-muted-foreground">Завантаження заявок...</p>;
  }

  if (requests.length === 0) {
    return <p className="mt-4 text-sm text-muted-foreground">Нових заявок на вступ немає.</p>;
  }

  return (
    <div className="mt-4 space-y-2 border-t border-border pt-4">
      <p className="text-sm font-semibold">Заявки на вступ</p>
      {requests.map((request) => (
        <JoinRequestRow
          approvePending={approveMutation.isPending}
          canAct={canAct}
          key={request.id}
          onApprove={() => approveMutation.mutate(request.id)}
          onReject={() => rejectMutation.mutate(request.id)}
          rejectPending={rejectMutation.isPending}
          request={request}
        />
      ))}
    </div>
  );
}

function JoinRequestRow({
  approvePending,
  canAct,
  onApprove,
  onReject,
  rejectPending,
  request,
}: {
  approvePending: boolean;
  canAct: boolean;
  onApprove: () => void;
  onReject: () => void;
  rejectPending: boolean;
  request: TournamentTeamJoinRequest;
}) {
  return (
    <div className="flex flex-col gap-2 rounded-md bg-muted/60 px-3 py-2 text-sm sm:flex-row sm:items-center sm:justify-between">
      <span className="font-mono text-xs text-muted-foreground">{request.playerId}</span>
      <div className="flex gap-2">
        <Button disabled={!canAct || approvePending} onClick={onApprove} size="sm" type="button">
          <Check aria-hidden />
          Прийняти
        </Button>
        <Button disabled={!canAct || rejectPending} onClick={onReject} size="sm" type="button" variant="outline">
          <X aria-hidden />
          Відхилити
        </Button>
      </div>
    </div>
  );
}

function getPaymentStatusLabel(status: string) {
  if (status === "Paid") {
    return "Внесок сплачено";
  }

  if (status === "Pending") {
    return "Оплата очікується";
  }

  return "Внесок не сплачено";
}
