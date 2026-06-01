import type { Match, MatchSet } from "@/entities/matches/types";
import type { Player } from "@/entities/players/types";
import type {
  TournamentDetails,
  TournamentListItem,
} from "@/entities/tournaments/types";
import type { TournamentTeam, TournamentTeamPlayer } from "@/entities/teams/types";
import type { Envelope } from "./envelope";

export type PageQuery = {
  page?: string;
  pageSize?: string;
  search?: string;
  status?: string;
  position?: string;
  tournamentId?: string;
  sortBy?: string;
  sortDirection?: string;
};

export type PaginationResponse<T> = {
  items: T[];
  totalItems?: number;
  totalCount?: number;
  page: number;
  pageSize: number;
  totalPages: number;
  sortBy?: string;
  sortDirection?: string;
};

export type DictionaryItemResponse = {
  id: string;
  name: string;
  startsAt: string;
};

export const PAGE_SIZE = 8;

export const PREFETCH = 4;

export type {
  Envelope,
  Match,
  MatchSet,
  Player,
  TournamentDetails,
  TournamentListItem,
  TournamentTeam,
  TournamentTeamPlayer,
};
