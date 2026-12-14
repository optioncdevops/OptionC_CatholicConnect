import { Hammer } from '@app/components/icons/fontAwesome'
import { useLocation } from 'react-router-dom'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { EmptyState, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useSession } from '@app/stores/sessionStore'

/** Stands in for a menu entry of the Diocese portal whose screen is not migrated yet; the title is the entry's menu title. */
export default function ComingSoonPage() {
  const { pathname } = useLocation()
  const title = useSession((state) => state.menu.find((entry) => entry.routePath === pathname)?.title) ?? appConfig.moduleTitle
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={title} />
      <PagePanel>
        <EmptyState icon={<Icon as={Hammer} size="lg" />} title="Coming Soon" description="This screen is being migrated from the legacy Diocese portal." />
      </PagePanel>
    </Stack>
  )
}
