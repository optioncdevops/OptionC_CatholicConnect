import { useState, type ReactNode } from 'react'
import { Archive, Inbox, Plus, School, Tags } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Button, ButtonNavbar, Icon, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { DataRequestTab } from '../types/DataRequest.types'
import { DATA_REQUEST_PATHS, DATA_REQUEST_TITLE, tabFromState } from '../utils/dataRequestUtils'
import { DATA_REQUEST_TABS } from '../validators/DataRequest.validator'
import { ArchiveTab } from './partials/ArchiveTab'
import { CategoriesTab } from './partials/CategoriesTab'
import { CategoryFormModal } from './partials/CategoryFormModal'
import { RequestsTab } from './partials/RequestsTab'
import { SchoolStatusTab } from './partials/SchoolStatusTab'

/** The icon of each tab, by key (chosen here, in code). */
const TAB_ICONS: Record<DataRequestTab, ReactNode> = {
  requests: <Icon as={Inbox} />,
  categories: <Icon as={Tags} />,
  schools: <Icon as={School} />,
  archive: <Icon as={Archive} />,
}

/** The tab buttons: the id and label of each tab with its icon. */
const TAB_ITEMS = DATA_REQUEST_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: TAB_ICONS[item.key] }))

/**
 * The data requests the diocese sends to its Catholic schools through the legacy school system (legacy `/category-list` and its tabs; menu
 * "Data Request", feature 52): the active requests, the categories, the status per school and the archive, as tabs inside one panel (a primary card; each tab's table is one level deeper, F-28). The legacy
 * API cannot page, so every tab's table is in client mode. The tab to open can come in `location.state` (`{ tab }`) from the submissions page.
 */
export default function DataRequestListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess(DATA_REQUEST_PATHS.list)
  //#endregion

  //#region States
  const [tab, setTab] = useState<DataRequestTab>(() => tabFromState(location.state))
  const [addingCategory, setAddingCategory] = useState(false)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={DATA_REQUEST_TITLE}
        actions={access.canWrite ? (
          <Row gap={2}>
            <Show when={tab === 'categories'}>
              <Button id="btnAddCategory" variant="outline" startIcon={<Icon as={Plus} />} onClick={() => { setAddingCategory(true) }}>Add Category</Button>
            </Show>
            <Button id="btnAddDataRequest" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(DATA_REQUEST_PATHS.add) }}>Add Data Request</Button>
          </Row>
        ) : undefined}
      />
      <PrimaryCard id="sectionDataRequests">
        <Stack gap={4}>
          <ButtonNavbar id="navDataRequests" ariaLabel="Choose Section" items={TAB_ITEMS} value={tab} onChange={setTab} />
          <Show when={tab === 'requests'}><RequestsTab canWrite={access.canWrite} /></Show>
          <Show when={tab === 'categories'}><CategoriesTab canWrite={access.canWrite} /></Show>
          <Show when={tab === 'schools'}><SchoolStatusTab /></Show>
          <Show when={tab === 'archive'}><ArchiveTab canWrite={access.canWrite} /></Show>
        </Stack>
      </PrimaryCard>
      <CategoryFormModal open={addingCategory} onClose={() => { setAddingCategory(false) }} />
    </Stack>
  )
  //#endregion
}
