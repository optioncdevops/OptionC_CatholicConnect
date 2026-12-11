import { useEffect, useRef } from 'react'
import { Navigate, useNavigate, useSearchParams } from 'react-router-dom'
import { Spinner } from '@app/components/ui'
import { useLaunchSignIn } from '../hooks/useLaunchSignIn'

/** Where a person lands after opening the app from CFR: the Dashboard. */
const LAUNCH_LANDING_PATH = '/'

export default function LaunchPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const launch = useLaunchSignIn()
  //#endregion

  //#region States
  const code = params.get('code') ?? ''
  const transfer = params.get('transfer') ?? ''
  /** The code and the hand-over token work once: a second call (React strict mode runs effects twice in development) would be refused. */
  const started = useRef(false)
  //#endregion

  //#region Effects
  const { mutate } = launch
  useEffect(() => {
    if ((!code && !transfer) || started.current) return
    started.current = true
    mutate(code ? { code } : { transfer }, {
      onSuccess: (result) => { if (!result.data.redirectUrl) void navigate(LAUNCH_LANDING_PATH, { replace: true }) },
      onError: () => { void navigate('/login', { replace: true }) },
    })
  }, [code, transfer, mutate, navigate])
  //#endregion

  //#region Render
  if (!code && !transfer) return <Navigate to="/login" replace />

  return <Spinner label="Opening Event" />
  //#endregion
}
