import { useEffect } from 'react'
import { useLocation } from 'react-router-dom'
import { Stack } from '@app/components/layout'
import { EmptyState, PageSpinner } from '@app/components/ui'
import { env } from '@app/config/env'
import { toPortalAddress } from '../utils/portalLinkUtils'

/**
 * The public links of an event (`/registration?eventId=12`, `/sharing?eventId=12`) on the address of this app, open to anyone: the pages themselves are
 * in the participant portal, so the visitor is forwarded there with the same path and query string. The portal address is `VITE_PUBLIC_PORTAL_URL`;
 * without it the page says the public page is not set up, and nothing is left.
 */
export default function PortalRedirectPage() {
  //#region Hooks
  const location = useLocation()
  //#endregion

  //#region Functions
  const address = toPortalAddress(env.publicPortalUrl, location.pathname, location.search)
  //#endregion

  //#region Effects
  useEffect(() => {
    if (address !== '') window.location.replace(address)
  }, [address])
  //#endregion

  //#region Render
  if (address === '') {
    return (
      <Stack gap={6}>
        <EmptyState title="Public Page Not Available" description="The public registration page is not set up for this environment. Ask the administrator to set the participant portal address." />
      </Stack>
    )
  }
  return <PageSpinner />
  //#endregion
}
