import { infiniteQueryOptions } from "@tanstack/react-query";
import { apiClient, unwrapEnvelope } from "@/shared/api/axios-instance";
import { Envelope } from "@/shared/api/envelope";
import { PAGE_SIZE, PaginationResponse } from "@/shared/api/types";
import {
  PlayerTournament,
  TeamNotification,
  TournamentTeam,
  TournamentTeamJoinRequest,
  TournamentTeamPlayer,
  TournamentTeamRoster,
} from "./types";

const TEAMS_API_PATH = "/tournament-teams";

export type TeamsFilter = {
  search?: string;
  status?: string;
  tournamentId?: string;
  pageSize?: number;
  sortBy?: string;
  sortDirection?: "asc" | "desc";
};

export type CreateTeamPayload = {
  tournamentId: string;
  name: string;
  captainPlayerId?: string | null;
};

export type AddTeamPlayerPayload = {
  playerId: string;
  isCaptain: boolean;
};

export type UpdateTeamPlayerPositionPayload = {
  position: string | null;
};

export type UpdateTeamPayload = {
  name: string;
};

export type UpdateTeamPaymentStatusPayload = {
  paymentStatus: string;
};

export const teamsApi = {
  getTeams: async (request: TeamsFilter & { page?: number }) => {
    const response = await apiClient.get<Envelope<PaginationResponse<TournamentTeam>>>(
      TEAMS_API_PATH,
      { params: request },
    );

    return unwrapEnvelope(response.data);
  },

  createTeam: async (request: CreateTeamPayload) => {
    const response = await apiClient.post<Envelope<TournamentTeam>>(TEAMS_API_PATH, request);
    return unwrapEnvelope(response.data);
  },

  updateTeam: async (teamId: string, request: UpdateTeamPayload) => {
    const response = await apiClient.put<Envelope<TournamentTeam>>(`${TEAMS_API_PATH}/${teamId}`, request);
    return unwrapEnvelope(response.data);
  },

  updatePaymentStatus: async (teamId: string, request: UpdateTeamPaymentStatusPayload) => {
    const response = await apiClient.put<Envelope<TournamentTeam>>(`${TEAMS_API_PATH}/${teamId}/payment-status`, request);
    return unwrapEnvelope(response.data);
  },

  addPlayer: async (teamId: string, request: AddTeamPlayerPayload) => {
    const response = await apiClient.post<Envelope<TournamentTeamPlayer>>(
      `${TEAMS_API_PATH}/${teamId}/players`,
      request,
    );

    return unwrapEnvelope(response.data);
  },

  removePlayer: async (teamId: string, playerId: string) => {
    await apiClient.delete(`${TEAMS_API_PATH}/${teamId}/players/${playerId}`);
  },

  deleteTeam: async (teamId: string) => {
    await apiClient.delete(`${TEAMS_API_PATH}/${teamId}`);
  },

  updatePlayerPosition: async (teamId: string, playerId: string, request: UpdateTeamPlayerPositionPayload) => {
    const response = await apiClient.put<Envelope<TournamentTeamPlayer>>(
      `${TEAMS_API_PATH}/${teamId}/players/${playerId}/position`,
      request,
    );
    return unwrapEnvelope(response.data);
  },

  getRosters: async (tournamentId: string) => {
    const response = await apiClient.get<Envelope<TournamentTeamRoster[]>>(
      `${TEAMS_API_PATH}/tournaments/${tournamentId}/rosters`,
    );
    return unwrapEnvelope(response.data);
  },

  requestToJoin: async (teamId: string) => {
    const response = await apiClient.post<Envelope<TournamentTeamJoinRequest>>(
      `${TEAMS_API_PATH}/${teamId}/join-requests`,
    );
    return unwrapEnvelope(response.data);
  },

  getJoinRequests: async (teamId: string) => {
    const response = await apiClient.get<Envelope<TournamentTeamJoinRequest[]>>(
      `${TEAMS_API_PATH}/${teamId}/join-requests`,
    );
    return unwrapEnvelope(response.data);
  },

  approveJoinRequest: async (requestId: string) => {
    const response = await apiClient.post<Envelope<TournamentTeamJoinRequest>>(
      `${TEAMS_API_PATH}/join-requests/${requestId}/approve`,
    );
    return unwrapEnvelope(response.data);
  },

  rejectJoinRequest: async (requestId: string) => {
    const response = await apiClient.post<Envelope<TournamentTeamJoinRequest>>(
      `${TEAMS_API_PATH}/join-requests/${requestId}/reject`,
    );
    return unwrapEnvelope(response.data);
  },

  getNotifications: async () => {
    const response = await apiClient.get<Envelope<TeamNotification[]>>(`${TEAMS_API_PATH}/notifications`);
    return unwrapEnvelope(response.data);
  },

  getPlayerTournaments: async (playerId: string) => {
    const response = await apiClient.get<Envelope<PlayerTournament[]>>(
      `${TEAMS_API_PATH}/players/${playerId}/tournaments`,
    );
    return unwrapEnvelope(response.data);
  },
};

export const teamsQueryOptions = {
  baseKey: "teams",
  list: (filter: TeamsFilter) =>
    infiniteQueryOptions({
      queryKey: [teamsQueryOptions.baseKey, filter],
      queryFn: ({ pageParam }) =>
        teamsApi.getTeams({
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
      select: (data): PaginationResponse<TournamentTeam> => {
        const itemsById = new Map<string, TournamentTeam>();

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
