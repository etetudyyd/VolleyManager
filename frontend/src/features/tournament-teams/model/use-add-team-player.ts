import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions, type AddTeamPlayerPayload } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";

export function useAddTeamPlayer() {
  const mutation = useMutation({
    mutationFn: ({ teamId, payload }: { teamId: string; payload: AddTeamPlayerPayload }) =>
      teamsApi.addPlayer(teamId, payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    addTeamPlayer: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
