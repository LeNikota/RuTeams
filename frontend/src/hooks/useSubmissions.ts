import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { submissionsApi } from '@/api/endpoints/submissions'
import { queryKeys } from '@/api/queryKeys'
import type { SubmissionStatus } from '@/types/api'
import type {
  GradeSubmissionRequest,
  ReturnForRevisionRequest,
  SubmitAssignmentRequest,
} from '@/types/submission'

export const SUBMISSIONS_PAGE_SIZE = 20

function useInvalidateSubmission(assignmentId: string) {
  const queryClient = useQueryClient()

  return () => {
    void queryClient.invalidateQueries({ queryKey: ['submissions'] })
    void queryClient.invalidateQueries({ queryKey: queryKeys.assignment(assignmentId) })
    void queryClient.invalidateQueries({ queryKey: ['assignments'] })
  }
}

export function useMySubmissionQuery(assignmentId: string) {
  return useQuery({
    queryKey: queryKeys.mySubmission(assignmentId),
    queryFn: () => submissionsApi.mine(assignmentId),
    enabled: Boolean(assignmentId),
  })
}

export function useSubmitWork(assignmentId: string) {
  const invalidate = useInvalidateSubmission(assignmentId)

  return useMutation({
    mutationFn: (body: SubmitAssignmentRequest) => submissionsApi.submit(assignmentId, body),
    onSuccess: invalidate,
  })
}

export function useWithdrawSubmission(assignmentId: string) {
  const invalidate = useInvalidateSubmission(assignmentId)

  return useMutation({
    mutationFn: () => submissionsApi.withdraw(assignmentId),
    onSuccess: invalidate,
  })
}

export function useSubmissionsQuery(
  assignmentId: string,
  page: number,
  status?: SubmissionStatus,
  pageSize: number = SUBMISSIONS_PAGE_SIZE,
) {
  return useQuery({
    queryKey: queryKeys.submissions(assignmentId, page, status),
    queryFn: () => submissionsApi.list(assignmentId, { page, pageSize, status }),
    enabled: Boolean(assignmentId),
  })
}

export function useGradeSubmission(assignmentId: string) {
  const invalidate = useInvalidateSubmission(assignmentId)

  return useMutation({
    mutationFn: ({ studentId, body }: { studentId: string; body: GradeSubmissionRequest }) =>
      submissionsApi.grade(assignmentId, studentId, body),
    onSuccess: invalidate,
  })
}

export function useReturnSubmission(assignmentId: string) {
  const invalidate = useInvalidateSubmission(assignmentId)

  return useMutation({
    mutationFn: ({ studentId, body }: { studentId: string; body: ReturnForRevisionRequest }) =>
      submissionsApi.returnForRevision(assignmentId, studentId, body),
    onSuccess: invalidate,
  })
}