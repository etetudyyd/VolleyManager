export type Envelope<T> = {
  result: T | null;
  error: ApiError | null;
  isError: boolean;
  timeGenerated: string;
};

export type ApiError = {
  messages: Array<{
    code: string;
    message: string;
    invalidField: string | null;
  }>;
  type: string;
  isCritical: boolean;
};

export type PaginationResponse<T> = {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
};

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

export type TournamentListItem = {
  id: string;
  slug: string;
  title: string;
  status: string;
  startsAt: string;
  endsAt: string;
  maxTeams: number;
};

export type TournamentDetails = TournamentListItem & {
  description: string | null;
  registrationDeadline: string;
  maxPlayersPerTeam: number;
  maxGroupsPerTeam: number;
  tournamentType: string;
  registrationFee: number;
};

export type Player = {
  id: string;
  userId: string | null;
  firstName: string;
  lastName: string;
  birthDate: string | null;
  position: string | null;
};

export type TournamentTeam = {
  id: string;
  tournamentId: string;
  name: string;
  captainPlayerId: string | null;
  status: string;
};

export type Match = {
  id: string;
  tournamentId: string;
  homeTournamentTeamId: string;
  awayTournamentTeamId: string;
  scheduledAt: string | null;
  court: string | null;
  status: string;
  homeSetsWon: number;
  awaySetsWon: number;
  winnerTournamentTeamId: string | null;
};
