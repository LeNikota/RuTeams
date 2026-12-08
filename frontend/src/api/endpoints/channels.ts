import { request } from '@/api/http'
import type { ChannelDto, CreateChannelRequest, UpdateChannelRequest } from '@/types/channel'
import type { PageQuery, PagedResult } from '@/types/paging'

export const channelsApi = {
  list: (teamId: string, query: PageQuery) =>
    request<PagedResult<ChannelDto>>({
      url: `/api/teams/${teamId}/channels`,
      method: 'GET',
      params: query,
    }),
  create: (teamId: string, body: CreateChannelRequest) =>
    request<ChannelDto>({ url: `/api/teams/${teamId}/channels`, method: 'POST', data: body }),
  get: (channelId: string) => request<ChannelDto>({ url: `/api/channels/${channelId}`, method: 'GET' }),
  update: (channelId: string, body: UpdateChannelRequest) =>
    request<ChannelDto>({ url: `/api/channels/${channelId}`, method: 'PUT', data: body }),
  remove: (channelId: string) => request<void>({ url: `/api/channels/${channelId}`, method: 'DELETE' }),
}