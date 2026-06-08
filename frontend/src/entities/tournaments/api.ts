import { apiClient, unwrapEnvelope } from "@/shared/api/axios-instance";
import {
  CreateTournamentRequest,
  CreateTournamentResponse,
  TournamentDetails,
  TournamentListItem,
} from "./types";
import { DictionaryItemResponse, PAGE_SIZE, PaginationResponse } from "@/shared/api/types";
import { Envelope } from "@/shared/api/envelope";
import routes from "@/shared/routes";
import { TournamentDictionaryState, TournamentsFilterState } from "@/features/tournaments/model/tournaments-filter-store";
import { infiniteQueryOptions } from "@tanstack/react-query";

export type GetTournamentsRequest = {
  search?: string;
  status?: string;
  page?: number;
  pageSize?: number;
  sortBy: string;
  sortDirection: "asc" | "desc";
}


export type GetTournamentsDictionaryRequest = {
  search?: string;
  page: number;
  pageSize: number;
}


export const tournamentsApi = {
  getTournaments: async (request: GetTournamentsRequest) => {
    const response = await apiClient.get<
      Envelope<PaginationResponse<TournamentListItem>>
    >(`${routes.tournaments}`, { params: request });

    return unwrapEnvelope(response.data);
  },

  createTournament: async (request: CreateTournamentRequest) => {
    const response = await apiClient.post<Envelope<CreateTournamentResponse>>(
      routes.tournaments,
      request,
    );

    return unwrapEnvelope(response.data);
  },

  getTournamentDetails: async (slug: string) => {
    const response = await apiClient.get<Envelope<TournamentDetails>>(
      `${routes.tournaments}/${slug}`,
    );

    return unwrapEnvelope(response.data);
  },

  updateTournament: async (id: string, request: CreateTournamentRequest) => {
    const response = await apiClient.put<Envelope<TournamentDetails>>(
      `${routes.tournaments}/${id}`,
      request,
    );

    return unwrapEnvelope(response.data);
  },

  updateStatus: async (id: string, status: string) => {
    const response = await apiClient.put<Envelope<TournamentDetails>>(
      `${routes.tournaments}/${id}/status`,
      { status },
    );

    return unwrapEnvelope(response.data);
  },

  syncStatuses: async () => {
    const response = await apiClient.post<Envelope<{ changed: number }>>(
      `${routes.tournaments}/sync-statuses`,
    );

    return unwrapEnvelope(response.data);
  },

  deleteTournament: async (id: string) => {
    await apiClient.delete(`${routes.tournaments}/${id}`);
  },

  getTournamentsDictionary: async (request: GetTournamentsDictionaryRequest) => {
    const response = await apiClient.get<
      Envelope<PaginationResponse<DictionaryItemResponse>>
    >(`${routes.tournaments}/dictionary`, { params: request });

    return unwrapEnvelope(response.data);
  },
};

export const tournamentsQueryOptions = {
  baseKey: "tournaments",

  getTournamentsInfinityOptions: (filter: TournamentsFilterState) => {
    return infiniteQueryOptions({
      queryKey: [tournamentsQueryOptions.baseKey, filter],
      queryFn: ({ pageParam }) => {
        return tournamentsApi.getTournaments({
          ...filter,
          page: pageParam,
        });
      },
      initialPageParam: 1,
      getNextPageParam: (response, pages) => {
        if (!response) return undefined;

        if (response.page && response.totalPages !== undefined) {
          return response.page >= response.totalPages ? undefined : response.page + 1;
        }

        const pageSize = filter.pageSize ?? PAGE_SIZE;
        return response.items.length < pageSize ? undefined : pages.length + 1;
      },
      select: (data): PaginationResponse<TournamentListItem> => {
        const itemsById = new Map<string, TournamentListItem>();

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
    });
  },

  getTournamentDictionaryInfinityOptions: (
    filter: TournamentDictionaryState,
  ) => {
    return infiniteQueryOptions({
      queryFn: ({ pageParam }) => {
        return tournamentsApi.getTournamentsDictionary({
          ...filter,
          page: pageParam,
        });
      },
      queryKey: [tournamentsQueryOptions.baseKey, filter],
      initialPageParam: 1,
      getNextPageParam: (response) => {
        return !response || response.page >= response.totalPages
          ? undefined
          : response.page + 1;
      },

      select: (data): PaginationResponse<DictionaryItemResponse> => ({
        items: data.pages.flatMap((page) => page?.items ?? []),
        totalItems: data.pages[0]?.totalItems ?? 0,
        page: data.pages[0]?.page ?? 1,
        pageSize: data.pages[0]?.pageSize ?? filter.pageSize ?? PAGE_SIZE,
        totalPages: data.pages[0]?.totalPages ?? 0,
      }),
    });
  },
};
