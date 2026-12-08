const MESSAGES_BY_CODE: Record<string, string> = {
  InvalidCredentials: 'Неверный email или пароль.',
  EmailAlreadyRegistered: 'Пользователь с таким email уже существует.',
  AlreadyMember: 'Вы уже участник этой команды.',
  InviteCodeInvalid: 'Код приглашения недействителен.',
  ChannelNameTaken: 'Канал с таким названием уже существует.',
  CannotRemoveSelf: 'Нельзя удалить себя из команды.',
  CannotRemoveOwner: 'Сначала передайте владение командой.',
  OwnerAlreadyAssigned: 'У команды уже есть владелец.',
  CannotChangeOwnRole: 'Нельзя изменить собственную роль.',
  CannotDemoteLastAdmin: 'Нельзя понизить последнего администратора.',
  CannotGradeOwnSubmission: 'Нельзя оценить собственную работу.',
  InvalidStatusTransition: 'Работа уже находится на проверке.',
  FileTooLarge: 'Файл превышает 10 МБ.',
  FileTypeNotAllowed: 'Этот тип файла запрещён.',
  TooManyAttachments: 'Можно прикрепить не более 10 файлов.',
  FileAlreadyAttached: 'Файл уже прикреплён к другой записи.',
  FileNotOwned: 'Можно прикреплять только свои файлы.',
  NotTeamMember: 'Вы не участник этой команды.',
  NotTeamOwner: 'Действие доступно только владельцу команды.',
  Unauthorized: 'Сессия истекла. Войдите снова.',
  Forbidden: 'Недостаточно прав.',
  Validation: 'Проверьте заполнение полей.',
  InternalError: 'Что-то пошло не так. Попробуйте ещё раз.',
  NetworkError: 'Сервер недоступен. Проверьте подключение.',
}

const MESSAGES_BY_STATUS: Record<number, string> = {
  0: 'Сервер недоступен. Проверьте подключение.',
  400: 'Проверьте заполнение полей.',
  401: 'Сессия истекла. Войдите снова.',
  403: 'Недостаточно прав.',
  404: 'Запись не найдена.',
  409: 'Действие конфликтует с текущим состоянием.',
  500: 'Что-то пошло не так. Попробуйте ещё раз.',
}

const FALLBACK_MESSAGE = 'Что-то пошло не так. Попробуйте ещё раз.'

interface ErrorShape {
  name?: unknown
  status?: unknown
  code?: unknown
  errors?: unknown
  response?: unknown
}

function asErrorShape(error: unknown): ErrorShape | null {
  return typeof error === 'object' && error !== null ? (error as ErrorShape) : null
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function isApiError(shape: ErrorShape | null): boolean {
  return shape !== null && shape.name === 'ApiError'
}

function statusOf(shape: ErrorShape | null): number | null {
  if (!shape) return null
  if (typeof shape.status === 'number') return shape.status
  if (isRecord(shape.response) && typeof shape.response.status === 'number') return shape.response.status
  if (shape.name === 'AxiosError' && shape.response === undefined) return 0
  return null
}

function codeOf(shape: ErrorShape | null): string | null {
  if (!shape) return null
  if (isApiError(shape) && typeof shape.code === 'string') return shape.code
  if (isRecord(shape.response) && isRecord(shape.response.data) && typeof shape.response.data.code === 'string') {
    return shape.response.data.code
  }
  return null
}

export function errorMessage(error: unknown): string {
  const shape = asErrorShape(error)
  const code = codeOf(shape)
  if (code && code in MESSAGES_BY_CODE) return MESSAGES_BY_CODE[code]
  const status = statusOf(shape)
  if (status !== null && status in MESSAGES_BY_STATUS) return MESSAGES_BY_STATUS[status]
  return FALLBACK_MESSAGE
}

export function fieldErrors(error: unknown): Record<string, string> {
  const shape = asErrorShape(error)
  const result: Record<string, string> = {}
  let source: unknown = shape?.errors
  if (!isRecord(source) && isRecord(shape?.response) && isRecord(shape.response.data)) {
    source = shape.response.data.errors
  }
  if (!isRecord(source)) return result
  for (const [field, messages] of Object.entries(source)) {
    if (!Array.isArray(messages)) continue
    const first = messages.find(
      (message): message is string => typeof message === 'string' && message.trim().length > 0,
    )
    if (first) result[field] = first
  }
  return result
}