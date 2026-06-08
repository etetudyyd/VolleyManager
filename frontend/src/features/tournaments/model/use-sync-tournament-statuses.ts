import { useMutation } from "@tanstack/react-query";
import { tournamentsApi, tournamentsQueryOptions } from "@/entities/tournaments/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useSyncTournamentStatuses() {
  const toast = useMutationToast({
    success: { title: "Статуси турнірів синхронізовано" },
    error: { title: "Не вдалося синхронізувати статуси турнірів" },
  });
  const mutation = useMutation({
    mutationFn: tournamentsApi.syncStatuses,
    onSuccess: (result) => toast.showSuccess(`Оновлено турнірів: ${result.changed}.`),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [tournamentsQueryOptions.baseKey] }),
  });

  return {
    syncTournamentStatuses: mutation.mutate,
    isPending: mutation.isPending,
  };
}
