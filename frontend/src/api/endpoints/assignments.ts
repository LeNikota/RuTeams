import { request } from '@/api/http'
import type {
  AssignmentDto,
  CreateAssignmentRequest,
  UpdateAssignmentRequest,
} from '@/types/assignment'
import type { PageQuery, PagedResult } from '@/types/paging'

export const assignmentsApi = {
  list: (channelId: string, query: PageQuery) =>
    request<PagedResult<AssignmentDto>>({
      url: `/api/channels/${channelId}/assignments`,
      method: 'GET',
      params: query,
    }),
  create: (channelId: string, body: CreateAssignmentRequest) =>
    request<AssignmentDto>({
      url: `/api/channels/${channelId}/assignments`,
      method: 'POST',
      data: body,
    }),
  get: (assignmentId: string) =>
    request<AssignmentDto>({ url: `/api/assignments/${assignmentId}`, method: 'GET' }),
  update: (assignmentId: string, body: UpdateAssignmentRequest) =>
    request<AssignmentDto>({ url: `/api/assignments/${assignmentId}`, method: 'PUT', data: body }),
  remove: (assignmentId: string) =>
    request<void>({ url: `/api/assignments/${assignmentId}`, method: 'DELETE' }),
}