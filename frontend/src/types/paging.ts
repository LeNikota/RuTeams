export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface PageQuery {
  page: number
  pageSize: number
}

export function pageTotalPages<T>(paged: PagedResult<T>): number {
  if (paged.pageSize <= 0) return 1
  return Math.max(1, Math.ceil(paged.totalCount / paged.pageSize))
}