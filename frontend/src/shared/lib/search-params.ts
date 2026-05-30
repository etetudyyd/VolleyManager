import type { PageQuery } from "@/shared/api/types";

export type SearchParams = Record<string, string | string[] | undefined>;

export function toPageQuery(searchParams: SearchParams): PageQuery {
  return {
    page: readParam(searchParams.page),
    pageSize: readParam(searchParams.pageSize) ?? "10",
    search: readParam(searchParams.search),
    status: readParam(searchParams.status),
    position: readParam(searchParams.position),
    tournamentId: readParam(searchParams.tournamentId),
    sortBy: readParam(searchParams.sortBy),
    sortDirection: readParam(searchParams.sortDirection),
  };
}

export function readParam(value: string | string[] | undefined) {
  return Array.isArray(value) ? value[0] : value;
}

export function buildPageHref(pathname: string, query: PageQuery, page: number) {
  const params = new URLSearchParams();

  for (const [key, value] of Object.entries({ ...query, page: String(page) })) {
    if (typeof value === "string" && value.trim().length > 0) {
      params.set(key, value);
    }
  }

  return `${pathname}?${params.toString()}`;
}
