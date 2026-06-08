import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useDeleteMatch() {
  const toast = useMutationToast({
    success: { title: "Матч видалено", description: "Розклад оновлено." },
    error: { title: "Не вдалося видалити матч" },
  });
  const mutation = useMutation({
    mutationFn: matchesApi.deleteMatch,
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    deleteMatch: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
