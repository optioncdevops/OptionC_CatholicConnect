import { Hammer } from '@app/components/icons/fontAwesome'
import { useLocation } from 'react-router-dom'
import { PageHeader, Stack } from '@app/components/layout'
import { EmptyState, Icon, PrimaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useSession } from '@app/stores/sessionStore'

/** Stands in for a menu entry of the Institution portal whose screen is not built yet (IN3, IN5); the title is the entry's menu title. */
export default function ComingSoonPage() {
  //#region Hooks
  const { pathname } = useLocation()
  const title = useSession((state) => state.menu.find((entry) => entry.routePath === pathname)?.title) ?? appConfig.moduleTitle
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={title} />
      <PrimaryCard>
        <EmptyState icon={<Icon as={Hammer} size="lg" />} title="Coming Soon" description="This screen of the Institution portal is being built." />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
