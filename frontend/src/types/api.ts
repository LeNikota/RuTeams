export type UserRole = 'User' | 'Admin'

export type TeamRole = 'Member' | 'Owner'

export type SubmissionStatus = 'NotStarted' | 'OnReview' | 'NeedsRevision' | 'Completed'

export interface ApiErrorBody {
  code: string
  message: string
  errors?: Record<string, string[]>
}