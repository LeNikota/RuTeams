import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '@/auth/AuthContext'
import { resolveRedirectPath } from '@/auth/guards'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'
import {
  validateDisplayName,
  validateEmail,
  validatePassword,
  validatePasswordConfirmation,
} from '@/domain/validation'

interface RegisterFormErrors {
  email?: string
  displayName?: string
  password?: string
  passwordConfirmation?: string
}

export function RegisterPage() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const redirectTo = resolveRedirectPath(location.state)

  const [email, setEmail] = useState('')
  const [displayName, setDisplayName] = useState('')
  const [password, setPassword] = useState('')
  const [passwordConfirmation, setPasswordConfirmation] = useState('')
  const [errors, setErrors] = useState<RegisterFormErrors>({})
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    const nextErrors: RegisterFormErrors = {
      email: validateEmail(email) ?? undefined,
      displayName: validateDisplayName(displayName) ?? undefined,
      password: validatePassword(password) ?? undefined,
      passwordConfirmation: validatePasswordConfirmation(password, passwordConfirmation) ?? undefined,
    }
    setErrors(nextErrors)
    if (Object.values(nextErrors).some(Boolean)) return

    setIsPending(true)
    try {
      await register(email.trim(), displayName.trim(), password)
      navigate(redirectTo, { replace: true })
    } catch (error) {
      const fields = fieldErrors(error)
      setErrors({
        email: fields.email,
        displayName: fields.displayName,
        password: fields.password,
      })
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
        <h1 className="mt-6 text-2xl font-semibold text-ink-900">{ru.auth.registerTitle}</h1>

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
            label={ru.auth.displayName}
            type="text"
            autoComplete="nickname"
            value={displayName}
            error={errors.displayName}
            onChange={(event) => setDisplayName(event.target.value)}
          />
          <TextField
            label={ru.auth.password}
            type="password"
            autoComplete="new-password"
            value={password}
            error={errors.password}
            onChange={(event) => setPassword(event.target.value)}
          />
          <TextField
            label={ru.auth.passwordConfirmation}
            type="password"
            autoComplete="new-password"
            value={passwordConfirmation}
            error={errors.passwordConfirmation}
            onChange={(event) => setPasswordConfirmation(event.target.value)}
          />
          <Button type="submit" fullWidth isLoading={isPending}>
            {ru.auth.register}
          </Button>
        </form>

        <p className="mt-6 text-center text-sm text-ink-600">
          <Link to="/login" className="font-medium text-primary-600 hover:text-primary-700">
            {ru.auth.toLogin}
          </Link>
        </p>
      </div>
    </div>
  )
}