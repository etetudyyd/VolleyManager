import type { Metadata } from "next";
import { TournamentsTable } from "@/features/tournaments/tournaments-table";

export const metadata: Metadata = {
  title: "Турніри",
  description: "Список волейбольних турнірів з пошуком, фільтрами та сортуванням.",
};

export default function TournamentsPage() {
  return <TournamentsTable />;
}
