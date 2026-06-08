import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions, type UpdateTeamPayload } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateTeam() {
  const toast = useMutationToast({
    success: { title: "Команду оновлено", description: "Зміни збережено." },
    error: { title: "Не вдалося оновити команду" },
  });
  const mutation = useMutation({
    mutationFn: ({ teamId, payload }: { teamId: string; payload: UpdateTeamPayload }) =>
      teamsApi.updateTeam(teamId, payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    updateTeam: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
