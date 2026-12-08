import { useState } from 'react'
import { useAuth } from '@/auth/AuthContext'
import { toApiError } from '@/api/errors'
import { useToast } from '@/components/feedback/ToastProvider'
import { Avatar } from '@/components/ui/Avatar'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { LoadingState } from '@/components/ui/LoadingState'
import { Pagination } from '@/components/ui/Pagination'
import { TextField } from '@/components/ui/TextField'
import { ADMIN_USERS_PAGE_SIZE, useAdminUsersQuery, useChangeUserRole } from '@/hooks/useAdminUsers'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { formatDate } from '@/domain/format'
import { roleLabel, ru } from '@/domain/labels'
import type { UserRole } from '@/types/api'
import type { UserDto } from '@/types/auth'

const ROLE_OPTIONS: UserRole[] = ['User', 'Admin']

export function AdminUsersPage() {
  const { user: currentUser } = useAuth()
  const { push } = useToast()
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [roleError, setRoleError] = useState<string | undefined>()

  const debouncedSearch = useDebouncedValue(search.trim(), 300)
  const usersQuery = useAdminUsersQuery(page, debouncedSearch)
  const changeRole = useChangeUserRole()

  function handleSearchChange(value: string) {
    setSearch(value)
    setPage(1)
    setRoleError(undefined)
  }

  async function handleRoleChange(target: UserDto, role: UserRole) {
    setRoleError(undefined)
    try {
      await changeRole.mutateAsync({ userId: target.id, body: { role } })
      push(ru.admin.roleUpdated, 'success')
    } catch (error) {
      setRoleError(fieldErrors(error).role ?? errorMessage(error))
      push(errorMessage(error), 'error')
    }
  }

  const users = usersQuery.data?.items ?? []
  const totalCount = usersQuery.data?.totalCount ?? 0

  if (usersQuery.isError && toApiError(usersQuery.error).status === 403) {
    return <ErrorState message={errorMessage(usersQuery.error)} />
  }

  return (
    <div className="mx-auto max-w-5xl">
      <h1 className="text-3xl font-semibold text-ink-900">{ru.admin.title}</h1>

      <div className="mt-5 max-w-sm">
        <TextField
          label={ru.common.search}
          type="search"
          value={search}
          placeholder={ru.admin.searchPlaceholder}
          onChange={(event) => handleSearchChange(event.target.value)}
        />
      </div>

      {roleError ? (
        <p className="mt-3 rounded-xl border border-danger/30 bg-danger/10 px-4 py-2.5 text-sm text-danger">
          {roleError}
        </p>
      ) : null}

      <div className="mt-6">
        {usersQuery.isLoading ? (
          <LoadingState label={ru.common.loading} />
        ) : usersQuery.isError ? (
          <ErrorState message={ru.misc.pageError} onRetry={() => void usersQuery.refetch()} />
        ) : users.length === 0 ? (
          <EmptyState title={ru.admin.empty} />
        ) : (
          <div className="overflow-x-auto rounded-2xl border border-line">
            <table className="w-full text-left text-sm">
              <thead className="bg-canvas text-xs uppercase tracking-wide text-ink-600">
                <tr>
                  <th className="px-4 py-3 font-medium">{ru.admin.user}</th>
                  <th className="px-4 py-3 font-medium">{ru.admin.role}</th>
                  <th className="px-4 py-3 font-medium">{ru.admin.registeredAt}</th>
                </tr>
              </thead>
              <tbody>
                {users.map((entry) => {
                  const isSelf = entry.id === currentUser?.id
                  return (
                    <tr key={entry.id} className="border-t border-line">
                      <td className="px-4 py-3">
                        <div className="flex items-center gap-2.5">
                          <Avatar name={entry.displayName} size="sm" />
                          <div className="min-w-0">
                            <p className="truncate font-medium text-ink-900">{entry.displayName}</p>
                            <p className="truncate text-xs text-ink-600">{entry.email}</p>
                          </div>
                        </div>
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex items-center gap-2">
                          <select
                            aria-label={`${ru.admin.role}: ${entry.displayName}`}
                            value={entry.role}
                            disabled={isSelf || changeRole.isPending}
                            onChange={(event) =>
                              void handleRoleChange(entry, event.target.value as UserRole)
                            }
                            className="rounded-xl border border-line bg-surface px-3 py-2 text-sm text-ink-900 outline-none transition focus:border-primary-600 focus:ring-2 focus:ring-primary-50 disabled:cursor-not-allowed disabled:opacity-60"
                          >
                            {ROLE_OPTIONS.map((role) => (
                              <option key={role} value={role}>
                                {roleLabel(role)}
                              </option>
                            ))}
                          </select>
                          {isSelf ? (
                            <span className="text-xs text-ink-600">{ru.admin.ownRoleDisabled}</span>
                          ) : null}
                        </div>
                      </td>
                      <td className="whitespace-nowrap px-4 py-3 text-ink-600">
                        {formatDate(entry.createdAtUtc)}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {users.length > 0 ? (
        <div className="mt-5">
          <Pagination
            page={page}
            pageSize={ADMIN_USERS_PAGE_SIZE}
            totalCount={totalCount}
            onChange={setPage}
          />
        </div>
      ) : null}
    </div>
  )
}