import { request } from '@/api/http'
import type { PageQuery, PagedResult } from '@/types/paging'
import type { CreatePostRequest, PostDto, UpdatePostRequest } from '@/types/post'

export const postsApi = {
  list: (channelId: string, query: PageQuery) =>
    request<PagedResult<PostDto>>({
      url: `/api/channels/${channelId}/posts`,
      method: 'GET',
      params: query,
    }),
  create: (channelId: string, body: CreatePostRequest) =>
    request<PostDto>({ url: `/api/channels/${channelId}/posts`, method: 'POST', data: body }),
  get: (postId: string) => request<PostDto>({ url: `/api/posts/${postId}`, method: 'GET' }),
  update: (postId: string, body: UpdatePostRequest) =>
    request<PostDto>({ url: `/api/posts/${postId}`, method: 'PUT', data: body }),
  remove: (postId: string) => request<void>({ url: `/api/posts/${postId}`, method: 'DELETE' }),
}