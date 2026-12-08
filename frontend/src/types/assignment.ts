import type { SubmissionStatus } from '@/types/api'
import type { UserSummaryDto } from '@/types/auth'
import type { FileDto } from '@/types/file'

export interface AssignmentDto {
  id: string
  channelId: string
  author: UserSummaryDto
  title: string
  description: string
  deadlineUtc: string | null
  files: FileDto[]
  myStatus: SubmissionStatus
  submissionCount: number
  createdAtUtc: string
  updatedAtUtc: string
}

export interface CreateAssignmentRequest {
  title: string
  description: string
  deadlineUtc: string | null
  fileIds: string[]
}

export interface UpdateAssignmentRequest {
  title: string
  description: string
  deadlineUtc: string | null
  fileIds: string[]
}