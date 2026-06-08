export type ApiError = {
  messages: ErrorMessage[];
  type: ErrorType;
};

export type ErrorMessage = {
  code: string;
  message: string;
  invalidField?: string | null;
};

export type ErrorType =
  | "VALIDATION"
  | "NOT_FOUND"
  | "CONFLICT"
  | "FAILURE"
  | "AUTHENTICATION"
  | "AUTHORIZATION";

export class EnvelopeError extends Error {
  public readonly apiError: ApiError;
  public readonly type: ErrorType;

  constructor(apiError: ApiError) {
    super(apiError.messages[0].message);

    this.name = "EnvelopeError";
    this.apiError = apiError;
    this.type = apiError.type;

    Object.setPrototypeOf(this, EnvelopeError.prototype);
  }

  get messages(): ErrorMessage[] {
    return this.apiError.messages;
  }

  get firstMessage(): string {
    return this.apiError.messages[0].message;
  }

  getAllMessages(): string {
    return this.apiError.messages.map((m) => m.message).join("; ");
  }
}

const TECHNICAL_ERROR_PATTERNS = [
  /database/i,
  /\bdb\b/i,
  /sql/i,
  /postgres/i,
  /npgsql/i,
  /constraint/i,
  /duplicate key/i,
  /foreign key/i,
  /relation .* does not exist/i,
  /column .* does not exist/i,
  /table .* does not exist/i,
  /schema .* does not exist/i,
  /exception/i,
  /stack trace/i,
  /\b23505\b/,
  /\b23503\b/,
];

const ERROR_TYPE_MESSAGES: Record<ErrorType, string> = {
  VALIDATION: "Перевірте введені дані.",
  NOT_FOUND: "Запис не знайдено.",
  CONFLICT: "Дію неможливо виконати через конфлікт даних.",
  FAILURE: "Не вдалося виконати дію. Спробуйте повторити пізніше.",
  AUTHENTICATION: "Потрібно увійти в систему.",
  AUTHORIZATION: "У вас немає прав для цієї дії.",
};

export function getUserFacingErrorMessage(error: unknown, fallback = "Не вдалося виконати дію.") {
  if (error instanceof EnvelopeError) {
    const messages = error.messages
      .map((message) => message.message.trim())
      .filter((message) => message.length > 0)
      .filter((message) => !isTechnicalMessage(message));

    return messages.length > 0 ? messages.join("; ") : ERROR_TYPE_MESSAGES[error.type];
  }

  if (isHttpStatusError(error, 401)) {
    return ERROR_TYPE_MESSAGES.AUTHENTICATION;
  }

  if (isHttpStatusError(error, 403)) {
    return ERROR_TYPE_MESSAGES.AUTHORIZATION;
  }

  if (error instanceof Error && error.message.trim() && !isTechnicalMessage(error.message)) {
    return error.message;
  }

  return fallback;
}

function isTechnicalMessage(message: string) {
  return TECHNICAL_ERROR_PATTERNS.some((pattern) => pattern.test(message));
}

function isHttpStatusError(error: unknown, status: number) {
  return Boolean(
    error &&
      typeof error === "object" &&
      "response" in error &&
      (error as { response?: { status?: number } }).response?.status === status,
  );
}
