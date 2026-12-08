import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { membersApi } from '@/api/endpoints/members'
import { queryKeys } from '@/api/queryKeys'
import type { AddMemberRequest, TransferOwnershipRequest } from '@/types/team'

export function useMembersQuery(teamId: string, page: number, pageSize = 20) {
  return useQuery({
    queryKey: queryKeys.members(teamId, page, pageSize),
    queryFn: () => membersApi.list(teamId, { page, pageSize }),
    enabled: Boolean(teamId),
  })
}

export function useAddMember(teamId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: AddMemberRequest) => membersApi.add(teamId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['members', teamId] })
      void queryClient.invalidateQueries({ queryKey: queryKeys.team(teamId) })
      void queryClient.invalidateQueries({ queryKey: ['teams'] })
    },
  })
}

export function useRemoveMember(teamId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (userId: string) => membersApi.remove(teamId, userId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['members', teamId] })
      void queryClient.invalidateQueries({ queryKey: queryKeys.team(teamId) })
      void queryClient.invalidateQueries({ queryKey: ['teams'] })
    },
  })
}

export function useTransferOwnership(teamId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: TransferOwnershipRequest) => membersApi.transferOwnership(teamId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['members', teamId] })
      void queryClient.invalidateQueries({ queryKey: queryKeys.team(teamId) })
      void queryClient.invalidateQueries({ queryKey: ['teams'] })
    },
  })
}
