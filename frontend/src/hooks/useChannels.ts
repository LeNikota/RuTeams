import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { channelsApi } from '@/api/endpoints/channels'
import { queryKeys } from '@/api/queryKeys'
import type { CreateChannelRequest, UpdateChannelRequest } from '@/types/channel'

export function useChannelsQuery(teamId: string, page = 1, pageSize = 100) {
  return useQuery({
    queryKey: queryKeys.channels(teamId, page),
    queryFn: () => channelsApi.list(teamId, { page, pageSize }),
    enabled: Boolean(teamId),
  })
}

export function useChannelQuery(channelId: string) {
  return useQuery({
    queryKey: queryKeys.channel(channelId),
    queryFn: () => channelsApi.get(channelId),
    enabled: Boolean(channelId),
  })
}

export function useCreateChannel(teamId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: CreateChannelRequest) => channelsApi.create(teamId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['channels', teamId] })
    },
  })
}

export function useUpdateChannel(teamId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ channelId, body }: { channelId: string; body: UpdateChannelRequest }) =>
      channelsApi.update(channelId, body),
    onSuccess: (channel) => {
      void queryClient.invalidateQueries({ queryKey: ['channels', teamId] })
      void queryClient.invalidateQueries({ queryKey: queryKeys.channel(channel.id) })
    },
  })
}

export function useDeleteChannel(teamId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (channelId: string) => channelsApi.remove(channelId),
    onSuccess: (_data, channelId) => {
      void queryClient.invalidateQueries({ queryKey: ['channels', teamId] })
      queryClient.removeQueries({ queryKey: queryKeys.channel(channelId) })
    },
  })
}
