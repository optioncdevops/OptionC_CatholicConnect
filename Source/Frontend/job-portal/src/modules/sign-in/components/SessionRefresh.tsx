import { useEffect } from 'react'
import { Outlet } from 'react-router-dom'
import { useSession } from '@app/stores/sessionStore'
import { useSessionAccount } from '../hooks/useSignIn'
import { menuForRole, toSessionUser } from '../utils/signInUtils'

/**
 * Reads the account of the stored token again when the signed-in part of the app opens (`Authentication/GetSession`) and keeps the session user in step
 * with the database (name, role, place) and the sidebar in step with the portal role (`menuForRole`). A 401 (the account is no longer active) signs the person out through `httpClient`, which sends them back to CFR
 * or to the sign-in page. The pages show at once: they do not wait for the answer. The router puts it around the signed-in layout.
 */
export function SessionRefresh() {
  //#region Hooks
  const { data } = useSessionAccount()
  //#endregion

  //#region Effects
  useEffect(() => {
    if (!data) return
    const { token, login } = useSession.getState()
    if (token) login(token, toSessionUser(data), [], menuForRole(data.portalRole))
  }, [data])
  //#endregion

  //#region Render
  return <Outlet />
  //#endregion
}
