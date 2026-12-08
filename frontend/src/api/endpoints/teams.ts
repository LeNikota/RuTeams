import { request } from '@/api/http'
import type { PageQuery, PagedResult } from '@/types/paging'
import type {
  CreateTeamRequest,
  InviteCodeResponse,
  JoinTeamRequest,
  TeamDto,
  UpdateTeamRequest,
} from '@/types/team'

export const teamsApi = {
  list: (query: PageQuery) =>
    request<PagedResult<TeamDto>>({ url: '/api/teams', method: 'GET', params: query }),
  create: (body: CreateTeamRequest) => request<TeamDto>({ url: '/api/teams', method: 'POST', data: body }),
  get: (teamId: string) => request<TeamDto>({ url: `/api/teams/${teamId}`, method: 'GET' }),
  update: (teamId: string, body: UpdateTeamRequest) =>
    request<TeamDto>({ url: `/api/teams/${teamId}`, method: 'PUT', data: body }),
  remove: (teamId: string) => request<void>({ url: `/api/teams/${teamId}`, method: 'DELETE' }),
  join: (body: JoinTeamRequest) => request<TeamDto>({ url: '/api/teams/join', method: 'POST', data: body }),
  regenerateInviteCode: (teamId: string) =>
    request<InviteCodeResponse>({ url: `/api/teams/${teamId}/invite-code/regenerate`, method: 'POST' }),
}