import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions, type CreateTeamPayload } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";

export function useCreateTeam() {
  const mutation = useMutation({
    mutationFn: (payload: CreateTeamPayload) => teamsApi.createTeam(payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    createTeam: mutation.mutate,
    createTeamAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
