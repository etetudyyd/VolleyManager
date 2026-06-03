import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions, type CreateMatchPayload } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";

export function useCreateMatch() {
  const mutation = useMutation({
    mutationFn: (payload: CreateMatchPayload) => matchesApi.createMatch(payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    createMatch: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
