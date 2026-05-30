import type {
  Envelope,
  Match,
  PageQuery,
  PaginationResponse,
  Player,
  TournamentDetails,
  TournamentListItem,
  TournamentTeam,
} from "./types";

const DEFAULT_API_BASE_URL = "http://localhost:5080/api";

export class ApiRequestError extends Error {
  constructor(
    message: string,
    public readonly status: number,
  ) {
    super(message);
  }
}

export function getApiBaseUrl() {
  return process.env.API_BASE_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? DEFAULT_API_BASE_URL;
}

export async function getTournaments(query: PageQuery) {
  return getPaginated<TournamentListItem>("/tournaments", query);
}

export async function getTournamentDetails(slug: string) {
  return getEnvelope<TournamentDetails>(`/tournaments/${slug}`, {});
}

export async function getPlayers(query: PageQuery) {
  return getPaginated<Player>("/players", query);
}

export async function getTournamentTeams(query: PageQuery & { tournamentId?: string }) {
  return getPaginated<TournamentTeam>("/tournament-teams", query);
}

export async function getMatches(query: PageQuery & { tournamentId?: string }) {
  return getPaginated<Match>("/matches", query);
}

async function getPaginated<T>(path: string, query: Record<string, string | undefined>) {
  return getEnvelope<PaginationResponse<T>>(path, query);
}

async function getEnvelope<T>(path: string, query: Record<string, string | undefined>) {
  const url = buildUrl(path, query);
  const response = await fetch(url, {
    cache: "no-store",
    headers: {
      Accept: "application/json",
    },
  });

  if (!response.ok) {
    throw new ApiRequestError(`API повернув ${response.status}`, response.status);
  }

  const envelope = (await response.json()) as Envelope<T>;
  if (envelope.isError || envelope.result === null) {
    const message = envelope.errorList?.messages[0]?.message ?? "API повернув помилку";
    throw new ApiRequestError(message, response.status);
  }

  return envelope.result;
}

function buildUrl(path: string, query: Record<string, string | undefined>) {
  const url = new URL(`${getApiBaseUrl()}${path}`);

  for (const [key, value] of Object.entries(query)) {
    if (value && value.trim().length > 0) {
      url.searchParams.set(key, value);
    }
  }

  return url;
}
