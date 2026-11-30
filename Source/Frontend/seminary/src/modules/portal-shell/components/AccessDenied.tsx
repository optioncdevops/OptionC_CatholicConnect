import { useNavigate } from 'react-router-dom'
import { House, Lock } from '@app/components/icons/fontAwesome'
import { PageHeader, Stack } from '@app/components/layout'
import { Button, EmptyState, Icon, PrimaryCard } from '@app/components/ui'

/** Shown instead of a page the signed-in person's menu does not open (a hidden menu typed into the address bar). */
export function AccessDenied() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title="Access Denied" />
      <PrimaryCard>
        <EmptyState
          icon={<Icon as={Lock} size="lg" />}
          title="Access Denied"
          description="Your role does not open this page. Ask the seminary's Admin if you need it."
          action={<Button id="btnGoHome" startIcon={<Icon as={House} />} onClick={() => { void navigate('/') }}>Go To Home</Button>}
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
