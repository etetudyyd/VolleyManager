import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions, type GenerateMatchesPayload } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useGenerateMatches() {
  const toast = useMutationToast({
    success: { title: "Розклад згенеровано" },
    error: { title: "Не вдалося згенерувати розклад" },
  });
  const mutation = useMutation({
    mutationFn: (payload: GenerateMatchesPayload) => matchesApi.generateMatches(payload),
    onSuccess: (matches) => toast.showSuccess(`Створено матчів: ${matches.length}.`),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    generateMatches: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
