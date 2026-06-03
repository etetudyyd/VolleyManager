"use client";

import Link from "next/link";
import { useEffect, useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Bell, Check, ExternalLink, Trash2, X } from "lucide-react";
import { getCurrentUser } from "@/entities/auth/api";
import { isAuthenticated } from "@/entities/auth/roles";
import { teamsApi, teamsQueryOptions } from "@/entities/teams/api";
import type { TeamNotification } from "@/entities/teams/types";
import { Button } from "@/shared/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/shared/components/ui/popover";
import { useApproveJoinRequest, useRejectJoinRequest } from "./model/use-process-join-request";

export function TeamNotificationsMenu() {
  const queryClient = useQueryClient();
  const [hiddenNotificationIds, setHiddenNotificationIds] = useState<string[]>([]);
  const currentUserQuery = useQuery({
    queryKey: ["auth", "me"],
    queryFn: getCurrentUser,
    retry: false,
  });
  const notificationsQuery = useQuery({
    queryKey: [teamsQueryOptions.baseKey, "notifications"],
    queryFn: teamsApi.getNotifications,
    enabled: isAuthenticated(currentUserQuery.data),
    refetchInterval: 30_000,
    retry: false,
  });
  const approveMutation = useApproveJoinRequest();
  const rejectMutation = useRejectJoinRequest();

  const storageKey = currentUserQuery.data?.id ? `team-notifications:hidden:${currentUserQuery.data.id}` : null;
  const hiddenNotificationIdsSet = useMemo(() => new Set(hiddenNotificationIds), [hiddenNotificationIds]);
  const notifications = useMemo(
    () => (notificationsQuery.data ?? []).filter((notification) => !hiddenNotificationIdsSet.has(getNotificationKey(notification))),
    [hiddenNotificationIdsSet, notificationsQuery.data],
  );
  const count = notifications.length;

  useEffect(() => {
    if (!storageKey || typeof window === "undefined") {
      setHiddenNotificationIds([]);
      return;
    }

    try {
      const saved = window.localStorage.getItem(storageKey);
      setHiddenNotificationIds(saved ? JSON.parse(saved) as string[] : []);
    } catch {
      setHiddenNotificationIds([]);
    }
  }, [storageKey]);

  async function invalidateNotifications() {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
      queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey, "notifications"] }),
    ]);
  }

  function clearAllNotifications() {
    if (!storageKey || typeof window === "undefined") {
      return;
    }

    const nextHiddenIds = Array.from(
      new Set([
        ...hiddenNotificationIds,
        ...(notificationsQuery.data ?? []).map(getNotificationKey),
      ]),
    );

    window.localStorage.setItem(storageKey, JSON.stringify(nextHiddenIds));
    setHiddenNotificationIds(nextHiddenIds);
  }

  if (!isAuthenticated(currentUserQuery.data)) {
    return null;
  }

  return (
    <Popover>
      <PopoverTrigger asChild>
        <Button className="relative" size="icon-sm" variant="outline">
          <Bell aria-hidden />
          {count > 0 ? (
            <span className="absolute -right-1 -top-1 grid min-w-5 place-items-center rounded-full bg-danger px-1 text-[11px] font-semibold text-danger-foreground">
              {count}
            </span>
          ) : null}
        </Button>
      </PopoverTrigger>
      <PopoverContent align="end" className="w-80 p-0">
        <div className="flex items-center justify-between gap-2 border-b border-border px-3 py-2">
          <span className="text-sm font-semibold">Сповіщення</span>
          <Button disabled={notifications.length === 0} onClick={clearAllNotifications} size="sm" type="button" variant="ghost">
            <Trash2 aria-hidden />
            Видалити всі
          </Button>
        </div>
        <div className="max-h-96 overflow-y-auto p-2">
          {notificationsQuery.isLoading ? (
            <p className="p-3 text-sm text-muted-foreground">Завантаження...</p>
          ) : notifications.length === 0 ? (
            <p className="p-3 text-sm text-muted-foreground">Нових сповіщень немає.</p>
          ) : (
            notifications.map((notification) => (
              <NotificationRow
                approvePending={approveMutation.isPending}
                key={`${notification.type}-${notification.id}`}
                notification={notification}
                onApprove={() => approveMutation.approveJoinRequest(notification.id, { onSuccess: invalidateNotifications })}
                onReject={() => rejectMutation.rejectJoinRequest(notification.id, { onSuccess: invalidateNotifications })}
                rejectPending={rejectMutation.isPending}
              />
            ))
          )}
        </div>
      </PopoverContent>
    </Popover>
  );
}

function NotificationRow({
  approvePending,
  notification,
  onApprove,
  onReject,
  rejectPending,
}: {
  approvePending: boolean;
  notification: TeamNotification;
  onApprove: () => void;
  onReject: () => void;
  rejectPending: boolean;
}) {
  const isCaptainRequest = notification.type === "CaptainJoinRequest";

  return (
    <div className="grid gap-2 rounded-md px-2 py-3 text-sm hover:bg-muted/60">
      <p className="font-medium">
        {isCaptainRequest
          ? `Новий запит у команду ${notification.teamName}`
          : getPlayerResultText(notification)}
      </p>
      {isCaptainRequest ? (
        <div className="grid gap-2">
          <Button asChild className="justify-start" size="sm" variant="outline">
            <Link href={`/players/${notification.playerId}`}>
              <ExternalLink aria-hidden />
              {getPlayerName(notification)}
            </Link>
          </Button>
          <div className="flex gap-2">
            <Button disabled={approvePending} onClick={onApprove} size="sm" type="button">
              <Check aria-hidden />
              Прийняти
            </Button>
            <Button disabled={rejectPending} onClick={onReject} size="sm" type="button" variant="outline">
              <X aria-hidden />
              Відхилити
            </Button>
          </div>
        </div>
      ) : null}
    </div>
  );
}

function getPlayerName(notification: TeamNotification) {
  const fullName = `${notification.playerLastName} ${notification.playerFirstName}`.trim();
  return fullName || "Профіль гравця";
}

function getNotificationKey(notification: TeamNotification) {
  return `${notification.type}:${notification.id}:${notification.status}:${notification.updatedAt}`;
}

function getPlayerResultText(notification: TeamNotification) {
  if (notification.status === "Approved") {
    return `Вас прийнято до команди ${notification.teamName}.`;
  }

  return `Запит до команди ${notification.teamName} відхилено.`;
}
