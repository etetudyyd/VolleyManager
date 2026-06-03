import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";

export function useRemoveTeamPlayer() {
  const mutation = useMutation({
    mutationFn: ({ teamId, playerId }: { teamId: string; playerId: string }) =>
      teamsApi.removePlayer(teamId, playerId),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    removeTeamPlayer: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
