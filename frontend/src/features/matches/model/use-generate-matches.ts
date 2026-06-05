import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions, type GenerateMatchesPayload } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";

export function useGenerateMatches() {
  const mutation = useMutation({
    mutationFn: (payload: GenerateMatchesPayload) => matchesApi.generateMatches(payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    generateMatches: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
