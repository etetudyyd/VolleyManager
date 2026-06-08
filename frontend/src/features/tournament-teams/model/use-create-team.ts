import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions, type CreateTeamPayload } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useCreateTeam() {
  const toast = useMutationToast({
    success: { title: "Команду створено", description: "Список команд оновлено." },
    error: { title: "Не вдалося створити команду" },
  });
  const mutation = useMutation({
    mutationFn: (payload: CreateTeamPayload) => teamsApi.createTeam(payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    createTeam: mutation.mutate,
    createTeamAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
