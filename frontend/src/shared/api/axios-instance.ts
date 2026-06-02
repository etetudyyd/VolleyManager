import axios from "axios";
import type { Envelope } from "./envelope";
import { EnvelopeError, type ApiError } from "./errors";
import routes from "@/shared/routes";

const DEFAULT_API_BASE_URL = "/api";

export function getBrowserApiBaseUrl() {
  return process.env.NEXT_PUBLIC_API_BASE_URL ?? DEFAULT_API_BASE_URL;
}

export const apiClient = axios.create({
  baseURL: getBrowserApiBaseUrl(),
  withCredentials: true,
  headers: { "Content-Type": "application/json" },
  paramsSerializer: {
    indexes: null,
  },
});

export function unwrapEnvelope<T>(envelope: Envelope<T>) {
  if (envelope.isError || envelope.result === null) {
    throw new EnvelopeError(
      envelope.error ?? {
        type: "FAILURE",
        messages: [{ code: "api.error", message: "API повернув помилку" }],
      },
    );
  }

  return envelope.result;
}

function getEnvelopeError(data: unknown): ApiError | null {
  if (!data || typeof data !== "object") {
    return null;
  }

  const envelope = data as {
    error?: ApiError | null;
    errorList?: ApiError | ApiError[] | null;
    isError?: boolean;
  };

  if (!envelope.isError) {
    return null;
  }

  if (envelope.error?.messages?.length) {
    return envelope.error;
  }

  if (Array.isArray(envelope.errorList) && envelope.errorList.length > 0) {
    return {
      type: envelope.errorList[0].type,
      messages: envelope.errorList.flatMap((error) => error.messages),
    };
  }

  if (envelope.errorList && !Array.isArray(envelope.errorList) && envelope.errorList.messages?.length) {
    return envelope.errorList;
  }

  return null;
}

apiClient.interceptors.response.use(
  (response) => {
    const apiError = getEnvelopeError(response.data);

    if (apiError) {
      throw new EnvelopeError(apiError);
    }

    return response;
  },
  (error) => {
    if (error.response?.status === 403 && typeof window !== "undefined" && window.location.pathname !== routes.forbidden) {
      window.location.assign(routes.forbidden);
    }

    const apiError = getEnvelopeError(error.response?.data);

    if (apiError) {
      throw new EnvelopeError(apiError);
    }

    return Promise.reject(error);
  },
);
