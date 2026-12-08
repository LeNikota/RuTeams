import type { UserRole } from '@/types/api'

export interface UserSummaryDto {
  id: string
  displayName: string
  email: string
}

export interface UserDto {
  id: string
  email: string
  displayName: string
  role: UserRole
  createdAtUtc: string
}

export interface AuthResponse {
  token: string
  expiresAtUtc: string
  user: UserDto
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest {
  email: string
  displayName: string
  password: string
}

export interface ChangeRoleRequest {
  role: UserRole
}