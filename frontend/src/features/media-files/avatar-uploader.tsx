"use client";

import { ChangeEvent, useId, useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Camera, Trash2, Upload } from "lucide-react";

import { getAvatar } from "@/entities/media-files/api";
import type { AvatarOwnerType } from "@/entities/media-files/types";
import { Button } from "@/shared/components/ui/button";
import { ConfirmDialog } from "@/shared/components/ui/confirm-dialog";
import { cn } from "@/shared/lib/utils";
import { useDeleteAvatar } from "./model/use-delete-avatar";
import { useUploadAvatar } from "./model/use-upload-avatar";

const MAX_AVATAR_SIZE = 5 * 1024 * 1024;
const ACCEPTED_AVATAR_TYPES = ["image/jpeg", "image/png", "image/webp"];

type AvatarUploaderProps = {
  ownerId: string;
  ownerType: AvatarOwnerType;
  title: string;
  initials: string;
  className?: string;
  readOnly?: boolean;
};

export function AvatarUploader({
  ownerId,
  ownerType,
  title,
  initials,
  className,
  readOnly = false,
}: AvatarUploaderProps) {
  const inputId = useId();
  const queryKey = useMemo(() => ["media-files", "avatar", ownerType, ownerId], [ownerId, ownerType]);
  const [message, setMessage] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [deleteDialogOpen, setDeleteDialogOpen] = useState(false);

  const avatarQuery = useQuery({
    queryKey,
    queryFn: () => getAvatar(ownerType, ownerId),
    retry: false,
  });
  const uploadMutation = useUploadAvatar(ownerType, ownerId);
  const deleteMutation = useDeleteAvatar(ownerType, ownerId);

  const avatarUrl = avatarQuery.data?.downloadUrl ?? null;
  const isBusy = uploadMutation.isPending || deleteMutation.isPending;

  function onFileChange(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    event.target.value = "";

    if (!file) {
      return;
    }

    setMessage(null);
    setErrorMessage(null);

    if (!ACCEPTED_AVATAR_TYPES.includes(file.type)) {
      setErrorMessage("Підтримуються JPG, PNG або WebP.");
      return;
    }

    if (file.size > MAX_AVATAR_SIZE) {
      setErrorMessage("Файл має бути до 5 МБ.");
      return;
    }

    uploadMutation.uploadAvatar(file, {
      onSuccess: () => {
        setMessage("Аватар оновлено.");
        setErrorMessage(null);
      },
      onError: (error) => {
        setMessage(null);
        setErrorMessage(error instanceof Error ? error.message : "Не вдалося завантажити аватар.");
      },
    });
  }

  return (
    <section className={cn("rounded-lg border border-border bg-surface p-4", className)}>
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center">
        <div className="grid size-24 shrink-0 place-items-center overflow-hidden rounded-full border border-border bg-muted text-xl font-semibold text-muted-foreground">
          {avatarUrl ? (
            <img alt={title} className="size-full object-cover" src={avatarUrl} />
          ) : (
            <span>{initials}</span>
          )}
        </div>
        <div className="min-w-0 flex-1">
          <div className="flex items-center gap-2">
            <Camera aria-hidden className="size-4 text-muted-foreground" />
            <h2 className="text-sm font-semibold">{title}</h2>
          </div>
          {!readOnly ? (
            <p className="mt-1 text-sm text-muted-foreground">JPG, PNG або WebP до 5 МБ.</p>
          ) : null}
          {avatarQuery.isLoading ? (
            <p className="mt-2 text-sm text-muted-foreground">Завантаження аватара...</p>
          ) : null}
          {message ? <p className="mt-2 text-sm text-success">{message}</p> : null}
          {errorMessage ? <p className="mt-2 text-sm text-danger">{errorMessage}</p> : null}
        </div>
        {!readOnly ? (
          <div className="flex flex-wrap gap-2">
            <input
              accept={ACCEPTED_AVATAR_TYPES.join(",")}
              className="sr-only"
              disabled={isBusy}
              id={inputId}
              onChange={onFileChange}
              type="file"
            />
            <Button asChild aria-disabled={isBusy} variant="outline">
              <label htmlFor={inputId}>
                <Upload aria-hidden />
                {avatarUrl ? "Замінити" : "Завантажити"}
              </label>
            </Button>
            <Button
              disabled={isBusy || !avatarUrl}
              onClick={() => setDeleteDialogOpen(true)}
              type="button"
              variant="destructive"
            >
              <Trash2 aria-hidden />
              Видалити
            </Button>
            <ConfirmDialog
              description="Аватар буде видалено. Цю дію не можна скасувати."
              isPending={deleteMutation.isPending}
              onConfirm={() =>
                deleteMutation.deleteAvatar(undefined, {
                  onSuccess: () => {
                    setMessage("Аватар видалено.");
                    setErrorMessage(null);
                    setDeleteDialogOpen(false);
                  },
                  onError: (error) => {
                    setMessage(null);
                    setErrorMessage(error instanceof Error ? error.message : "Не вдалося видалити аватар.");
                  },
                })
              }
              onOpenChange={setDeleteDialogOpen}
              open={deleteDialogOpen}
              title="Видалити аватар?"
            />
          </div>
        ) : null}
      </div>
    </section>
  );
}
