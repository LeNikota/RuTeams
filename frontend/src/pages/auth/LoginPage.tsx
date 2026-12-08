import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '@/auth/AuthContext'
import { resolveRedirectPath } from '@/auth/guards'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'
import { validateEmail, validateRequired } from '@/domain/validation'

interface LoginFormErrors {
  email?: string
  password?: string
}

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const redirectTo = resolveRedirectPath(location.state)

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [errors, setErrors] = useState<LoginFormErrors>({})
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    const nextErrors: LoginFormErrors = {
      email: validateEmail(email) ?? undefined,
      password: validateRequired(password, ru.auth.password) ?? undefined,
    }
    setErrors(nextErrors)
    if (nextErrors.email || nextErrors.password) return

    setIsPending(true)
    try {
      await login(email.trim(), password)
      navigate(redirectTo, { replace: true })
    } catch (error) {
      const fields = fieldErrors(error)
      setErrors({ email: fields.email, password: fields.password })
      setBanner(errorMessage(error))
    } finally {
      setIsPending(false)
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-navy-950 px-4 py-10">
      <div className="w-full max-w-md rounded-[28px] bg-surface p-8 shadow-xl">
        <Link to="/login" className="text-2xl font-semibold text-ink-900">
          <span>Ru</span>
          <span className="text-primary-600">Teams</span>
        </Link>
        <h1 className="mt-6 text-2xl font-semibold text-ink-900">{ru.auth.loginTitle}</h1>

        {banner ? (
          <div role="alert" className="mt-4 rounded-xl border border-danger/30 bg-danger/5 px-4 py-3 text-sm text-danger">
            {banner}
          </div>
        ) : null}

        <form className="mt-6 space-y-4" onSubmit={handleSubmit} noValidate>
          <TextField
            label={ru.auth.email}
            type="email"
            autoComplete="email"
            value={email}
            error={errors.email}
            onChange={(event) => setEmail(event.target.value)}
          />
          <TextField
            label={ru.auth.password}
            type="password"
            autoComplete="current-password"
            value={password}
            error={errors.password}
            onChange={(event) => setPassword(event.target.value)}
          />
          <Button type="submit" fullWidth isLoading={isPending}>
            {ru.auth.login}
          </Button>
        </form>

        <p className="mt-6 text-center text-sm text-ink-600">
          <Link to="/register" className="font-medium text-primary-600 hover:text-primary-700">
            {ru.auth.toRegister}
          </Link>
        </p>
      </div>
    </div>
  )
}