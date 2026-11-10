import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Card } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useProfileSession } from '../hooks/useProfile'
import { sessionFullName } from '../utils/profileUtils'
import { ChangePasswordCard } from './partials/ChangePasswordCard'

const PAGE_TITLE = 'Profile'

/**
 * The profile of the signed-in user: name, email and role (read-only, from the session the API sends; the stored session shows while it
 * loads), and the change password form. The session does not carry the phones and address; a user edits them in User Details.
 */
export default function ProfilePage() {
  //#region Hooks
  const stored = useSession((state) => state.user)
  const session = useProfileSession()
  //#endregion

  //#region Functions
  const user = session.data?.user
  const name = user ? sessionFullName(user) : (stored?.name ?? '')
  const email = user?.email ?? stored?.email ?? ''
  const role = user?.roleName ?? stored?.role ?? ''
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={session.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(session.error)}</Alert>
      </Show>
      <Card title="Account Information">
        <Row gap={4} wrap>
          <Avatar name={name || 'User'} size="lg" />
          <Stack gap={1}>
            <Text id="txtProfileName" size="md" weight="semibold">{name}</Text>
            <Text id="txtProfileEmail" tone="muted">{email}</Text>
            <Text id="txtProfileRole" tone="muted">{role}</Text>
          </Stack>
        </Row>
      </Card>
      <ChangePasswordCard pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
