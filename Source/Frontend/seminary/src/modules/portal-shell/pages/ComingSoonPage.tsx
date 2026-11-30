import { useLocation } from 'react-router-dom'
import { Hammer } from '@app/components/icons/fontAwesome'
import { PageHeader, Stack } from '@app/components/layout'
import { EmptyState, Icon, PrimaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { PENDING_PAGES } from '../utils/portalShellUtils'

/** Stands in for a menu that a later phase of the prototype builds: the menu title, "Coming In Phase N" and what the page will hold. */
export default function ComingSoonPage() {
  //#region Hooks
  const { pathname } = useLocation()
  const menuTitle = useSession((state) => state.menu.find((entry) => entry.routePath === pathname)?.title)
  //#endregion

  //#region Functions
  const pending = PENDING_PAGES.find((page) => `/${page.path}` === pathname)
  const title = menuTitle ?? (pathname === '/notifications' ? 'Notifications' : 'Seminary Portal')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={title} breadcrumbs={[{ label: 'Home', to: '/' }, { label: title }]} />
      <PrimaryCard>
        <EmptyState icon={<Icon as={Hammer} size="lg" />} title={`Coming In Phase ${String(pending?.phase ?? '')}`} description={pending?.summary} />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
