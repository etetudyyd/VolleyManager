import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions, type AddTeamPlayerPayload } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

type AddTeamPlayersPayload = {
  playerIds: string[];
  isCaptain: boolean;
};

export function useAddTeamPlayer() {
  const toast = useMutationToast({
    success: { title: "Гравців додано" },
    error: { title: "Не вдалося додати гравців" },
  });
  const mutation = useMutation({
    mutationFn: async ({ teamId, payload }: { teamId: string; payload: AddTeamPlayersPayload }) => {
      const uniquePlayerIds = Array.from(new Set(payload.playerIds.map((playerId) => playerId.trim()).filter(Boolean)));

      return Promise.all(
        uniquePlayerIds.map((playerId): Promise<unknown> => {
          const request: AddTeamPlayerPayload = {
            playerId,
            isCaptain: payload.isCaptain && uniquePlayerIds.length === 1,
          };

          return teamsApi.addPlayer(teamId, request);
        }),
      );
    },
    onSuccess: (players) => {
      toast.showSuccess(
        players.length === 1
          ? "Склад команди оновлено."
          : `Склад команди оновлено: ${players.length} гравців.`,
      );
    },
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    addTeamPlayer: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
