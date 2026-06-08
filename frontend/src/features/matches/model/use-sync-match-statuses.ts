import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useSyncMatchStatuses() {
  const toast = useMutationToast({
    success: { title: "Статуси матчів синхронізовано" },
    error: { title: "Не вдалося синхронізувати статуси матчів" },
  });
  const mutation = useMutation({
    mutationFn: matchesApi.syncStatuses,
    onSuccess: (result) => toast.showSuccess(`Оновлено матчів: ${result.changed}.`),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    syncMatchStatuses: mutation.mutate,
    isPending: mutation.isPending,
  };
}
