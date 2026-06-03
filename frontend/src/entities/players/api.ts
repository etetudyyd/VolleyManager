import { infiniteQueryOptions } from "@tanstack/react-query";
import { apiClient, unwrapEnvelope } from "@/shared/api/axios-instance";
import { Envelope } from "@/shared/api/envelope";
import { PAGE_SIZE, PaginationResponse } from "@/shared/api/types";
import routes from "@/shared/routes";
import { Player } from "./types";

export type PlayersFilter = {
  search?: string;
  position?: string;
  pageSize?: number;
  sortBy?: string;
  sortDirection?: "asc" | "desc";
};

export type PlayerPayload = {
  userId?: string | null;
  firstName: string;
  lastName: string;
  birthDate?: string | null;
  position?: string | null;
  gender?: string | null;
  heightCm?: number | null;
};

export const playersApi = {
  getPlayers: async (request: PlayersFilter & { page?: number }) => {
    const response = await apiClient.get<Envelope<PaginationResponse<Player>>>(
      routes.players,
      { params: request },
    );

    return unwrapEnvelope(response.data);
  },

  getPlayer: async (id: string) => {
    const response = await apiClient.get<Envelope<Player>>(`${routes.players}/${id}`);
    return unwrapEnvelope(response.data);
  },

  getCurrentPlayer: async () => {
    const response = await apiClient.get<Envelope<Player>>(`${routes.players}/me`);
    return unwrapEnvelope(response.data);
  },

  createPlayer: async (request: PlayerPayload) => {
    const response = await apiClient.post<Envelope<Player>>(routes.players, request);
    return unwrapEnvelope(response.data);
  },

  updatePlayer: async (id: string, request: PlayerPayload) => {
    const response = await apiClient.put<Envelope<Player>>(`${routes.players}/${id}`, request);
    return unwrapEnvelope(response.data);
  },

  updateCurrentPlayer: async (request: PlayerPayload) => {
    const response = await apiClient.put<Envelope<Player>>(`${routes.players}/me`, request);
    return unwrapEnvelope(response.data);
  },

  deletePlayer: async (id: string) => {
    await apiClient.delete(`${routes.players}/${id}`);
  },
};

export const playersQueryOptions = {
  baseKey: "players",
  list: (filter: PlayersFilter) =>
    infiniteQueryOptions({
      queryKey: [playersQueryOptions.baseKey, filter],
      queryFn: ({ pageParam }) =>
        playersApi.getPlayers({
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
      select: (data): PaginationResponse<Player> => {
        const itemsById = new Map<string, Player>();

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
