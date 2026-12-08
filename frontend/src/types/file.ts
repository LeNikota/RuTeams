export interface FileDto {
  id: string
  originalName: string
  contentType: string
  sizeBytes: number
  uploadedByUserId: string
  isAttached: boolean
  createdAtUtc: string
}