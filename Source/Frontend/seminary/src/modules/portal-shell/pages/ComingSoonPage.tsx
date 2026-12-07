import { useLocation } from 'react-router-dom'
import { Hammer } from '@app/components/icons/fontAwesome'
import { PageHeader, Stack } from '@app/components/layout'
import { EmptyState, Icon, PrimaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { PENDING_PAGES } from '../utils/portalShellUtils'

/** Stands in for a menu whose Seminary API is not built yet: the menu title, "Not Available Yet" and what the page will hold. No data is shown. */
export default function ComingSoonPage() {
  //#region Hooks
  const { pathname } = useLocation()
  const menuTitle = useSession((state) => state.menu.find((entry) => entry.routePath === pathname)?.title)
  //#endregion

  //#region Functions
  const pending = PENDING_PAGES.find((page) => `/${page.path}` === pathname)
  const title = menuTitle ?? 'Seminary Portal'
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={title} breadcrumbs={[{ label: 'Home', to: '/' }, { label: title }]} />
      <PrimaryCard>
        <EmptyState icon={<Icon as={Hammer} size="lg" />} title="Not Available Yet" description={pending?.summary} />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
