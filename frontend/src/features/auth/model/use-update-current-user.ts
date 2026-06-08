import { useMutation } from "@tanstack/react-query";
import { updateCurrentUser } from "@/entities/auth/api";
import type { UpdateCurrentUserRequest } from "@/entities/auth/types";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateCurrentUser() {
  const toast = useMutationToast({
    success: { title: "Профіль оновлено", description: "Дані користувача збережено." },
    error: { title: "Не вдалося оновити профіль" },
  });
  const mutation = useMutation({
    mutationFn: (payload: UpdateCurrentUserRequest) => updateCurrentUser(payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: ["auth", "me"] }),
  });

  return {
    updateCurrentUser: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
    isSuccess: mutation.isSuccess,
  };
}
