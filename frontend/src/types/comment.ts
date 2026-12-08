import type { UserSummaryDto } from '@/types/auth'
import type { FileDto } from '@/types/file'

export interface CommentDto {
  id: string
  author: UserSummaryDto
  content: string
  postId: string | null
  assignmentId: string | null
  files: FileDto[]
  createdAtUtc: string
  updatedAtUtc: string
}

export interface CreateCommentRequest {
  content: string
  fileIds: string[]
}

export interface UpdateCommentRequest {
  content: string
}