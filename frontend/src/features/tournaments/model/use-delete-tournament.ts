import { useMutation } from "@tanstack/react-query";
import { tournamentsApi, tournamentsQueryOptions } from "@/entities/tournaments/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useDeleteTournament() {
  const toast = useMutationToast({
    success: { title: "Турнір видалено", description: "Список турнірів оновлено." },
    error: { title: "Не вдалося видалити турнір" },
  });
  const mutation = useMutation({
    mutationFn: tournamentsApi.deleteTournament,
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [tournamentsQueryOptions.baseKey] }),
  });

  return {
    deleteTournament: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
