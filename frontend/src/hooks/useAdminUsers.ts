import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { adminUsersApi } from '@/api/endpoints/adminUsers'
import { queryKeys } from '@/api/queryKeys'
import type { ChangeRoleRequest } from '@/types/auth'

export const ADMIN_USERS_PAGE_SIZE = 20

export function useAdminUsersQuery(page: number, search = '', pageSize = ADMIN_USERS_PAGE_SIZE) {
  return useQuery({
    queryKey: queryKeys.adminUsers(page, search),
    queryFn: () => adminUsersApi.list({ page, pageSize, search: search || undefined }),
  })
}

export function useChangeUserRole() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, body }: { userId: string; body: ChangeRoleRequest }) =>
      adminUsersApi.changeRole(userId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['admin', 'users'] })
    },
  })
}