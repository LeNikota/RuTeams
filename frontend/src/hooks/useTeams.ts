import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { teamsApi } from '@/api/endpoints/teams'
import { queryKeys } from '@/api/queryKeys'
import type { CreateTeamRequest, JoinTeamRequest, UpdateTeamRequest } from '@/types/team'

export function useTeamsQuery(page: number, pageSize = 20) {
  return useQuery({
    queryKey: queryKeys.teams(page),
    queryFn: () => teamsApi.list({ page, pageSize }),
  })
}

export function useTeamQuery(teamId: string) {
  return useQuery({
    queryKey: queryKeys.team(teamId),
    queryFn: () => teamsApi.get(teamId),
  })
}

export function useCreateTeam() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: CreateTeamRequest) => teamsApi.create(body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['teams'] })
    },
  })
}

export function useJoinTeam() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: JoinTeamRequest) => teamsApi.join(body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['teams'] })
    },
  })
}

export function useUpdateTeam(teamId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: UpdateTeamRequest) => teamsApi.update(teamId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['teams'] })
      void queryClient.invalidateQueries({ queryKey: queryKeys.team(teamId) })
    },
  })
}

export function useDeleteTeam() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (teamId: string) => teamsApi.remove(teamId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['teams'] })
    },
  })
}

export function useRegenerateInviteCode(teamId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: () => teamsApi.regenerateInviteCode(teamId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.team(teamId) })
    },
  })
}