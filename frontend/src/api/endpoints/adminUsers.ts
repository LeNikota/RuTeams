import { request } from '@/api/http'
import type { ChangeRoleRequest, UserDto } from '@/types/auth'
import type { PageQuery, PagedResult } from '@/types/paging'

export interface AdminUsersQuery extends PageQuery {
  search?: string
}

export const adminUsersApi = {
  list: (query: AdminUsersQuery) =>
    request<PagedResult<UserDto>>({ url: '/api/admin/users', method: 'GET', params: query }),
  changeRole: (userId: string, body: ChangeRoleRequest) =>
    request<void>({ url: `/api/admin/users/${userId}/role`, method: 'PUT', data: body }),
}