import { useToast } from "@/shared/components/ui/toaster";
import { getUserFacingErrorMessage } from "@/shared/api/errors";

type MutationToastMessages = {
  success: {
    title: string;
    description?: string;
  };
  error: {
    title: string;
    description?: string;
  };
};

const DEFAULT_ERROR_DESCRIPTION = "Спробуйте повторити дію пізніше.";

export function useMutationToast(messages: MutationToastMessages) {
  const { showToast } = useToast();

  return {
    showSuccess: (description = messages.success.description) => {
      showToast({
        title: messages.success.title,
        description,
        variant: "success",
      });
    },
    showError: (error: unknown) => {
      showToast({
        title: messages.error.title,
        description: getUserFacingErrorMessage(error, messages.error.description ?? DEFAULT_ERROR_DESCRIPTION),
        variant: "error",
      });
    },
  };
}
