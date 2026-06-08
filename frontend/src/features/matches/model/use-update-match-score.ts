import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions, type UpdateMatchScorePayload } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateMatchScore() {
  const toast = useMutationToast({
    success: { title: "Рахунок оновлено", description: "Результат матчу збережено." },
    error: { title: "Не вдалося оновити рахунок" },
  });
  const mutation = useMutation({
    mutationFn: ({ matchId, payload }: { matchId: string; payload: UpdateMatchScorePayload }) =>
      matchesApi.updateScore(matchId, payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    updateMatchScore: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
