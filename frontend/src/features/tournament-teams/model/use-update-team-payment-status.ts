import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions, type UpdateTeamPaymentStatusPayload } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateTeamPaymentStatus() {
  const toast = useMutationToast({
    success: { title: "Статус оплати оновлено", description: "Дані команди збережено." },
    error: { title: "Не вдалося оновити статус оплати" },
  });
  const mutation = useMutation({
    mutationFn: ({ teamId, payload }: { teamId: string; payload: UpdateTeamPaymentStatusPayload }) =>
      teamsApi.updatePaymentStatus(teamId, payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    updateTeamPaymentStatus: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
