import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";

export function useDeleteTeam() {
  const mutation = useMutation({
    mutationFn: teamsApi.deleteTeam,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    deleteTeam: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
