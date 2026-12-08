import { useInfiniteQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { commentsApi } from '@/api/endpoints/comments'
import { queryKeys } from '@/api/queryKeys'
import { pageTotalPages } from '@/types/paging'
import type { CreateCommentRequest, UpdateCommentRequest } from '@/types/comment'

export const COMMENTS_PAGE_SIZE = 20

export function usePostCommentsQuery(postId: string) {
  return useInfiniteQuery({
    queryKey: queryKeys.postComments(postId),
    queryFn: ({ pageParam }) =>
      commentsApi.listForPost(postId, { page: pageParam, pageSize: COMMENTS_PAGE_SIZE }),
    initialPageParam: 1,
    getNextPageParam: (lastPage) =>
      lastPage.page < pageTotalPages(lastPage) ? lastPage.page + 1 : undefined,
    enabled: Boolean(postId),
  })
}

export function useAssignmentCommentsQuery(assignmentId: string) {
  return useInfiniteQuery({
    queryKey: queryKeys.assignmentComments(assignmentId),
    queryFn: ({ pageParam }) =>
      commentsApi.listForAssignment(assignmentId, {
        page: pageParam,
        pageSize: COMMENTS_PAGE_SIZE,
      }),
    initialPageParam: 1,
    getNextPageParam: (lastPage) =>
      lastPage.page < pageTotalPages(lastPage) ? lastPage.page + 1 : undefined,
    enabled: Boolean(assignmentId),
  })
}

export function useCreatePostComment(postId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: CreateCommentRequest) => commentsApi.createForPost(postId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['comments'] })
      void queryClient.invalidateQueries({ queryKey: queryKeys.post(postId) })
      void queryClient.invalidateQueries({ queryKey: ['posts'] })
    },
  })
}

export function useCreateAssignmentComment(assignmentId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: CreateCommentRequest) => commentsApi.createForAssignment(assignmentId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['comments'] })
      void queryClient.invalidateQueries({ queryKey: queryKeys.assignment(assignmentId) })
    },
  })
}

export function useUpdateComment() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ commentId, body }: { commentId: string; body: UpdateCommentRequest }) =>
      commentsApi.update(commentId, body),
    onSuccess: (comment) => {
      void queryClient.invalidateQueries({ queryKey: ['comments'] })
      if (comment.postId) {
        void queryClient.invalidateQueries({ queryKey: queryKeys.post(comment.postId) })
        void queryClient.invalidateQueries({ queryKey: ['posts'] })
      }
      if (comment.assignmentId) {
        void queryClient.invalidateQueries({ queryKey: queryKeys.assignment(comment.assignmentId) })
      }
    },
  })
}

export function useDeleteComment() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (commentId: string) => commentsApi.remove(commentId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['comments'] })
      void queryClient.invalidateQueries({ queryKey: ['post'] })
      void queryClient.invalidateQueries({ queryKey: ['posts'] })
      void queryClient.invalidateQueries({ queryKey: ['assignment'] })
    },
  })
}