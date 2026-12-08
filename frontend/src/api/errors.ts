import axios from 'axios'
import type { ApiErrorBody } from '@/types/api'

export class ApiError extends Error {
  status: number
  code: string
  errors?: Record<string, string[]>

  constructor(status: number, code: string, message: string, errors?: Record<string, string[]>) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.errors = errors
  }
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error

  if (axios.isAxiosError(error)) {
    if (!error.response) {
      return new ApiError(0, 'NetworkError', 'Сервер недоступен.')
    }
    const status = error.response.status
    const body = error.response.data as Partial<ApiErrorBody> | undefined
    if (body && typeof body.code === 'string' && typeof body.message === 'string') {
      return new ApiError(status, body.code, body.message, body.errors)
    }
    return new ApiError(status, `Http${status}`, error.message)
  }

  if (error instanceof Error) {
    return new ApiError(0, 'UnknownError', error.message)
  }

  return new ApiError(0, 'UnknownError', 'Неизвестная ошибка.')
}