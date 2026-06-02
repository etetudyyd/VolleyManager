import { apiClient } from "@/shared/api/axios-instance";
import type { Envelope } from "@/shared/api/envelope";
import { EnvelopeError, type ApiError } from "@/shared/api/errors";
import type { AvatarOwnerType, MediaAssetInfo } from "./types";

function getAvatarPath(ownerType: AvatarOwnerType, ownerId: string) {
  const ownerSegment = ownerType === "user" ? "users" : "tournaments";
  return `/files/avatars/${ownerSegment}/${ownerId}`;
}

export async function getAvatar(ownerType: AvatarOwnerType, ownerId: string) {
  const response = await apiClient.get<Envelope<MediaAssetInfo | null>>(
    getAvatarPath(ownerType, ownerId),
  );

  if (response.data.isError) {
    throw toEnvelopeError(response.data.error);
  }

  return response.data.result;
}

export async function uploadAvatar(
  ownerType: AvatarOwnerType,
  ownerId: string,
  file: File,
) {
  const formData = new FormData();
  formData.append("formFile", file);

  const response = await apiClient.post<Envelope<string>>(
    getAvatarPath(ownerType, ownerId),
    formData,
    {
      headers: { "Content-Type": "multipart/form-data" },
    },
  );

  if (response.data.isError || response.data.result === null) {
    throw toEnvelopeError(response.data.error);
  }

  return response.data.result;
}

export async function deleteAvatar(ownerType: AvatarOwnerType, ownerId: string) {
  const response = await apiClient.delete<Envelope<null>>(
    getAvatarPath(ownerType, ownerId),
  );

  if (response.data.isError) {
    throw toEnvelopeError(response.data.error);
  }
}

function toEnvelopeError(error: ApiError | null) {
  return new EnvelopeError(
    error ?? {
      type: "FAILURE",
      messages: [{ code: "media-files.error", message: "Не вдалося виконати дію з аватаром." }],
    },
  );
}
