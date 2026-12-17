import { Hammer } from '@app/components/icons/fontAwesome'
import { useLocation } from 'react-router-dom'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { EmptyState, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useSession } from '@app/stores/sessionStore'

/** The placeholder pages whose module is deferred (not being migrated): their own title and text instead of "Coming Soon". */
const DEFERRED_PAGES: Readonly<Record<string, { title: string; description: string }>> = Object.freeze({
  '/scholarships': { title: 'Scholarships', description: 'The Scholarships module is deferred and is not available in the Diocese portal yet.' },
})

/**
 * Stands in for a menu entry of the Diocese portal that has no screen: a deferred module (Scholarships) shows its own title and says it is deferred; any other
 * entry, not migrated yet, shows "Coming Soon" under its menu title.
 */
export default function ComingSoonPage() {
  //#region Hooks
  const { pathname } = useLocation()
  const menuTitle = useSession((state) => state.menu.find((entry) => entry.routePath === pathname)?.title) ?? appConfig.moduleTitle
  //#endregion

  //#region Render
  const deferred = DEFERRED_PAGES[pathname] as { title: string; description: string } | undefined
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={deferred?.title ?? menuTitle} />
      <PagePanel>
        <EmptyState
          icon={<Icon as={Hammer} size="lg" />}
          title={deferred ? 'Module Deferred' : 'Coming Soon'}
          description={deferred?.description ?? 'This screen is being migrated from the legacy Diocese portal.'}
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
