import type { Metadata } from "next";
import { TeamsTable } from "@/features/teams/teams-table";

export const metadata: Metadata = {
  title: "Команди",
  description: "Команди турнірів та керування складом.",
};

export default function TeamsPage() {
  return <TeamsTable />;
}
