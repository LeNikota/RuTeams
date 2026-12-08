import { request } from '@/api/http'
import type { AuthResponse, LoginRequest, RegisterRequest, UserDto } from '@/types/auth'

export const authApi = {
  register: (body: RegisterRequest) =>
    request<AuthResponse>({ url: '/api/auth/register', method: 'POST', data: body }),
  login: (body: LoginRequest) =>
    request<AuthResponse>({ url: '/api/auth/login', method: 'POST', data: body }),
  me: () => request<UserDto>({ url: '/api/auth/me', method: 'GET' }),
}