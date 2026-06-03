import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions, type UpdateTeamPaymentStatusPayload } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";

export function useUpdateTeamPaymentStatus() {
  const mutation = useMutation({
    mutationFn: ({ teamId, payload }: { teamId: string; payload: UpdateTeamPaymentStatusPayload }) =>
      teamsApi.updatePaymentStatus(teamId, payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    updateTeamPaymentStatus: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
