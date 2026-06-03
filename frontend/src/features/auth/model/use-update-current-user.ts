import { useMutation } from "@tanstack/react-query";
import { updateCurrentUser } from "@/entities/auth/api";
import type { UpdateCurrentUserRequest } from "@/entities/auth/types";
import { queryClient } from "@/shared/api/query-client";

export function useUpdateCurrentUser() {
  const mutation = useMutation({
    mutationFn: (payload: UpdateCurrentUserRequest) => updateCurrentUser(payload),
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
