import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions, type UpdateTeamPayload } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";

export function useUpdateTeam() {
  const mutation = useMutation({
    mutationFn: ({ teamId, payload }: { teamId: string; payload: UpdateTeamPayload }) =>
      teamsApi.updateTeam(teamId, payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    updateTeam: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
