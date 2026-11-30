import { useNavigate } from 'react-router-dom'
import { ArrowRight, LogOut } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { AuthShell, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Skeleton, TertiaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useChooseSeminary, useSeminaryChoices } from '../hooks/useSignIn'

const PAGE_TITLE = 'Choose Seminary'

/** A person linked to two or more seminaries picks the one to work in; the portal then opens with that seminary's menu and data. */
export default function ChooseSeminaryPage() {
  //#region Hooks
  const navigate = useNavigate()
  const user = useSession((state) => state.user)
  const logout = useSession((state) => state.logout)
  const { data: seminaries = [], isLoading, error } = useSeminaryChoices()
  const choose = useChooseSeminary()
  //#endregion

  //#region Handlers
  const handleChoose = (seminaryId: number) => {
    choose.mutate(seminaryId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); void navigate('/', { replace: true }) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  const handleSignOut = () => {
    logout()
    void navigate('/login', { replace: true })
  }
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle={`${user?.name ?? ''}, you serve in more than one seminary. Choose where to work now.`}>
      <Stack gap={3}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={isLoading}>
          <Skeleton height="md" />
          <Skeleton height="md" />
        </Show>
        {seminaries.map((seminary) => (
          <TertiaryCard key={seminary.id} id={`cardSeminary${String(seminary.id)}`}>
            <Row justify="between" gap={3}>
              <Stack gap={1}>
                <Text weight="semibold">{seminary.name}</Text>
                <Text size="xs" tone="muted">{seminary.city}, {seminary.state} · Owned By {seminary.owner}</Text>
                <Badge tone="primary">{seminary.type}</Badge>
              </Stack>
              <Button id={`btnEnterSeminary${String(seminary.id)}`} size="sm" endIcon={<Icon as={ArrowRight} />} loading={choose.isPending && choose.variables === seminary.id} onClick={() => { handleChoose(seminary.id) }}>Enter</Button>
            </Row>
          </TertiaryCard>
        ))}
        <Button id="btnSignOut" variant="ghost" startIcon={<Icon as={LogOut} />} onClick={handleSignOut}>Sign Out</Button>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
