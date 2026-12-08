import { request } from '@/api/http'
import type { PageQuery, PagedResult } from '@/types/paging'
import type {
  AddMemberRequest,
  TeamMemberDto,
  TransferOwnershipRequest,
} from '@/types/team'

export const membersApi = {
  list: (teamId: string, query: PageQuery) =>
    request<PagedResult<TeamMemberDto>>({
      url: `/api/teams/${teamId}/members`,
      method: 'GET',
      params: query,
    }),
  add: (teamId: string, body: AddMemberRequest) =>
    request<TeamMemberDto>({ url: `/api/teams/${teamId}/members`, method: 'POST', data: body }),
  remove: (teamId: string, userId: string) =>
    request<void>({ url: `/api/teams/${teamId}/members/${userId}`, method: 'DELETE' }),
  transferOwnership: (teamId: string, body: TransferOwnershipRequest) =>
    request<void>({ url: `/api/teams/${teamId}/transfer-ownership`, method: 'POST', data: body }),
}