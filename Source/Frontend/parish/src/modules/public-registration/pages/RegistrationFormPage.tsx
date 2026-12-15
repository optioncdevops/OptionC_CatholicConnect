import { useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { Row, Show, Stack } from '@app/components/layout'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Alert, Button, Icon } from '@app/components/ui'
import { RegistrationFrame } from '../components/RegistrationFrame'
import type { RegistrationKind } from '../types/PublicRegistration.types'
import { REGISTRATION_PATHS, REGISTRATION_TITLES, registrationKindOf, registrationUrl } from '../utils/publicRegistrationUtils'
import { FamilyRegistrationForm } from './partials/FamilyRegistrationForm'
import { MemberRegistrationForm } from './partials/MemberRegistrationForm'

/** The welcome text of each form page's hero. */
const INTROS: Record<RegistrationKind, string> = {
  family: 'Register your household in one go: the family details, your home address and every member of the family.',
  member: 'Register yourself on your own: your personal details, your address and a few profile questions.',
}

/**
 * The form page of one online registration, opened from the choice on `/register`, on the module's website frame (`RegistrationFrame`): `/register-family?key=`
 * shows the Family Registration form and `/register-member?key=` the Member Registration form (the registration is read from the path), full width with the
 * fields in columns and Send Registration in the page's action bar. Back returns to the choice with the same key. A sent registration waits for the parish
 * staff on New Registrations; nothing of it can be read back here.
 */
export default function RegistrationFormPage() {
  //#region Hooks
  const { pathname } = useLocation()
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [sentMessage, setSentMessage] = useState<string>()
  const [round, setRound] = useState(0)
  //#endregion

  //#region Functions
  const kind = registrationKindOf(pathname)
  const pageTitle = REGISTRATION_TITLES[kind]
  const again = () => { setSentMessage(undefined); setRound((current) => current + 1) }
  //#endregion

  //#region Render
  return (
    <RegistrationFrame title={pageTitle} heading={pageTitle} intro={INTROS[kind]}>
      {(registrationKey, form, options) => (
        <Stack gap={5}>
          <Row>
            <Button id="btnBackToRegistration" variant="outline" size="sm" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(registrationUrl(REGISTRATION_PATHS.choice, registrationKey)) }}>Back</Button>
          </Row>
          <Show when={sentMessage !== undefined}>
            <Stack gap={4}>
              <Alert tone="success" title={pageTitle}>{sentMessage}</Alert>
              <Row>
                <Button id="btnRegisterAnother" variant="outline" onClick={again}>Register Another</Button>
              </Row>
            </Stack>
          </Show>
          <Show when={sentMessage === undefined}>
            {kind === 'family'
              ? <FamilyRegistrationForm key={`family-${String(round)}`} registrationKey={registrationKey} form={form} options={options} pageTitle={pageTitle} onSent={setSentMessage} />
              : <MemberRegistrationForm key={`member-${String(round)}`} registrationKey={registrationKey} form={form} options={options} pageTitle={pageTitle} onSent={setSentMessage} />}
          </Show>
        </Stack>
      )}
    </RegistrationFrame>
  )
  //#endregion
}
