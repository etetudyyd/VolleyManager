import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions, type UpdateMatchScorePayload } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";

export function useUpdateMatchScore() {
  const mutation = useMutation({
    mutationFn: ({ matchId, payload }: { matchId: string; payload: UpdateMatchScorePayload }) =>
      matchesApi.updateScore(matchId, payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    updateMatchScore: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
