import { request } from '@/api/http'
import type { SubmissionStatus } from '@/types/api'
import type { PageQuery, PagedResult } from '@/types/paging'
import type {
  GradeSubmissionRequest,
  ReturnForRevisionRequest,
  SubmissionDto,
  SubmitAssignmentRequest,
} from '@/types/submission'

export interface SubmissionsQuery extends PageQuery {
  status?: SubmissionStatus
}

export const submissionsApi = {
  list: (assignmentId: string, query: SubmissionsQuery) =>
    request<PagedResult<SubmissionDto>>({
      url: `/api/assignments/${assignmentId}/submissions`,
      method: 'GET',
      params: query,
    }),
  mine: (assignmentId: string) =>
    request<SubmissionDto>({
      url: `/api/assignments/${assignmentId}/submissions/me`,
      method: 'GET',
    }),
  submit: (assignmentId: string, body: SubmitAssignmentRequest) =>
    request<SubmissionDto>({
      url: `/api/assignments/${assignmentId}/submissions`,
      method: 'POST',
      data: body,
    }),
  withdraw: (assignmentId: string) =>
    request<SubmissionDto>({
      url: `/api/assignments/${assignmentId}/submissions/me`,
      method: 'DELETE',
    }),
  grade: (assignmentId: string, studentId: string, body: GradeSubmissionRequest) =>
    request<SubmissionDto>({
      url: `/api/assignments/${assignmentId}/submissions/${studentId}/grade`,
      method: 'POST',
      data: body,
    }),
  returnForRevision: (assignmentId: string, studentId: string, body: ReturnForRevisionRequest) =>
    request<SubmissionDto>({
      url: `/api/assignments/${assignmentId}/submissions/${studentId}/return`,
      method: 'POST',
      data: body,
    }),
}