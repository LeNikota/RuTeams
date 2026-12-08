const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export const DISPLAY_NAME_MIN = 1
export const DISPLAY_NAME_MAX = 50
export const PASSWORD_MIN = 8
export const PASSWORD_MAX = 128
export const PASSWORD_LETTER_PATTERN = /[A-Za-zА-Яа-я]/
export const PASSWORD_DIGIT_PATTERN = /\d/
export const INVITE_CODE_LENGTH = 8
export const POST_TITLE_MAX = 200
export const POST_CONTENT_MAX = 10000
export const COMMENT_MAX = 2000
export const TEAM_NAME_MAX = 100
export const CHANNEL_NAME_MAX = 100
export const ASSIGNMENT_TITLE_MAX = 200
export const ASSIGNMENT_DESCRIPTION_MAX = 10000
export const GRADE_MIN = 1
export const GRADE_MAX = 5

export function validateEmail(value: string): string | null {
  const trimmed = value.trim()
  if (!trimmed) return 'Укажите email.'
  if (!EMAIL_PATTERN.test(trimmed)) return 'Некорректный email.'
  return null
}

export function validateDisplayName(value: string): string | null {
  const trimmed = value.trim()
  if (trimmed.length < DISPLAY_NAME_MIN) return 'Укажите имя.'
  if (trimmed.length > DISPLAY_NAME_MAX) return `Имя не длиннее ${DISPLAY_NAME_MAX} символов.`
  return null
}

export function validatePassword(value: string): string | null {
  if (value.length < PASSWORD_MIN) return `Пароль не короче ${PASSWORD_MIN} символов.`
  if (value.length > PASSWORD_MAX) return `Пароль не длиннее ${PASSWORD_MAX} символов.`
  if (!PASSWORD_LETTER_PATTERN.test(value)) return 'Пароль должен содержать хотя бы одну букву.'
  if (!PASSWORD_DIGIT_PATTERN.test(value)) return 'Пароль должен содержать хотя бы одну цифру.'
  return null
}

export function validatePasswordConfirmation(password: string, confirmation: string): string | null {
  if (!confirmation) return 'Повторите пароль.'
  if (password !== confirmation) return 'Пароли не совпадают.'
  return null
}

export function validateRequired(value: string, label: string): string | null {
  return value.trim() ? null : `Заполните поле «${label}».`
}

export function validateMaxLength(value: string, max: number, label: string): string | null {
  return value.length > max ? `«${label}» не длиннее ${max} символов.` : null
}

export function validateInviteCode(value: string): string | null {
  const trimmed = value.trim()
  if (trimmed.length !== INVITE_CODE_LENGTH) return `Код состоит из ${INVITE_CODE_LENGTH} символов.`
  if (!/^[A-Z0-9]+$/.test(trimmed)) return 'Код содержит только латинские буквы и цифры.'
  return null
}

export function validateGrade(value: number | string): string | null {
  const numeric = typeof value === 'number' ? value : Number(value)
  if (!Number.isInteger(numeric) || numeric < GRADE_MIN || numeric > GRADE_MAX) {
    return `Оценка от ${GRADE_MIN} до ${GRADE_MAX}.`
  }
  return null
}