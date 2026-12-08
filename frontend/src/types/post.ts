import type { UserSummaryDto } from '@/types/auth'
import type { FileDto } from '@/types/file'

export interface PostDto {
  id: string
  channelId: string
  author: UserSummaryDto
  title: string
  content: string
  files: FileDto[]
  commentsCount: number
  createdAtUtc: string
  updatedAtUtc: string
}

export interface CreatePostRequest {
  title: string
  content: string
  fileIds: string[]
}

export interface UpdatePostRequest {
  title: string
  content: string
  fileIds: string[]
}