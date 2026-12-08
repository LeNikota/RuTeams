import { request } from '@/api/http'
import type { CommentDto, CreateCommentRequest, UpdateCommentRequest } from '@/types/comment'
import type { PageQuery, PagedResult } from '@/types/paging'

export const commentsApi = {
  listForPost: (postId: string, query: PageQuery) =>
    request<PagedResult<CommentDto>>({
      url: `/api/posts/${postId}/comments`,
      method: 'GET',
      params: query,
    }),
  createForPost: (postId: string, body: CreateCommentRequest) =>
    request<CommentDto>({ url: `/api/posts/${postId}/comments`, method: 'POST', data: body }),
  listForAssignment: (assignmentId: string, query: PageQuery) =>
    request<PagedResult<CommentDto>>({
      url: `/api/assignments/${assignmentId}/comments`,
      method: 'GET',
      params: query,
    }),
  createForAssignment: (assignmentId: string, body: CreateCommentRequest) =>
    request<CommentDto>({
      url: `/api/assignments/${assignmentId}/comments`,
      method: 'POST',
      data: body,
    }),
  update: (commentId: string, body: UpdateCommentRequest) =>
    request<CommentDto>({ url: `/api/comments/${commentId}`, method: 'PUT', data: body }),
  remove: (commentId: string) => request<void>({ url: `/api/comments/${commentId}`, method: 'DELETE' }),
}