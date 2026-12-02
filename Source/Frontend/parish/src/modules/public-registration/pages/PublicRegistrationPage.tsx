import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { House, UserRound } from '@app/components/icons/fontAwesome'
import { Alert, Button, ButtonNavbar, Icon, PageSpinner, TextLink } from '@app/components/ui'
import { useRegistrationForm } from '../hooks/usePublicRegistration'
import { REGISTRATION_KINDS, parishAddress, personOptions } from '../utils/publicRegistrationUtils'
import { FamilyRegistrationForm } from './partials/FamilyRegistrationForm'
import { MemberRegistrationForm } from './partials/MemberRegistrationForm'

const PAGE_TITLE = 'Registration'

/** The two registrations of the page. */
type RegistrationKind = 'family' | 'member'

/**
 * The public online registration of a parish (`/register?key=`, legacy `registeration-form?parish=`; no sign-in): the parish card (name, address, pastor) and the
 * Family Registration or Member Registration form. The key is the parish's random registration key (P36); a parish whose switch is off shows that registration is
 * closed. A sent registration waits for the parish staff on New Registrations; nothing of it can be read back here.
 */
export default function PublicRegistrationPage() {
  //#region Hooks
  const [params] = useSearchParams()
  const key = params.get('key') ?? ''
  const form = useRegistrationForm(key)
  //#endregion

  //#region States
  const [kind, setKind] = useState<RegistrationKind>('family')
  const [sentMessage, setSentMessage] = useState<string>()
  const [round, setRound] = useState(0)
  //#endregion

  //#region Functions
  const options = useMemo(() => (form.data ? personOptions(form.data) : undefined), [form.data])
  const again = () => { setSentMessage(undefined); setRound((current) => current + 1) }
  //#endregion

  //#region Render
  if (key !== '' && form.isLoading) return <PageSpinner />

  return (
    <AuthShell title={PAGE_TITLE} subtitle={form.data?.parish.parishName ?? 'Online Registration'}>
      <Stack gap={5}>
        <Show when={key === '' || form.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{key === '' ? 'Open The Registration Link Your Parish Gave You.' : errorMessage(form.error)}</Alert>
        </Show>
        <Show when={form.data}>
          <Stack gap={1}>
            <Text id="txtParishAddress" tone="muted">{form.data ? parishAddress(form.data.parish) : ''}</Text>
            <Show when={form.data?.parish.pastorName}>
              <Text id="txtPastorName" tone="muted">{`Parish Priest: ${form.data?.parish.pastorName ?? ''}`}</Text>
            </Show>
          </Stack>
          <Show when={form.data && !form.data.parish.isOpen}>
            <Alert tone="warning" title="Registration Closed">This Parish Is Not Taking Online Registrations At The Moment.</Alert>
          </Show>
          <Show when={sentMessage !== undefined}>
            <Stack gap={4}>
              <Alert tone="success" title={PAGE_TITLE}>{sentMessage}</Alert>
              <Button id="btnRegisterAnother" variant="outline" onClick={again}>Register Another</Button>
            </Stack>
          </Show>
          <Show when={form.data?.parish.isOpen && sentMessage === undefined && options}>
            <ButtonNavbar<RegistrationKind>
              id="navRegistrationKind"
              ariaLabel="Choose Registration"
              items={REGISTRATION_KINDS.map((item) => ({ key: item.value as RegistrationKind, id: item.value === 'family' ? 'tabFamilyRegistration' : 'tabMemberRegistration', label: item.label, icon: <Icon as={item.value === 'family' ? House : UserRound} /> }))}
              value={kind}
              onChange={setKind}
            />
            {form.data && options && (kind === 'family'
              ? <FamilyRegistrationForm key={`family-${String(round)}`} registrationKey={key} form={form.data} options={options} pageTitle={PAGE_TITLE} onSent={setSentMessage} />
              : <MemberRegistrationForm key={`member-${String(round)}`} registrationKey={key} form={form.data} options={options} pageTitle={PAGE_TITLE} onSent={setSentMessage} />)}
          </Show>
        </Show>
        <TextLink id="lnkSignIn" to="/login">Already Registered? Sign In</TextLink>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
