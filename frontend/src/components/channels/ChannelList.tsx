import { useEffect, useRef, useState } from 'react'
import { Hash, MoreHorizontal, Pencil, Trash2 } from 'lucide-react'
import { IconButton } from '@/components/ui/IconButton'
import { ru } from '@/domain/labels'
import type { ChannelDto } from '@/types/channel'

export interface ChannelListProps {
  channels: ChannelDto[]
  activeChannelId?: string
  canManage: boolean
  onCreate: () => void
  onEdit: (channel: ChannelDto) => void
  onDelete: (channel: ChannelDto) => void
  onOpen: (channel: ChannelDto) => void
}

export function ChannelList({
  channels,
  activeChannelId,
  canManage,
  onCreate,
  onEdit,
  onDelete,
  onOpen,
}: ChannelListProps) {
  const [openMenuId, setOpenMenuId] = useState<string | null>(null)
  const menuRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!openMenuId) return

    function handlePointerDown(event: MouseEvent) {
      if (menuRef.current && !menuRef.current.contains(event.target as Node)) {
        setOpenMenuId(null)
      }
    }

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') setOpenMenuId(null)
    }

    document.addEventListener('mousedown', handlePointerDown)
    document.addEventListener('keydown', handleKeyDown)
    return () => {
      document.removeEventListener('mousedown', handlePointerDown)
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [openMenuId])

  return (
    <div className="space-y-2">
      <div className="flex items-center justify-between gap-2 px-1">
        <h2 className="text-xs font-semibold uppercase tracking-wide text-ink-600">
          {ru.channels.title}
        </h2>
        {canManage ? (
          <button
            type="button"
            onClick={onCreate}
            className="inline-flex items-center gap-1 rounded-lg px-2 py-1 text-xs font-medium text-primary-700 transition hover:bg-primary-50"
          >
            {ru.channels.create}
          </button>
        ) : null}
      </div>

      {channels.length === 0 ? (
        <p className="px-1 text-sm text-ink-600">{ru.channels.empty}</p>
      ) : (
        <ul className="space-y-1">
          {channels.map((channel) => {
            const isActive = channel.id === activeChannelId
            return (
              <li key={channel.id} className="relative flex items-center gap-1">
                <button
                  type="button"
                  onClick={() => onOpen(channel)}
                  aria-current={isActive ? 'page' : undefined}
                  className={`flex min-w-0 flex-1 items-center gap-2 rounded-xl px-3 py-2 text-left text-sm transition ${
                    isActive
                      ? 'bg-primary-50 font-medium text-primary-700'
                      : 'text-ink-900 hover:bg-canvas'
                  }`}
                >
                  <Hash
                    className={`h-4 w-4 shrink-0 ${isActive ? 'text-primary-600' : 'text-ink-600'}`}
                    aria-hidden="true"
                  />
                  <span className="truncate">{channel.name}</span>
                </button>

                {canManage ? (
                  <div
                    ref={openMenuId === channel.id ? menuRef : undefined}
                    className="relative"
                  >
                    <IconButton
                      label={ru.channels.manage}
                      size="sm"
                      onClick={() => setOpenMenuId(openMenuId === channel.id ? null : channel.id)}
                    >
                      <MoreHorizontal className="h-4 w-4" aria-hidden="true" />
                    </IconButton>
                    {openMenuId === channel.id ? (
                      <div className="absolute right-0 top-full z-20 mt-1 w-44 overflow-hidden rounded-xl border border-line bg-surface py-1 shadow-lg">
                        <button
                          type="button"
                          onClick={() => {
                            setOpenMenuId(null)
                            onEdit(channel)
                          }}
                          className="flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-ink-900 transition hover:bg-canvas"
                        >
                          <Pencil className="h-4 w-4 text-ink-600" aria-hidden="true" />
                          {ru.channels.rename}
                        </button>
                        <button
                          type="button"
                          onClick={() => {
                            setOpenMenuId(null)
                            onDelete(channel)
                          }}
                          className="flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-danger transition hover:bg-danger/10"
                        >
                          <Trash2 className="h-4 w-4" aria-hidden="true" />
                          {ru.channels.delete}
                        </button>
                      </div>
                    ) : null}
                  </div>
                ) : null}
              </li>
            )
          })}
        </ul>
      )}
    </div>
  )
}
