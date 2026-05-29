import { Badge } from "./badge";

const STATUS_LABELS: Record<string, string> = {
  Draft: "Чернетка",
  RegistrationOpen: "Реєстрація",
  RegistrationClosed: "Реєстрацію закрито",
  InProgress: "Триває",
  Completed: "Завершено",
  Archived: "Архів",
  Submitted: "Подано",
  Approved: "Підтверджено",
  Rejected: "Відхилено",
  Cancelled: "Скасовано",
  Scheduled: "Заплановано",
  Postponed: "Перенесено",
};

const STATUS_TONE: Record<string, "default" | "secondary" | "success" | "warning" | "danger" | "outline"> = {
  RegistrationOpen: "success",
  InProgress: "default",
  Completed: "secondary",
  Archived: "secondary",
  Approved: "success",
  Rejected: "danger",
  Cancelled: "danger",
  Postponed: "warning",
};

export function StatusBadge({ status }: { status: string }) {
  return <Badge variant={STATUS_TONE[status] ?? "outline"}>{STATUS_LABELS[status] ?? status}</Badge>;
}
