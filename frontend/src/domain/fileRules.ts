export const MAX_FILE_SIZE_BYTES = 10 * 1024 * 1024

export const MAX_ATTACHMENTS = 10

export const BLOCKED_EXTENSIONS = [
  '.exe',
  '.dll',
  '.so',
  '.sh',
  '.bat',
  '.cmd',
  '.ps1',
  '.js',
  '.msi',
  '.jar',
  '.vbs',
  '.scr',
  '.com',
  '.apk',
  '.dmg',
  '.iso',
] as const

export function fileExtension(fileName: string): string {
  const dotIndex = fileName.lastIndexOf('.')
  return dotIndex < 0 ? '' : fileName.slice(dotIndex).toLowerCase()
}

export function isExtensionBlocked(fileName: string): boolean {
  const extension = fileExtension(fileName)
  if (!extension) return false
  return (BLOCKED_EXTENSIONS as readonly string[]).includes(extension)
}

export function validateFile(file: File): string | null {
  if (file.size > MAX_FILE_SIZE_BYTES) return 'Файл превышает 10 МБ.'
  if (isExtensionBlocked(file.name)) return 'Этот тип файла запрещён.'
  return null
}

export function validateFileSelection(files: File[]): string | null {
  for (const file of files) {
    const error = validateFile(file)
    if (error) return error
  }
  return null
}