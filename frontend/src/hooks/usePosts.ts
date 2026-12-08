import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { postsApi } from '@/api/endpoints/posts'
import { queryKeys } from '@/api/queryKeys'
import type { CreatePostRequest, UpdatePostRequest } from '@/types/post'

export function usePostsQuery(channelId: string, page: number, pageSize = 20) {
  return useQuery({
    queryKey: queryKeys.posts(channelId, page),
    queryFn: () => postsApi.list(channelId, { page, pageSize }),
    enabled: Boolean(channelId),
  })
}

export function usePostQuery(postId: string) {
  return useQuery({
    queryKey: queryKeys.post(postId),
    queryFn: () => postsApi.get(postId),
    enabled: Boolean(postId),
  })
}

export function useCreatePost(channelId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (body: CreatePostRequest) => postsApi.create(channelId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['posts', channelId] })
    },
  })
}

export function useUpdatePost(channelId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ postId, body }: { postId: string; body: UpdatePostRequest }) =>
      postsApi.update(postId, body),
    onSuccess: (_data, { postId }) => {
      void queryClient.invalidateQueries({ queryKey: ['posts', channelId] })
      void queryClient.invalidateQueries({ queryKey: queryKeys.post(postId) })
    },
  })
}

export function useDeletePost(channelId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (postId: string) => postsApi.remove(postId),
    onSuccess: (_data, postId) => {
      void queryClient.invalidateQueries({ queryKey: ['posts', channelId] })
      queryClient.removeQueries({ queryKey: queryKeys.post(postId) })
    },
  })
}