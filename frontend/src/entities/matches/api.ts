import { infiniteQueryOptions } from "@tanstack/react-query";
import { apiClient, unwrapEnvelope } from "@/shared/api/axios-instance";
import { Envelope } from "@/shared/api/envelope";
import { PAGE_SIZE, PaginationResponse } from "@/shared/api/types";
import routes from "@/shared/routes";
import { Match } from "./types";

export type MatchesFilter = {
  status?: string;
  tournamentId?: string;
  pageSize?: number;
  sortBy?: string;
  sortDirection?: "asc" | "desc";
};

export type CreateMatchPayload = {
  tournamentId: string;
  homeTournamentTeamId: string;
  awayTournamentTeamId: string;
  scheduledAt?: string | null;
  court?: string | null;
};

export type UpdateMatchScorePayload = {
  sets: Array<{
    setNumber: number;
    homePoints: number;
    awayPoints: number;
  }>;
};

export type GenerateMatchesPayload = {
  tournamentId: string;
  startAt: string;
  groupsCount: number;
  matchDurationMinutes?: number | null;
  court?: string | null;
};

export const matchesApi = {
  getMatches: async (request: MatchesFilter & { page?: number }) => {
    const response = await apiClient.get<Envelope<PaginationResponse<Match>>>(
      routes.matches,
      { params: request },
    );

    return unwrapEnvelope(response.data);
  },

  createMatch: async (request: CreateMatchPayload) => {
    const response = await apiClient.post<Envelope<Match>>(routes.matches, request);
    return unwrapEnvelope(response.data);
  },

  updateScore: async (id: string, request: UpdateMatchScorePayload) => {
    const response = await apiClient.put<Envelope<Match>>(
      `${routes.matches}/${id}/score`,
      request,
    );

    return unwrapEnvelope(response.data);
  },

  generateMatches: async (request: GenerateMatchesPayload) => {
    const response = await apiClient.post<Envelope<Match[]>>(
      `${routes.matches}/generate`,
      request,
    );

    return unwrapEnvelope(response.data);
  },
};

export const matchesQueryOptions = {
  baseKey: "matches",
  list: (filter: MatchesFilter) =>
    infiniteQueryOptions({
      queryKey: [matchesQueryOptions.baseKey, filter],
      queryFn: ({ pageParam }) =>
        matchesApi.getMatches({
          ...filter,
          page: pageParam,
        }),
      initialPageParam: 1,
      getNextPageParam: (response, pages) => {
        if (!response) return undefined;

        if (response.page && response.totalPages !== undefined) {
          return response.page >= response.totalPages ? undefined : response.page + 1;
        }

        const pageSize = filter.pageSize ?? PAGE_SIZE;
        return response.items.length < pageSize ? undefined : pages.length + 1;
      },
      select: (data): PaginationResponse<Match> => {
        const itemsById = new Map<string, Match>();

        for (const item of data.pages.flatMap((page) => page?.items ?? [])) {
          itemsById.set(item.id, item);
        }

        return {
          items: Array.from(itemsById.values()),
          totalItems: data.pages[0]?.totalItems ?? data.pages[0]?.totalCount ?? 0,
          page: data.pages[0]?.page ?? 1,
          pageSize: data.pages[0]?.pageSize ?? filter.pageSize ?? PAGE_SIZE,
          totalPages: data.pages[0]?.totalPages ?? 0,
          sortBy: data.pages[0]?.sortBy ?? filter.sortBy,
          sortDirection: data.pages[0]?.sortDirection ?? filter.sortDirection,
        };
      },
    }),
};
