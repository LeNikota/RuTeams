import type { SubmissionStatus } from '@/types/api'
import type { UserSummaryDto } from '@/types/auth'
import type { FileDto } from '@/types/file'

export interface SubmissionDto {
  assignmentId: string
  student: UserSummaryDto
  status: SubmissionStatus
  statusBeforeReview: SubmissionStatus | null
  comment: string
  files: FileDto[]
  submittedAtUtc: string
  grade: number | null
  reviewComment: string | null
  reviewedAtUtc: string | null
  isLate: boolean
}

export interface SubmitAssignmentRequest {
  comment: string
  fileIds: string[]
}

export interface GradeSubmissionRequest {
  grade: number
  comment: string | null
}

export interface ReturnForRevisionRequest {
  comment: string
}