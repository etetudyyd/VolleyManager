import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useDeleteTeam() {
  const toast = useMutationToast({
    success: { title: "Команду видалено", description: "Список команд оновлено." },
    error: { title: "Не вдалося видалити команду" },
  });
  const mutation = useMutation({
    mutationFn: teamsApi.deleteTeam,
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    deleteTeam: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
