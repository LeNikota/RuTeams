import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { assignmentsApi } from '@/api/endpoints/assignments'
import { queryKeys } from '@/api/queryKeys'
import type { CreateAssignmentRequest, UpdateAssignmentRequest } from '@/types/assignment'

export function useAssignmentsQuery(channelId: string, page: number, pageSize = 20) {
  return useQuery({
    queryKey: queryKeys.assignments(channelId, page),
    queryFn: () => assignmentsApi.list(channelId, { page, pageSize }),
    enabled: Boolean(channelId),
  })
}

export function useAssignmentQuery(assignmentId: string) {
  return useQuery({
    queryKey: queryKeys.assignment(assignmentId),
    queryFn: () => assignmentsApi.get(assignmentId),
    enabled: Boolean(assignmentId),
  })
}

export function useCreateAssignment(channelId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: CreateAssignmentRequest) => assignmentsApi.create(channelId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['assignments', channelId] })
    },
  })
}

export function useUpdateAssignment(channelId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ assignmentId, body }: { assignmentId: string; body: UpdateAssignmentRequest }) =>
      assignmentsApi.update(assignmentId, body),
    onSuccess: (_data, { assignmentId }) => {
      void queryClient.invalidateQueries({ queryKey: ['assignments', channelId] })
      void queryClient.invalidateQueries({ queryKey: queryKeys.assignment(assignmentId) })
    },
  })
}

export function useDeleteAssignment(channelId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (assignmentId: string) => assignmentsApi.remove(assignmentId),
    onSuccess: (_data, assignmentId) => {
      void queryClient.invalidateQueries({ queryKey: ['assignments', channelId] })
      queryClient.removeQueries({ queryKey: queryKeys.assignment(assignmentId) })
    },
  })
}