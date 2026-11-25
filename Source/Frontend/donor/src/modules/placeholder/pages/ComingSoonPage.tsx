import { Hammer } from '@app/components/icons/fontAwesome'
import { useLocation } from 'react-router-dom'
import { NotFoundPage, PageHeader, Stack } from '@app/components/layout'
import { EmptyState, Icon, PrimaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'

/** Stands in for a menu entry of the Donor portal whose screen is not migrated yet (the title is the entry's menu title); a path outside the menu is "Not Found". */
export default function ComingSoonPage() {
  //#region Hooks
  const { pathname } = useLocation()
  const title = useSession((state) => state.menu.find((entry) => entry.routePath === pathname || `/${entry.routePath ?? ''}` === pathname)?.title)
  //#endregion

  //#region Render
  if (!title) return <NotFoundPage />
  return (
    <Stack gap={6}>
      <PageHeader title={title} />
      <PrimaryCard>
        <EmptyState icon={<Icon as={Hammer} size="lg" />} title="Coming Soon" description="This screen is being migrated from the legacy Donor portal." />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
