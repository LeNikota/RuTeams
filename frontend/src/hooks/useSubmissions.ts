import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { submissionsApi } from '@/api/endpoints/submissions'
import { queryKeys } from '@/api/queryKeys'
import type { SubmitAssignmentRequest } from '@/types/submission'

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