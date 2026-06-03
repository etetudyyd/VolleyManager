import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";

export function useUpdateTeamPlayerPosition() {
  const mutation = useMutation({
    mutationFn: ({ teamId, playerId, position }: { teamId: string; playerId: string; position: string | null }) =>
      teamsApi.updatePlayerPosition(teamId, playerId, { position }),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    updateTeamPlayerPosition: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
