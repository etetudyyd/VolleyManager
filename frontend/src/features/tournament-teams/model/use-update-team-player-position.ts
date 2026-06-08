import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateTeamPlayerPosition() {
  const toast = useMutationToast({
    success: { title: "Позицію оновлено", description: "Склад команди оновлено." },
    error: { title: "Не вдалося оновити позицію" },
  });
  const mutation = useMutation({
    mutationFn: ({ teamId, playerId, position }: { teamId: string; playerId: string; position: string | null }) =>
      teamsApi.updatePlayerPosition(teamId, playerId, { position }),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    updateTeamPlayerPosition: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
