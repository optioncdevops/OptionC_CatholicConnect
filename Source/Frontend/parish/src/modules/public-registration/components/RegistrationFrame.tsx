import { useMemo, type ReactNode } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PublicSiteShell, Show, Stack, type PublicSiteFact } from '@app/components/layout'
import { Church, LogIn, MapPin, UserRound } from '@app/components/icons/fontAwesome'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useRegistrationForm } from '../hooks/usePublicRegistration'
import type { RegistrationForm } from '../types/PublicRegistration.types'
import { parishAddress, personOptions } from '../utils/publicRegistrationUtils'

export interface RegistrationFrameProps {
  /** The page title (browser tab, alert title). */
  title: string
  /** The headline of the hero; left out, the parish name is the headline (and is not repeated as a chip). */
  heading?: string
  /** The welcome text under the headline. */
  intro: string
  /** The page's own sections, drawn only while the parish takes registrations: gets the key of the link, the parish's lists and the person options. */
  children: (registrationKey: string, form: RegistrationForm, options: ReturnType<typeof personOptions>) => ReactNode
}

/**
 * The website frame of every online registration page (`/register`, `/register-family`, `/register-member`, all with `?key=`) on the shared `PublicSiteShell`:
 * reads the key, loads the parish card and lists, and shows the top bar with Sign In, the hero (the headline, the parish name, address and priest as chips),
 * a missing or unknown key, a closed registration, and the page's sections while the parish is open.
 */
export function RegistrationFrame({ title, heading, intro, children }: RegistrationFrameProps) {
  //#region Hooks
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const key = params.get('key') ?? ''
  const form = useRegistrationForm(key)
  //#endregion

  //#region Functions
  const options = useMemo(() => (form.data ? personOptions(form.data) : undefined), [form.data])
  const parish = form.data?.parish
  const facts: PublicSiteFact[] = parish
    ? [
      ...(heading ? [{ id: 'txtParishName', icon: Church, text: parish.parishName }] : []),
      { id: 'txtParishAddress', icon: MapPin, text: parishAddress(parish) },
      ...(parish.pastorName ? [{ id: 'txtPastorName', icon: UserRound, text: `Parish Priest: ${parish.pastorName}` }] : []),
    ]
    : []
  //#endregion

  //#region Render
  if (key !== '' && form.isLoading) return <PageSpinner />

  return (
    <PublicSiteShell
      title={title}
      eyebrow="Online Registration"
      heading={heading ?? parish?.parishName ?? 'Parish Registration'}
      intro={intro}
      facts={facts}
      headerActions={<Button id="btnSignIn" variant="outline" size="sm" startIcon={<Icon as={LogIn} />} onClick={() => { void navigate('/login') }}>Sign In</Button>}
    >
      <Show when={key === '' || form.error || (parish && !parish.isOpen)}>
        <Stack gap={4}>
          <Show when={key === '' || form.error}>
            <Alert tone="danger" title={title}>{key === '' ? 'Open The Registration Link Your Parish Gave You.' : errorMessage(form.error)}</Alert>
          </Show>
          <Show when={parish && !parish.isOpen}>
            <Alert tone="warning" title="Registration Closed">This Parish Is Not Taking Online Registrations At The Moment.</Alert>
          </Show>
        </Stack>
      </Show>
      {parish?.isOpen && form.data && options ? children(key, form.data, options) : null}
    </PublicSiteShell>
  )
  //#endregion
}
