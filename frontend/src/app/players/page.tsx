import type { Metadata } from "next";
import { PlayersTable } from "@/features/players/players-table";

export const metadata: Metadata = {
  title: "Гравці",
  description: "Реєстр гравців волейбольних турнірів.",
};

export default function PlayersPage() {
  return <PlayersTable />;
}
